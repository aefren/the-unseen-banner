using System.Text.RegularExpressions;
using TheUnseenBanner.Companion;

const string ModName = "The Unseen Banner";
const string ModVersion = "1.8.0";

// Explicit flag, then UNSEEN_BANNER_LANG, then the language of the installed
// translation pack read from the game's log, then English. Resolved once so the
// already-running branch and the normal start always agree.
string logPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    "Battle Brothers", "log.html");
string language = ResolveLanguage(args, logPath);

// Set when the game itself started this process. install.bat registers the
// unseenbanner: link with this flag in its command, and the mod opens that link
// as soon as its interface is up, so a player who starts Battle Brothers from
// Steam gets the voice without any launcher.
bool fromGame = args.Any(a => string.Equals(a, "--from-game", StringComparison.OrdinalIgnoreCase));

// One companion per desktop session. Each instance waits for the game on its own, so
// a launcher run twice - the game slow to appear, Steam stuck on a dialog nobody can
// see - left several waiting, and all of them woke when the game finally started and
// said every line once each. Checked before Diagnostics.Init on purpose: the running
// instance holds companion.log open, and a second one must not even try to take it.
// The OS frees the mutex with the process, so a crashed companion never locks out the
// next one.
using var instanceLock = new Mutex(true, @"Local\TheUnseenBanner.Companion", out bool firstInstance);
if (!firstInstance)
{
    // The game asks for the companion on every launch, including the ones that
    // came through play-unseen-banner.bat, which started it a moment earlier. That
    // one is already speaking; saying so would greet every such launch with a
    // sentence about nothing.
    if (fromGame) return;

    // A blind player who launches again hears nothing new otherwise, and cannot
    // look for a window to learn that the voice is already there.
    L10n.Init(language);
    Speech.Init();
    Speech.Speak(L10n.T("companion.already_running"));
    // NVDA speaks in its own process, but a SAPI fallback speaks in ours and stops
    // when Tolk unloads. Nobody is waiting on this process; let the sentence finish.
    Thread.Sleep(3000);
    Speech.Shutdown();
    return;
}

// The link is registered with Windows, so anything can open it: a page in a
// browser, a shortcut. When the game asks, the game is running by definition;
// when it is not, nobody asked for the voice. Checked before Diagnostics.Init so a
// stray start does not overwrite the log of the last real session.
if (fromGame && !GameWatch.IsRunning()) return;

// Before any other line, because there is no console to print to and everything
// written before the redirect is written to nowhere.
Diagnostics.Init(ModVersion);

L10n.Init(language);

Console.WriteLine($"{ModName} companion — v{ModVersion}");
Console.WriteLine("Loading Tolk...");

string sonarConfig = Path.Combine(AppContext.BaseDirectory, "sonar.json");
CombatSonar.Init(sonarConfig);
// The map sonar reads the same file and streams through its own device, so the
// two never contend for a playback slot.
WorldSonar.Init(sonarConfig);
Speech.Init();
Speech.Speak(L10n.F("companion.loaded", ModVersion));

using var bridgeCts = new CancellationTokenSource();
// Started by the game, the companion comes up after the mod has already begun to
// speak, so it reads this session's log from the top: the game empties log.html
// when it starts, and nothing in it predates this launch.
LogBridge.Watch(logPath, bridgeCts.Token, fromStart: fromGame);
Console.WriteLine($"[LogBridge] Watching {logPath}");

// The game is the switch now. Nobody can press Enter in a window that does not
// exist, and a companion left running after the game closed was the other half of
// the problem: the next launch started a second one, and two instances tailing the
// same log said every line twice.
GameWatch.WaitForGameToClose(bridgeCts.Token);

bridgeCts.Cancel();
WorldSonar.Shutdown();
CombatSonar.Shutdown();
Speech.Shutdown();
Diagnostics.Shutdown();

// Language codes become file names under lang/, so only plain lowercase ASCII
// letters of 2 to 5 characters are accepted; anything else falls through to the
// next source rather than pointing L10n at an unexpected path.
static string ResolveLanguage(string[] args, string logPath)
{
    for (int i = 0; i < args.Length; i++)
    {
        string? code = null;
        if (string.Equals(args[i], "--lang", StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 < args.Length) code = args[i + 1];
            else continue;
        }
        else if (args[i].StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
        {
            code = args[i].Substring("--lang=".Length);
        }
        else continue;

        if (NormalizeLanguage(code) is string fromArgs) return fromArgs;
    }

    if (NormalizeLanguage(Environment.GetEnvironmentVariable("UNSEEN_BANNER_LANG")) is string fromEnv)
        return fromEnv;

    // The translation pack registers with Modern Hooks as
    // "Battle Brothers en Español (mod_battle_brothers_es)", so its suffix is the
    // language the player already reads in game and needs no extra setup.
    try
    {
        if (File.Exists(logPath))
        {
            // The game keeps log.html open for writing while it runs, so the
            // default share mode fails; read what is there without blocking it.
            using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            Match match = Regex.Match(
                reader.ReadToEnd(),
                @"\(mod_battle_brothers_([a-z]{2,5})\)",
                RegexOptions.IgnoreCase);
            if (match.Success && NormalizeLanguage(match.Groups[1].Value) is string fromLog)
                return fromLog;
        }
    }
    catch (Exception)
    {
        // A missing or unreadable log must never stop the companion; English is safe.
    }

    return L10n.DefaultLanguage;
}

static string? NormalizeLanguage(string? code)
{
    if (string.IsNullOrWhiteSpace(code)) return null;
    code = code.Trim().ToLowerInvariant();
    return Regex.IsMatch(code, @"^[a-z]{2,5}\z") ? code : null;
}

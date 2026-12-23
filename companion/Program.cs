using TheUnseenBanner.Companion;

const string ModName = "The Unseen Banner";
const string ModVersion = "1.8.0";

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
    L10n.Init(L10n.DefaultLanguage);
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

// TODO: let the player choose the language; "en" for now. Not on the roadmap yet.
L10n.Init(L10n.DefaultLanguage);

Console.WriteLine($"{ModName} companion — v{ModVersion}");
Console.WriteLine("Loading Tolk...");

string sonarConfig = Path.Combine(AppContext.BaseDirectory, "sonar.json");
CombatSonar.Init(sonarConfig);
// The map sonar reads the same file and streams through its own device, so the
// two never contend for a playback slot.
WorldSonar.Init(sonarConfig);
Speech.Init();
Speech.Speak(L10n.F("companion.loaded", ModVersion));

string logPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    "Battle Brothers", "log.html");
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

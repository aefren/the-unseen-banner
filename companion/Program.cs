using TheUnseenBanner.Companion;

const string ModName = "The Unseen Banner";
const string ModVersion = "1.3";

// TODO: read from a config file once one exists (roadmap 6.0); "en" for now.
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
LogBridge.Watch(logPath, bridgeCts.Token);
Console.WriteLine($"[LogBridge] Watching {logPath}");

Console.WriteLine("Press Enter to exit.");
Console.ReadLine();

bridgeCts.Cancel();
WorldSonar.Shutdown();
CombatSonar.Shutdown();
Speech.Shutdown();

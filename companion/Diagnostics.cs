namespace TheUnseenBanner.Companion;

/// <summary>Where the companion's own chatter goes once it has no console.
///
/// Hiding the console window (WinExe in the csproj) would otherwise throw away every
/// diagnostic in the app - the waveOut return codes, the sonar's parsed settings, the
/// log path it settled on, Tolk's verdict on which screen reader answered. Those lines
/// are how a problem in the voice layer gets found at all, and they are worth more than
/// a window nobody can see.
///
/// Rather than rewrite three dozen Console.WriteLine calls into a logger, the console
/// itself is pointed at a file: every existing call keeps working, untouched, and so
/// does every future one. Written beside the uninstall manifest in LOCALAPPDATA, which
/// is writable wherever the player unpacked the release - a log next to the exe is not,
/// if that happens to be under Program Files.
///
/// Truncated on each run, like the game's own log.html: the interesting session is
/// always the one that just went wrong.</summary>
internal static class Diagnostics
{
    private static StreamWriter? _writer;

    internal static string? Path { get; private set; }

    /// <summary>Redirects the console streams to the log file. Never throws: a
    /// companion that cannot open its log still has a game to speak for.</summary>
    internal static void Init(string version)
    {
        try
        {
            string folder = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TheUnseenBanner");
            Directory.CreateDirectory(folder);

            string path = System.IO.Path.Combine(folder, "companion.log");
            _writer = new StreamWriter(path, false) { AutoFlush = true };
            Console.SetOut(_writer);
            Console.SetError(_writer);
            Path = path;

            Console.WriteLine($"=== The Unseen Banner companion v{version}, "
                + $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");

            // A windowless process that dies takes its reason with it: no console to
            // print the stack to, and nothing on screen to say it happened at all.
            // The player would only notice that the voice went quiet.
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                try
                {
                    Console.WriteLine("=== unhandled exception ===");
                    Console.WriteLine(e.ExceptionObject?.ToString() ?? "(no detail)");
                    _writer?.Flush();
                }
                catch (Exception)
                {
                    // Nothing left to report it to.
                }
            };
        }
        catch (Exception)
        {
            _writer = null;
            Path = null;
        }
    }

    internal static void Shutdown()
    {
        StreamWriter? writer = _writer;
        _writer = null;
        if (writer == null) return;

        try
        {
            Console.WriteLine("=== companion closed ===");
            writer.Flush();
            writer.Dispose();
        }
        catch (Exception)
        {
            // Nothing left to report it to.
        }
    }
}

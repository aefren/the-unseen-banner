using System.Diagnostics;

namespace TheUnseenBanner.Companion;

/// <summary>Ties the companion's life to the game's.
///
/// The companion used to stay up until someone pressed Enter in its console window,
/// which asked a blind player to find and close a window they cannot see - and a
/// forgotten one kept running after the game was gone, so the next launch left two
/// instances tailing the same log and saying everything twice.
///
/// There is no parent-child relationship to lean on: play.bat starts the two side by
/// side, a player may start the companion by hand and the game through Steam in
/// whichever order they please, and even when the game starts the companion itself
/// (the unseenbanner: link, see Program.cs) it does so through the Windows shell,
/// which leaves no handle to wait on. So the game is found by process name and simply
/// watched.
///
/// Polled rather than waited on with a process handle, which is the duller choice and
/// the right one here: a launcher that hands off to another executable, a game started
/// after the companion, several matching processes at once - polling treats all of them
/// the same and cannot throw for want of rights on another process. Once a second
/// against three names costs nothing measurable next to the log tail's ten.</summary>
internal static class GameWatch
{
    /// <summary>Process names, without the .exe. The Steam build is the one players
    /// run; bb-launcher-steam is the development launcher play.bat uses, and it IS the
    /// game process rather than a parent of it, which is why both are listed.</summary>
    private static readonly string[] Names =
    {
        "BattleBrothers",
        "bb-launcher-steam",
        "bb-launcher",
    };

    private const int PollMilliseconds = 1000;

    /// <summary>How many consecutive empty polls it takes to call the game gone. Two,
    /// so a launcher that exits the instant it has spawned the real process cannot be
    /// read as the player quitting.</summary>
    private const int MissesBeforeExit = 2;

    /// <summary>Whether any of the game's processes is up right now. Also asked once
    /// at startup by a companion the game is supposed to have started.</summary>
    internal static bool IsRunning()
    {
        foreach (string name in Names)
        {
            Process[] found;
            try
            {
                found = Process.GetProcessesByName(name);
            }
            catch (Exception)
            {
                // A process list we cannot read is not a game we can declare dead.
                return true;
            }

            try
            {
                if (found.Length > 0) return true;
            }
            finally
            {
                foreach (Process p in found) p.Dispose();
            }
        }

        return false;
    }

    /// <summary>Blocks until the game has been seen running and has then gone away.
    ///
    /// Waiting for it to appear first is what makes the order of the two launches
    /// irrelevant, and it is also the reason this never exits on its own when the
    /// companion is started alone to try the voice out: with no game yet, there is
    /// nothing to outlive.</summary>
    internal static void WaitForGameToClose(CancellationToken token)
    {
        while (!token.IsCancellationRequested && !IsRunning())
        {
            if (token.WaitHandle.WaitOne(PollMilliseconds)) return;
        }

        if (token.IsCancellationRequested) return;
        Console.WriteLine("[GameWatch] The game is running; the companion will close with it.");

        int misses = 0;
        while (!token.IsCancellationRequested && misses < MissesBeforeExit)
        {
            if (token.WaitHandle.WaitOne(PollMilliseconds)) return;
            misses = IsRunning() ? 0 : misses + 1;
        }

        if (!token.IsCancellationRequested)
        {
            Console.WriteLine("[GameWatch] The game has closed; shutting the companion down.");
        }
    }
}

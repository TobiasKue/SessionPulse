namespace SessionPulse.Core.Platform;

/// <summary>
/// ShellHarbor, a terminal app that can show a Claude Code session itself: its shells run under a daemon process
/// named <c>harbor-daemon</c> (inside ShellHarbor.app or a copy elsewhere, so the name counts, not the path),
/// and it opens a session through <c>shellharbor://open?claudeSession=&lt;id&gt;&amp;pid=&lt;CLAUDE_PID&gt;</c>.
/// </summary>
public static class ShellHarbor
{
    /// <summary>Executable name of ShellHarbor's daemon, without path and extension.</summary>
    public const string DaemonName = "harbor-daemon";

    private const int MaxDepth = 8;

    /// <summary>Process names of Claude Code itself: the native build, or the npm package on Node.</summary>
    private static readonly HashSet<string> ClaudeProcesses = new(StringComparer.Ordinal) { "claude", "node" };

    /// <summary>
    /// True if the Claude Code process <paramref name="processId"/> runs in a ShellHarbor terminal (macOS):
    /// <c>harbor-daemon</c> is among its ancestors. <paramref name="process"/> gives parent id and executable
    /// path (ps -o comm) of a process, or null if it is gone.
    /// </summary>
    public static bool Hosts(int processId, Func<int, (int Parent, string Command)?> process) =>
        HasDaemonAbove(processId, id => process(id) is { } p ? (p.Parent, NameOf(p.Command)) : null);

    /// <summary>Like <see cref="Hosts(int, Func{int, ValueTuple{int, string}?})"/>, for Windows' process tree.</summary>
    public static bool Hosts(int processId, IProcessTree tree) =>
        HasDaemonAbove(processId, id => tree.NameOf(id) is { } name ? (tree.ParentOf(id), NameOf(name)) : null);

    /// <summary>The URI that makes ShellHarbor show the session, with both values URL-encoded.</summary>
    public static string OpenUri(string claudeSession, int processId) =>
        "shellharbor://open?claudeSession=" + Uri.EscapeDataString(claudeSession)
        + "&pid=" + Uri.EscapeDataString(processId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static bool HasDaemonAbove(int processId, Func<int, (int Parent, string Name)?> process)
    {
        // A recycled id would point at some unrelated program.
        if (processId <= 0 || process(processId) is not { } self || !ClaudeProcesses.Contains(self.Name))
        {
            return false;
        }

        var seen = new HashSet<int> { processId };
        for (var id = self.Parent; id > 1 && seen.Count <= MaxDepth && seen.Add(id);)
        {
            if (process(id) is not { } info)
            {
                return false;
            }

            if (info.Name == DaemonName)
            {
                return true;
            }

            id = info.Parent;
        }

        return false;
    }

    /// <summary>File name without directory, login dash and .exe, in lower case.</summary>
    private static string NameOf(string command)
    {
        var name = command[(command.LastIndexOfAny(['/', '\\']) + 1)..].TrimStart('-').ToLowerInvariant();
        return name.EndsWith(".exe", StringComparison.Ordinal) ? name[..^4] : name;
    }
}

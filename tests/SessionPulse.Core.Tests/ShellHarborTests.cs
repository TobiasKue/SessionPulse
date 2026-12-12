using SessionPulse.Core.Platform;

namespace SessionPulse.Core.Tests;

public class ShellHarborTests
{
    private static Func<int, (int Parent, string Command)?> Tree(params (int Id, int Parent, string Command)[] processes) =>
        id => processes.Where(p => p.Id == id).Select(p => ((int, string)?)(p.Parent, p.Command)).FirstOrDefault();

    [Theory]
    [InlineData("/Applications/ShellHarbor.app/Contents/MacOS/harbor-daemon")]
    [InlineData("/Users/me/Library/Application Support/ShellHarbor/bin/harbor-daemon")]
    [InlineData("harbor-daemon")]
    public void DaemonAboveTheShellIsFoundWhereverItRunsFrom(string daemon)
    {
        var tree = Tree(
            (1, 0, "/sbin/launchd"),
            (500, 1, daemon),
            (501, 500, "-zsh"),
            (502, 501, "claude"));

        Assert.True(ShellHarbor.Hosts(502, tree));
    }

    [Fact]
    public void OtherTerminalsAreNotShellHarbor()
    {
        var tree = Tree(
            (1076, 1, "/System/Applications/Utilities/Terminal.app/Contents/MacOS/Terminal"),
            (45355, 1076, "login"),
            (45356, 45355, "-zsh"),
            (45425, 45356, "claude"));

        Assert.False(ShellHarbor.Hosts(45425, tree));
    }

    [Fact]
    public void RecycledOrUnknownProcessIsNotShellHarbor()
    {
        var tree = Tree((500, 1, "harbor-daemon"), (501, 500, "-zsh"), (502, 501, "vim"));

        Assert.False(ShellHarbor.Hosts(502, tree));   // not Claude Code
        Assert.False(ShellHarbor.Hosts(501, tree));
        Assert.False(ShellHarbor.Hosts(0, tree));
        Assert.False(ShellHarbor.Hosts(99, tree));
    }

    [Fact]
    public void ParentLoopEnds()
    {
        var tree = Tree((7, 8, "node"), (8, 9, "zsh"), (9, 8, "zsh"));

        Assert.False(ShellHarbor.Hosts(7, tree));
    }

    [Fact]
    public void WindowsDaemonIsFoundInTheProcessTree()
    {
        var inHarbor = new FakeTree((10, 4, "explorer"), (20, 10, "harbor-daemon"), (21, 20, "pwsh"), (22, 21, "claude"));
        var inTerminal = new FakeTree((30, 4, "windowsterminal"), (31, 30, "cmd"), (32, 31, "claude"));

        Assert.True(ShellHarbor.Hosts(22, inHarbor));
        Assert.False(ShellHarbor.Hosts(32, inTerminal));
    }

    [Theory]
    [InlineData("3f2a-9c", 4242, "shellharbor://open?claudeSession=3f2a-9c&pid=4242")]
    [InlineData("a b&c=d/e?", 7, "shellharbor://open?claudeSession=a%20b%26c%3Dd%2Fe%3F&pid=7")]
    public void OpenUriEncodesItsValues(string session, int pid, string expected) =>
        Assert.Equal(expected, ShellHarbor.OpenUri(session, pid));

    private sealed class FakeTree(params (int Id, int Parent, string Name)[] processes) : IProcessTree
    {
        public string? NameOf(int processId) => processes.Where(p => p.Id == processId).Select(p => p.Name).FirstOrDefault();

        public int ParentOf(int processId) => processes.Where(p => p.Id == processId).Select(p => p.Parent).FirstOrDefault();

        public int ConsoleHostOf(int processId) => 0;

        public bool HasWindow(int processId) => false;

        public IReadOnlyList<int> ProcessesNamed(string name) => [.. processes.Where(p => p.Name == name).Select(p => p.Id)];
    }
}

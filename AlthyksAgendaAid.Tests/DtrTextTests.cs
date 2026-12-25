using AlthyksAgendaAid.Services;
using Xunit;

namespace AlthyksAgendaAid.Tests;

public class DtrTextTests
{
    private const string Open = "\ue05c";
    private const string Done = "\ue05b";
    private const string ProgressOpen = "\ue040";
    private const string ProgressClose = "\ue041";

    [Fact]
    public void PlainText_OpenAndDoneOnly() =>
        Assert.Equal($"{Open} 3 {Done} 2", DtrService.PlainText(new TaskCounts(3, 2, 0, 3, 0)));

    [Fact]
    public void PlainText_ShowsDueInBrackets() =>
        Assert.Equal($"{Open} 3 (1) {Done} 2", DtrService.PlainText(new TaskCounts(3, 2, 1, 3, 0)));

    [Fact]
    public void PlainText_ShowsInProgress() =>
        Assert.Equal($"{Open} 3 {ProgressOpen} 1 {ProgressClose} {Done} 2",
            DtrService.PlainText(new TaskCounts(3, 2, 0, 2, 1)));
}

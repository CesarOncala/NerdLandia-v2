using NerdLandia.Application.Common;

namespace NerdLandia.UnitTests.Application;

public class InterleaveTests
{
    [Fact]
    public void Merges_round_robin_and_keeps_leftovers()
    {
        IReadOnlyList<IReadOnlyList<string>> sources = [["m1", "m2", "m3"], ["t1"], [], ["g1", "g2"]];

        sources.Interleave().ShouldBe(["m1", "t1", "g1", "m2", "g2", "m3"]);
    }

    [Fact]
    public void Empty_sources_give_empty_result()
    {
        IReadOnlyList<IReadOnlyList<int>> sources = [];

        sources.Interleave().ShouldBeEmpty();
    }
}

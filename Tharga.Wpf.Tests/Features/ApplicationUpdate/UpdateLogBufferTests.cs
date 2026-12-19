using Tharga.Wpf.ApplicationUpdate;

namespace Tharga.Wpf.Tests.Features.ApplicationUpdate;

public class UpdateLogBufferTests
{
    [Fact]
    public void Snapshot_Returns_Entries_Oldest_First()
    {
        var sut = new UpdateLogBuffer(10);
        sut.Add("a");
        sut.Add("b");

        Assert.Equal(["a", "b"], sut.Snapshot());
    }

    [Fact]
    public void Add_Beyond_Capacity_Drops_The_Oldest_Entries()
    {
        var sut = new UpdateLogBuffer(3);
        foreach (var entry in new[] { "1", "2", "3", "4", "5" }) sut.Add(entry);

        Assert.Equal(["3", "4", "5"], sut.Snapshot());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_Rejects_A_Capacity_Below_One(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UpdateLogBuffer(capacity));
    }

    [Fact]
    public void Snapshot_Is_Not_Affected_By_Later_Adds()
    {
        var sut = new UpdateLogBuffer(10);
        sut.Add("a");
        var snapshot = sut.Snapshot();

        sut.Add("b");

        Assert.Equal(["a"], snapshot);
    }

    [Fact]
    public async Task Concurrent_Adds_And_Snapshots_Neither_Throw_Nor_Lose_Entries()
    {
        const int writers = 8;
        const int perWriter = 2_000;
        var sut = new UpdateLogBuffer(writers * perWriter);

        var adding = Enumerable.Range(0, writers)
            .Select(w => Task.Run(() =>
            {
                for (var i = 0; i < perWriter; i++) sut.Add($"{w}:{i}");
            }))
            .ToArray();
        var reading = Task.Run(() =>
        {
            while (!adding.All(t => t.IsCompleted))
            {
                foreach (var _ in sut.Snapshot()) { }
            }
        });

        await Task.WhenAll(adding.Append(reading));

        Assert.Equal(writers * perWriter, sut.Snapshot().Distinct().Count());
    }

    [Fact]
    public void The_Shared_Update_Log_Is_Bounded()
    {
        Assert.Equal(ApplicationUpdateStateServiceBase.UpdateLogCapacity, ApplicationUpdateStateServiceBase.UpdateLog.Capacity);
    }
}

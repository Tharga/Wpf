using Tharga.Wpf.ApplicationUpdate;

namespace Tharga.Wpf.Tests.Features.ApplicationUpdate;

public class VelopackUpdateMessageTests
{
    [Theory]
    [InlineData(1, 100, 1000, 10, true)]
    [InlineData(10, 300, 1000, 10, true)]
    [InlineData(0, 0, 1000, 10, false)]
    [InlineData(11, 300, 1000, 10, false)]
    [InlineData(3, 1500, 1000, 10, false)]
    [InlineData(1, 100, 1000, -1, false)]
    public void Uses_Deltas_Mirrors_The_Fallback_Rule(int deltaCount, long deltaSize, long fullSize, int maximumDeltasBeforeFallback, bool expected)
    {
        var result = VelopackUpdateMessage.UsesDeltas(deltaCount, deltaSize, fullSize, maximumDeltasBeforeFallback);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 2, "version 2.4.1 (delta 1 of 2)")]
    [InlineData(1, 2, "version 2.4.1 (delta 2 of 2)")]
    [InlineData(2, 2, "version 2.4.1 (delta 2 of 2)")]
    [InlineData(0, 1, "version 2.4.1 (delta 1 of 1)")]
    [InlineData(4, 5, "version 2.4.1 (delta 5 of 5)")]
    public void Delta_Counter_Shows_The_Delta_Being_Worked_Towards(int finishedCount, int totalCount, string expected)
    {
        var result = VelopackUpdateMessage.BuildDelta("2.4.1", finishedCount, totalCount);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Full_Message()
    {
        var result = VelopackUpdateMessage.BuildFull("2.4.1");

        Assert.Equal("version 2.4.1 (full)", result);
    }

    [Theory]
    [InlineData(1, "Applying 1 delta.")]
    [InlineData(2, "Applying 2 deltas.")]
    [InlineData(10, "Applying 10 deltas.")]
    public void Applying_Message(int totalCount, string expected)
    {
        var result = VelopackUpdateMessage.BuildApplying(totalCount);

        Assert.Equal(expected, result);
    }
}

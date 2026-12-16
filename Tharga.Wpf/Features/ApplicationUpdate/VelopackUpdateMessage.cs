namespace Tharga.Wpf.ApplicationUpdate;

internal static class VelopackUpdateMessage
{
    public static bool UsesDeltas(int deltaCount, long deltaSize, long fullSize, int maximumDeltasBeforeFallback)
    {
        return deltaCount > 0 && deltaCount <= maximumDeltasBeforeFallback && deltaSize <= fullSize;
    }

    public static string BuildDelta(string targetVersion, int finishedCount, int totalCount)
    {
        var current = Math.Min(finishedCount + 1, totalCount);
        return $"version {targetVersion} (delta {current} of {totalCount})";
    }

    public static string BuildFull(string targetVersion)
    {
        return $"version {targetVersion} (full)";
    }

    public static string BuildApplying(int totalCount)
    {
        return totalCount == 1
            ? "Applying 1 delta."
            : $"Applying {totalCount} deltas.";
    }
}

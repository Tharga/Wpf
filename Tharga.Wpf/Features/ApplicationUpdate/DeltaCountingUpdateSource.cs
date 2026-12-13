using System.IO;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Tharga.Wpf.ApplicationUpdate;

internal class DeltaCountingUpdateSource : IUpdateSource
{
    private readonly Lock _gate = new();
    private int _finishedDeltaCount;

    public DeltaCountingUpdateSource(IUpdateSource inner)
    {
        Inner = inner;
    }

    public IUpdateSource Inner { get; }

    public event EventHandler<int> DeltaDownloaded;
    public event EventHandler FullDownloadStarted;

    public static DeltaCountingUpdateSource Create(string urlOrPath)
    {
        IUpdateSource inner = IsHttpUrl(urlOrPath)
            ? new SimpleWebSource(urlOrPath)
            : new SimpleFileSource(new DirectoryInfo(urlOrPath));
        return new DeltaCountingUpdateSource(inner);
    }

    public Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string appId, string channel, Guid? stagingId = null, VelopackAsset latestLocalRelease = null)
    {
        return Inner.GetReleaseFeed(logger, appId, channel, stagingId, latestLocalRelease);
    }

    public async Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset releaseEntry, string localFile, Action<int> progress, CancellationToken cancelToken = default)
    {
        if (releaseEntry.Type == VelopackAssetType.Full) FullDownloadStarted?.Invoke(this, EventArgs.Empty);

        await Inner.DownloadReleaseEntry(logger, releaseEntry, localFile, progress, cancelToken);

        if (releaseEntry.Type != VelopackAssetType.Delta) return;

        // Raised under the lock so parallel downloads report their counts in order.
        lock (_gate)
        {
            _finishedDeltaCount++;
            DeltaDownloaded?.Invoke(this, _finishedDeltaCount);
        }
    }

    private static bool IsHttpUrl(string urlOrPath)
    {
        return Uri.TryCreate(urlOrPath, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}

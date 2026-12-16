using System.IO;
using Moq;
using Tharga.Wpf.ApplicationUpdate;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Tharga.Wpf.Tests.Features.ApplicationUpdate;

public class DeltaCountingUpdateSourceTests
{
    [Theory]
    [InlineData("https://updates.example/app")]
    [InlineData("http://updates.example/app")]
    public void A_Web_Address_Uses_A_Web_Source(string clientLocation)
    {
        var sut = DeltaCountingUpdateSource.Create(clientLocation);

        var inner = Assert.IsType<SimpleWebSource>(sut.Inner);
        Assert.Equal(new Uri(clientLocation), inner.BaseUri);
    }

    [Fact]
    public void A_Folder_Uses_A_File_Source()
    {
        var folder = Path.Combine(Path.GetTempPath(), "releases");

        var sut = DeltaCountingUpdateSource.Create(folder);

        var inner = Assert.IsType<SimpleFileSource>(sut.Inner);
        Assert.Equal(folder, inner.BaseDirectory.FullName);
    }

    [Fact]
    public async Task The_Release_Feed_Comes_From_The_Inner_Source()
    {
        var feed = new VelopackAssetFeed();
        var inner = new Mock<IUpdateSource>();
        inner.Setup(x => x.GetReleaseFeed(It.IsAny<IVelopackLogger>(), "app", "win", null, null)).ReturnsAsync(feed);
        var sut = new DeltaCountingUpdateSource(inner.Object);

        var result = await sut.GetReleaseFeed(Mock.Of<IVelopackLogger>(), "app", "win");

        Assert.Same(feed, result);
    }

    [Fact]
    public async Task Each_Finished_Delta_Download_Is_Counted()
    {
        var inner = new Mock<IUpdateSource>();
        var sut = new DeltaCountingUpdateSource(inner.Object);
        var counts = new List<int>();
        sut.DeltaDownloaded += (_, count) => counts.Add(count);

        await DownloadAsync(sut, VelopackAssetType.Delta);
        await DownloadAsync(sut, VelopackAssetType.Delta);

        Assert.Equal(new[] { 1, 2 }, counts);
        inner.Verify(x => x.DownloadReleaseEntry(It.IsAny<IVelopackLogger>(), It.IsAny<VelopackAsset>(), It.IsAny<string>(), It.IsAny<Action<int>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Deltas_Finishing_Together_Are_Reported_In_Order()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var inner = new Mock<IUpdateSource>();
        inner.Setup(x => x.DownloadReleaseEntry(It.IsAny<IVelopackLogger>(), It.IsAny<VelopackAsset>(), It.IsAny<string>(), It.IsAny<Action<int>>(), It.IsAny<CancellationToken>())).Returns(() => gate.Task);
        var sut = new DeltaCountingUpdateSource(inner.Object);
        var counts = new List<int>();
        sut.DeltaDownloaded += (_, count) => { lock (counts) counts.Add(count); };

        var downloads = Enumerable.Range(0, 4).Select(_ => Task.Run(() => DownloadAsync(sut, VelopackAssetType.Delta))).ToArray();
        gate.SetResult();
        await Task.WhenAll(downloads);

        Assert.Equal(new[] { 1, 2, 3, 4 }, counts);
    }

    [Fact]
    public async Task A_Failed_Delta_Download_Is_Not_Counted()
    {
        var inner = new Mock<IUpdateSource>();
        inner.Setup(x => x.DownloadReleaseEntry(It.IsAny<IVelopackLogger>(), It.IsAny<VelopackAsset>(), It.IsAny<string>(), It.IsAny<Action<int>>(), It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("Download failed."));
        var sut = new DeltaCountingUpdateSource(inner.Object);
        var counted = false;
        sut.DeltaDownloaded += (_, _) => counted = true;

        await Assert.ThrowsAsync<IOException>(() => DownloadAsync(sut, VelopackAssetType.Delta));

        Assert.False(counted);
    }

    [Fact]
    public async Task A_Full_Download_Is_Announced_And_Not_Counted_As_A_Delta()
    {
        var sut = new DeltaCountingUpdateSource(Mock.Of<IUpdateSource>());
        var fullStarted = 0;
        var deltaCounted = false;
        sut.FullDownloadStarted += (_, _) => fullStarted++;
        sut.DeltaDownloaded += (_, _) => deltaCounted = true;

        await DownloadAsync(sut, VelopackAssetType.Full);

        Assert.Equal(1, fullStarted);
        Assert.False(deltaCounted);
    }

    [Fact]
    public async Task The_Download_Arguments_Reach_The_Inner_Source()
    {
        var inner = new Mock<IUpdateSource>();
        var sut = new DeltaCountingUpdateSource(inner.Object);
        var logger = Mock.Of<IVelopackLogger>();
        var asset = new VelopackAsset { Type = VelopackAssetType.Delta };
        Action<int> progress = _ => { };
        using var cancellation = new CancellationTokenSource();

        await sut.DownloadReleaseEntry(logger, asset, "local.nupkg", progress, cancellation.Token);

        inner.Verify(x => x.DownloadReleaseEntry(logger, asset, "local.nupkg", progress, cancellation.Token), Times.Once);
    }

    private static Task DownloadAsync(DeltaCountingUpdateSource sut, VelopackAssetType type)
    {
        return sut.DownloadReleaseEntry(Mock.Of<IVelopackLogger>(), new VelopackAsset { Type = type }, "local.nupkg", _ => { }, CancellationToken.None);
    }
}

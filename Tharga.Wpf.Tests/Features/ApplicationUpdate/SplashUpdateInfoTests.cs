using Moq;
using Tharga.Wpf.ApplicationUpdate;

namespace Tharga.Wpf.Tests.Features.ApplicationUpdate;

public class SplashUpdateInfoTests
{
    [Fact]
    public void A_New_Message_Is_Added()
    {
        var splash = new Mock<ISplash>();

        ApplicationUpdateStateServiceBase.ShowUpdateInfo(splash.Object, new UpdateInfoEventArgs("Installing."));

        splash.Verify(x => x.UpdateInfo("Installing."), Times.Once);
        splash.Verify(x => x.ReplaceLastInfo(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void A_Message_That_Replaces_The_Previous_One_Replaces_The_Last_Line()
    {
        var splash = new Mock<ISplash>();

        ApplicationUpdateStateServiceBase.ShowUpdateInfo(splash.Object, new UpdateInfoEventArgs("Downloading version 2.4.1 (delta 2 of 2).", true));

        splash.Verify(x => x.ReplaceLastInfo("Downloading version 2.4.1 (delta 2 of 2)."), Times.Once);
        splash.Verify(x => x.UpdateInfo(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void No_Splash_Is_Ignored()
    {
        ApplicationUpdateStateServiceBase.ShowUpdateInfo(null, new UpdateInfoEventArgs("Installing.", true));
    }

    [Fact]
    public void A_Custom_Splash_Without_Replace_Shows_The_Message_As_A_New_Line()
    {
        var splash = new AppendOnlySplash();

        ((ISplash)splash).ReplaceLastInfo("Downloading version 2.4.1 (delta 2 of 2).");

        Assert.Equal(new[] { "Downloading version 2.4.1 (delta 2 of 2)." }, splash.Messages);
    }

    private sealed class AppendOnlySplash : ISplash
    {
        public List<string> Messages { get; } = new();
        public bool IsCloseButtonVisible => false;
        public void UpdateInfo(string message) => Messages.Add(message);
        public void Show() { }
        public void Hide() { }
        public void SetErrorMessage(string message) { }
        public void ShowCloseButton() { }
        public void HideCloseButton() { }
        public void ShowProgress() { }
        public void HideProgress() { }
        public void Close() { }
        public void ClearMessages() => Messages.Clear();
    }
}

using Tharga.Wpf.TabNavigator;

namespace Tharga.Wpf.Tests.Features.TabNavigator;

public class TabViewDiscoveryTests
{
    private static readonly System.Reflection.Assembly[] ThisAssembly = [typeof(TabViewDiscoveryTests).Assembly];

    [Fact]
    public void Finds_Concrete_Tab_Views()
    {
        var result = ApplicationBase.GetTabViewTypes(ThisAssembly).ToArray();

        Assert.Contains(typeof(DiscoverableTabView), result);
        Assert.Contains(typeof(DerivedDiscoverableTabView), result);
    }

    [Fact]
    public void Skips_Abstract_Tab_Views()
    {
        var result = ApplicationBase.GetTabViewTypes(ThisAssembly).ToArray();

        Assert.DoesNotContain(typeof(AbstractDiscoverableTabView), result);
        Assert.DoesNotContain(typeof(TabView), result);
    }

    [Fact]
    public void Skips_Types_That_Are_Not_Tab_Views()
    {
        var result = ApplicationBase.GetTabViewTypes(ThisAssembly).ToArray();

        Assert.DoesNotContain(typeof(TabViewDiscoveryTests), result);
        Assert.All(result, t => Assert.True(typeof(TabView).IsAssignableFrom(t)));
    }

    public abstract class AbstractDiscoverableTabView : TabView;

    public class DiscoverableTabView : TabView;

    public class DerivedDiscoverableTabView : AbstractDiscoverableTabView;
}

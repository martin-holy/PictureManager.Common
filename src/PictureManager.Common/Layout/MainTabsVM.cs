using MH.UI.Controls;
using MH.Utils.Localization;
using PictureManager.Common.Localization;
using System.Reflection;

namespace PictureManager.Common.Layout;

public sealed class MainTabsSlotVM;

public sealed class MainTabsVM : TabControl {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MainTabs.";
    public const string NoTabsText = _prefix + "NoTabsText";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (NoTabsText, "Main tabs")
      ]);
    }

    public static void Register() { }
  }

  static MainTabsVM() { _loc.Register(); }

  public MainTabsVM() : base(new(Dock.Left) { StartSlot = new MainTabsSlotVM(), RotationAngle = 270, JustifyTabSize = true }) {
    CanCloseTabs = true;
    NoTabsText = L.Get(_loc.NoTabsText);
  }
}
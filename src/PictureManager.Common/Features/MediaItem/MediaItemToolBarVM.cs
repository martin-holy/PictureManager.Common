using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Layout;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaItemToolBarVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.ToolBar.";
    public const string HintThumbScale = _prefix + "ThumbScale.hint";
    public const string HintShowThumbInfo = _prefix + "ShowThumbInfo.hint";
    public const string HintCompareLimit = _prefix + "CompareLimit.hint";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (HintThumbScale, "Thumbnail scale"),
        (HintShowThumbInfo, "Show thumbnail info"),
        (HintCompareLimit, "Compare limit")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    OnPropertyChanged(nameof(HintThumbScale));
    OnPropertyChanged(nameof(HintShowThumbInfo));
    OnPropertyChanged(nameof(HintCompareLimit));
  }

  public MediaItemsViewsVM MediaItemViews { get; }
  public MainWindowVM MainWindow { get; }

  public string HintThumbScale => _loc.Get(_loc.HintThumbScale);
  public string HintShowThumbInfo => _loc.Get(_loc.HintShowThumbInfo);
  public string HintCompareLimit => _loc.Get(_loc.HintCompareLimit);

  public MediaItemToolBarVM(MediaItemsViewsVM mediaItemViews, MainWindowVM mainWindow) {
    MediaItemViews = mediaItemViews;
    MainWindow = mainWindow;
    LocalizationManager.LanguageChanged += _localize;
  }
}
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Layout;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaItemToolBarVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.ToolBar.";
    public const string TxtThumbScale = _prefix + "txt.ThumbScale";
    public const string TxtShowThumbInfo = _prefix + "txt.ShowThumbInfo";
    public const string TxtCompareLimit = _prefix + "txt.CompareLimit";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (TxtThumbScale, "Thumbnail scale"),
        (TxtShowThumbInfo, "Show thumbnail info"),
        (TxtCompareLimit, "Compare limit")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    OnPropertyChanged(nameof(TxtThumbScale));
    OnPropertyChanged(nameof(TxtShowThumbInfo));
    OnPropertyChanged(nameof(TxtCompareLimit));
  }

  public MediaItemsViewsVM MediaItemViews { get; }
  public MainWindowVM MainWindow { get; }

  public string TxtThumbScale => _loc.Get(_loc.TxtThumbScale);
  public string TxtShowThumbInfo => _loc.Get(_loc.TxtShowThumbInfo);
  public string TxtCompareLimit => _loc.Get(_loc.TxtCompareLimit);

  public MediaItemToolBarVM(MediaItemsViewsVM mediaItemViews, MainWindowVM mainWindow) {
    MediaItemViews = mediaItemViews;
    MainWindow = mainWindow;
    LocalizationManager.LanguageChanged += _localize;
  }
}
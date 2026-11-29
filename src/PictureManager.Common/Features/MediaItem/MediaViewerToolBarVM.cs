using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Layout;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaViewerToolBarVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaViewer.ToolBar.";
    public const string TxtExpandToFill = _prefix + "txt.ExpandToFill";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (TxtExpandToFill, "Expand to fill")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    OnPropertyChanged(nameof(TxtExpandToFill));
  }

  public MediaViewerVM MediaViewer { get; }
  public MainWindowVM MainWindow { get; }

  public string TxtExpandToFill => _loc.Get(_loc.TxtExpandToFill);

  public MediaViewerToolBarVM(MediaViewerVM mediaViewer, MainWindowVM mainWindow) {
    MediaViewer = mediaViewer;
    MainWindow = mainWindow;
    LocalizationManager.LanguageChanged += _localize;
  }
}
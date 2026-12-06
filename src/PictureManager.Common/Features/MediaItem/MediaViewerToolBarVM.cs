using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Layout;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaViewerToolBarVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaViewer.ToolBar.";
    public const string HintExpandToFill = _prefix + "ExpandToFill.hint";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (HintExpandToFill, "Expand to fill")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    OnPropertyChanged(nameof(HintExpandToFill));
  }

  public MediaViewerVM MediaViewer { get; }
  public MainWindowVM MainWindow { get; }

  public string HintExpandToFill => _loc.Get(_loc.HintExpandToFill);

  public MediaViewerToolBarVM(MediaViewerVM mediaViewer, MainWindowVM mainWindow) {
    MediaViewer = mediaViewer;
    MainWindow = mainWindow;
    LocalizationManager.LanguageChanged += _localize;
  }
}
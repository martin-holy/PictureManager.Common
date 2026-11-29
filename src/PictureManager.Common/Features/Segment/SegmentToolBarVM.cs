using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System.Reflection;

namespace PictureManager.Common.Features.Segment;

public sealed class SegmentToolBarVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Segments.ToolBar.";
    public const string TxtShowSegments = _prefix + "txt.ShowSegments";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (TxtShowSegments, "Segments edit")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    OnPropertyChanged(nameof(TxtShowSegments));
  }

  public SegmentVM SegmentVM { get; }
  public string TxtShowSegments => _loc.Get(_loc.TxtShowSegments);

  public SegmentToolBarVM(SegmentVM segmentVM) {
    SegmentVM = segmentVM;
    LocalizationManager.LanguageChanged += _localize;
  }
}
using MH.UI.Tree;
using MH.Utils.Localization;
using System.Reflection;

namespace PictureManager.Common.Features.Viewer;

public sealed class ViewerTreeCategory : TreeCategory<ViewerM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Viewers.";
    public const string Title = _prefix + "Tree.Title";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Viewers"),
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    Name = _loc.Get(_loc.Title);
  }

  public ViewerTreeCategory(ViewerR r) : base(new(), Res.IconEye, _loc.Get(_loc.Title), (int)Category.Viewers, r) {
    LocalizationManager.LanguageChanged += _localize;
  }

  protected override void _onItemSelected(object o) =>
    Core.VM.Viewer.OpenDetail(o as ViewerM);
}
using MH.UI.Tree;
using MH.Utils.Localization;
using PictureManager.Common.Localization;
using System.Reflection;

namespace PictureManager.Common.Features.Viewer;

public sealed class ViewerTreeCategory(ViewerR r)
  : TreeCategory<ViewerM>(new(), Res.IconEye, L.Get(_loc.Title), (int)Category.Viewers, r) {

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
  }

  static ViewerTreeCategory() { _loc.Register(); }

  protected override void _onItemSelected(object o) =>
    Core.VM.Viewer.OpenDetail(o as ViewerM);
}
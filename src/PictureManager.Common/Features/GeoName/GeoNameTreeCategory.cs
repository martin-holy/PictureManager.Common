using MH.UI.Tree;
using MH.Utils.Localization;
using System.Reflection;

namespace PictureManager.Common.Features.GeoName;

public sealed class GeoNameTreeCategory : TreeCategory<GeoNameM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "GeoNames.";
    public const string Title = _prefix + "Tree.Title";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "GeoNames")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    Name = _loc.Get(_loc.Title);
  }

  public GeoNameTreeCategory(GeoNameR r) :
    base(new(), Res.IconLocationCheckin, _loc.Get(_loc.Title), (int)Category.GeoNames, r) {

    LocalizationManager.LanguageChanged += _localize;
  }

  protected override void _onItemSelected(object o) =>
    _ = Core.VM.ToggleDialog.Toggle(o as GeoNameM);
}
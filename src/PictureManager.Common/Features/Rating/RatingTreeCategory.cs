using MH.UI.Tree;
using MH.Utils.Localization;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Rating;

public sealed class RatingTreeCategory : TreeCategory {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Rating.";
    public const string Title = _prefix + "Tree.Title";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Ratings")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    Name = _loc.Get(_loc.Title);
  }

  public RatingTreeCategory() : base(new(), Res.IconStar, _loc.Get(_loc.Title), (int)Category.Ratings) {
    _load();
    LocalizationManager.LanguageChanged += _localize;
  }

  protected override void _onItemSelected(object o) =>
    _ = Core.VM.ToggleDialog.Toggle(o as RatingTreeM);

  private void _load() {
    for (var i = 0; i < 6; i++)
      Items.Add(new RatingTreeM(i));
  }

  public RatingTreeM GetRatingByValue(int value) =>
    Items.Cast<RatingTreeM>().Single(x => x.Rating.Value == value);
}

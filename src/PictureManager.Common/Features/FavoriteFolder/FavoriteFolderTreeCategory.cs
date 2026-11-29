using MH.UI.Tree;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Features.Folder;
using System.Reflection;

namespace PictureManager.Common.Features.FavoriteFolder;

public sealed class FavoriteFolderTreeCategory : TreeCategory<FavoriteFolderM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    public const string Title = "FavoriteFolders.Tree.Title";
    public const string Add = "FavoriteFolder.Add.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Favorites"),
        (Add, "Add to Favorites")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    Name = _loc.Get(_loc.Title);
  }

  private static void _localizeStatic() {
    AddToFavoritesCommand.Text = _loc.Get(_loc.Add);
  }

  public static RelayCommand<FolderM> AddToFavoritesCommand { get; set; } = null!;

  static FavoriteFolderTreeCategory() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public FavoriteFolderTreeCategory(FavoriteFolderR r) :
    base(new(), Res.IconFolderStar, _loc.Get(_loc.Title), (int)Category.FavoriteFolders, r) {
    CanMoveItem = true;
    AddToFavoritesCommand = new(x => r.ItemCreate(x!), x => x != null, null, _loc.Get(_loc.Add));

    LocalizationManager.LanguageChanged += _localize;
  }

  protected override void _onItemSelected(object o) =>
    Core.R.Folder.Tree.Category.ScrollTo((o as FavoriteFolderM)?.Folder);
}
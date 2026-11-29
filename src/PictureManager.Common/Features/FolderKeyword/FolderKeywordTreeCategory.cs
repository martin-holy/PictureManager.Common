using MH.UI.Controls;
using MH.UI.Tree;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Features.Folder;
using System.Reflection;

namespace PictureManager.Common.Features.FolderKeyword;

public sealed class FolderKeywordTreeCategory : TreeCategory<FolderM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "FolderKeywords.";
    public const string Title = _prefix + "Tree.Title";
    public const string Add = _prefix + "Add.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Folder Keywords"),
        (Add, "Set as Folder Keyword")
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
    SetAsFolderKeywordCommand.Text = _loc.Get(_loc.Add);
  }

  public static RelayCommand<FolderM> SetAsFolderKeywordCommand { get; set; } = null!;

  static FolderKeywordTreeCategory() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public FolderKeywordTreeCategory(FolderKeywordR r, TreeView treeView) :
    base(treeView, Res.IconFolderPuzzle, _loc.Get(_loc.Title), (int)Category.FolderKeywords, r) {
    SetAsFolderKeywordCommand = new(x => r.SetAsFolderKeyword(x!), x => x != null, null, _loc.Get(_loc.Add));
    LocalizationManager.LanguageChanged += _localize;
  }
}
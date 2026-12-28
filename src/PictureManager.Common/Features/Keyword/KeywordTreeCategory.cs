using MH.UI.Tree;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.CategoryGroup;
using System;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Keyword;

public sealed class KeywordTreeCategory : TreeCategory<KeywordM, CategoryGroupM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Keywords.";
    public const string Title = _prefix + "Tree.Title";
    public const string AutoAddedGroupName = _prefix + "AutoAddedGroupName";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Keywords"),
        (AutoAddedGroupName, "Auto Added")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    Name = _loc.Get(_loc.Title);
  }

  public CategoryGroupM AutoAddedGroup { get; set; } = null!;

  public KeywordTreeCategory(KeywordR r, CategoryGroupR groupR)
    : base(new(), Res.IconTagLabel, _loc.Get(_loc.Title), (int)Category.Keywords, r, groupR) {
    CanMoveItem = true;
    UseTreeDelete = true;
    ScrollToAfterCreate = true;
    LocalizationManager.LanguageChanged += _localize;
  }

  protected override void _onItemSelected(object o) =>
    _ = Core.VM.ToggleDialog.Toggle(o as KeywordM);

  public override bool CanDrop(object? src, ITreeItem? dst) =>
    base.CanDrop(src, dst) && src is ITreeItem srcItem &&
    (!(dst is ITreeGroup ? dst : dst!.Parent!).Items
       .Any(x => x.Name.Equals(srcItem.Name, StringComparison.OrdinalIgnoreCase)) ||
     (dst is not ITreeGroup && ReferenceEquals(srcItem.Parent, dst.Parent)));

  internal void SetAutoAddedGroup(CategoryGroupR cgR) {
    // group for keywords automatically added from MediaItems metadata
    var gName = _loc.Get(_loc.AutoAddedGroupName);
    AutoAddedGroup = Items.OfType<CategoryGroupM>().SingleOrDefault(x => x.Name.Equals(gName))
                   ?? cgR.ItemCreate(this, gName);
  }
}
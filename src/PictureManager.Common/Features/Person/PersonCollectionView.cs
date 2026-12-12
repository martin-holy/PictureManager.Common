using MH.UI.Controls;
using MH.Utils.EventsArgs;
using MH.Utils.Localization;
using PictureManager.Common.Features.Common;
using PictureManager.Common.Features.Segment;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Person;

public class PersonCollectionView : CollectionView<PersonM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Persons.";
    public const string Title = _prefix + "Title";
    public const string SortFieldName = _prefix + "SortField.Name";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "People"),
        (SortFieldName, "Name")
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
    _sortFields[0].Title = _loc.Get(_loc.SortFieldName);
  }

  private static readonly IReadOnlyList<SortField<PersonM>> _sortFields;
  private readonly PersonS _personS; 

  static PersonCollectionView() {
    _sortFields = [
      new SortField<PersonM>("Name", _loc.Get(_loc.SortFieldName), x => x.Name, StringComparer.CurrentCultureIgnoreCase)
    ];

    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public PersonCollectionView(PersonS personS) : base(Res.IconPeopleMultiple, _loc.Get(_loc.Title), [ViewMode.ThumbSmall, ViewMode.List, ViewMode.Tiles]) {
    _personS = personS;
    DefaultSortField = _sortFields[0];
    LocalizationManager.LanguageChanged += _localize;
    _personS.Selected.ItemsChangedEvent += _onSelectedItemsChanged;
    SelectedCount = _personS.Selected.Items.Count;
  }

  private void _onSelectedItemsChanged(object? sender, PersonM[] e) =>
    SelectedCount = _personS.Selected.Items.Count;

  public override IEnumerable<GroupByItem<PersonM>> GetGroupByItems(IEnumerable<PersonM> source) {
    var src = source.ToArray();
    var top = new List<GroupByItem<PersonM>>();
    top.Add(GroupByItems.GetPeopleGroupsInGroup(src));
    top.Add(GroupByItems.GetKeywordsInGroup(src));
    top.AddRange(GroupByItems.GetFolders(src));

    return top;
  }

  public override int GetItemSize(ViewMode viewMode, PersonM item, bool getWidth) =>
    viewMode switch {
      ViewMode.List => getWidth ? PersonVM.PersonListWidth : PersonVM.PersonListHeight,
      ViewMode.Tiles => getWidth ? PersonVM.PersonTileTextWidth + SegmentVM.SegmentUiFullWidth : SegmentVM.SegmentUiFullWidth,
      _ => SegmentVM.SegmentUiFullWidth
    };

  public override IEnumerable<SortField<PersonM>> GetSortFields() => _sortFields;

  public override int SortCompare(PersonM itemA, PersonM itemB) =>
    string.Compare(itemA.Name, itemB.Name, StringComparison.CurrentCultureIgnoreCase);

  protected override void _onItemSelected(SelectionEventArgs<PersonM> e) =>
    Core.S.Person.Select(e);

  protected override void _onItemOpened(PersonM item) =>
    Core.S.Segment.ViewMediaItemsWithSegment(this, item.Segment);

  public override string GetItemTemplateName(ViewMode viewMode) =>
    viewMode switch {
      ViewMode.List => "PM.DT.Person.ListItem",
      ViewMode.Tiles => "PM.DT.Person.Tile",
      _ => "PM.DT.Person.Thumb"
    };
}
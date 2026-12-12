using MH.UI.Controls;
using MH.Utils.EventsArgs;
using MH.Utils.Localization;
using PictureManager.Common.Features.Common;
using PictureManager.Common.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Segment;

public class SegmentCollectionView : CollectionView<SegmentM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Segments.";
    public const string Title = _prefix + "Title";
    public const string SortFieldFileName = _prefix + "SortField.FileName";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Segments"),
        (SortFieldFileName, "File name")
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
    _sortFields[0].Title = _loc.Get(_loc.SortFieldFileName);
  }

  private static readonly IReadOnlyList<SortField<SegmentM>> _sortFields;
  private readonly SegmentS _segmentS;

  static SegmentCollectionView() {
    _sortFields = [
      new SortField<SegmentM>("File name", _loc.Get(_loc.SortFieldFileName), x => x.MediaItem.FileName, StringComparer.CurrentCultureIgnoreCase)
    ];

    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public SegmentCollectionView(SegmentS segmentS) : base(Res.IconSegment, _loc.Get(_loc.Title), [ViewMode.ThumbSmall]) {
    _segmentS = segmentS;
    DefaultSortField = _sortFields[0];
    LocalizationManager.LanguageChanged += _localize;
    _segmentS.Selected.ItemsChangedEvent += _onSelectedItemsChanged;
    SelectedCount = _segmentS.Selected.Items.Count;
  }

  ~SegmentCollectionView() {
    _segmentS.Selected.ItemsChangedEvent -= _onSelectedItemsChanged;
  }

  private void _onSelectedItemsChanged(object? sender, SegmentM[] e) =>
    SelectedCount = _segmentS.Selected.Items.Count;

  public override IEnumerable<GroupByItem<SegmentM>> GetGroupByItems(IEnumerable<SegmentM> source) {
    var src = source.ToArray();
    var top = new List<GroupByItem<SegmentM>>();
    top.AddRange(GroupByItems.GetFolders(src));
    top.AddRange(GroupByItems.GetGeoNames(src));
    top.Add(GroupByItems.GetKeywordsInGroup(src));
    top.Add(GroupByItems.GetPeopleInGroup(src));
    top.Add(GroupByItems.GetSegmentSizesInGroup(src));

    return top;
  }

  public override int GetItemSize(ViewMode viewMode, SegmentM item, bool getWidth) =>
    SegmentVM.SegmentUiFullWidth;

  public override IEnumerable<SortField<SegmentM>> GetSortFields() => _sortFields;

  public override int SortCompare(SegmentM itemA, SegmentM itemB) =>
    string.Compare(itemA.MediaItem.FileName, itemB.MediaItem.FileName, StringComparison.CurrentCultureIgnoreCase);

  protected override void _onItemSelected(SelectionEventArgs<SegmentM> e) =>
    _segmentS.Select(e.Items, e.Item, e.IsCtrlOn, e.IsShiftOn);

  protected override void _onItemOpened(SegmentM item) =>
    _segmentS.ViewMediaItemsWithSegment(this, item);

  public override string GetItemTemplateName(ViewMode viewMode) => "PM.DT.Segment";
}
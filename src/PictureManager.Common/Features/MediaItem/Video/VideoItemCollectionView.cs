using MH.UI.Controls;
using MH.Utils;
using MH.Utils.EventsArgs;
using MH.Utils.Localization;
using PictureManager.Common.Features.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem.Video;

public class VideoItemCollectionView : CollectionView<VideoItemM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "VideoItems.";
    public const string Title = _prefix + "Title";
    public const string SortFieldTime = _prefix + "SortField.Time";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Video Items"),
        (SortFieldTime, "Time")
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
    _sortFields[0].Title = _loc.Get(_loc.SortFieldTime);
  }

  private static readonly IReadOnlyList<SortField<VideoItemM>> _sortFields;

  public Selecting<VideoItemM> Selected { get; } = new();

  static VideoItemCollectionView() {
    _sortFields = [
      new SortField<VideoItemM>("Time", _loc.Get(_loc.SortFieldTime), x => x.TimeStart, StringComparer.CurrentCultureIgnoreCase)
    ];

    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public VideoItemCollectionView() : base(Res.IconImageMultiple, _loc.Get(_loc.Title), [ViewMode.ThumbBig]) {
    DefaultSortField = _sortFields[0];
    LocalizationManager.LanguageChanged += _localize;
    Selected.ItemsChangedEvent += _onSelectedItemsChanged;
    SelectedCount = Selected.Items.Count;
  }

  ~VideoItemCollectionView() {
    Selected.ItemsChangedEvent -= _onSelectedItemsChanged;
  }

  private void _onSelectedItemsChanged(object? sender, VideoItemM[] e) =>
    SelectedCount = Selected.Items.Count;

  public override int GetItemSize(ViewMode viewMode, VideoItemM item, bool getWidth) =>
    (int)((getWidth ? item.ThumbWidth : item.ThumbHeight) * Core.Settings.MediaItem.VideoItemThumbScale);

  public override IEnumerable<GroupByItem<VideoItemM>> GetGroupByItems(IEnumerable<VideoItemM> source) {
    var src = source.ToArray();
    var top = new List<GroupByItem<VideoItemM>>();
    top.AddRange(GroupByItems.GetFolders(src));
    top.Add(GroupByItems.GetDatesInGroup(src));
    top.AddRange(GroupByItems.GetGeoNames(src));
    top.Add(GroupByItems.GetKeywordsInGroup(src));
    top.Add(GroupByItems.GetPeopleInGroup(src));

    return top;
  }

  public override IEnumerable<SortField<VideoItemM>> GetSortFields() => _sortFields;

  public override int SortCompare(VideoItemM itemA, VideoItemM itemB) =>
    itemA.TimeStart - itemB.TimeStart;

  protected override void _onItemSelected(SelectionEventArgs<VideoItemM> e) =>
    Selected.Select(e.Items, e.Item, e.IsCtrlOn, e.IsShiftOn);

  public override string GetItemTemplateName(ViewMode viewMode) => "PM.DT.VideoItem.Thumb";
}
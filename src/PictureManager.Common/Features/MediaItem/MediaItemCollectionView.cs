using MH.UI.Controls;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.EventsArgs;
using MH.Utils.Localization;
using PictureManager.Common.Features.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.MediaItem;

public class MediaItemCollectionView : CollectionView<MediaItemM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.";
    public const string Title = _prefix + "Title";
    public const string SortFieldFileName = _prefix + "SortField.FileName";
    public const string SortFieldLastWriteTime = _prefix + "SortField.LastWriteTime";
    public const string SortFieldCreationTime = _prefix + "SortField.CreationTime";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Media Items"),
        (SortFieldFileName, "File name"),
        (SortFieldLastWriteTime, "Modified"),
        (SortFieldCreationTime, "Created")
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
    SortFields[0].Title = _loc.Get(_loc.SortFieldFileName);
    SortFields[1].Title = _loc.Get(_loc.SortFieldLastWriteTime);
    SortFields[2].Title = _loc.Get(_loc.SortFieldCreationTime);
  }

  private double _thumbScale;

  public static readonly IReadOnlyList<SortField<MediaItemM>> SortFields;

  public double ThumbScale { get => _thumbScale; set { _thumbScale = value; OnPropertyChanged(); } }
  public Selecting<MediaItemM> Selected { get; } = new();

  public RelayCommand ThumbScaleChangedCommand { get; }

  static MediaItemCollectionView() {
    SortFields = [
      new SortField<MediaItemM>("File name",  _loc.Get(_loc.SortFieldFileName), x => x.FileName, StringComparer.CurrentCultureIgnoreCase),
      new SortField<MediaItemM>("Modified", _loc.Get(_loc.SortFieldLastWriteTime), x => new System.IO.FileInfo(x.FilePath).LastWriteTime),
      new SortField<MediaItemM>("Created", _loc.Get(_loc.SortFieldCreationTime), x => new System.IO.FileInfo(x.FilePath).CreationTime)
    ];

    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public MediaItemCollectionView(double thumbScale) :
    base(Res.IconImageMultiple, _loc.Get(_loc.Title), [ViewMode.ThumbBig]) {

    ThumbScale = thumbScale;
    ThumbScaleChangedCommand = new(_onThumbScaleChanged);
    DefaultSortField = SortFields.SingleOrDefault(x => x.Name.Equals(Core.Settings.MediaItem.SortField), SortFields[0]);
    DefaultSortOrder = Core.Settings.MediaItem.SortOrder;
    LocalizationManager.LanguageChanged += _localize;
    Selected.ItemsChangedEvent += _onSelectedItemsChanged;
    SelectedCount = Selected.Items.Count;
  }

  ~MediaItemCollectionView() {
    Selected.ItemsChangedEvent -= _onSelectedItemsChanged;
  }

  private void _onThumbScaleChanged() =>
    ReWrapAll();

  private void _onSelectedItemsChanged(object? sender, MediaItemM[] e) =>
    SelectedCount = Selected.Items.Count;

  public override IEnumerable<GroupByItem<MediaItemM>> GetGroupByItems(IEnumerable<MediaItemM> source) {
    var src = source.ToArray();
    var top = new List<GroupByItem<MediaItemM>>();
    // TODO remove trunk from folders => remove common branch starting from root
    top.AddRange(GroupByItems.GetFolders(src));
    top.Add(GroupByItems.GetDatesInGroup(src));
    top.AddRange(GroupByItems.GetGeoNames(src));
    top.Add(GroupByItems.GetKeywordsInGroup(src));
    top.Add(GroupByItems.GetPeopleInGroup(src));

    return top;
  }

  public override int GetItemSize(ViewMode viewMode, MediaItemM item, bool getWidth) =>
    (int)((getWidth ? item.ThumbWidth : item.ThumbHeight) * ThumbScale);

  public override IEnumerable<SortField<MediaItemM>> GetSortFields() => SortFields;

  public override int SortCompare(MediaItemM itemA, MediaItemM itemB) =>
    string.Compare(itemA.FileName, itemB.FileName, StringComparison.CurrentCultureIgnoreCase);

  protected override void _onItemSelected(SelectionEventArgs<MediaItemM> e) =>
    Selected.Select(e.Items, e.Item, e.IsCtrlOn, e.IsShiftOn);

  public override string GetItemTemplateName(ViewMode viewMode) => "PM.DT.MediaItem.Thumb-Full";
}
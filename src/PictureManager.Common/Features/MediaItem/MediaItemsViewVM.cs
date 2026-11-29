using MH.UI.Controls;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.EventsArgs;
using MH.Utils.Extensions;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.MediaItem.Image;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace PictureManager.Common.Features.MediaItem;

public class MediaItemsViewVM : MediaItemCollectionView {
  internal new static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.";
    public const string TxtLoading = _prefix + "txt.Loading";
    public const string TxtImporting = _prefix + "txt.Importing";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (TxtLoading, "Loading ..."),
        (TxtImporting, "Importing {0} new items ...")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);

    public static string Format(string key, params object?[] args) =>
      LocalizationManager.Format(_assembly, key, args);
  }

  private void _localize() {
    OnPropertyChanged(nameof(TxtLoading));
  }

  private bool _isLoading;
  private bool _showThumbInfo = true;
  
  public event EventHandler SelectionChangedEvent = delegate { };
  public event EventHandler FilteredChangedEvent = delegate { };

  public MediaItemsFilterVM Filter { get; } = new();
  public MediaItemsImport Import { get; } = new();
  public ImageComparerVM? ImageComparer { get; private set; }
  public DragDropHelper.CanDragFunc CanDragFunc { get; }
  public bool IsLoading { get => _isLoading; set { _isLoading = value; OnPropertyChanged(); } }
  public bool ShowThumbInfo { get => _showThumbInfo; set { _showThumbInfo = value; OnPropertyChanged(); } }

  public string TxtLoading => _loc.Get(_loc.TxtLoading);
  public string TxtImporting => _loc.Format(_loc.TxtImporting, Import.Count);

  public RelayCommand SelectAllCommand { get; }

  public MediaItemsViewVM(double thumbScale) : base(thumbScale) {
    CanDragFunc = _canDrag;
    SetFilter(Filter);
    SelectAllCommand = new(() => Selected.Set(Root.Source));
    Selected.ItemsChangedEvent += delegate { _selectionChanged(); };
    Selected.AllDeselectedEvent += delegate { _selectionChanged(); };
    PropertyChanged += _onPropertyChanged;
    FilterAppliedEvent += _onFilterApplied;
    Import.Bind(nameof(MediaItemsImport.Count), x => x.Count, _ => OnPropertyChanged(nameof(TxtImporting)), false);
    LocalizationManager.LanguageChanged += _localize;
  }

  private void _onPropertyChanged(object? sender, PropertyChangedEventArgs e) {
    if (e.Is(nameof(ThumbScale)))
      ShowThumbInfo = ThumbScale > 0.4;
  }

  /*protected override void _onIsVisibleChanged() {
    if (!IsVisible) return;
    _applyWidth();
    _reGroupPendingItems();
    ScrollTo(TopGroup, TopItem, Core.Settings.MediaItem.ScrollExactlyToMediaItem);
  }*/

  protected override void _onItemOpened(MediaItemM item) {
    Selected.DeselectAll();

    if (LastSelectedRow?.Parent is not CollectionViewGroup<MediaItemM> group) return;
    Core.VM.OpenMediaItems(group.Source.ToList(), item);
  }

  protected override void _onItemSelected(SelectionEventArgs<MediaItemM> e) {
    base._onItemSelected(e);
    Core.VM.MediaItem.Current = Selected.Items.Contains(e.Item) ? e.Item : null;
  }

  private object? _canDrag(object source) {
    if (source is not MediaItemM) return null;
    var data = Selected.Items.OfType<RealMediaItemM>().Select(p => p.FilePath).ToArray();
    return data.Length == 0 ? null : data;
  }

  private void _selectionChanged() {
    SelectionChangedEvent(this, EventArgs.Empty);
  }

  public void UpdateSelected() {
    foreach (var mi in Selected.Items)
      mi.IsSelected = true;

    foreach (var mi in Root.Source.Except(Selected.Items).Where(x => x.IsSelected))
      mi.IsSelected = false;

    _selectionChanged();
  }

  public void Remove(IList<MediaItemM> items, bool isCurrent) {
    foreach (var item in items) {
      if (isCurrent)
        Selected.Set(item, false);
      else
        Selected.Items.Remove(item);
    }

    Remove(items.ToArray());
    _selectionChanged();
  }

  public List<MediaItemM> GetSelectedOrAll() =>
    Selected.Items.Count == 0 ? Root.Source : Selected.Items.ToList();

  private MediaItemM? _getItemToScrollTo() =>
    Core.VM.MediaItem.Current is { } current && Root.Source.Contains(current)
      ? current
      : Selected.Items.FirstOrDefault();

  public void SelectAndScrollToCurrentMediaItem() {
    var mi = _getItemToScrollTo();
    Core.VM.MediaItem.Current = mi;
    if (mi == null) return;
    Selected.Set(mi, true);
    var group = LastSelectedRow?.Parent as CollectionViewGroup<MediaItemM> ?? Root;
    ScrollTo(group, mi, Core.Settings.MediaItem.ScrollExactlyToMediaItem);
    LastSelectedRow = LastSelectedRow?.Parent?.Items
      .OfType<CollectionViewRow<MediaItemM>>()
      .FirstOrDefault(x => x.Leaves.Contains(mi));
    LastSelectedItem = mi;
    OnPropertyChanged(nameof(PositionSlashCount));
    _selectionChanged();
  }

  public async Task LoadByFolder(ITreeItem item, bool and, bool hide, bool recursive) {
    IsLoading = true;

    var folders = Core.S.Folder.GetFolders(item, recursive);
    var newItems = new List<MediaItemMetadata>();
    var toProcess = new List<MediaItemM>();

    foreach (var folder in folders) {
      // TODO do this check in Core.S.Folder.GetFolders
      if (!Directory.Exists(folder.FullPath)
          || !Core.S.Viewer.CanViewerSeeContentOf(folder)) continue;

      // add MediaItems from current Folder to dictionary for faster search
      var mediaItems = folder.MediaItems.ToDictionary(x => x.FileName);

      // get new items from folder
      foreach (var file in Directory.EnumerateFiles(folder.FullPath, "*.*", SearchOption.TopDirectoryOnly)) {
        var fileName = Path.GetFileName(file);
        if (mediaItems.Remove(fileName)) continue;
        if (Core.R.MediaItem.ItemCreate(folder, fileName) is not { } mi) continue;
        newItems.Add(new(mi));
      }

      // remove MediaItems deleted outside of this application
      Core.R.MediaItem.ItemsDelete(mediaItems.Values.Cast<MediaItemM>().ToArray());

      toProcess.AddRange(folder.MediaItems);
    }

    await Import.Import(newItems);
    var notImported = newItems.Where(x => !x.Success).Select(x => x.MediaItem);
    var items = toProcess.Except(notImported).Where(Core.S.Viewer.CanViewerSee).ToArray();
    _load(items, and, hide);
    IsLoading = false;
    Filter.UpdateSizeRanges(GetUnfilteredItems().ToArray());
    _openItemIfInViewMode();
  }

  public async Task LoadByTag(MediaItemM[] items, bool and, CancellationToken token) {
    IsLoading = true;
    items = await MediaItemS.FilterByViewer(items, Core.S.Viewer, token);
    _load(items, and, false);
    IsLoading = false;
    Filter.UpdateSizeRanges(GetUnfilteredItems().ToArray());
    _openItemIfInViewMode();
  }

  private void _load(MediaItemM[] items, bool and, bool hide) {
    ImageComparer = null;
    OnPropertyChanged(nameof(ImageComparer));
    Core.VM.MediaItem.Current = null;
    Selected.DeselectAll();
    foreach (var mi in items.Where(mi => mi.IsSelected))
      mi.IsSelected = false;

    if (hide) {
      Remove(items);
    }
    else {
      foreach (var mi in items) {
        mi.SetThumbSize();
        mi.SetInfoBox();
      }

      if (and)
        Insert(items);
      else
        Reload([.. items], GroupMode.ThenByRecursive, null, true, true);
    }

    _selectionChanged();
  }

  private void _openItemIfInViewMode() {
    if (Core.VM.MainWindow.IsInViewMode && Root.Source.Count > 0) {
      SelectFirstItem();
      OpenItem(Root.Source[0]);
    }
  }

  private void _onFilterApplied(object? sender, EventArgs e) {
    foreach (var mi in Selected.Items.Where(x => !Root.Source.Contains(x)).ToArray())
      Selected.Set(mi, false);

    _selectionChanged();
  }

  public void Add(MediaItemM mi) {
    Insert(mi);
    FilteredChangedEvent(this, EventArgs.Empty);
  }

  public void OnMediaItemRenamed(MediaItemM item) {
    Remove(item);
    Insert(item);
  }

  public async Task CompareImages(Func<ImageComparerVM, Task<List<MediaItemM>>> method) {
    if (ImageComparer == null) {
      ImageComparer = new(Root.Source.ToArray());
      OnPropertyChanged(nameof(ImageComparer));
    }

    Selected.DeselectAll();
    Reload(await method(ImageComparer), GroupMode.ThenByRecursive, null, true, false);
  }
}
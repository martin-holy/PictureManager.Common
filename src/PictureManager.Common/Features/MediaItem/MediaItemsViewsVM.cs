using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.Folder;
using PictureManager.Common.Features.GeoName;
using PictureManager.Common.Features.Keyword;
using PictureManager.Common.Features.Person;
using PictureManager.Common.Features.Rating;
using PictureManager.Common.Features.Segment;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaItemsViewsVM : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.";
    public const string AddView = _prefix + "AddView.cmd";
    public const string CompareAverageHash = _prefix + "CompareAverageHash.cmd";
    public const string ComparePHash = _prefix + "ComparePHash.cmd";
    public const string CopyPaths = _prefix + "CopyPaths.cmd";
    public const string FilterSetAnd = _prefix + "Filter.SetAnd.cmd";
    public const string FilterSetOr = _prefix + "Filter.SetOr.cmd";
    public const string FilterSetNot = _prefix + "Filter.SetNot.cmd";
    public const string LoadByTag = _prefix + "LoadByTag.cmd";
    public const string RebuildThumbnails = _prefix + "RebuildThumbnails.cmd";
    public const string TabNameEmpty = _prefix + "TabName.Empty";
    public const string TabNameModified = _prefix + "TabName.Modified";
    public const string TabNamePeople = _prefix + "TabName.People";
    public const string TabNameSegments = _prefix + "TabName.Segments";
    public const string LoadModified = _prefix + "LoadModified.cmd";
    public const string LoadByFolder = _prefix + "LoadByFolder.cmd";
    public const string LoadByFolderRecursive = _prefix + "LoadByFolderRecursive.cmd";
    public const string LoadByFolderAppend = _prefix + "LoadByFolderAppend.cmd";
    public const string LoadByFolderAppendRecursive = _prefix + "LoadByFolderAppendRecursive.cmd";
    public const string LoadByFolderExclude = _prefix + "LoadByFolderExclude.cmd";
    public const string LoadByFolderExcludeRecursive = _prefix + "LoadByFolderExcludeRecursive.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (AddView, "Add Media Items View Tab"),
        (CompareAverageHash, "Compare images using average hash"),
        (ComparePHash, "Compare images using perceptual hash"),
        (CopyPaths, "Copy Paths"),
        (FilterSetAnd, "Filter And"),
        (FilterSetOr, "Filter Or"),
        (FilterSetNot, "Filter Not"),
        (LoadByTag, "Load"),
        (RebuildThumbnails, "Rebuild Thumbnails"),
        (TabNameEmpty, "Empty"),
        (TabNameModified, "Modified"),
        (TabNamePeople, "By People"),
        (TabNameSegments, "By Segments"),
        (LoadModified, "Load Modified"),
        (LoadByFolder, "Load"),
        (LoadByFolderRecursive, "Load recursive"),
        (LoadByFolderAppend, "Append"),
        (LoadByFolderAppendRecursive, "Append recursive"),
        (LoadByFolderExclude, "Exclude"),
        (LoadByFolderExcludeRecursive, "Exclude recursive")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private static void _localizeStatic() {
    FilterSetAndCommand.Text = _loc.Get(_loc.FilterSetAnd);
    FilterSetOrCommand.Text = _loc.Get(_loc.FilterSetOr);
    FilterSetNotCommand.Text = _loc.Get(_loc.FilterSetNot);
    AddViewCommand.Text = _loc.Get(_loc.AddView);
    CopyPathsCommand.Text = _loc.Get(_loc.CopyPaths);
    LoadByTagCommand.Text = _loc.Get(_loc.LoadByTag);
    RebuildThumbnailsCommand.Text = _loc.Get(_loc.RebuildThumbnails);
    ViewModifiedCommand.Text = _loc.Get(_loc.LoadModified);
    CompareAverageHashCommand.Text = _loc.Get(_loc.CompareAverageHash);
    ComparePHashCommand.Text = _loc.Get(_loc.ComparePHash);
  }

  private readonly List<MediaItemsViewVM> _all = [];
  private MediaItemsViewVM? _current;

  public MediaItemsViewVM? Current { get => _current; private set { _current = value; OnPropertyChanged(); } }
  public static RelayCommand<object> FilterSetAndCommand { get; set; } = null!;
  public static RelayCommand<object> FilterSetOrCommand { get; set; } = null!;
  public static RelayCommand<object> FilterSetNotCommand { get; set; } = null!;
  public static RelayCommand AddViewCommand { get; set; } = null!;
  public static RelayCommand CopyPathsCommand { get; set; } = null!;
  public static AsyncRelayCommand<object> LoadByTagCommand { get; set; } = null!;
  public static RelayCommand<FolderM> RebuildThumbnailsCommand { get; set; } = null!;
  public static AsyncRelayCommand ViewModifiedCommand { get; set; } = null!;
  public static AsyncRelayCommand CompareAverageHashCommand { get; set; } = null!;
  public static AsyncRelayCommand ComparePHashCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderRecursiveCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderAppendCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderAppendRecursiveCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderExcludeCommand { get; set; } = null!;
  public static AsyncRelayCommand<ITreeItem> LoadByFolderExcludeRecursiveCommand { get; set; } = null!;

  public event EventHandler? CurrentViewSelectionChangedEvent;

  static MediaItemsViewsVM() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public MediaItemsViewsVM() {
    FilterSetAndCommand = new(item => Current!.Filter.Set(item, DisplayFilter.And), _ => Current != null, Res.IconFilter, _loc.Get(_loc.FilterSetAnd));
    FilterSetOrCommand = new(item => Current!.Filter.Set(item, DisplayFilter.Or), _ => Current != null, Res.IconFilter, _loc.Get(_loc.FilterSetOr));
    FilterSetNotCommand = new(item => Current!.Filter.Set(item, DisplayFilter.Not), _ => Current != null, Res.IconFilter, _loc.Get(_loc.FilterSetNot));

    AddViewCommand = new(() => _addView(_loc.Get(_loc.TabNameEmpty)), Res.IconTabPlus, _loc.Get(_loc.AddView));
    CopyPathsCommand = new(
      () => Clipboard.SetText(string.Join("\n", Current!.Selected.Items.Select(x => x.FilePath))),
      () => Current?.Selected.Items.Count != 0 == true, null, _loc.Get(_loc.CopyPaths));
    LoadByTagCommand = new(LoadByTag, null, _loc.Get(_loc.LoadByTag));
    RebuildThumbnailsCommand = new(
      x => _rebuildThumbnails(x, Keyboard.IsShiftOn()),
      x => x != null || Current?.Root.Source.Count > 0, null, _loc.Get(_loc.RebuildThumbnails));
    ViewModifiedCommand = new(_viewModified, Res.IconImageMultiple, _loc.Get(_loc.LoadModified));
    CompareAverageHashCommand = new(_ => _current!.CompareImages(c => c.CompareAverageHash()), () => _current != null, Res.IconCompare, _loc.Get(_loc.CompareAverageHash));
    ComparePHashCommand = new(_ => _current!.CompareImages(c => c.ComparePHash()), () => _current != null, Res.IconCompare, _loc.Get(_loc.ComparePHash));
    LoadByFolderCommand = new((x, _) => LoadByFolder(x!, false, false, false), x => x != null, null, _loc.Get(_loc.LoadByFolder));
    LoadByFolderRecursiveCommand = new((x, _) => LoadByFolder(x!, false, false, true), x => x != null, null, _loc.Get(_loc.LoadByFolderRecursive));
    LoadByFolderAppendCommand = new((x, _) => LoadByFolder(x!, true, false, false), x => x != null, null, _loc.Get(_loc.LoadByFolderAppend));
    LoadByFolderAppendRecursiveCommand = new((x, _) => LoadByFolder(x!, true, false, true), x => x != null, null, _loc.Get(_loc.LoadByFolderAppendRecursive));
    LoadByFolderExcludeCommand = new((x, _) => LoadByFolder(x!, false, true, false), x => x != null, null, _loc.Get(_loc.LoadByFolderExclude));
    LoadByFolderExcludeRecursiveCommand = new((x, _) => LoadByFolder(x!, false, true, true), x => x != null, null, _loc.Get(_loc.LoadByFolderExcludeRecursive));
  }

  public void RemoveMediaItems(IList<MediaItemM> items) {
    foreach (var view in _all)
      view.Remove(items, Current == view);
  }

  public void CloseView(MediaItemsViewVM view) {
    view.Selected.DeselectAll();
    view.SelectionChangedEvent -= _onViewSelectionChanged;
    view.FilteredChangedEvent -= _onViewFilteredChanged;
    _all.Remove(view);
    if (!ReferenceEquals(view, Current)) return;
    Current = null;
    Core.VM.MediaItem.Current = null;
  }

  public void SetCurrentView(MediaItemsViewVM? view) {
    Current = view;
    Current?.UpdateSelected();
  }

  private MediaItemsViewVM _addViewIfNotActive(string? tabName) {
    if (Core.VM.MainTabs.Selected?.Data is not MediaItemsViewVM view)
      return _addView(tabName ?? string.Empty);

    if (tabName != null)
      Core.VM.MainTabs.Selected.Name = tabName;

    return view;
  }

  private MediaItemsViewVM _addView(string tabName) {
    var view = new MediaItemsViewVM(Core.Settings.MediaItem.MediaItemThumbScale);
    _all.Add(view);
    Current = view;
    view.SelectionChangedEvent += _onViewSelectionChanged;
    view.FilteredChangedEvent += _onViewFilteredChanged;
    Core.VM.MainTabs.Activate(Res.IconImageMultiple, tabName, view);
    return view;
  }

  private void _onViewSelectionChanged(object? o, EventArgs e) {
    if (!ReferenceEquals(o, Current) || Core.VM.MainWindow.IsInViewMode) return;

    CurrentViewSelectionChangedEvent?.Invoke(this, EventArgs.Empty);
    Core.VM.MainWindow.TreeViewCategories.MarkUsedKeywordsAndPeople();
    _ = Core.VM.MainWindow.StatusBar.UpdateFileSize();
  }

  private void _onViewFilteredChanged(object? o, EventArgs e) {
    Core.VM.MainWindow.TreeViewCategories.MarkUsedKeywordsAndPeople();
  }

  public void ReWrapViews(MediaItemM[] mediaItems) =>
    _all.ForEach(x => x.ReWrapAll(mediaItems));

  public void UpdateViews(MediaItemM[] mediaItems) =>
    _all.ForEach(x => x.Update(mediaItems));

  public Task LoadByFolder(ITreeItem item) =>
    LoadByFolder(item, Keyboard.IsCtrlOn(), Keyboard.IsAltOn(), Keyboard.IsShiftOn());

  public Task LoadByFolder(ITreeItem item, bool and, bool hide, bool recursive) {
    if (Current?.Import.IsImporting == true) return Task.CompletedTask;
    if (item is FolderM { IsAccessible: false }) return Task.CompletedTask;
    var view = _addViewIfNotActive(and || hide ? null : item.Name);
    item.IsSelected = true;
    return view.LoadByFolder(item, and, hide, recursive);
  }

  public Task LoadByTag(object? item, CancellationToken token) {
    if (item == null) return Task.CompletedTask;
    var and = Keyboard.IsCtrlOn() && Current != null;
    var items = Core.R.MediaItem.GetItems(item, Keyboard.IsShiftOn()).OfType<RealMediaItemM>().Cast<MediaItemM>();

    if (and) items = items.Except(Current!.GetUnfilteredItems());

    var tabTitle = and
      ? null
      : item switch {
        RatingTreeM rating => rating.Rating.Value.ToString(),
        PersonM person => person.Name,
        PersonM[] => _loc.Get(_loc.TabNamePeople),
        SegmentM[] => _loc.Get(_loc.TabNameSegments),
        KeywordM keyword => keyword.Name,
        GeoNameM geoName => geoName.Name,
        _ => string.Empty
      };

    var view = and ? _addViewIfNotActive(null) : _addView(tabTitle!);
    return view.LoadByTag([.. items], and, token);
  }

  public void SelectAndScrollToCurrentMediaItem() {
    if (Current != null)
      Current.SelectAndScrollToCurrentMediaItem();
    else
      Core.VM.MediaItem.Current = null;
  }

  private void _rebuildThumbnails(FolderM? folder, bool recursive) {
    var mediaItems = (folder == null
        ? Current!.GetSelectedOrAll().OfType<RealMediaItemM>()
        : folder.GetMediaItems(recursive))
      .Cast<MediaItemM>()
      .Where(x => File.Exists(x.FilePathCache))
      .ToArray();

    foreach (var mi in mediaItems) {
      File.Delete(mi.FilePathCache);
      MediaItemVM.ThumbConverter.ErrorCache.Remove(mi);
      mi.OnPropertyChanged(nameof(mi.FilePathCache));
    }
  }

  private async Task<Task> _viewModified(CancellationToken token) {
    var mis = await MediaItemS.FilterByViewer([.. Core.R.MediaItem.GetModified()], Core.S.Viewer, token);
    return _addView(_loc.Get(_loc.TabNameModified)).LoadByTag(mis, false, token);
  }

  public Task ViewMediaItems(MediaItemM[] items, string name, CancellationToken token) =>
    _addView(name).LoadByTag(items, false, token);
}
using MH.Utils.Tree;
using PictureManager.Common.Features.CategoryGroup;
using PictureManager.Common.Features.FavoriteFolder;
using PictureManager.Common.Features.Folder;
using PictureManager.Common.Features.FolderKeyword;
using PictureManager.Common.Features.GeoLocation;
using PictureManager.Common.Features.GeoName;
using PictureManager.Common.Features.Keyword;
using PictureManager.Common.Features.MediaItem;
using PictureManager.Common.Features.MediaItem.Image;
using PictureManager.Common.Features.MediaItem.Video;
using PictureManager.Common.Features.Person;
using PictureManager.Common.Features.Segment;
using PictureManager.Common.Features.Viewer;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PictureManager.Common;

public sealed class CoreR {
  public delegate Dictionary<string, string>? FileOperationDeleteFunc(List<string> items, bool recycle, bool silent);
  public static FileOperationDeleteFunc FileOperationDelete { get; set; } = null!;
  public bool IsCopyMoveInProgress { get; set; }
  public MH.Utils.DB.SimpleDB DB { get; }

  public CategoryGroupR CategoryGroup { get; }
  public FavoriteFolderR FavoriteFolder { get; }
  public FolderKeywordR FolderKeyword { get; }
  public FolderR Folder { get; }
  public GeoNameR GeoName { get; }
  public GeoLocationR GeoLocation { get; }
  public ImageR Image { get; }
  public KeywordR Keyword { get; }
  public MediaItemR MediaItem { get; }
  public PersonR Person { get; }
  public SegmentR Segment { get; }
  public VideoClipR VideoClip { get; }
  public VideoImageR VideoImage { get; }
  public VideoR Video { get; }
  public ViewerR Viewer { get; }

  public MediaItemGeoLocationRel MediaItemGeoLocation { get; }
  //public VideoItemsOrderRel VideoItemsOrder { get; }

  public CoreR(string appDir) {
    DB = new(Path.Combine(appDir, "db"));

    CategoryGroup = new(this);
    FavoriteFolder = new(this);
    FolderKeyword = new(this);
    Folder = new(this);
    GeoName = new(this);
    GeoLocation = new(this);
    Image = new(this);
    Keyword = new(this, CategoryGroup);
    MediaItem = new(this);
    Person = new(this, CategoryGroup);
    Segment = new(this);
    VideoClip = new(this);
    VideoImage = new(this);
    Video = new(this);
    Viewer = new(this);

    MediaItemGeoLocation = new(this, MediaItem, GeoLocation);
    //VideoItemsOrder = new(this);
  }

  public void AddDataSources() {
    DB.AddRepositoryDataSource(CategoryGroup.DataSource);
    DB.AddRepositoryDataSource(Keyword.DataSource);
    DB.AddRepositoryDataSource(Folder.DataSource); // needs to be before Viewers, FavoriteFolders and FolderKeywords
    DB.AddRepositoryDataSource(FolderKeyword.DataSource); // needs to be before Viewers
    DB.AddRepositoryDataSource(Viewer.DataSource);
    DB.AddRepositoryDataSource(Person.DataSource); // needs to be before Segments
    DB.AddRepositoryDataSource(GeoName.DataSource);
    DB.AddRepositoryDataSource(GeoLocation.DataSource);
    DB.AddRepositoryDataSource(Image.DataSource);
    DB.AddRepositoryDataSource(Video.DataSource);
    DB.AddRepositoryDataSource(VideoClip.DataSource);
    DB.AddRepositoryDataSource(VideoImage.DataSource);
    DB.AddRepositoryDataSource(FavoriteFolder.DataSource);
    DB.AddRepositoryDataSource(Segment.DataSource);

    DB.AddRelationDataSource(MediaItemGeoLocation.DataSource);
    //DB.AddRelationDataSource(VideoItemsOrder.DataSource);
  }

  public static Dictionary<string, IEnumerable<T>> GetAsDriveRelated<T>(IEnumerable<T> source, Func<T, ITreeItem> folder) =>
    source
      .GroupBy(x => folder(x).GetParentOf<DriveM>())
      .Where(x => x.Key != null)
      .ToDictionary(x => x.Key!.Name, x => x.AsEnumerable());

  public void AttachEvents() {
    CategoryGroup.ItemDeletedEvent += _onCategoryGroupDeleted;

    Folder.ItemCreatedEvent += _onFolderCreated;
    Folder.ItemRenamedEvent += _onFolderRenamed;
    Folder.ItemDeletedEvent += _onFolderDeleted;
    Folder.ItemsDeletedEvent += _onFoldersDeleted;

    GeoLocation.ItemDeletedEvent += _onGeoLocationDeleted;
    GeoLocation.ItemUpdatedEvent += _onGeoLocationUpdated;

    GeoName.ItemDeletedEvent += _onGeoNameDeleted;

    Keyword.ItemDeletedEvent += _onKeywordDeleted;
    Keyword.ItemRenamedEvent += _onKeywordRenamed;

    MediaItem.ItemDeletedEvent += _onMediaItemDeleted;
    MediaItem.OrientationChangedEvent += _onMediaItemsOrientationChanged;

    Person.ItemDeletedEvent += _onPersonDeleted;
    Person.ItemRenamedEvent += _onPersonRenamed;

    Segment.ItemCreatedEvent += _onSegmentCreated;
    Segment.ItemDeletedEvent += _onSegmentDeleted;
    Segment.ItemsDeletedEvent += _onSegmentsDeleted;
    Segment.SegmentsKeywordsChangedEvent += _onSegmentsKeywordsChanged;
    Segment.SegmentPersonChangedEvent += _onSegmentPersonChanged;
    Segment.SegmentsPersonChangedEvent += _onSegmentsPersonChanged;
  }

  private void _onCategoryGroupDeleted(object? sender, CategoryGroupM item) {
    Keyword.MoveGroupItemsToRoot(item);
    Person.MoveGroupItemsToRoot(item);
  }

  private void _onFolderCreated(object? sender, FolderM item) {
    FolderKeyword.LoadIfContains(item.Parent as FolderM);
  }

  private void _onFolderRenamed(object? sender, FolderM item) {
    FolderKeyword.LoadIfContains(item);
  }

  private void _onFoldersDeleted(object? sender, IList<FolderM> item) {
    FolderKeyword.Reload();
  }

  private void _onFolderDeleted(object? sender, FolderM item) {
    FavoriteFolder.ItemDeleteByFolder(item);
    MediaItem.ItemsDelete([.. item.MediaItems.Cast<MediaItemM>()]);
  }

  private void _onGeoLocationUpdated(object? sender, GeoLocationM item) {
    MediaItem.ModifyIfContains(item);
  }

  private void _onGeoLocationDeleted(object? sender, GeoLocationM item) {
    MediaItem.ModifyIfContains(item);
  }

  private void _onGeoNameDeleted(object? sender, GeoNameM item) {
    GeoLocation.RemoveGeoName(item);
  }

  private void _onKeywordDeleted(object? sender, KeywordM item) {
    Person.RemoveKeyword(item);
    Segment.RemoveKeyword(item);
    MediaItem.RemoveKeyword(item);
  }

  private void _onKeywordRenamed(object? sender, KeywordM item) {
    MediaItem.ModifyIfContains(item);
  }

  private void _onMediaItemDeleted(object? sender, MediaItemM item) {
    Segment.ItemsDelete(item.Segments?.ToArray());
    if (item.GeoLocation != null)
      MediaItemGeoLocation.IsModified = true;
  }

  private void _onMediaItemsOrientationChanged(object? sender, RealMediaItemM[] items) {
    foreach (var rmi in items)
      rmi.SetThumbSize(true);
  }

  private void _onPersonDeleted(object? sender, PersonM item) {
    MediaItem.RemovePerson(item);
    Segment.RemovePerson(item);
  }

  private void _onPersonRenamed(object? sender, PersonM item) {
    MediaItem.ModifyIfContains(item);
  }

  private void _onSegmentCreated(object? sender, SegmentM e) {
    MediaItem.AddSegment(e);
  }

  private void _onSegmentDeleted(object? sender, SegmentM item) {
    Person.OnSegmentPersonChanged(item, item.Person, null);
  }

  private void _onSegmentsDeleted(object? sender, IList<SegmentM> items) {
    MediaItem.RemoveSegments(items);
  }

  private void _onSegmentsKeywordsChanged(object? sender, SegmentM[] items) {
    MediaItem.ModifyIfContains(items);
  }

  private void _onSegmentPersonChanged(object? sender, (SegmentM, PersonM?, PersonM?) e) {
    Person.OnSegmentPersonChanged(e.Item1, e.Item2, e.Item3);
  }

  private void _onSegmentsPersonChanged(object? sender, (SegmentM[], PersonM?, PersonM[]) e) {
    Person.OnSegmentsPersonChanged(e.Item1, e.Item2, e.Item3);
    MediaItem.TogglePerson(e.Item1);
  }
}
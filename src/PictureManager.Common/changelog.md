*** Picture Manager - Common ***
[N] - New
[U] - Update
[B] - Bug fix

2.38.0(not released):
	- [B] Segments Drawer: Changes in drawer makes DB modified
	- [N] Segment: Count of selected items over the thumbnail
	- [N] MediaItem: Count of selected items over the thumbnail
	- [N] VideoItem: Count of selected items over the thumbnail
	- [N] Person: Count of selected items over the thumbnail
	- [U] SegmentsViewsVM: Open and AddEmptyView commands moved in the class
	- [N] MediaItemsViewsVM: Commands to load, append and exclude items
	- [N] Folder menu: Load, append and exclude recursive
	- [N] Folder keyword menu: Load, append and exclude recursive

2.37.0:
	- [U] VideoVM: Get FPS using new VideoMetadata
	- [U] MediaItemS: using new VideoMetadata
	- [U] MediaItemsImport: using new VideoMetadata
	- [N] MediaItemS: Read and write of rating, comment, keywords, people and GeoNameId from/to MP4 files
	- [N] MediaItemSettings: VideoMetadataFullRewriteThreshold
	- [B] MediaItem: Removing comment
	- [U] ImageS: ResizeJpeg - metadata padding
	- [U] Remove MediaItem from thumbnail error cache when rebuilding thumbnail
	- [U] MediaItemS: TryRestoreCreationTime, check for different DateTime
	- [U] ImageS: TryEncodeJpeg, write metadata even if image doesn't need encoding
	- [B] PeopleToolsTab: Clear the view if load didn't return any person
	- [B] View modified media items filtered by current viewer
	- [B] Duplicated segment size group when segment keywords changed
	- [B] MediaItemsViewVM: Updating filter size ranges and marked tags after MediaItems load
	- [U] MediaItem thumbnail info box: comment is now last item
	- [B] SegmentsViews: Remove segment when deleted right after creation
	- [N] Settings: Preferred app language with multiple fallback languages for missing translations
	- [N] Core: AppDir prop
	- [N] Localization
	- [N] MainMenu: Export translations
	- [N] Czech translation

2.36.0:
	- [N] MediaItemS: GetVideoMetadata func
	- [U] VideoVM: GetVideoMetadataFunc replaced with MediaItemS.GetVideoMetadata
	- [N] ImageS: GetGeoNameId
	- [N] ImageS: TryEncodeJpeg
	- [N] ImageS: ResizeJpeg method
	- [N] ImageS: OnMetadataWrittenEvent
	- [U] CompressImagesDialog: Using new ImageMetadata
	- [U] ImageResizeDialog: Using new ImageMetadata
	- [U] SaveMetadataDialog: Using new ImageMetadata, does not re-encode the image data
	- [U] ReadGeoLocationFromFilesDialog: Using new ImageMetadata
	- [U] ImageS: Old write metadata code removed
	- [U] MediaItemS: Old read metadata removed
	- [N] MediaItemS: ReadMetadata
	- [N] FF: Feature flags class
	- [U] MH.Utils v5.1.0
	- [U] MH.UI v6.1.0

2.35.1:
	- [B] GeoLocationDS: Saving to DB
	- [B] GeoNameDS: Saving to DB
	- [B] ViewerDS: Saving to DB

2.35.0:
	- [U] ViewerVM: CategoryGroups is ObservableCollection<IListItem>
	- [N] ViewerVM: AddIncludedFolderCommand
	- [N] MenuFactory: Folder-Viewer-AddIncludedFolderCommand
	- [N] ViewerVM: AddExcludedFolderCommand
	- [N] MenuFactory: Folder-Viewer-AddExcludedFolderCommand
	- [N] ViewerVM: AddExcludedKeywordCommand
	- [N] MenuFactory: Keyword-Viewer-AddExcludedKeywordCommand
	- [N] ViewerVM: remove commands: inc/exc folder and exc keyword
	- [U] ViewerVM: OpenDetail execution order
	- [N] MainMenu: Viewers
	- [U] ViewerS: SetCurrent, FavoriteFolder removed, IsHidden
	- [N] MediaViewerVM: MediaItemsSetedEvent
	- [U] Refactor to new SimpleDB
	- [C] MH.Utils v5.0.1
	- [C] MH.UI v6.0.1

2.34.1:
	- [C] MainWindowVM: SlidePanelsGrid IsPinned replaced by Mode
	- [C] MH.UI v 5.1.1

2.34.0:
	- [U] MainWindowVM: FullScreenInLayout

2.33.0:
	- [N] MenuFactory: Keyword menu: move item to group

2.32.0:
	- [B] ImageResizeDialog: not preserve folders was ingnored
	- [B] ImageResizeDialog: resizing only one image
	- [C] AboutDialog: opening url resolved on UI platform
	- [C] BindingU update
	- [C] dependency versions
	- [C] MediaItemVM: MainWindow.IsInViewMode
	- [C] PersonDetailVM: menu moved to MenuFactory
	- [C] SegmentRect refactoring
	- [C] SegmentRectS: segment DeleteCache
	- [C] SegmentsViewsVM: method rename
	- [N] CoreVM: ExportSegmentsToCommand
	- [N] CoreVM: ResizeImages selected/to forlder/in folder commands
	- [N] ImageS: BuildXmp
	- [N] ImageS: GetPeopleSegmentsKeywords
	- [N] MainMenu - Segments: Set selected as same person
	- [N] MainMenu: Add MediaItems view tab
	- [N] MainMenuVM: Delete selected segments
	- [N] MainMenuVM: HideMenuItems method
	- [N] MainMenuVM: SegmentsDrawer commands
	- [N] MenuFactory: Folder: resize images in/to folder
	- [N] MenuFactory: FolderMenu: ExportSegmentsToCommand
	- [N] MenuFactory: PersonDetail
	- [N] MenuFactory: SegmentsDrawerMenu
	- [N] PersonCategoryGroupMenu: GroupMoveInItemsCommand
	- [N] PersonDetailVM: AddSelectedToPersonsTopSegmentsCommand and RemoveSelectedFromPersonsTopSegmentsCommand in menu
	- [N] PersonDetailVM: Menu
	- [N] PersonS: AddToTopSegments and RemoveFromTopSegments methods
	- [N] PersonTreeCategory: Move items to group
	- [N] Res: IconDrawerRemove
	- [N] Res: IconSegmentAdd and IconSegmentRemove
	- [N] Res: IconSegmentDelete
	- [N] Res: IconSegmentEdit and IconSegmentPerson
	- [N] Res: IconSegmentNew
	- [N] Res: IconTabPlus
	- [N] SegmentRectS: GetBy method
	- [N] SegmentRectS: RemoveIfContains
	- [N] SegmentRectVM: CanCreateNew prop
	- [N] SegmentRectVM: IsEditEnabled prop
	- [N] SegmentS: DeleteCache metohd
	- [N] SegmentsDrawerVM: RemoveSelectedCommand
	- [N] SegmentVM: AddSelectedToPersonsTopSegmentsCommand and RemoveSelectedFromPersonsTopSegmentsCommand
	- [N] SegmentVM: DeleteSelectedCommand
	- [N] ToolsTabsVM: ItemMenuFactory
	- [U] ExportSegmentsDialog: autoRun ctor with destDir
	- [U] ImageResizeDialog: ctor with destDir
	- [U] MainMenuVM: ResizeImages -> ResizeSelectedImages
	- [U] MediaItemsViewsVM: AddViewCommand icon
	- [U] MenuFactory: RatingTreeMenu
	- [U] PersonVM: Sizes for views
	- [U] SegmentR: check cache path before delete
	- [U] SegmentRectS: public EditLimit
	- [U] SegmentRectS: SetCurrent returns bool
	- [U] SegmentVM: AddEmptyViewCommand
	- [U] SegmentVM: icons for add/remove selected segments to/from top segments
	- [U] set MainWindow.IsInViewMode to false onMainTabsTabActivated
	- [U] Update all views with person when is moved to different group
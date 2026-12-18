using MH.UI.Controls;
using MH.Utils;
using MH.Utils.Extensions;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.Common;
using PictureManager.Common.Features.Folder;
using PictureManager.Common.Features.MediaItem;
using PictureManager.Common.Features.MediaItem.Video;
using PictureManager.Common.Features.Segment;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PictureManager.Common.Utils;

public sealed class CopyMoveU(FileOperationMode mode, CoreR coreR) {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.CopyMove.";
    public const string TitleCopy = _prefix + "dlg.Title.Copy";
    public const string TitleMove = _prefix + "dlg.Title.Move";
    public const string TitleDelete = _prefix + "dlg.Title.Delete";
    public const string ErrMediaItemIsNull = _prefix + "err.MediaItemIsNull";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (TitleCopy, "File Operation (Copy)"),
        (TitleMove, "File Operation (Move)"),
        (TitleDelete, "File Operation (Delete)"),
        (ErrMediaItemIsNull, "MediaItem is null")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private readonly FileOperationDialog _dlg = new(_modeToString(mode));
  private readonly Dictionary<MediaItemM, string> _renamed = [];
  private readonly HashSet<MediaItemM> _replaced = [];
  private readonly List<(SegmentM, SegmentM)> _segments = [];
  private readonly List<(VideoItemM, VideoItemM)> _videoItems = [];

  public HashSet<MediaItemM> Skipped = [];

  private static string _modeToString(FileOperationMode mode) =>
    mode switch {
      FileOperationMode.Copy => _loc.Get(_loc.TitleCopy),
      FileOperationMode.Move => _loc.Get(_loc.TitleMove),
      FileOperationMode.Delete => _loc.Get(_loc.TitleDelete),
      _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

  public async Task<T> Do<T>(Task<T> work) {
    _dlg.SetWorkTask(work);
    await Dialog.ShowAsync(_dlg);
    return await work;
  }

  public static async Task CopyMoveFolder(FolderM src, FolderM dst, FileOperationMode mode) {
    try {
      Core.R.IsCopyMoveInProgress = true;
      var cm = new CopyMoveU(mode, Core.R);
      if (!await cm.Do(cm.CopyMoveFolder(src, dst))) return;

      Core.R.FolderKeyword.Reload();
      if (mode == FileOperationMode.Move)
        Core.VM.MainWindow.StatusBar.UpdateFilePath();
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
    finally {
      Core.R.IsCopyMoveInProgress = false;
    }
  }

  public static async Task CopyMoveMediaItems(RealMediaItemM[] items, FolderM dst, FileOperationMode mode) {
    try {
      Core.R.IsCopyMoveInProgress = true;
      var cm = new CopyMoveU(mode, Core.R);
      if (!await cm.Do(cm.CopyMoveMediaItems(items, dst))) return;

      if (mode == FileOperationMode.Move) {
        var mis = items.Except(cm.Skipped).ToList();
        Core.VM.MediaItem.Current = null;
        Core.VM.MediaItem.Views.Current?.Remove(mis, true);
      }
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
    finally {
      Core.R.IsCopyMoveInProgress = false;
    }
  }

  public async Task<bool> CopyMoveFolder(FolderM src, FolderM dst) {
    _dlg.IsIndeterminate = true;
    await Task.Run(() => _copyMoveFolderRecursive(src, dst));
    _opyMoveFolderInDBRecursive(src, dst);
    _copySegmentsCacheOnDrive();
    _copyVideoItemsCacheOnDrive();
    return true;
  }

  public async Task<bool> CopyMoveMediaItems(RealMediaItemM[] items, FolderM dst) {
    _dlg.IsIndeterminate = false;
    await Task.Run(() => _copyMoveMediaItemsFiles(items, dst));
    _copyMoveMediaItemsInDB(items, dst);
    _copySegmentsCacheOnDrive();
    _copyVideoItemsCacheOnDrive();
    return true;
  }

  private async Task _copyMoveFolderRecursive(FolderM src, FolderM dst) {
    // create target folder and reload sub folders to update DB
    Directory.CreateDirectory(IOExtensions.PathCombine(dst.FullPath, src.Name));
    await Tasks.RunOnUiThread(() => {
      src.LoadSubFolders(false);
      dst.LoadSubFolders(false);
    });

    var srcPath = src.FullPath;
    var srcPathCache = src.FullPathCache;
    var srcPathLength = srcPath.Length + 1;
    var target = dst.GetByName(src.Name);
    var targetPath = target!.FullPath;
    var targetPathCache = target.FullPathCache;

    // for each file in the folder (all files *.*)
    foreach (var srcFilePath in Directory.EnumerateFiles(srcPath)) {
      var srcFileName = srcFilePath[srcPathLength..];
      var mi = src.MediaItems.GetByFileName(srcFileName);

      if (_dlg.WorkCts?.Token.IsCancellationRequested == true) {
        if (mi != null) Skipped.Add(mi);
        continue; // continue so that all files are added to skipped files
      }

      _dlg.Progress.Report([0, srcPath, targetPath, srcFileName]);

      if (await _resolveTargetFileName(src, target, srcFileName, targetPath, mi) is not var (targetFilePath, targetFileName, createdMi))
        continue;

      if (mi == null) mi = createdMi;

      try {
        _copyMoveFileOnDrive(srcFilePath, targetFilePath);
      }
      catch (Exception ex) {
        Log.Error(ex, mi?.FilePath ?? _loc.Get(_loc.ErrMediaItemIsNull));
        if (mi != null) Skipped.Add(mi);
        continue;
      }

      _copyMoveCacheOnDrive(mi, srcPathCache, targetPathCache, targetFileName);
    }

    if (src.HasSubFolders) // recursive copy/move
      foreach (var srcSub in src.Items.OfType<FolderM>())
        await _copyMoveFolderRecursive(srcSub, target);
  }

  private void _opyMoveFolderInDBRecursive(FolderM src, FolderM dst) {
    _opyMoveCommonInDB();
    switch (mode) {
      case FileOperationMode.Copy: _copyMoveFolderInDBRecursive(src, dst, _mediaItemCopy, null); break;
      case FileOperationMode.Move: _copyMoveFolderInDBRecursive(src, dst, _mediaItemMove, _releteEmptyFolder); break;
    }
  }

  private void _copyMoveMediaItemsInDB(IEnumerable<RealMediaItemM> items, FolderM dst) {
    _opyMoveCommonInDB();
    switch (mode) {
      case FileOperationMode.Copy: _copyMoveMediaItemsInDB(items, dst, _mediaItemCopy); break;
      case FileOperationMode.Move: _copyMoveMediaItemsInDB(items, dst, _mediaItemMove); break;
    }
  }

  private void _opyMoveCommonInDB() {
    coreR.MediaItem.ItemsDelete([.. _replaced]);
    if (mode != FileOperationMode.Move) return;
    foreach (var (mi, newFileName) in _renamed)
      mi.FileName = newFileName;
  }

  private void _copyMoveFolderInDBRecursive(FolderM src, FolderM dst, Action<RealMediaItemM, FolderM> itemAction, Action<FolderM>? folderAction) {
    if (dst.GetByName(src.Name) is not { } targetFolder) return;
    _copyMoveMediaItemsInDB(src.MediaItems, targetFolder, itemAction);

    foreach (var subFolder in src.Items.OfType<FolderM>().ToArray())
      _copyMoveFolderInDBRecursive(subFolder, targetFolder, itemAction, folderAction);

    folderAction?.Invoke(src);
  }

  private void _releteEmptyFolder(FolderM folder) {
    if (!IOExtensions.DeleteDirectoryIfEmpty(folder.FullPath)) return;
    IOExtensions.DeleteDirectoryIfEmpty(folder.FullPathCache);
    coreR.Folder.TreeItemDelete(folder);
  }

  private void _copyMoveMediaItemsInDB(IEnumerable<RealMediaItemM> items, FolderM dst, Action<RealMediaItemM, FolderM> action) =>
    items.Except(Skipped).Cast<RealMediaItemM>().ToList().ForEach(mi => action(mi, dst));

  private async Task _copyMoveMediaItemsFiles(RealMediaItemM[] items, FolderM dst) {
    var count = items.Length;
    var targetPathCache = dst.FullPathCache;

    for (int i = 0; i < count; i++) {
      RealMediaItemM mi = items[i];
      if (_dlg.WorkCts?.Token.IsCancellationRequested == true) {
        Skipped.Add(mi);
        continue; // continue so that all files are added to skipped files
      }

      var srcPath = mi.Folder.FullPath;
      var srcPathCache = mi.Folder.FullPathCache;
      var targetPath = dst.FullPath;

      _dlg.Progress.Report([Convert.ToInt32((double)i / count * 100), srcPath, targetPath, mi.FileName]);

      if (await _resolveTargetFileName(mi.Folder, dst, mi.FileName, targetPath, mi) is not var (targetFilePath, targetFileName, _))
        continue;

      try {
        _copyMoveFileOnDrive(IOExtensions.PathCombine(srcPath, mi.FileName), targetFilePath);
      }
      catch (Exception) {
        Skipped.Add(mi);
        continue;
      }

      _copyMoveCacheOnDrive(mi, srcPathCache, targetPathCache, targetFileName);
    }
  }

  private async Task<(string, string, RealMediaItemM?)?> _resolveTargetFileName(FolderM src, FolderM target, string srcFileName, string targetPath, RealMediaItemM? srcMi) {
    var targetFileName = srcFileName;
    var targetFilePath = IOExtensions.PathCombine(targetPath, targetFileName);
    if (!File.Exists(targetFilePath)) return new(targetFilePath, targetFileName, srcMi);

    if (srcMi == null) srcMi = await CreateMediaItemAndReadMetadata(src, srcFileName);
    var dstMi = target.MediaItems.GetByFileName(targetFileName) ?? await CreateMediaItemAndReadMetadata(target, targetFileName);
    RealMediaItemM? replacedMi = null;
    var result = await FileOperationCollisionDialog.Open(src, target, srcMi, dstMi, targetFileName, replacedMi);
    targetFileName = result.Item2;
    replacedMi = result.Item3;

    switch (result.Item1) {
      case CollisionResult.Rename: {
        if (srcMi != null) _renamed.Add(srcMi, targetFileName);
        targetFilePath = IOExtensions.PathCombine(targetPath, targetFileName);
        break;
      }
      case CollisionResult.Replace: {
        if (replacedMi != null) _replaced.Add(replacedMi);
        break;
      }
      case CollisionResult.Skip: {
        if (srcMi != null) Skipped.Add(srcMi);
        return null;
      }
    }

    return new(targetFilePath, targetFileName, srcMi);
  }

  private void _copyMoveFileOnDrive(string src, string dst) {
    switch (mode) {
      case FileOperationMode.Copy:
        File.Copy(src, dst, true);
        break;
      case FileOperationMode.Move: {
        if (File.Exists(dst)) File.Delete(dst);
        File.Move(src, dst);
        break;
      }
    }
  }

  private void _copyMoveCacheOnDrive(MediaItemM? mi, string srcPathCache, string targetPathCache, string targetFileName) {
    if (mi == null) return;
    var mis = new List<MediaItemM> { mi };
    var fileNames = new List<(string, string)>();

    if (mode == FileOperationMode.Move) {
      if (mi is VideoM vid) mis.AddRange(vid.GetVideoItems());
      fileNames.AddRange(mis.GetSegments().Select(x => (x.FileNameCache, x.FileNameCache)));
    }

    fileNames.AddRange(mis.Select(x => (x.FileNameCache(x.FileName), x.FileNameCache(targetFileName))));

    try {
      foreach (var fileName in fileNames) {
        var src = IOExtensions.PathCombine(srcPathCache, fileName.Item1);
        if (!File.Exists(src)) continue;
        Directory.CreateDirectory(targetPathCache);
        _copyMoveFileOnDrive(src, IOExtensions.PathCombine(targetPathCache, fileName.Item2));
      }
    }
    catch (Exception) {
      // ignored
    }
  }

  private void _copySegmentsCacheOnDrive() {
    _copyCacheOnDrive(_segments
      .GroupBy(x => x.Item2.MediaItem.Folder)
      .Select(x => (x.Key.FullPathCache, x.Select(y => (y.Item1.FilePathCache, y.Item2.FilePathCache)))));
  }

  private void _copyVideoItemsCacheOnDrive() =>
    _copyCacheOnDrive(_videoItems
      .GroupBy(x => x.Item2.Folder)
      .Select(x => (x.Key.FullPathCache, x.Select(y => (y.Item1.FilePathCache, y.Item2.FilePathCache)))));

  private void _copyCacheOnDrive(IEnumerable<(string, IEnumerable<(string, string)>)> folders) {
    if (mode != FileOperationMode.Copy) return;
    try {
      foreach (var folder in folders) {
        Directory.CreateDirectory(folder.Item1);
        foreach (var (src, dst) in folder.Item2) {
          if (!File.Exists(src)) continue;
          _copyMoveFileOnDrive(src, dst);
        }
      }
    }
    catch (Exception) {
      // ignored
    }
  }

  public static async Task<RealMediaItemM?> CreateMediaItemAndReadMetadata(FolderM folder, string fileName) {
    if (Core.R.MediaItem.ItemCreate(folder, fileName) is not { } mi) return null;
    var mim = new MediaItemMetadata(mi);
    MediaItemS.ReadMetadata(mim);
    if (mim.Success) await mim.FindRefs();
    return mi;
  }

  private void _mediaItemCopy(RealMediaItemM mi, FolderM folder) {
    var fileName = _renamed.TryGetValue(mi, out var newFileName) ? newFileName : mi.FileName;
    var copy = folder.MediaItems.GetByFileName(fileName) ?? coreR.MediaItem.ItemCreate(folder, fileName);
    if (copy == null) return;

    copy.Width = mi.Width;
    copy.Height = mi.Height;
    copy.Orientation = mi.Orientation;
    copy.IsOnlyInDb = mi.IsOnlyInDb;
    _mediaItemCopyCommon(mi, copy);
    _mediaItemVideoCopyClips(mi as VideoM, copy as VideoM);
    _mediaItemVideoCopyImages(mi as VideoM, copy as VideoM);
  }

  private void _mediaItemVideoCopyClips(VideoM? vid, VideoM? copy) {
    if (vid?.VideoClips == null || copy == null) return;
    copy.VideoClips = [];
    foreach (var vc in vid.VideoClips) {
      var vcCopy = coreR.VideoClip.CustomItemCreate(copy, vc.TimeStart);
      vcCopy.TimeEnd = vc.TimeEnd;
      vcCopy.Volume = vc.Volume;
      vcCopy.Speed = vc.Speed;
      _mediaItemCopyCommon(vc, vcCopy);
      _videoItems.Add((vc, vcCopy));
    }
  }

  private void _mediaItemVideoCopyImages(VideoM? vid, VideoM? copy) {
    if (vid?.VideoImages == null || copy == null) return;
    copy.VideoImages = [];
    foreach (var vi in vid.VideoImages) {
      var viCopy = coreR.VideoImage.CustomItemCreate(copy, vi.TimeStart);
      _mediaItemCopyCommon(vi, viCopy);
      _videoItems.Add((vi, viCopy));
    }
  }

  private void _mediaItemCopyCommon(MediaItemM mi, MediaItemM copy) {
    copy.Rating = mi.Rating;
    copy.Comment = mi.Comment;

    if (mi.GeoLocation != null) {
      copy.GeoLocation = mi.GeoLocation;
      coreR.MediaItemGeoLocation.IsModified = true;
    }

    if (mi.People != null)
      copy.People = [..mi.People];

    if (mi.Keywords != null)
      copy.Keywords = [..mi.Keywords];

    if (mi.Segments != null)
      foreach (var segment in mi.Segments)
        _segments.Add(new(segment, coreR.Segment.ItemCopy(segment, copy)));
  }

  private void _mediaItemMove(RealMediaItemM item, FolderM folder) {
    if (item.GeoLocation != null && _moveToAnotherDrive(item, folder))
      coreR.MediaItemGeoLocation.IsModified = true;

    item.Folder.MediaItems.Remove(item);
    item.Folder = folder;
    item.Folder.MediaItems.Add(item);
    coreR.MediaItem.ModifyOnlyRepository(item);
  }

  private static bool _moveToAnotherDrive(RealMediaItemM item, FolderM folder) =>
    !ReferenceEquals(item.Folder.GetParentOf<DriveM>(), folder.GetParentOf<DriveM>());
}
using MH.Utils.BaseClasses;
using MH.Utils.DB.Repositories;
using MH.Utils.Extensions;
using MH.Utils.Localization;
using MH.Utils.Tree;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Folder;

public sealed class FolderR : TreeRepository<FolderM> {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "Folder.";
    public const string ErrEmptyName = _prefix + "err.EmptyName";
    public const string ErrFolderExists = _prefix + "err.FolderExists";
    public const string ErrInvalidCharacters = _prefix + "err.InvalidCharacters";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (ErrEmptyName, "The name is empty!"),
        (ErrFolderExists, "Folder already exists!"),
        (ErrInvalidCharacters, "New folder's name contains incorrect character(s)!")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  public static FolderM Dummy { get; } = new(0, string.Empty, null);
  public FolderTreeView Tree { get; }
  public FolderDS DataSource { get; }

  public FolderR(CoreR coreR) {
    Tree = new(this);
    DataSource = new(coreR, this);
  }

  public static IEnumerable<T> GetAll<T>(ITreeItem root) {
    yield return (T)root;

    foreach (var item in root.Items)
      foreach (var subItem in GetAll<T>(item))
        if (!ReferenceEquals(FolderS.FolderPlaceHolder, subItem))
          yield return subItem;
  }

  public override FolderM ItemCreate(ITreeItem parent, string name) {
    Directory.CreateDirectory(IOExtensions.PathCombine(((FolderM)parent).FullPath, name));

    return TreeItemCreate(new(GetNextId(), name, parent) { IsAccessible = true });
  }

  public override void ItemRename(ITreeItem item, string name) {
    var folder = (FolderM)item;
    var parent = (FolderM)item.Parent!;

    Directory.Move(folder.FullPath, IOExtensions.PathCombine(parent.FullPath, name));
    if (Directory.Exists(folder.FullPathCache))
      Directory.Move(folder.FullPathCache, IOExtensions.PathCombine(parent.FullPathCache, name));

    base.ItemRename(item, name);
  }

  public override string? ValidateNewItemName(ITreeItem parent, string? name) {
    if (string.IsNullOrEmpty(name)) return _loc.Get(_loc.ErrEmptyName);

    // check if folder already exists
    if (Directory.Exists(IOExtensions.PathCombine(((FolderM)parent).FullPath, name)))
      return _loc.Get(_loc.ErrFolderExists);

    // check if is correct folder name
    if (Path.GetInvalidPathChars().Any(name.Contains))
      return _loc.Get(_loc.ErrInvalidCharacters);

    return null;
  }

  protected override void _onItemDeleted(object sender, FolderM item) {
    if (!Core.R.IsCopyMoveInProgress) DeleteFromDrive(item);
  }

  public DriveM AddDrive(ITreeItem parent, string name, string sn) {
    return (DriveM)TreeItemCreate(new DriveM(GetNextId(), name, parent, sn));
  }

  public static void DeleteFromDrive(FolderM item) {
    var path = item.FullPath;
    var cachePath = item.FullPathCache;
    if (Directory.Exists(path)) CoreR.FileOperationDelete([path], true, false);
    if (Directory.Exists(cachePath)) Directory.Delete(cachePath, true);
  }

  public FolderM? GetFolder(string folderPath) {
    if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return null;
    var parts = Path.GetFullPath(folderPath).Split(Path.DirectorySeparatorChar);
    if (Tree.Category.Items.GetByName(parts[0], StringComparison.OrdinalIgnoreCase) is not { } folder) return null;

    for (int i = 1; i < parts.Length; i++) {
      ((FolderM)folder).RemovePlaceHolder();
      folder = folder.Items.GetByName(parts[i], StringComparison.OrdinalIgnoreCase)
               ?? ItemCreate(folder, parts[i]);
    }

    return folder as FolderM;
  }
}
using System.Linq;
using System.Reflection;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using PictureManager.Common.Features.Folder;
using PictureManager.Common.Features.MediaItem;
using PictureManager.Common.Features.Person;
using PictureManager.Common.Features.Segment;
using PictureManager.Common.Features.Viewer;

namespace PictureManager.Common;

public class CoreS(CoreR coreR) : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "App.";
    public const string WarnNewDriveDetectedTitle = _prefix + "warn.NewDriveDetected.Title";
    public const string WarnNewDriveDetectedMessage = _prefix + "warn.NewDriveDetected.Message";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (WarnNewDriveDetectedTitle, "A new drive {0} was detected"),
        (WarnNewDriveDetectedMessage, "A new drive was detected and it won't be visible until it is added to the included folders of the current viewer or until the viewer is changed to All.")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);

    public static string Format(string key, params object?[] args) =>
      LocalizationManager.Format(_assembly, key, args);
  }

  public FolderS Folder { get; } = new();
  public MediaItemS MediaItem { get; } = new(coreR.MediaItem, coreR.Image, coreR.Video);
  public PersonS Person { get; } = new(coreR.Person);
  public SegmentS Segment { get; } = new(coreR.Segment);
  public ViewerS Viewer { get; } = new(coreR);

  public void AttachEvents() {
    coreR.Folder.ItemCreatedEvent += _onFolderCreated;
    coreR.Person.ItemDeletedEvent += _onPersonDeleted;
    coreR.Segment.ItemDeletedEvent += _onSegmentDeleted;
    coreR.Segment.SegmentsPersonChangedEvent += _onSegmentsPersonChanged;
  }

  private void _onFolderCreated(object? sender, FolderM item) {
    if (item is not DriveM drive || !coreR.Viewer.All.Any(x => x.IsDefault)) return;
    Log.Warning(_loc.Format(_loc.WarnNewDriveDetectedTitle, drive.Name), _loc.Get(_loc.WarnNewDriveDetectedMessage));
  }

  private void _onPersonDeleted(object? sender, PersonM item) {
    Person.Selected.Set(item, false);
  }

  private void _onSegmentDeleted(object? sender, SegmentM item) {
    Segment.Selected.Set(item, false);
  }

  private void _onSegmentsPersonChanged(object? sender, (SegmentM[], PersonM?, PersonM[]) e) {
    Segment.Selected.DeselectAll();
  }
}
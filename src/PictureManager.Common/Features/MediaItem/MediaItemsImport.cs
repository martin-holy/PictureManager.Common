using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace PictureManager.Common.Features.MediaItem;

public sealed class MediaItemsImport : ObservableObject {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "MediaItems.Import.";
    public const string Cancel = _prefix + "Cancel.cmd";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Cancel, "Cancel")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    CancelCommand.Text = _loc.Get(_loc.Cancel);
  }

  private readonly IProgress<int> _progress;
  private readonly WorkTask _task = new();

  private bool _isImporting;
  private int _count;
  private int _doneCount;

  public bool IsImporting { get => _isImporting; set { _isImporting = value; OnPropertyChanged(); } }
  public int Count { get => _count; set { _count = value; OnPropertyChanged(); } }
  public int DoneCount { get => _doneCount; set { _doneCount = value; OnPropertyChanged(); } }

  public RelayCommand CancelCommand { get; }

  public MediaItemsImport() {
    _progress = new Progress<int>(x => DoneCount += x);
    CancelCommand = new(_cancelImport, null, _loc.Get(_loc.Cancel));
    LocalizationManager.LanguageChanged += _localize;
  }

  public async Task Import(List<MediaItemMetadata> items) {
    if (items.Count == 0) return;
    IsImporting = true;
    Count = items.Count;
    DoneCount = 0;

    try {
      await _task.Start(token => Task.Run(() => _readMetadata(items), token));

      Tasks.Dispatch(delegate { DoneCount = 0; }); // new counter for loading GeoNames if any

      foreach (var mim in items) {
        if (mim.Success)
          await mim.FindRefs();
        else
          Core.R.MediaItem.ItemDelete(mim.MediaItem);

        Tasks.Dispatch(delegate { DoneCount++; });
      }
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
    finally {
      IsImporting = false;
    }
  }

  private void _readMetadata(List<MediaItemMetadata> items) {
    try {
      var po = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = _task.Token };
      Parallel.ForEach(items, po, mim => {
        MediaItemS.ReadMetadata(mim);
        _progress.Report(1);
      });
    }
    catch (OperationCanceledException) { }
  }

  private async void _cancelImport() =>
    await _task.Cancel();
}
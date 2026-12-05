using MH.UI.Controls;
using MH.UI.Dialogs;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace PictureManager.Common.Features.GeoName;

public sealed class GeoNameVM {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "GeoName.";
    public const string NewFromGps = _prefix + "NewFromGps.cmd";
    public const string NewFromGpsTitle = _prefix + "NewFromGps.dlg.Title";
    public const string NewFromGpsMessage = _prefix + "NewFromGps.dlg.Message";
    public const string ErrNewFromGpsFormat = _prefix + "NewFromGps.dlg.err.Format";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (NewFromGps, "New GeoName from GPS"),
        (NewFromGpsTitle, "GeoName latitude and longitude"),
        (NewFromGpsMessage, "Enter in format: N36.75847,W3.84609"),
        (ErrNewFromGpsFormat, "Incorrect format")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private static void _localizeStatic() {
    NewGeoNameFromGpsCommand.Text = _loc.Get(_loc.NewFromGps);
  }

  private readonly GeoNameR _r;

  public static AsyncRelayCommand NewGeoNameFromGpsCommand { get; private set; } = null!;

  static GeoNameVM() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  internal GeoNameVM(GeoNameR r) {
    _r = r;
    NewGeoNameFromGpsCommand = new(_newGeoNameFromGps, Res.IconLocationCheckin, _loc.Get(_loc.NewFromGps));
  }

  private async Task _newGeoNameFromGps(CancellationToken token) {
    var inputDialog = new InputDialog(
      _loc.Get(_loc.NewFromGpsTitle),
      _loc.Get(_loc.NewFromGpsMessage),
      Res.IconLocationCheckin,
      string.Empty,
      answer => {
        var (a, b) = GeoNameR.ParseLatLng(answer);
        return a == 0 && b == 0
          ? _loc.Get(_loc.ErrNewFromGpsFormat)
          : string.Empty;
      });

    if (await Dialog.ShowAsync(inputDialog) != 1) return;

    var (lat, lng) = GeoNameR.ParseLatLng(inputDialog.Answer);
    await _r.CreateGeoNameHierarchy(lat, lng);
  }
}
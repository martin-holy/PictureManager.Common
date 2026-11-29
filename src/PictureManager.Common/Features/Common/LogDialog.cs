using MH.UI.Controls;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System.Reflection;

namespace PictureManager.Common.Features.Common;

public sealed class LogDialog : Dialog {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "App.Log.dlg.";
    public const string Title = _prefix + "Title";
    public const string Clear = _prefix + "btn.Clear";
    public const string TxtWrapText = _prefix + "txt.WrapText";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "Log"),
        (Clear, "Clear"),
        (TxtWrapText, "Wrap text")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  public string TxtWrapText { get; } = _loc.Get(_loc.TxtWrapText);

  public LogDialog() : base(_loc.Get(_loc.Title), MH.UI.Res.IconSort) {
    Buttons = [
      new(new RelayCommand(() => { Log.Items.Clear(); Result = 1; }, null, _loc.Get(_loc.Clear)), true),
      new(CloseCommand, false, true)
    ];
  }
}
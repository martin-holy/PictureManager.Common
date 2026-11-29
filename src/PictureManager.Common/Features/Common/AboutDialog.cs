using MH.UI.Controls;
using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System;
using System.Diagnostics;
using System.Reflection;

namespace PictureManager.Common.Features.Common;

public sealed class AboutDialog : Dialog {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "App.About.";
    public const string Title = _prefix + "dlg.Title";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Title, "About")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  public string Version => $"Version: {Core.UiVersion} (Core: {Core.Version})";
  public string? Copyright => FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).LegalCopyright;
  public string HomePageUrl => "https://github.com/martin-holy/PictureManager";
  public string TelegramUrl => "https://t.me/PictureManager";
  public static Action<string>? OpenUrl { get; set; }

  public RelayCommand OpenHomePageCommand { get; }
  public RelayCommand OpenTelegramCommand { get; }
    
  public AboutDialog() : base(_loc.Get(_loc.Title), MH.UI.Res.IconImage) {
    OpenHomePageCommand = new(() => OpenUrl?.Invoke(HomePageUrl), null, HomePageUrl);
    OpenTelegramCommand = new(() => OpenUrl?.Invoke(TelegramUrl), null, TelegramUrl);
  }
}
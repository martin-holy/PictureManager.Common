using MH.Utils.BaseClasses;
using MH.Utils.Localization;
using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace PictureManager.Common.Features.WhatIsNew;

public class WhatIsNewVM {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "WhatIsNew.";
    public const string Open = _prefix + "Open.cmd";
    public const string TabName = _prefix + "TabName";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (Open, "What's new"),
        (TabName, "What's new")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    if (Core.VM.MainTabs.GetTabByData(this) is { } tab)
      tab.Name = _loc.Get(_loc.TabName);
  }

  private static void _localizeStatic() {
    OpenCommand.Text = _loc.Get(_loc.Open);
  }

  private static WhatIsNewVM? _inst;

  public static string Content { get; set; } = string.Empty;

  public static RelayCommand OpenCommand { get; } = new(_open, null, _loc.Get(_loc.Open));

  static WhatIsNewVM() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  private WhatIsNewVM() {
    LocalizationManager.LanguageChanged += _localize;
  }

  private static void _open() {
    try {
      _inst ??= new();
      using var sr = new StreamReader("changelog.txt", Encoding.UTF8);
      Content = sr.ReadToEnd();
      Core.VM.MainTabs.Activate(Res.IconInformation, _loc.Get(_loc.TabName), _inst);
    }
    catch (Exception) {
      // ignored
    }
  }
}
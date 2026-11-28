using MH.Utils;
using MH.Utils.Extensions;
using MH.Utils.Localization;
using PictureManager.Common.Features.Common;
using PictureManager.Common.Interfaces.Plugin;
using PictureManager.Common.Localization;
using PictureManager.Common.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PictureManager.Common;

public sealed class Core {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "App.";
    public const string DbMigration = _prefix + "Db.Migration";
    public const string LoadingUI = _prefix + "LoadingUI";
    public const string LoadingPlugins = _prefix + "LoadingPlugins";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (DbMigration, "Migrating Database"),
        (LoadingUI, "Loading UI"),
        (LoadingPlugins , "Loading Picture Manager plugins ...")
      ]);
    }

    public static void Register() { }
  }

  static Core() { _loc.Register(); }

  private static Core? _inst;
  private static readonly object _lock = new();
  public static Core Inst { get { lock (_lock) { return _inst ??= new(); } } }

  public static ICoreP P { get; private set; } = null!;
  public static CoreR R { get; private set; } = null!;
  public static CoreS S { get; private set; } = null!;
  public static CoreVM VM { get; private set; } = null!;
  public static Settings Settings { get; private set; } = null!;
  public AllSettings AllSettings { get; private set; } = null!;
  public List<IPluginCore> Plugins { get; } = [];
  public static string Version => GetVersionWithoutHash(Assembly.GetExecutingAssembly());
  public static string UiVersion { get; set; } = "?";
  public string AppDir { get; private set; } = string.Empty;

  private Core() { }

  public Task InitAsync(IProgress<string> progress, string appDir) {
    AppDir = appDir;
    Settings = Settings.Load(Path.Combine(appDir, "settings.json"));

    LocalizationManager.MissingTranslation +=
      (asm, key) => Log.Warning("Missing translation", $"Assembly: {asm.GetName().Name}, Key: {key}");
    LocalizationManager.Initialize(Settings.Common.Languages, new EmbeddedLanguageFileProvider(appDir));

    Settings.Localize(); // this already needs localization

    R = new(appDir);
    return Task.Run(async () => {
      R.AddDataSources();
      Drives.UpdateSerialNumbers();
      progress.Report(L.Get(_loc.DbMigration));
      R.DB.Migrate(8, DatabaseMigration.Resolver);
      R.DB.LoadAll(progress);
      R.DB.LinkReferences(progress);
      R.DB.LinkProps(progress);
      await LoadPlugins(progress);
      R.DB.FillRepositories();
      R.DB.ClearDataSources();
      R.DB.SetIsReady();
      progress.Report(L.Get(_loc.LoadingUI));
    });
  }

  public void AfterInit(ICoreP coreP) {
    P = coreP;
    S = new(R);
    VM = new(S, R, P);
    AllSettings = new(Settings, Plugins);

    R.AttachEvents();
    S.AttachEvents();
    VM.AttachEvents();

    R.Folder.Tree.Category.AddDrives();

    foreach (var plugin in Plugins) plugin.AfterInit(S, VM);

    AttachEvents();

    S.Viewer.SetCurrent(R.Viewer.All.SingleOrDefault(x => x.IsDefault));
    S.Viewer.Current?.UpdateHashSets();
    VM.MainWindow.TreeViewCategories.AddCategories();
    R.CategoryGroup.AddCategory(R.Person.Tree);
    R.CategoryGroup.AddCategory(R.Keyword.Tree);
  }

  private async Task LoadPlugins(IProgress<string> progress) {
    if (!Directory.Exists("plugins")) return;
    progress.Report(L.Get(_loc.LoadingPlugins));

    try {
      foreach (var pluginDir in Directory.EnumerateDirectories("plugins", "*", SearchOption.TopDirectoryOnly)) {
        var pluginPath = Path.Combine(pluginDir, $"{pluginDir.Split(Path.DirectorySeparatorChar)[1]}.Common.dll");
        if (!File.Exists(pluginPath) || Plugin.LoadPlugin<IPluginCore>(pluginPath) is not { } plugin) continue;
        await plugin.InitAsync(this, R, progress);
        Plugins.Add(plugin);
      }
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
  }

  private void AttachEvents() {
    Settings.GeoName.PropertyChanged += (_, e) => {
      if (e.Is(nameof(Settings.GeoName.UserName)))
        R.GeoName.ApiLimitExceeded = false;
    };
  }

  public static string GetVersionWithoutHash(Assembly? assembly) {
    var ver = assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";
    var plusIndex = ver.IndexOf('+');
    return plusIndex > 0 ? ver[..plusIndex] : ver;
  }
}
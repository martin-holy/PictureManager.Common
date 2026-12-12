using MH.UI.Controls;
using MH.Utils.BaseClasses;
using MH.Utils.Interfaces;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.Person;
using PictureManager.Common.Utils;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PictureManager.Common.Layout;

public sealed class ToolsTabsVM : TabControl {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "ToolsTabs.";
    public const string NoTabsText = _prefix + "NoTabsText";
    public const string PersonDetailOpen = "Person.Detail.Open.cmd";
    public const string PersonDetailTabName = "Person.Detail.TabName";
    public const string PeopleOpen = "Persons.ToolsTabs.Open.cmd";
    public const string PeopleTabName = "Persons.ToolsTabs.TabName";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (NoTabsText, "Tools tabs"),
        (PersonDetailOpen, "Detail"),
        (PersonDetailTabName, "Person"),
        (PeopleOpen, "People"),
        (PeopleTabName, "People")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private void _localize() {
    NoTabsText = _loc.Get(_loc.NoTabsText);

    if (GetTabByData(PeopleTab) is { } peopleTab)
      peopleTab.Name = _loc.Get(_loc.PeopleTabName);

    if (GetTabByData(PersonDetailTab) is { } personTab)
      personTab.Name = _loc.Get(_loc.PersonDetailTabName);
  }

  private static void _localizeStatic() {
    OpenPersonTabCommand.Text = _loc.Get(_loc.PersonDetailOpen);
    OpenPeopleTabCommand.Text = _loc.Get(_loc.PeopleOpen);
  }

  public PeopleToolsTabVM? PeopleTab { get; private set; }
  public PersonDetailVM? PersonDetailTab { get; private set; }

  public static RelayCommand<PersonM> OpenPersonTabCommand { get; set; } = null!;
  public static AsyncRelayCommand OpenPeopleTabCommand { get; set; } = null!;

  static ToolsTabsVM() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public ToolsTabsVM() : base(new(Dock.Top) { EndSlot = new SlidePanelPinButton(), JustifyTabSize = true }) {
    NoTabsText = _loc.Get(_loc.NoTabsText);
    OpenPersonTabCommand = new(_openPersonTab, Res.IconInformation, _loc.Get(_loc.PersonDetailOpen));
    OpenPeopleTabCommand = new(_ => OpenPeopleTab(null), Res.IconPeopleMultiple, _loc.Get(_loc.PeopleOpen));
    LocalizationManager.LanguageChanged += _localize;
  }

  public async Task OpenPeopleTab(PersonM[]? people) {
    PeopleTab ??= new(Core.S.Person);
    await PeopleTab.Reload(people);
    Activate(Res.IconPeopleMultiple, _loc.Get(_loc.PeopleTabName), PeopleTab);
  }

  private void _openPersonTab(PersonM? person) {
    PersonDetailTab ??= new(Core.S.Person, Core.S.Segment);
    PersonDetailTab.Reload(person);
    Activate(Res.IconPeople, _loc.Get(_loc.PersonDetailTabName), PersonDetailTab);
  }

  public override IEnumerable<ITreeItem> ItemMenuFactory(object item) =>
    MenuFactory.GetMenu(((IListItem)item).Data!)
    .Append(new MenuItem(CloseTabCommand, item));
}
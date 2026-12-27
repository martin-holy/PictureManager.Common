using MH.UI.Controls;
using MH.Utils.BaseClasses;
using MH.Utils.Extensions;
using MH.Utils.Localization;
using MH.Utils.Tree;
using PictureManager.Common.Features.CategoryGroup;
using PictureManager.Common.Features.Folder;
using PictureManager.Common.Features.GeoName;
using PictureManager.Common.Features.Keyword;
using PictureManager.Common.Features.MediaItem;
using PictureManager.Common.Features.Person;
using PictureManager.Common.Features.Segment;
using PictureManager.Common.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace PictureManager.Common.Features.Common;

public static class GroupByItems {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "GroupByItems.Group.";
    public const string DateGroup = _prefix + "Date";
    public const string PeopleGroupsGroup = _prefix + "PeopleGroups";
    public const string SegmentSizeGroup = _prefix + "SegmentSize";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (DateGroup, "Date"),
        (PeopleGroupsGroup, "People groups"),
        (SegmentSizeGroup, "Size")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);
  }

  private static void _localizeStatic() {
    _dateGroup.Name = _loc.Get(_loc.DateGroup);
    _peopleGroupsGroup.Name = _loc.Get(_loc.PeopleGroupsGroup);
    _segmentSizeGroup.Name = _loc.Get(_loc.SegmentSizeGroup);
  }

  private static readonly ListItem _dateGroup;
  private static readonly ListItem _peopleGroupsGroup;
  private static readonly ListItem _segmentSizeGroup;
  private static readonly Dictionary<(int GroupSize, int Bucket), SizeM> _segmentSizeGroups = [];

  private static readonly Dictionary<string, string> _mediaItemsDates = new();
  private static readonly Dictionary<string, string> _dateFormats =
    new() { { "d", "d. " }, { "M", "MMMM " }, { "y", "yyyy" } };

  static GroupByItems() {
    _dateGroup = new(Res.IconCalendar, _loc.Get(_loc.DateGroup));
    _peopleGroupsGroup = new(Res.IconPeopleMultiple, _loc.Get(_loc.PeopleGroupsGroup));
    _segmentSizeGroup = new(Res.IconRuler, _loc.Get(_loc.SegmentSizeGroup));

    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public static GroupByItem<T> GetDatesInGroup<T>(IEnumerable<T> items) where T : MediaItemM =>
    items
      .GetDates()
      .InGroup(_dateGroup, _groupMediaItemByDate);

  public static IEnumerable<GroupByItem<T>> GetDates<T>(this IEnumerable<T> items) where T : MediaItemM {
    var dates = items
      .Where(x => x.FileName.Length > 8)
      .Select(x => x.FileName[..8])
      .Distinct();

    foreach (var key in dates) {
      if (!_mediaItemsDates.TryGetValue(key, out var value)) {
        value = DateTimeExtensions.DateFromString(key, _dateFormats);
        // TODO check what is stored, how much is it
        _mediaItemsDates.Add(key, value);
      }

      if (!string.IsNullOrEmpty(value))
        yield return new(new DateM(Res.IconCalendar, value, key), _groupMediaItemByDate);
    }
  }

  public static GroupByItem<SegmentM> GetSegmentSizesInGroup(IEnumerable<SegmentM> items) =>
    items
      .GetSegmentSizes()
      .InGroup(_segmentSizeGroup, _groupSegmentBySize);

  public static IEnumerable<GroupByItem<SegmentM>> GetSegmentSizes(this IEnumerable<SegmentM> items) {
    var groupSize = Core.Settings.Segment.GroupSize;

    return items
      .GroupBy(x => (int)(x.Size / groupSize))
      .OrderBy(x => x.Key)
      .Select(x => {
        var key = (groupSize, x.Key);

        if (!_segmentSizeGroups.TryGetValue(key, out var size)) {
          var min = x.Key * groupSize + 1;
          var max = min + groupSize - 1;
          size = new SizeM(Res.IconRuler, max.ToString(), min, max);
          _segmentSizeGroups.Add(key, size);
        }

        return new GroupByItem<SegmentM>(size, _groupSegmentBySize);
      });
  }

  public static IEnumerable<GroupByItem<T>> GetFolders<T>(IEnumerable<T> items)
    where T : MediaItemM =>
    items.GetFolders().ToGroupByItemsAsTree<T>(_groupByFolder);

  public static IEnumerable<GroupByItem<PersonM>> GetFolders(IEnumerable<PersonM> items) =>
    items.GetFolders().ToGroupByItemsAsTree<PersonM>(_groupByFolder);

  public static IEnumerable<GroupByItem<SegmentM>> GetFolders(IEnumerable<SegmentM> items) =>
    items.GetFolders().ToGroupByItemsAsTree<SegmentM>(_groupByFolder);

  public static IEnumerable<GroupByItem<T>> ToGroupByItemsAsTree<T>(this IEnumerable<FolderM> items, Func<T, object, bool> func)
    where T : class =>
    items.ToGroupByItems(func).AsTree<GroupByItem<T>, FolderM, string>(x => x.FullPath);

  public static IEnumerable<GroupByItem<T>> GetGeoNames<T>(IEnumerable<T> items)
    where T : MediaItemM =>
    items.GetGeoNames().ToGroupByItemsAsTree<T>(_groupByGeoName);

  public static IEnumerable<GroupByItem<SegmentM>> GetGeoNames(IEnumerable<SegmentM> items) =>
    items.GetGeoNames().ToGroupByItemsAsTree<SegmentM>(_groupByGeoName);

  public static IEnumerable<GroupByItem<T>> ToGroupByItemsAsTree<T>(this IEnumerable<GeoNameM> items, Func<T, object, bool> func)
    where T : class =>
    items.ToGroupByItems(func).AsTree<GroupByItem<T>, GeoNameM, string>(x => x.FullName);

  public static IEnumerable<GroupByItem<SegmentM>> GetPeople(IEnumerable<SegmentM> items) =>
    items
      .GetPeople()
      .OrderBy(x => x.Name)
      .ToGroupByItems<SegmentM, PersonM>(_groupByPerson);

  public static GroupByItem<T> GetKeywordsInGroup<T>(IEnumerable<T> items) where T : class, IHaveKeywords =>
    items.GetKeywords()._toGroupedGroupByItemsInGroup<T>(_groupByKeyword);

  private static GroupByItem<T> _toGroupedGroupByItemsInGroup<T>(this IEnumerable<KeywordM> items, Func<T, object, bool> func)
    where T : class =>
    items
      .ToGroupByItems(func)
      .AsTree<GroupByItem<T>, KeywordM, string>(x => x.FullName)
      .GroupByParent<T, CategoryGroupM>(func)
      .InGroup(Core.R.Keyword.Tree, func);

  public static GroupByItem<T> GetPeopleInGroup<T>(IEnumerable<T> items) where T : MediaItemM =>
    items.GetPeople()._toGroupedGroupByItemsInGroup<T>(_groupByPerson);

  public static GroupByItem<SegmentM> GetPeopleInGroup(IEnumerable<SegmentM> items) =>
    items.GetPeople()._toGroupedGroupByItemsInGroup<SegmentM>(_groupByPerson);

  private static GroupByItem<T> _toGroupedGroupByItemsInGroup<T>(this IEnumerable<PersonM> items, Func<T, object, bool> func)
    where T : class =>
    items
      .OrderBy(x => x.Name)
      .ToGroupByItems(func)
      .GroupByParent<T, CategoryGroupM>(func)
      .InGroup(Core.R.Person.Tree, func);

  public static GroupByItem<PersonM> GetPeopleGroupsInGroup(IEnumerable<PersonM> people) =>
    people
      .GroupBy(x => x.Parent!)
      .Select(x => x.Key)
      .OrderBy(x => x.Name)
      .ToGroupByItems<PersonM, ITreeItem>(GroupPersonByGroup)
      .InGroup(_peopleGroupsGroup, GroupPersonByGroup);

  public static bool GroupPersonByGroup(PersonM item, object parameter) =>
    ReferenceEquals(parameter, _peopleGroupsGroup) ||
    ReferenceEquals(parameter, item.Parent);

  private static bool _groupMediaItemByDate(MediaItemM item, object parameter) =>
    ReferenceEquals(parameter, _dateGroup) ||
    (item.FileName.Length > 7 && 
     parameter is DateM date && 
     string.Equals(item.FileName[..8], date.Raw, StringComparison.Ordinal));

  private static bool _groupByFolder(FolderM folder, object parameter) =>
    parameter is FolderM f && folder.GetThisAndParents().Contains(f);

  private static bool _groupByFolder(IEnumerable<FolderM> items, object parameter) =>
    items.Any(x => _groupByFolder(x, parameter));

  private static bool _groupByFolder(MediaItemM item, object parameter) =>
    _groupByFolder(item.Folder, parameter);

  private static bool _groupByFolder(PersonM item, object parameter) =>
    _groupByFolder(item.GetFolders(), parameter);

  private static bool _groupByFolder(SegmentM item, object parameter) =>
    _groupByFolder(item.MediaItem.Folder, parameter);

  private static bool _groupByGeoName(GeoNameM? geoName, object parameter) =>
    geoName?.GetThisAndParents().Contains(parameter as GeoNameM) == true;

  private static bool _groupByGeoName(MediaItemM item, object parameter) =>
    _groupByGeoName(item.GeoLocation?.GeoName, parameter);

  private static bool _groupByGeoName(SegmentM item, object parameter) =>
    _groupByGeoName(item.MediaItem.GeoLocation?.GeoName, parameter);

  private static bool _groupByPerson(PersonM? person, object parameter) =>
    ReferenceEquals(parameter, person) ||
    ReferenceEquals(parameter, person?.Parent);

  private static bool _groupByPerson(IEnumerable<PersonM> items, object parameter) =>
    ReferenceEquals(parameter, Core.R.Person.Tree) ||
    items.Any(x => _groupByPerson(x, parameter));

  private static bool _groupByPerson(this MediaItemM item, object parameter) =>
    _groupByPerson(item.GetPeople(), parameter);

  private static bool _groupByPerson(this SegmentM item, object parameter) =>
    ReferenceEquals(parameter, Core.R.Person.Tree) || 
    _groupByPerson(item.Person, parameter);

  private static bool _groupSegmentBySize(SegmentM item, object parameter) =>
    ReferenceEquals(parameter, _segmentSizeGroup) ||
    (parameter is SizeM size && size.Fits((int)item.Size));

  private static bool _groupByKeyword(IEnumerable<KeywordM> items, object parameter) =>
    ReferenceEquals(parameter, Core.R.Keyword.Tree) ||
    items.SelectMany(x => x.GetThisAndParents<ITreeItem>()).Contains(parameter);

  private static bool _groupByKeyword(this IHaveKeywords item, object parameter) =>
    _groupByKeyword(item.GetKeywords(), parameter);
}
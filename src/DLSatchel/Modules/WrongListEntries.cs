using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>One entry of a list (Player.ListInventories) that the game itself would never put there.</summary>
    public sealed class WrongListEntry
    {
        public required string ListKey { get; init; }
        public required string ListLabel { get; init; }
        public required long Id { get; init; }
        /// <summary>The item lists' name, or "Photo Mode item" for an ID they don't know.</summary>
        public required string Name { get; init; }
        public required ListFit Fit { get; init; }
        /// <summary>The list of this save the game would use for the ID; null when none of them takes it.</summary>
        public string? RightListKey { get; init; }
        public string? RightListLabel { get; init; }
        /// <summary>The right list holds the same ID too, so this entry is only an extra copy.</summary>
        public bool AlsoInRightList { get; init; }
        /// <summary>The repair moves the entry to the right list (it is not there yet and the editor can write that list).</summary>
        public bool WillMove { get; init; }
        /// <summary>Save path of the entry, as Check Save reports it.</summary>
        public required string Path { get; init; }
    }

    /// <summary>
    /// Finds and removes list entries that break the game's own rule (GameItemRules, from the game's code 1.26.2).
    /// Game-written saves have none; tools put them there. Tested in the game (1.26.2): the game keeps such
    /// entries through its own saves and shows them in that list - a building put among furniture was offered
    /// as furniture, and with it in the furniture list Replace (R) on a path tile did nothing: the game logged
    /// "InvalidCastException: Item Building/House/Mirabel_House cannot be converted to FurnitureItem".
    /// From the game's code: doors, paths and fences take their replacements from the furniture list, the player's
    /// house from the building list; the plaza, the castle, stalls and villager houses are not affected.
    /// </summary>
    public static class WrongListEntries
    {
        public static List<WrongListEntry> Find(JObject root)
        {
            var found = new List<WrongListEntry>();
            if (root["Player"]?["ListInventories"] is not JObject lists) return found;
            var all = lists.Properties().Where(p => p.Value is JObject).ToList();

            foreach (var list in all)
            {
                if (list.Value["Inventory"] is not JObject inventory) continue;
                if (GameItemRules.ListType(list.Value) == null) continue;   // can't say what this list takes
                foreach (var entry in inventory.Properties())
                {
                    if (!long.TryParse(entry.Name, out long id)) continue;   // reported separately by Check Save
                    var fit = GameItemRules.CheckFit(list.Value, id);
                    if (fit is ListFit.Fits or ListFit.UnknownList) continue;

                    var right = all.FirstOrDefault(p => p != list && GameItemRules.Fits(p.Value, id));
                    found.Add(new WrongListEntry
                    {
                        ListKey = list.Name,
                        ListLabel = Label(list.Value),
                        Id = id,
                        Name = NameOf(id),
                        Fit = fit,
                        RightListKey = right?.Name,
                        RightListLabel = right == null ? null : Label(right.Value),
                        AlsoInRightList = right?.Value["Inventory"]?[entry.Name] != null,
                        WillMove = right != null && right.Value["Inventory"]?[entry.Name] == null &&
                                   ListInventoryModule.IsEditableType(TypeText(right.Value)),
                        Path = $"Player.ListInventories.{list.Name}.Inventory.{entry.Name}"
                    });
                }
            }
            return found;
        }

        /// <summary>
        /// Deletes each entry's row from the editor's table of the list it sits in - never from another list,
        /// so a copy in the right list stays. An entry the right list doesn't have yet is put there with the
        /// same amount (what the game would have done), the others are only taken out. Save Changes then
        /// writes it (ListInventoryModule.Save), like any other edit. Returns how many were moved / taken out.
        /// </summary>
        public static (int Moved, int Removed) Repair(IEnumerable<WrongListEntry> entries, Func<string, DataTable?> tableOfList)
        {
            int moved = 0, removed = 0;
            foreach (var entry in entries)
            {
                var row = tableOfList(entry.ListKey)?.AsEnumerable()
                    .FirstOrDefault(r => r.RowState != DataRowState.Deleted && r.Field<long>("Item ID") == entry.Id);
                if (row == null) continue;
                int amount = Math.Max(1, row.Field<int>("Amount"));
                row.Delete();

                var right = entry.WillMove ? tableOfList(entry.RightListKey!) : null;
                if (right != null && !right.AsEnumerable().Any(r => r.RowState != DataRowState.Deleted && r.Field<long>("Item ID") == entry.Id))
                {
                    right.Rows.Add(entry.Id, "?", "?", amount, "?");
                    ListInventoryModule.FillNames(right.Rows[^1]);
                    moved++;
                }
                else removed++;
            }
            return (moved, removed);
        }

        /// <summary>The Check Save message for one entry.</summary>
        public static string IssueMessage(WrongListEntry e)
        {
            string what = e.Fit == ListFit.WrongSubtype
                ? $"{e.Name} ({e.Id}) is {GameItemRules.KindPhrase(e.Id)} of a kind ({GameItemRules.SubtypeName(e.Id)}) " +
                  $"that your {e.ListLabel} list doesn't take."
                : $"{e.Name} ({e.Id}) is {GameItemRules.KindPhrase(e.Id)} sitting in your {e.ListLabel} list.";
            string source = $" From the game's code (version {GameItemRules.GameVersion}): the game never puts it there itself.";
            string seen = e.Fit == ListFit.WrongSubtype
                ? " What the game does with such an entry is not tested."
                : " Tested in the game: it keeps such entries when it saves. A building put among furniture showed up as furniture, " +
                  "and with it there the Replace menu no longer opened for a path.";
            string loss = e.RightListLabel == null
                ? GameItemRules.TypeOf(e.Id) == GameItemType.Tool
                    ? " Tools and held items are kept with your tools, not in a list, so taking this entry out removes it from your lists."
                    : " None of your lists is meant for it, so taking this entry out removes it from your lists."
                : e.AlsoInRightList
                    ? $" Your {e.RightListLabel} list has it too, so taking this entry out loses nothing."
                    : e.WillMove
                        ? $" It is not in your {e.RightListLabel} list yet, where it belongs."
                        : $" It is not in your {e.RightListLabel} list, so taking this entry out removes it from your save.";
            return what + source + seen + loss + (e.WillMove ? " Check Save can move it there." : " Check Save can take it out.");
        }

        /// <summary>The one repair question Check Save asks.</summary>
        public static string RepairQuestion(IReadOnlyList<WrongListEntry> entries)
        {
            var lines = entries.Take(15).Select(e =>
                $"• {e.Name} ({e.Id}) - in {e.ListLabel}, belongs in {e.RightListLabel ?? "none of your lists"}" +
                (e.AlsoInRightList ? " (you have it there too)" : e.WillMove ? " (will be moved there)" : "")).ToList();
            if (entries.Count > 15) lines.Add($"… and {entries.Count - 15} more");
            return $"{entries.Count} item(s) are in a list the game never puts them in (from the game's code, " +
                   $"version {GameItemRules.GameVersion}). Tested in the game: it keeps them when it saves, and a building put " +
                   "among furniture stopped the Replace menu from opening for a path.\n\n" +
                   string.Join("\n", lines) + "\n\n" +
                   "Items that belong in another list of yours are moved there, the rest are taken out; a copy already " +
                   "in the right list stays. Do it? Nothing is written until you click Save Changes.";
        }

        private static string TypeText(JToken list) =>
            (list["CompatibleItemType"]?.ToString() ?? "").Replace(ListInventoryModule.ItemTypePrefix, "");

        private static string Label(JToken list) => ListInventoryModule.DisplayName(TypeText(list));

        private static string NameOf(long id) =>
            ItemDatabase.Get(ItemDatabase.Find(id), "LOCALIZED_DISPLAY_NAME", GameItemRules.FallbackName(id));
    }
}

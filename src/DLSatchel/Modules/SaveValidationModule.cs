using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    public enum SaveIssueLevel { Info, Caution, Error }

    public sealed class SaveValidationIssue
    {
        public required SaveIssueLevel Level { get; init; }
        public required string Path { get; init; }
        public required string Message { get; init; }
    }

    /// <summary>Read-only inspection of item placement and complex save areas.</summary>
    public static class SaveValidationModule
    {
        public static IReadOnlyList<SaveValidationIssue> Analyze(JObject root)
        {
            var issues = new List<SaveValidationIssue>();
            if (root["Player"] is not JObject player)
            {
                issues.Add(new() { Level = SaveIssueLevel.Error, Path = "Player", Message = "This file has no player data. It may not be a save, or it is damaged." });
                return issues;
            }

            if (player["ListInventories"] is JObject inventories)
            {
                foreach (var list in inventories.Properties())
                {
                    if (list.Value["Inventory"] is not JObject items) continue;
                    foreach (var item in items.Properties())
                    {
                        if (!long.TryParse(item.Name, out _))
                            issues.Add(new() { Level = SaveIssueLevel.Caution, Path = $"Player.ListInventories.{list.Name}.Inventory.{item.Name}", Message = "An item here has an ID that is not a number. The game may not read it." });
                    }
                }

                // Where a list entry belongs is decided by the game's own rule on the ID (GameItemRules),
                // not by the item lists: an entry that fits is fine whatever the lists call it.
                foreach (var wrong in WrongListEntries.Find(root))
                    issues.Add(new() { Level = SaveIssueLevel.Error, Path = wrong.Path, Message = WrongListEntries.IssueMessage(wrong) });

                foreach (var reward in QuestRewardSkins.OwnedTooEarly(root))
                {
                    string name = ItemDatabase.Get(ItemDatabase.Find(reward.SkinId), "LOCALIZED_DISPLAY_NAME", reward.SkinName);
                    string? skinList = inventories.Properties()
                        .FirstOrDefault(p => GameItemRules.ListType(p.Value) == GameItemType.Skin)?.Name;
                    issues.Add(new()
                    {
                        Level = SaveIssueLevel.Caution,
                        Path = $"Player.ListInventories.{skinList}.Inventory.{reward.SkinId}",
                        Message = QuestRewardSkins.CheckSaveMessage(reward, name)
                    });
                }
            }

            // The player backpack lives at ContainerInventories["0"]. Other
            // ContainerInventories entries belong to character data and are never inspected here.
            if (player["ContainerInventories"]?["0"]?["Inventory"] is JArray backpack)
            {
                for (int i = 0; i < backpack.Count; i++)
                {
                    long id = backpack[i] is JObject slot ? ReadId(slot["ItemID"]) : 0;
                    if (id > 0)
                        CheckItem(root, id, PlacementKind.Backpack, null,
                            $"Player.ContainerInventories.0.Inventory[{i}]", issues);
                }
            }

            InspectBackpackSize(player, issues);

            if (player["Pets"] is JArray pets)
            {
                var seenPets = new HashSet<long>();
                bool profile626 = root["GameInfo"]?["Version"]?.Value<int>() >= 626;
                for (int i = 0; i < pets.Count; i++)
                {
                    string path = $"Player.Pets[{i}]";
                    long id = ReadId(pets[i]?.Type == JTokenType.Object ? pets[i]?["PetItemID"] : pets[i]);
                    if (id <= 0)
                    {
                        issues.Add(new() { Level = SaveIssueLevel.Caution, Path = path, Message = "This companion has no valid ID. It is left as it is." });
                        continue;
                    }

                    if (!seenPets.Add(id))
                        issues.Add(new() { Level = SaveIssueLevel.Error, Path = path, Message = $"Companion {id} is in the save twice." });

                    if (ItemPlacement.IsWildCritter(id))
                    {
                        string critter = ItemDatabase.Get(ItemDatabase.Find(id), "LOCALIZED_DISPLAY_NAME", id.ToString());
                        issues.Add(new()
                        {
                            Level = SaveIssueLevel.Error, Path = path,
                            Message = $"{critter} ({id}) is a wild critter, not a companion. Tested in the game: it empties the Companions list. " +
                                      "Remove it (Companions tab, Remove selected) - Check Save also offers it."
                        });
                        continue;
                    }

                    CheckItem(root, id, PlacementKind.Pet, null, path, issues);

                    if (profile626 && pets[i] is JObject pet &&
                        new[] { "FriendshipLevel", "FriendshipXp", "GrantedInventorySlots", "CritterInteractions", "PendingHangoutRewards" }
                            .Any(field => pet[field] == null))
                    {
                        issues.Add(new()
                        {
                            Level = SaveIssueLevel.Caution,
                            Path = path,
                            Message = "This companion is missing some of its data. Check it in the game."
                        });
                    }
                }
            }

            if (player["CurrencyAmounts"] is JObject currencies)
            {
                foreach (var currency in currencies.Properties())
                {
                    string path = $"Player.CurrencyAmounts.{currency.Name}";
                    if (!long.TryParse(currency.Name, out long id))
                    {
                        issues.Add(new() { Level = SaveIssueLevel.Caution, Path = path, Message = "A currency here has an ID that is not a number." });
                        continue;
                    }
                    CheckItem(root, id, PlacementKind.Currency, null, path, issues);
                }
            }

            InspectIdArray(root, player["Tools"] as JArray, "ToolItemID", PlacementKind.Tool, "Player.Tools", issues);
            InspectRecipeArray(root, player["Cookbook"]?["Recipes"] as JArray,
                PlacementKind.CookingRecipe, "Player.Cookbook.Recipes", issues);
            InspectRecipeArray(root, player["UnlockedCraftingRecipes"] as JArray,
                PlacementKind.CraftingRecipe, "Player.UnlockedCraftingRecipes", issues);

            InspectMounts(player, issues);

            return issues;
        }

        private static void CheckItem(JObject root, long id, PlacementKind expected, string? listKey,
                                      string path, List<SaveValidationIssue> issues)
        {
            // Only what a player can act on. Items the lists don't know are listed once, separately.
            var row = ItemDatabase.Find(id);
            if (row == null) return;
            string name = $"{ItemDatabase.Get(row, "LOCALIZED_DISPLAY_NAME", id.ToString())} ({id})";

            var actual = ItemPlacement.Resolve(root, id.ToString());
            if (actual.Kind == PlacementKind.Unsupported)
            {
                // The lists simply say too little about something the player has: not a problem with the save.
                if (ItemDatabase.Get(row, "TYPE", "").Length == 0) return;
                issues.Add(new()
                {
                    Level = SaveIssueLevel.Caution, Path = path,
                    Message = $"{name} is here, but the item lists say it isn't something you can own. " +
                              "If the editor added it, take it out; if the game gave it to you, leave it."
                });
                return;
            }

            bool matches = actual.Kind == expected &&
                           (expected != PlacementKind.ListInventory || actual.ListKey == listKey);
            if (!matches)
            {
                // Also where the game uses it: an old copy (older game versions or tools left these), usually harmless.
                bool alsoInRightPlace = actual.Kind == PlacementKind.ListInventory &&
                    root["Player"]?["ListInventories"]?[actual.ListKey!]?["Inventory"]?[id.ToString()] != null;
                // List entries never come here: the game's own rule decides those (WrongListEntries).
                issues.Add(alsoInRightPlace
                    ? new() { Level = SaveIssueLevel.Info, Path = path, Message = $"{name}: an old extra copy. The one the game uses is in {actual.Label}." }
                    : new() { Level = SaveIssueLevel.Error, Path = path, Message = $"{name} is in the wrong place. It belongs in {actual.Label}." });
            }
            // Warnings about adding an item (untested paths, the mermaid form) don't concern items you already have.
        }

        /// <summary>
        /// A backpack the game changes when it loads the save. The game counts what was bought as Size minus
        /// ExtraSize (slots from pets assigned to villagers) and rounds it down to 21, 28, 35 or 42 (game code,
        /// Profile.ResyncBackpackExtraSize). Above 42 it sets the backpack back and deletes items beyond slot 42
        /// when there is no free slot for them (tested in the game with ExtraSize 0).
        /// </summary>
        private static void InspectBackpackSize(JObject player, List<SaveValidationIssue> issues)
        {
            if (player["ContainerInventories"]?["0"] is not JObject container) return;
            long size = ReadId(container["Size"]);
            long extra = container["ExtraSize"]?.Type == JTokenType.Integer ? (long)container["ExtraSize"]! : 0;
            long bought = size - extra;
            const int max = InventoryModule.GameMaxBackpackSlots;
            string pets = extra != 0 ? $" ({size} slots minus {extra} from pets)" : "";

            if (bought > max)
            {
                int beyond = container["Inventory"] is JArray slots
                    ? slots.Skip((int)(max + extra)).Count(slot => slot is JObject s && ReadId(s["ItemID"]) > 0)
                    : 0;
                string advice = beyond > 0
                    ? $" {beyond} item(s) are beyond slot {max + extra}: move them to the first {max + extra} slots or set the backpack to {max}."
                    : $" Set the backpack to {max}.";
                issues.Add(new()
                {
                    Level = SaveIssueLevel.Caution,
                    Path = "Player.ContainerInventories.0",
                    Message = $"Your backpack is set to {bought} bought slots{pets}; the game allows {max}. On its next save the game sets it back to {max} " +
                              $"and deletes items beyond slot {max + extra} if there is no free slot for them.{advice}"
                });
                return;
            }

            if (InventoryModule.GameBackpackSizes.Contains((int)bought)) return;
            int rounded = InventoryModule.GameRoundsTo((int)bought);
            issues.Add(new()
            {
                Level = SaveIssueLevel.Caution,
                Path = "Player.ContainerInventories.0",
                Message = $"Your backpack counts as {bought} bought slots{pets}. The game only has {string.Join(", ", InventoryModule.GameBackpackSizes)}: " +
                          $"when it loads the save it makes it {rounded} (from the game's code). Pick a size in Backpack slots to set it right."
            });
        }

        private static void AddComplexAreaNote(JObject player, string key, string path, string message,
                                               List<SaveValidationIssue> issues)
        {
            if (player[key] is not JToken value) return;
            int count = value switch
            {
                JObject obj => obj.Count,
                JArray arr => arr.Count,
                _ => 1
            };
            issues.Add(new()
            {
                Level = SaveIssueLevel.Info,
                Path = path,
                Message = $"{message} ({count:N0} found)"
            });
        }

        private static void InspectMounts(JObject player, List<SaveValidationIssue> issues)
        {
            if (player["Mounts"] is not JArray mounts) return;
            var seen = new HashSet<long>();
            for (int i = 0; i < mounts.Count; i++)
            {
                string path = $"Player.Mounts[{i}]";
                long id = ReadId(mounts[i]?["MountItemID"]);
                if (id <= 0)
                {
                    issues.Add(new() { Level = SaveIssueLevel.Caution, Path = path, Message = "A mount here has no valid ID. The game may not read it." });
                    continue;
                }

                var row = id > 0 ? ItemDatabase.Find(id) : null;
                string name = row == null
                    ? "unknown mount"
                    : ItemDatabase.Get(row, "LOCALIZED_DISPLAY_NAME", ItemDatabase.Get(row, "NAME", id.ToString()));
                string rawType = ItemDatabase.Get(row, "TYPE", "");
                string internalName = ItemDatabase.Get(row, "NAME", "");
                bool isMount = rawType.Equals("Companion", System.StringComparison.OrdinalIgnoreCase) &&
                               internalName.StartsWith("Mount/", System.StringComparison.OrdinalIgnoreCase);
                string progress = mounts[i]?["BondingLevel"] is JToken level
                    ? $"Bond level: {level}. "
                    : "";

                if (!seen.Add(id))
                {
                    issues.Add(new() { Level = SaveIssueLevel.Error, Path = path, Message = $"Mount {name} ({id}) is in the save twice." });
                    continue;
                }

                bool minimalRecord = mounts[i] is JObject record && record.Properties().All(p => p.Name == "MountItemID");
                // An ordinary mount, or one the editor just added (the game completes its record on load).
                // Unknown mounts are already in the separate list of items the lists don't know.
                if (row == null || isMount) continue;
                issues.Add(new()
                {
                    Level = row == null || (isMount && minimalRecord) ? SaveIssueLevel.Caution : isMount ? SaveIssueLevel.Info : SaveIssueLevel.Error,
                    Path = path,
                    Message = row == null
                        ? $"Mount {id} is not in your item lists. {progress}"
                        : !isMount
                            ? $"{name} ({id}) is with your mounts, but the item lists say it is not a mount."
                            : minimalRecord
                                ? $"Mount {name} ({id}) was added by the editor and has no bond or look settings yet. Check it in the game; keep a backup."
                                : $"Mount {name} ({id}). {progress}"
                });
            }
        }

        private static void InspectIdArray(JObject root, JArray? entries, string idProperty,
            PlacementKind expected, string path, List<SaveValidationIssue> issues)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                long id = ReadId(entries[i] is JObject obj ? obj[idProperty] : entries[i]);
                string itemPath = $"{path}[{i}]";
                if (id <= 0)
                {
                    issues.Add(new() { Level = SaveIssueLevel.Caution, Path = itemPath, Message = "An entry here has no valid ID." });
                    continue;
                }
                CheckItem(root, id, expected, null, itemPath, issues);
            }
        }

        private static void InspectRecipeArray(JObject root, JArray? entries,
            PlacementKind expected, string path, List<SaveValidationIssue> issues)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Count; i++)
            {
                long id = ReadId(entries[i]);
                string itemPath = $"{path}[{i}]";
                if (id <= 0)
                {
                    issues.Add(new() { Level = SaveIssueLevel.Caution, Path = itemPath, Message = "A recipe here has no valid ID." });
                    continue;
                }
                CheckItem(root, id, expected, null, itemPath, issues);
            }
        }

        private static long ReadId(JToken? token)
        {
            if (token == null) return 0;
            return long.TryParse(token.ToString(), out long id) ? id : 0;
        }
    }
}

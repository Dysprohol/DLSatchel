using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>The game's item type numbers (Definitions.Items.ItemType, game 1.26.2). Type = ID / 10,000,000.</summary>
    public enum GameItemType
    {
        Character = 1, Building = 2, ActivityItem = 3, Furniture = 4, Clothing = 5, Environment = 6,
        AvatarFeature = 7, Currency = 8, TouchOfMagic = 10, Tool = 11, Companion = 12, MemoryShard = 13,
        Makeup = 14, Upgrade = 15, Trimming = 16, Skin = 17, BoardGame = 18, PhotoMode = 19, Story = 20, MountGear = 21
    }

    /// <summary>Building subtypes (BuildingItemType_*). Subtype = (ID / 100,000) % 100.</summary>
    public enum BuildingSubtype { House = 0, Stall = 1, Garden = 2, Other = 3, OffGridBuilding = 4, PlayerHouse = 5 }

    /// <summary>Furniture subtypes (FurnitureItemType_*). Subtype = (ID / 100,000) % 100.</summary>
    public enum FurnitureSubtype
    {
        Default = 0, GroundAlteration = 1, Landscaping = 2, Door = 3, Request = 5, Blocker = 6, Fence = 7,
        AncientMachine = 8, SnippetTrap = 9
    }

    /// <summary>What the game's own check says about one ID in one list.</summary>
    public enum ListFit
    {
        /// <summary>The game would put it in this list itself.</summary>
        Fits,
        /// <summary>The ID's type is not the list's type.</summary>
        WrongType,
        /// <summary>Right type, but the list does not take this subtype.</summary>
        WrongSubtype,
        /// <summary>The list's own type can't be read, so nothing can be said.</summary>
        UnknownList
    }

    /// <summary>
    /// The game's own arithmetic on item IDs, read from its code (Meta.ListInventory.IsCompatibleItem,
    /// game 1.26.2) and checked against every known item: the ID alone says what an item is, so this
    /// works for IDs the item lists don't know too.
    /// A list in the save (Player.ListInventories[key]) takes an ID when the ID's type is the list's
    /// CompatibleItemType and, only when the list names allowed subtypes, the ID's subtype is one of them
    /// (CompatibleFurnitureTypes for furniture lists, CompatibleBuildingTypes for building lists).
    /// </summary>
    public static class GameItemRules
    {
        /// <summary>The game version the rules were read from.</summary>
        public const string GameVersion = "1.26.2";

        private const string ItemTypePrefix = "ItemType_";
        private const string FurnitureTypesField = "CompatibleFurnitureTypes";
        private const string FurnitureTypePrefix = "FurnitureItemType_";
        private const string BuildingTypesField = "CompatibleBuildingTypes";
        private const string BuildingTypePrefix = "BuildingItemType_";

        public static int TypeNumber(long id) => (int)(id / 10_000_000);

        public static int SubtypeNumber(long id) => (int)(id / 100_000 % 100);

        /// <summary>The game's type of an ID, or null when the number is not a type the game has.</summary>
        public static GameItemType? TypeOf(long id)
        {
            if (id <= 0) return null;
            int number = TypeNumber(id);
            return Enum.IsDefined(typeof(GameItemType), number) ? (GameItemType)number : null;
        }

        /// <summary>The subtype's name for buildings and furniture ("Landscaping", "PlayerHouse"); null for other types.</summary>
        public static string? SubtypeName(long id)
        {
            int subtype = SubtypeNumber(id);
            return TypeOf(id) switch
            {
                GameItemType.Building when Enum.IsDefined(typeof(BuildingSubtype), subtype) => ((BuildingSubtype)subtype).ToString(),
                GameItemType.Furniture when Enum.IsDefined(typeof(FurnitureSubtype), subtype) => ((FurnitureSubtype)subtype).ToString(),
                GameItemType.Building or GameItemType.Furniture => $"subtype {subtype}",
                _ => null
            };
        }

        /// <summary>The type a list holds, from its CompatibleItemType ("ItemType_Furniture"); null when it can't be read.</summary>
        public static GameItemType? ListType(JToken? list)
        {
            string? raw = (list as JObject)?["CompatibleItemType"]?.ToString();
            if (string.IsNullOrEmpty(raw) || !raw.StartsWith(ItemTypePrefix, StringComparison.Ordinal)) return null;
            return Enum.TryParse(raw[ItemTypePrefix.Length..], ignoreCase: false, out GameItemType type) &&
                   Enum.IsDefined(typeof(GameItemType), type)
                ? type
                : null;
        }

        /// <summary>The game's IsCompatibleItem for one list of the save (a Player.ListInventories entry).</summary>
        public static ListFit CheckFit(JToken? list, long id)
        {
            if (ListType(list) is not GameItemType listType) return ListFit.UnknownList;
            if (TypeNumber(id) != (int)listType) return ListFit.WrongType;

            var allowed = listType switch
            {
                GameItemType.Furniture => AllowedSubtypes<FurnitureSubtype>(list, FurnitureTypesField, FurnitureTypePrefix),
                GameItemType.Building => AllowedSubtypes<BuildingSubtype>(list, BuildingTypesField, BuildingTypePrefix),
                _ => null   // no subtype rule the editor can read (a clothing list in real saves has none)
            };
            return allowed == null || allowed.Contains(SubtypeNumber(id)) ? ListFit.Fits : ListFit.WrongSubtype;
        }

        /// <summary>True when the game would put this ID in this list itself.</summary>
        public static bool Fits(JToken? list, long id) => CheckFit(list, id) == ListFit.Fits;

        /// <summary>The allowed subtype numbers, or null when the list has no such restriction.</summary>
        private static HashSet<int>? AllowedSubtypes<TSubtype>(JToken? list, string field, string prefix)
            where TSubtype : struct, Enum
        {
            if (list is not JObject obj || obj[field] is not JObject restriction) return null;
            // A restriction the editor can't read says nothing: better no verdict than a wrong one.
            if (restriction["List"] is not JArray names) return null;
            var allowed = new HashSet<int>();
            foreach (var name in names.Select(n => n.ToString()))
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal) &&
                    Enum.TryParse(name[prefix.Length..], ignoreCase: false, out TSubtype subtype) &&
                    Enum.IsDefined(typeof(TSubtype), subtype))
                    allowed.Add(Convert.ToInt32(subtype));
            }
            return allowed;
        }

        /// <summary>A short readable name of a type: "Photo Mode", "Touch of Magic", "Building".</summary>
        public static string TypeName(GameItemType? type) => type switch
        {
            GameItemType.ActivityItem => "Backpack",
            GameItemType.Environment => "World object",
            GameItemType.AvatarFeature => "Avatar feature",
            GameItemType.TouchOfMagic => "Touch of Magic",
            GameItemType.Tool => "Tool",
            GameItemType.MemoryShard => "Memory",
            GameItemType.BoardGame => "Board game",
            GameItemType.PhotoMode => "Photo Mode",
            GameItemType.MountGear => "Mount gear",
            null => "Unknown",
            GameItemType t => t.ToString()
        };

        /// <summary>What an ID is, in a sentence: "a photo mode item", "a building", "a tool or held item".</summary>
        public static string KindPhrase(long id) => TypeOf(id) switch
        {
            GameItemType.Character => "a character",
            GameItemType.Building => "a building",
            GameItemType.ActivityItem => "a backpack item",
            GameItemType.Furniture => "a furniture item",
            GameItemType.Clothing => "a clothing item",
            GameItemType.Environment => "a world object",
            GameItemType.AvatarFeature => "an avatar feature",
            GameItemType.Currency => "a currency",
            GameItemType.TouchOfMagic => "a Touch of Magic item",
            GameItemType.Tool => "a tool or held item",
            GameItemType.Companion => "a companion",
            GameItemType.MemoryShard => "a memory",
            GameItemType.Makeup => "a makeup item",
            GameItemType.Upgrade => "an upgrade",
            GameItemType.Trimming => "a trimming",
            GameItemType.Skin => "a skin",
            GameItemType.BoardGame => "a board game",
            GameItemType.PhotoMode => "a photo mode item",
            GameItemType.Story => "a story item",
            GameItemType.MountGear => "a mount gear item",
            _ => $"an item of a type the game doesn't have ({TypeNumber(id)})"
        };

        /// <summary>A name for an ID the item lists don't know: "Photo Mode item".</summary>
        public static string FallbackName(long id) =>
            TypeOf(id) is GameItemType type ? $"{TypeName(type)} item" : "Unknown item";
    }
}

using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>A skin the game hands out as a quest reward.</summary>
    public sealed record QuestRewardSkin(long SkinId, string SkinName, long MissionId, string QuestName);

    /// <summary>
    /// Skins that are quest rewards. The game's code (Profile.CanAddItem, 1.26.2) refuses a skin the player
    /// already owns, so owning one before its quest is done can leave the quest unable to finish.
    /// Of all quests in the game data (1.26.2) exactly one gives a skin; add more here if a game update brings them.
    /// </summary>
    public static class QuestRewardSkins
    {
        public static readonly IReadOnlyDictionary<long, QuestRewardSkin> Table = new Dictionary<long, QuestRewardSkin>
        {
            // A player's save got stuck at the end of this quest with the suit already owned; another player
            // repaired it by taking the suit out (the two saves differ only in that).
            [170000029] = new(170000029, "Jack's Santa Suit", 2070000989, "Dreamlight Day"),
        };

        /// <summary>True when the save lists the mission as completed (World.QuestInfo.MissionsCompleted).</summary>
        public static bool QuestCompleted(JObject root, long missionId) =>
            root["World"]?["QuestInfo"]?["MissionsCompleted"] is JArray done &&
            done.Any(t => long.TryParse(t.ToString(), out long id) && id == missionId);

        /// <summary>The reward skins this save owns (Amount above 0 in a skin list) while their quest is not done.</summary>
        public static List<QuestRewardSkin> OwnedTooEarly(JObject root)
        {
            var found = new List<QuestRewardSkin>();
            if (root["Player"]?["ListInventories"] is not JObject lists) return found;
            var skinLists = lists.Properties()
                .Where(p => GameItemRules.ListType(p.Value) == GameItemType.Skin)
                .Select(p => p.Value["Inventory"] as JObject)
                .OfType<JObject>()
                .ToList();
            foreach (var reward in Table.Values)
            {
                bool owned = skinLists.Any(inv => inv[reward.SkinId.ToString()]?["Amount"] is JToken amount &&
                                                  long.TryParse(amount.ToString(), out long n) && n > 0);
                if (owned && !QuestCompleted(root, reward.MissionId)) found.Add(reward);
            }
            return found;
        }

        /// <summary>Check Save's caution for a reward skin owned before its quest is done.</summary>
        public static string CheckSaveMessage(QuestRewardSkin r, string name) =>
            $"{name} ({r.SkinId}) is in your skins, but the quest \"{r.QuestName}\" is not done yet - and that quest gives this " +
            $"skin as its reward. From the game's code and data (version {GameItemRules.GameVersion}): the game doesn't give a " +
            "skin you already own. A player's save got stuck at the end of this quest with the skin already there; taking the " +
            "skin out fixed it. Not tested in the game. Take the skin out (Styles & Skins tab) until the quest is done - the quest gives it to you.";

        /// <summary>The warning before adding a reward skin; null when the save has finished its quest.</summary>
        public static string? AddWarning(JObject root, long id)
        {
            if (!Table.TryGetValue(id, out var r) || QuestCompleted(root, r.MissionId)) return null;
            return $"The quest \"{r.QuestName}\" gives this skin as its reward, and this save hasn't finished it. From the game's " +
                   $"code and data (version {GameItemRules.GameVersion}): the game doesn't give a skin you already own. A player's " +
                   "save got stuck at the end of this quest with the skin already there. Not tested in the game. Finish the quest instead - it gives you the skin.";
        }
    }
}

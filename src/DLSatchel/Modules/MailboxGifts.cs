using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>
    /// Items the editor does not write into the save itself but hands to the game through a letter in the
    /// mailbox (Player.Inbox). Claiming the letter runs the game's own add function, so the game creates
    /// everything that belongs to the item.
    ///
    /// Facts (game 1.26.2):
    ///  • Tested in the game: an unread letter of the kind the game itself writes for items that did not fit
    ///    (Type InventoryFull, local key, no online id) with characters 10000049 and 10000050 as rewards shows
    ///    up with a Claim button; after claiming, the game adds both character records (in the valley,
    ///    friendship 1) and their collection flags.
    ///  • From the game's code: a character item is only handed out while the save has no record of that
    ///    character (Profile.CanAddItem), and only then does the game unlock it (Profile.UnlockCharacter).
    ///    Every other character has a record from the start, so this works for these two only.
    ///  • From the game's data: the quest "Undersea Reunion" needs the story quest "The Four Guardians"
    ///    completed and Ariel, Sebastian and Flounder in the valley. Tested: it started right after the claim
    ///    on a save that had that story quest marked completed.
    /// </summary>
    public static class MailboxGifts
    {
        /// <summary>Characters the letter was tested with in the game.</summary>
        private static readonly HashSet<long> TestedCharacters = new() { 10000049, 10000050 };

        /// <summary>True for items the editor hands over as a letter.</summary>
        public static bool IsGift(long id) => TestedCharacters.Contains(id);

        /// <summary>Item list filter for these characters (the list keeps IDs as text).</summary>
        public static string CatalogClause =>
            "[ID] IN (" + string.Join(", ", TestedCharacters.OrderBy(id => id).Select(id => $"'{id}'")) + ")";

        private const long FourGuardiansMission = 2070001508;
        internal const string LetterTitle = "From your save editor";
        internal const string LetterMessage = "Claim this letter to get what you added.";

        /// <summary>Where a character item goes: the mailbox for the two tested ones, nowhere for the rest.</summary>
        public static Placement PlacementFor(JObject root, long id)
        {
            if (!TestedCharacters.Contains(id))
                return Unsupported("This is a character. Characters join your valley through the story; the editor can't add them. " +
                                   $"From the game's code (version {GameItemRules.GameVersion}): the game only hands a character out " +
                                   "when the save has no record of it, and every story character has one from the start.");

            if (CharacterRecord(root, id) is JObject record)
            {
                string status = record["Status"]?.ToString() ?? "";
                return Unsupported(status is "CharacterStatus_InVillage" or "CharacterStatus_Unlocked"
                    ? "This character is already in your valley."
                    : "Your save already has a record of this character, so the game won't hand it out again " +
                      $"(from the game's code, version {GameItemRules.GameVersion}).");
            }

            if (Inbox(root) == null)
                return Unsupported("The editor adds this character as a letter in your mailbox, and this save has no mailbox it can read.");

            if (PendingRewards(root).Contains(id))
                return Unsupported("A letter with this character is already waiting in your mailbox. Claim it in the game.");

            return new Placement { Kind = PlacementKind.MailboxGift, Label = "Mailbox", Warning = Warning(root, id) };
        }

        /// <summary>What the player is told before the letter is added.</summary>
        private static string Warning(JObject root, long id)
        {
            string quest = QuestRewardSkins.QuestCompleted(root, FourGuardiansMission)
                ? "This save has finished the story quest \"The Four Guardians\", so Ariel's quest \"Undersea Reunion\" " +
                  "should start once Flounder and Sebastian are both claimed."
                : "Ariel's quest \"Undersea Reunion\" starts only when the story quest \"The Four Guardians\" is finished and " +
                  "Flounder and Sebastian are both in your valley; this save hasn't finished that story quest yet " +
                  $"(from the game's data, version {GameItemRules.GameVersion}).";
            return $"Tested in the game (version {GameItemRules.GameVersion}): the editor puts a letter in your mailbox. Open the " +
                   "mailbox in the game and claim it - the game then adds the character itself. " + quest +
                   " No other quest in the game's data uses these two." +
                   " In the game these two come with a paid edition; if you buy it later, its letter holds them too, and what " +
                   "the game does then is not tested.";
        }

        /// <summary>
        /// Adds the item to the editor's unread letter (creating the letter when there is none).
        /// False when the save has no mailbox or the item is already waiting in it.
        /// </summary>
        public static bool Add(JObject root, long id, int amount = 1)
        {
            if (Inbox(root) is not JObject inbox || inbox["InboxMessages"] is not JArray messages) return false;
            if (PendingRewards(root).Contains(id)) return false;

            var reward = new JObject { ["Id"] = id, ["Amount"] = Math.Max(1, amount), ["State"] = null };
            if (EditorLetter(messages) is JObject letter)
            {
                Rewards(letter)!.Add(reward);
                return true;
            }

            if (!long.TryParse(inbox["uniqueMessageId"]?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out long next))
                return false;
            // The game numbers its own local letters with this counter; never reuse a number that is taken.
            var taken = new HashSet<string>(messages.OfType<JObject>().Select(m => m["Key"]?["Id"]?.ToString() ?? ""));
            while (taken.Contains(next.ToString(CultureInfo.InvariantCulture))) next++;

            DateTime now = DateTime.UtcNow;
            messages.Add(new JObject
            {
                ["Key"] = new JObject { ["Id"] = next.ToString(CultureInfo.InvariantCulture), ["OnlineInstanceId"] = "" },
                ["Title"] = LetterTitle,
                ["Message"] = LetterMessage,
                ["FriendlyName"] = "",
                ["ImageAddress"] = "",
                ["Type"] = "InventoryFull",
                ["Status"] = "Unread",
                ["AccessRestriction"] = 0,
                ["OriginId"] = "",
                ["CreationDate"] = Stamp(now),
                ["StartDate"] = null,
                ["ExpirationDate"] = Stamp(now.AddDays(30)),
                ["Attachments"] = new JArray
                {
                    new JObject { ["RewardAttachment"] = new JObject { ["Rewards"] = new JArray { reward } } }
                },
                ["Priority"] = 0,
                ["LastReadDate"] = "2020-01-01T00:00:00Z",
                ["CurrentLang"] = "",
                ["FromVillager"] = 0,
                ["IsImportant"] = false,
                ["CloudImageData"] = null,
                ["LocParams"] = new JObject(),
                ["ExtraData"] = null
            });
            inbox["uniqueMessageId"] = (next + 1).ToString(CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>Item IDs waiting in an unclaimed letter the editor added.</summary>
        public static IReadOnlyList<long> PendingRewards(JObject root)
        {
            if (Inbox(root)?["InboxMessages"] is not JArray messages || EditorLetter(messages) is not JObject letter)
                return Array.Empty<long>();
            return Rewards(letter)!.OfType<JObject>()
                .Select(r => long.TryParse(r["Id"]?.ToString(), out long id) ? id : 0)
                .Where(id => id > 0)
                .ToList();
        }

        /// <summary>The editor's own letter that the player has not claimed yet, if any.</summary>
        private static JObject? EditorLetter(JArray messages) =>
            messages.OfType<JObject>().LastOrDefault(m =>
                m["Title"]?.ToString() == LetterTitle &&
                m["Type"]?.ToString() == "InventoryFull" &&
                m["Status"]?.ToString() is "Unread" or "Read" &&
                (m["Key"]?["OnlineInstanceId"]?.ToString() ?? "") == "" &&
                Rewards(m) != null);

        private static JArray? Rewards(JObject letter) =>
            (letter["Attachments"] as JArray)?.OfType<JObject>()
                .Select(a => a["RewardAttachment"]?["Rewards"] as JArray)
                .FirstOrDefault(r => r != null);

        private static JObject? Inbox(JObject root) =>
            root["Player"]?["Inbox"] is JObject inbox && inbox["InboxMessages"] is JArray &&
            long.TryParse(inbox["uniqueMessageId"]?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out _)
                ? inbox
                : null;

        private static JObject? CharacterRecord(JObject root, long id) =>
            (root["World"]?["Characters"] as JArray)?.OfType<JObject>()
                .FirstOrDefault(c => long.TryParse(c["Base"]?["id"]?.ToString(), out long cid) && cid == id);

        /// <summary>The game's own timestamp form: 2026-11-19T06:25:28.649743100Z.</summary>
        private static string Stamp(DateTime utc) =>
            utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "00Z";

        private static Placement Unsupported(string why) =>
            new() { Kind = PlacementKind.Unsupported, Label = "—", Problem = why };
    }
}

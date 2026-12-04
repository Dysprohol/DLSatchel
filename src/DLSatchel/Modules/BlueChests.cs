using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>
    /// The blue chests the game puts out every day (item 31400039, "Daily Reward"); opening one needs the
    /// game's server.
    ///
    /// Facts (game 1.26.2):
    ///  • From the game's data: the recurring event 2010000064 ("MoonStoneChest") puts them out. In the save it
    ///    is an entry of World.RecurringEvents with RecurringEventItemID 2010000064 and a NextOccurrence date.
    ///  • Tested in the game (2026-12-04, PC, online): with the chests removed and that date left in the past,
    ///    the game put a new chest out as soon as the save loaded and moved the date to the next day. With the
    ///    chests removed and the date set to 2099, no chest came back and the game kept the date when it saved.
    ///  • Not tested: several days in a row, offline copies of the game, a game update.
    /// </summary>
    public static class BlueChests
    {
        public const long ChestItemId = 31400039;
        public const long SpawnEventId = 2010000064;
        public const string StoppedDate = "2099-12-31T00:00:00Z";

        /// <summary>The save's entry for the event that puts the chests out, or null when it has none.</summary>
        private static JObject? SpawnEvent(JObject? save) =>
            (save?["World"]?["RecurringEvents"] as JObject)?.Properties()
                .Select(p => p.Value).OfType<JObject>()
                .SelectMany(e => e.Properties().Select(p => p.Value).OfType<JObject>())
                .FirstOrDefault(e => (long?)e["RecurringEventItemID"] == SpawnEventId);

        /// <summary>True when the save has the event, so the chests can be stopped or let back in.</summary>
        public static bool CanChange(JObject? save) => SpawnEvent(save) != null;

        /// <summary>True when the event's next date is 2099 or later: the game puts no new chests out.</summary>
        public static bool AreStopped(JObject? save)
        {
            // The editor reads dates as text; a token parsed elsewhere may already be a date.
            var next = SpawnEvent(save)?["NextOccurrence"];
            if (next?.Type == JTokenType.Date) return ((DateTime)next).Year >= 2099;
            return DateTime.TryParse(next?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal,
                                     out var date)
                   && date.Year >= 2099;
        }

        private static IEnumerable<(JObject Objects, string Key)> Chests(JObject? save) =>
            (save?["World"]?["GridCollection"]?["Grids"] as JObject)?.Properties()
                .Select(g => g.Value["Objects"]).OfType<JObject>()
                .SelectMany(objects => objects.Properties()
                    .Where(o => (long?)o.Value["ItemID"] == ChestItemId)
                    .Select(o => (objects, o.Name)))
                .ToList()
            ?? Enumerable.Empty<(JObject, string)>();

        /// <summary>How many blue chests stand in the valley.</summary>
        public static int Count(JObject? save) => Chests(save).Count();

        /// <summary>Removes the chests and moves the event to 2099. Returns how many chests were removed.</summary>
        public static int Stop(JObject save)
        {
            var spawn = SpawnEvent(save) ?? throw new InvalidOperationException("This save has no blue chest event.");
            var chests = Chests(save).ToList();
            foreach (var (objects, key) in chests) objects.Remove(key);
            spawn["NextOccurrence"] = StoppedDate;
            return chests.Count;
        }

        /// <summary>
        /// Lets the chests back in: the event's date is set to today (00:00 UTC), which is in the past, so the game
        /// puts chests out again the next time the save loads (seen in the game test).
        /// </summary>
        public static void Allow(JObject save, DateTime utcNow)
        {
            var spawn = SpawnEvent(save) ?? throw new InvalidOperationException("This save has no blue chest event.");
            spawn["NextOccurrence"] = utcNow.Date.ToString("yyyy-MM-dd'T'00:00:00'Z'", CultureInfo.InvariantCulture);
        }
    }
}

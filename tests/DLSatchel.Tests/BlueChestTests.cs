using System;
using System.IO;
using System.Runtime.CompilerServices;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// The blue daily chests (31400039) and the event that puts them out (2010000064). Tested in the game
    /// (2026-12-04): chests removed + the event's date in 2099 -> none came back and the game kept the date;
    /// a date in the past -> the game put a chest out at once.
    /// </summary>
    public class BlueChestTests
    {
        // Shaped like a real save (the user's own, game 1.26.2): three chests in two areas, other objects around.
        private static JObject Save(string next = "2026-11-20T00:00:00Z") => SaveJson.ParseObject($$"""
            { "World": {
                "GridCollection": { "Grids": {
                    "5": { "ID": 5, "Objects": {
                        "854": { "ID": 854, "ItemID": 31400000, "X": 1, "Y": 2, "State": null },
                        "855": { "ID": 855, "ItemID": 31400039, "X": 272, "Y": 22, "State": null },
                        "971": { "ID": 971, "ItemID": 31400039, "X": 41, "Y": 38, "State": null } } },
                    "7": { "ID": 7, "Objects": {
                        "953": { "ID": 953, "ItemID": 31400039, "X": 116, "Y": 91, "State": null },
                        "954": { "ID": 954, "ItemID": 40000047, "X": 3, "Y": 4, "State": null } } },
                    "8": { "ID": 8 } } },
                "RecurringEvents": {
                    "92": { "FishSpawningInVillage": { "RecurringEventItemID": 2010200014, "NextOccurrence": "2026-11-19T06:43:23Z" } },
                    "93": { "ItemSpawning": { "RecurringEventItemID": 2010000064, "NextOccurrence": "{{next}}",
                                              "EndDate": null, "LastOccurrence": "2026-11-19T06:41:58.994211Z" } } } } }
            """);

        private static string Next(JObject save) => (string)save["World"]!["RecurringEvents"]!["93"]!["ItemSpawning"]!["NextOccurrence"]!;

        [Fact]
        public void Stop_RemovesOnlyTheBlueChests_AndMovesTheEventTo2099()
        {
            var save = Save();
            Assert.True(BlueChests.CanChange(save));
            Assert.False(BlueChests.AreStopped(save));
            Assert.Equal(3, BlueChests.Count(save));

            Assert.Equal(3, BlueChests.Stop(save));

            Assert.Equal(0, BlueChests.Count(save));
            Assert.True(BlueChests.AreStopped(save));
            Assert.Equal("2099-12-31T00:00:00Z", Next(save));
            var grids = save["World"]!["GridCollection"]!["Grids"]!;
            Assert.NotNull(grids["5"]!["Objects"]!["854"]);   // a hidden reward chest of another kind stays
            Assert.NotNull(grids["7"]!["Objects"]!["954"]);   // furniture stays
            Assert.Equal("2026-11-19T06:43:23Z",
                (string)save["World"]!["RecurringEvents"]!["92"]!["FishSpawningInVillage"]!["NextOccurrence"]!);
        }

        [Fact]
        public void Allow_PutsTheDateBackInThePast_SoTheGamePutsChestsOutAgain()
        {
            var save = Save(BlueChests.StoppedDate);
            Assert.True(BlueChests.AreStopped(save));

            BlueChests.Allow(save, new DateTime(2026, 12, 4, 7, 30, 0, DateTimeKind.Utc));

            Assert.False(BlueChests.AreStopped(save));
            Assert.Equal("2026-12-04T00:00:00Z", Next(save));
        }

        [Fact]
        public void ASaveWithoutTheEvent_CannotBeChanged()
        {
            var save = SaveJson.ParseObject("""{ "World": { "RecurringEvents": {}, "GridCollection": { "Grids": {} } } }""");
            Assert.False(BlueChests.CanChange(save));
            Assert.False(BlueChests.AreStopped(save));
            Assert.Equal(0, BlueChests.Count(save));
            Assert.Throws<InvalidOperationException>(() => BlueChests.Stop(save));
            Assert.False(BlueChests.CanChange(new JObject()));
        }

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        [Fact]
        public void TheProfilePanelHasTheBox_AndSaveChangesAppliesIt()
        {
            string xaml = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.xaml"));
            Assert.Contains("Name=\"StopBlueChestsCheckBox\"", xaml);
            Assert.Contains("Tested in the game", xaml);
            string code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.xaml.cs"));
            int save = code.IndexOf("private void SaveChanges_Click", StringComparison.Ordinal);
            int compare = code.IndexOf("SaveDiffModule.Compare", save, StringComparison.Ordinal);
            Assert.Contains("ApplyBlueChests();", code[save..compare]);
        }
    }
}

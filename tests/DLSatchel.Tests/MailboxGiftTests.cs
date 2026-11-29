using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using DDV.SaveEditor.Tests.TestData;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// Flounder (10000049) and Sebastian (10000050) are added as a letter in the mailbox: tested in the game
    /// (1.26.2), claiming it makes the game add the characters itself. Every other character stays refused.
    /// </summary>
    public class MailboxGiftTests
    {
        private static async Task LoadCatalogAsync()
        {
            string directory = XlsxBuilder.NewTempDirectory();
            string dump = XlsxBuilder.WriteCsv(Path.Combine(directory, "dump.csv"),
                "ID,NAME,LOCALIZED_DISPLAY_NAME,TYPE\n" +
                "10000049,LilMermaid!Flounder,Flounder,Character\n" +
                "10000050,LilMermaid!Sebastian,Sebastian,Character\n" +
                "10000209,FindingNemo!Dory,Dory,Character\n" +
                "10000100,DreamlightValley!TheForgottenIce,The Forgotten,Character\n");
            var (catalog, _) = await CatalogHarness.LoadAsync((dump, 10));
            ItemDatabase.SetCatalog(catalog);
        }

        /// <summary>A save shaped like the game's: a mailbox with one local letter, Dory's record as the game pre-creates it.</summary>
        private static JObject Save(bool fourGuardiansDone = false) => JObject.Parse($$"""
            {
              "Player": {
                "Inbox": {
                  "uniqueMessageId": "39",
                  "InboxMessages": [
                    { "Key": { "Id": "38", "OnlineInstanceId": "" }, "Title": "Lost and found!", "Type": "InventoryFull", "Status": "Claimed",
                      "Attachments": [ { "RewardAttachment": { "Rewards": [ { "Id": 30000062, "Amount": 3, "State": null } ] } } ] }
                  ]
                },
                "CollectionSets": [ { "GroupData": [ { "GroupsCollectionItems": { "10000049": false, "10000050": false } } ] } ]
              },
              "World": {
                "Characters": [ { "Base": { "id": 10000209, "obtainedTime": null }, "FriendshipLevel": 0, "Status": "CharacterStatus_Secret" } ],
                "QuestInfo": { "MissionsCompleted": [ 2070000620{{(fourGuardiansDone ? ", 2070001508" : "")}} ] }
              }
            }
            """);

        [Fact]
        public async Task FlounderAndSebastian_GoToTheMailbox_OtherCharactersAreRefused()
        {
            await LoadCatalogAsync();
            var save = Save();

            foreach (string id in new[] { "10000049", "10000050" })
            {
                var placement = ItemPlacement.Resolve(save, id);
                Assert.Equal(PlacementKind.MailboxGift, placement.Kind);
                Assert.Null(placement.Problem);
                Assert.Contains("Tested in the game", placement.Warning);
                Assert.Contains("claim", placement.Warning, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("No other quest in the game's data uses these two.", placement.Warning);
            }

            // Dory has a record from the start: the game would not hand her out (from its code).
            var dory = ItemPlacement.Resolve(save, "10000209");
            Assert.Equal(PlacementKind.Unsupported, dory.Kind);
            Assert.Contains("character", dory.Problem, StringComparison.OrdinalIgnoreCase);

            // No record either, but never tested in the game: stays refused.
            Assert.Equal(PlacementKind.Unsupported, ItemPlacement.Resolve(save, "10000100").Kind);
        }

        [Fact]
        public async Task TheNote_SaysWhetherTheQuestCanStart()
        {
            await LoadCatalogAsync();

            string notYet = ItemPlacement.Resolve(Save(fourGuardiansDone: false), "10000049").Warning!;
            Assert.Contains("hasn't finished", notYet);
            Assert.Contains("The Four Guardians", notYet);

            string ready = ItemPlacement.Resolve(Save(fourGuardiansDone: true), "10000049").Warning!;
            Assert.Contains("has finished", ready);
            Assert.DoesNotContain("hasn't finished", ready);
        }

        [Fact]
        public async Task Adding_WritesOneLetterShapedLikeTheGamesOwn_AndNothingElse()
        {
            await LoadCatalogAsync();
            var save = Save();
            var before = (JObject)save.DeepClone();

            Assert.True(MailboxGifts.Add(save, 10000049));
            Assert.True(MailboxGifts.Add(save, 10000050));
            Assert.False(MailboxGifts.Add(save, 10000050));   // already waiting

            var inbox = (JObject)save["Player"]!["Inbox"]!;
            var messages = (JArray)inbox["InboxMessages"]!;
            Assert.Equal(2, messages.Count);                  // both characters in one letter
            Assert.Equal("40", inbox["uniqueMessageId"]!.ToString());

            var letter = (JObject)messages[1];
            Assert.Equal("39", letter["Key"]!["Id"]!.ToString());
            Assert.Equal("", letter["Key"]!["OnlineInstanceId"]!.ToString());
            Assert.Equal("InventoryFull", letter["Type"]!.ToString());
            Assert.Equal("Unread", letter["Status"]!.ToString());
            Assert.Equal(new long[] { 10000049, 10000050 },
                letter["Attachments"]![0]!["RewardAttachment"]!["Rewards"]!.Select(r => (long)r["Id"]!).ToArray());
            Assert.All(letter["Attachments"]![0]!["RewardAttachment"]!["Rewards"]!, r =>
            {
                Assert.Equal(1, (int)r["Amount"]!);
                Assert.Equal(JTokenType.Null, r["State"]!.Type);
            });
            // The same fields, in the same order, as a letter the game wrote.
            Assert.Equal(new[] { "Key", "Title", "Message", "FriendlyName", "ImageAddress", "Type", "Status", "AccessRestriction", "OriginId",
                                 "CreationDate", "StartDate", "ExpirationDate", "Attachments", "Priority", "LastReadDate", "CurrentLang",
                                 "FromVillager", "IsImportant", "CloudImageData", "LocParams", "ExtraData" },
                         letter.Properties().Select(p => p.Name).ToArray());
            Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{9}Z$", letter["CreationDate"]!.ToString());
            Assert.True(DateTime.Parse(letter["ExpirationDate"]!.ToString()) > DateTime.Parse(letter["CreationDate"]!.ToString()).AddDays(29));

            // Nothing else changes: no character record and no collection flag - the game writes those when the letter is claimed.
            Assert.True(JToken.DeepEquals(before["World"], save["World"]));
            Assert.True(JToken.DeepEquals(before["Player"]!["CollectionSets"], save["Player"]!["CollectionSets"]));
            Assert.True(JToken.DeepEquals(before["Player"]!["Inbox"]!["InboxMessages"]![0], messages[0]));

            // Once it waits in the mailbox it is not offered again.
            var again = ItemPlacement.Resolve(save, "10000049");
            Assert.Equal(PlacementKind.Unsupported, again.Kind);
            Assert.Contains("already waiting", again.Problem);

            Assert.Equal("Mailbox", SaveDiffModule.Describe(save, "$.Player.Inbox.InboxMessages"));
        }

        [Fact]
        public async Task ACharacterAlreadyInTheValley_OrASaveWithoutAMailbox_IsRefused()
        {
            await LoadCatalogAsync();

            var owned = Save();
            ((JArray)owned["World"]!["Characters"]!).Add(JObject.Parse(
                """{ "Base": { "id": 10000049, "obtainedTime": null }, "FriendshipLevel": 1, "Status": "CharacterStatus_InVillage" }"""));
            var placement = ItemPlacement.Resolve(owned, "10000049");
            Assert.Equal(PlacementKind.Unsupported, placement.Kind);
            Assert.Contains("already in your valley", placement.Problem);

            var noMailbox = Save();
            ((JObject)noMailbox["Player"]!).Remove("Inbox");
            Assert.Equal(PlacementKind.Unsupported, ItemPlacement.Resolve(noMailbox, "10000050").Kind);
            Assert.False(MailboxGifts.Add(noMailbox, 10000050));
        }

        [Fact]
        public async Task ATakenLetterNumber_IsNeverReused()
        {
            await LoadCatalogAsync();
            var save = Save();
            save["Player"]!["Inbox"]!["uniqueMessageId"] = "38";   // a counter that points at an existing letter

            Assert.True(MailboxGifts.Add(save, 10000049));

            var inbox = save["Player"]!["Inbox"]!;
            Assert.Equal("39", inbox["InboxMessages"]![1]!["Key"]!["Id"]!.ToString());
            Assert.Equal("40", inbox["uniqueMessageId"]!.ToString());
        }

        /* ---------------- the real save the game test used (skipped when the local file is missing) ---------------- */

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        [Fact]
        public async Task OnTheRealSave_TheLetterMatchesTheOneTestedInTheGame()
        {
            await LoadCatalogAsync();
            string dir = Path.Combine(RepoRoot(), "pliki_testowe");
            string basePath = Path.Combine(dir, "saves", "y-1.26.json");
            string testedPath = Path.Combine(dir, "game-test", "edited", "t1m-flounder-sebastian-as-mail-gift.json");
            if (!File.Exists(basePath) || !File.Exists(testedPath)) return;   // local test data, not in the repository
            Assert.True(SaveDecoder.TryDecode(basePath, out var save, out _));
            Assert.True(SaveDecoder.TryDecode(testedPath, out var tested, out _));

            Assert.Equal(PlacementKind.MailboxGift, ItemPlacement.Resolve(save, "10000049").Kind);
            Assert.True(MailboxGifts.Add(save, 10000049));
            Assert.True(MailboxGifts.Add(save, 10000050));

            var mine = (JObject)((JArray)save["Player"]!["Inbox"]!["InboxMessages"]!).Last!;
            var theirs = (JObject)((JArray)tested["Player"]!["Inbox"]!["InboxMessages"]!).Last!;
            // Everything but the wording and the dates is what the game accepted in the test.
            foreach (string field in new[] { "Title", "Message", "CreationDate", "ExpirationDate" })
            {
                mine.Remove(field);
                theirs.Remove(field);
            }
            Assert.True(JToken.DeepEquals(theirs, mine), $"expected {theirs}\nbut got {mine}");
            Assert.Equal(tested["Player"]!["Inbox"]!["uniqueMessageId"]!.ToString(), save["Player"]!["Inbox"]!["uniqueMessageId"]!.ToString());
            // The rest of the save is untouched.
            ((JObject)save["Player"]!).Remove("Inbox");
            ((JObject)tested["Player"]!).Remove("Inbox");
            Assert.True(JToken.DeepEquals(tested, save));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using DDV.SaveEditor.Tests.TestData;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// The game's own rule for list inventories (GameItemRules, from its code 1.26.2), Check Save's use of it,
    /// the repair that takes wrong entries out, and the quest-reward skin warning.
    /// </summary>
    public class WrongListTests
    {
        private readonly ITestOutputHelper _output;
        public WrongListTests(ITestOutputHelper output) => _output = output;

        private static readonly JObject FurnitureList = JObject.Parse("""
            { "CompatibleItemType": "ItemType_Furniture",
              "CompatibleFurnitureTypes": { "List": ["FurnitureItemType_Default", "FurnitureItemType_GroundAlteration", "FurnitureItemType_Door",
                "FurnitureItemType_Request", "FurnitureItemType_Blocker", "FurnitureItemType_Fence", "FurnitureItemType_AncientMachine",
                "FurnitureItemType_SnippetTrap"] } }
            """);

        private static readonly JObject BuildingList = JObject.Parse("""
            { "CompatibleItemType": "ItemType_Building",
              "CompatibleBuildingTypes": { "List": ["BuildingItemType_House", "BuildingItemType_Stall", "BuildingItemType_Other", "BuildingItemType_PlayerHouse"] } }
            """);

        private static readonly JObject ClothingList = JObject.Parse("""{ "CompatibleItemType": "ItemType_Clothing" }""");

        /* ---------------- the rule itself ---------------- */

        [Theory]
        [InlineData(10000049L, GameItemType.Character)]
        [InlineData(20500047L, GameItemType.Building)]
        [InlineData(40200507L, GameItemType.Furniture)]
        [InlineData(50000320L, GameItemType.Clothing)]
        [InlineData(70100005L, GameItemType.AvatarFeature)]
        [InlineData(110800029L, GameItemType.Tool)]
        [InlineData(170000029L, GameItemType.Skin)]
        [InlineData(190000015L, GameItemType.PhotoMode)]
        [InlineData(210600006L, GameItemType.MountGear)]
        public void TheTypeIsTheIdDividedByTenMillion(long id, GameItemType type)
        {
            Assert.Equal(type, GameItemRules.TypeOf(id));
        }

        [Fact]
        public void SubtypesComeFromTheNextTwoDigits()
        {
            Assert.Equal(5, GameItemRules.SubtypeNumber(20500047));
            Assert.Equal("PlayerHouse", GameItemRules.SubtypeName(20500047));
            Assert.Equal("Landscaping", GameItemRules.SubtypeName(40200507));
            Assert.Equal("GroundAlteration", GameItemRules.SubtypeName(40100001));
            Assert.Equal("Garden", GameItemRules.SubtypeName(20200001));
            Assert.Null(GameItemRules.SubtypeName(50000320));             // clothing: no subtype rule here
            Assert.Null(GameItemRules.TypeOf(90000001));                  // 9 is not a type the game has
            Assert.Null(GameItemRules.TypeOf(0));
            Assert.Equal("Photo Mode item", GameItemRules.FallbackName(190000099));
            Assert.Equal("a photo mode item", GameItemRules.KindPhrase(190000015));
            Assert.Equal("Touch of Magic", GameItemRules.TypeName(GameItemType.TouchOfMagic));
        }

        [Fact]
        public void AListTakesItsOwnTypeAndOnlyTheSubtypesItNames()
        {
            Assert.Equal(GameItemType.Furniture, GameItemRules.ListType(FurnitureList));
            Assert.Equal(ListFit.Fits, GameItemRules.CheckFit(FurnitureList, 40000001));
            Assert.Equal(ListFit.Fits, GameItemRules.CheckFit(FurnitureList, 40100001));       // GroundAlteration
            Assert.Equal(ListFit.WrongSubtype, GameItemRules.CheckFit(FurnitureList, 40200507)); // Landscaping
            Assert.Equal(ListFit.WrongType, GameItemRules.CheckFit(FurnitureList, 20000074));    // a building

            Assert.True(GameItemRules.Fits(BuildingList, 20500047));                             // NOTHING: a PlayerHouse ID
            Assert.Equal(ListFit.WrongSubtype, GameItemRules.CheckFit(BuildingList, 20200001));  // Garden
            Assert.Equal(ListFit.WrongSubtype, GameItemRules.CheckFit(BuildingList, 20400001));  // OffGridBuilding

            // No restriction: any subtype of the type fits, any other type does not.
            Assert.True(GameItemRules.Fits(ClothingList, 51700001));
            Assert.Equal(ListFit.WrongType, GameItemRules.CheckFit(ClothingList, 170000054));

            // A list whose type can't be read gets no verdict.
            Assert.Equal(ListFit.UnknownList, GameItemRules.CheckFit(JObject.Parse("""{ "CompatibleItemType": "ItemType_Spaceship" }"""), 40000001));
            Assert.Equal(ListFit.UnknownList, GameItemRules.CheckFit(new JObject(), 40000001));
        }

        /* ---------------- Check Save ---------------- */

        private static async Task LoadCatalogAsync()
        {
            string directory = XlsxBuilder.NewTempDirectory();
            string dump = XlsxBuilder.WriteCsv(Path.Combine(directory, "dump.csv"),
                "ID,NAME,LOCALIZED_DISPLAY_NAME,TYPE\n" +
                "40000001,Furniture/Chair,Chair,Furniture\n" +
                "20000074,House/MiniCasita,Mini-Casita,Building\n" +
                "190000015,Frame/Frame15,Frame 15,PhotoMode\n" +
                "170000029,Skin/Jack!SantaSuit,Jack's Santa Suit,Skin\n" +
                "170000054,Skin/Ariel!PinkGown,Ariel's Pink Gown,Skin\n" +
                // The community list's label: it calls this furniture, the ID says building.
                "20500047,NOTHING,NOTHING,Furniture\n");
            var (catalog, _) = await CatalogHarness.LoadAsync((dump, 10));
            ItemDatabase.SetCatalog(catalog);
        }

        private static JObject Inventory(params long[] ids)
        {
            var inv = new JObject();
            foreach (long id in ids) inv[id.ToString()] = new JObject { ["Amount"] = 1, ["Marker"] = "ItemMarker_None" };
            return inv;
        }

        private static JObject List(JObject meta, params long[] ids)
        {
            var list = (JObject)meta.DeepClone();
            list["Inventory"] = Inventory(ids);
            return list;
        }

        private static JObject Save(JObject lists, params long[] missionsCompleted) => new()
        {
            ["Player"] = new JObject { ["ListInventories"] = lists },
            ["World"] = new JObject { ["QuestInfo"] = new JObject { ["MissionsCompleted"] = new JArray(missionsCompleted) } }
        };

        private static JObject WrongSave() => Save(new JObject
        {
            ["0"] = List(FurnitureList, 40000001, 20000074),                       // a building among furniture
            ["1"] = List(ClothingList, 170000054),                                 // a skin among clothes (not owned as skin)
            ["5"] = List(BuildingList, 20000074, 20500047),                        // NOTHING is fine here
            ["6"] = List(JObject.Parse("""{ "CompatibleItemType": "ItemType_TouchOfMagic" }"""), 190000015, 190000099),
            ["7"] = List(JObject.Parse("""{ "CompatibleItemType": "ItemType_Skin" }""")),
            ["10"] = List(JObject.Parse("""{ "CompatibleItemType": "ItemType_PhotoMode" }"""), 190000000)
        });

        [Fact]
        public async Task CheckSave_FollowsTheGamesRule_NotTheItemLists()
        {
            await LoadCatalogAsync();
            var save = WrongSave();
            var before = save.DeepClone();

            var issues = SaveValidationModule.Analyze(save);
            var errors = issues.Where(i => i.Level == SaveIssueLevel.Error).ToList();

            Assert.Equal(new[]
            {
                "Player.ListInventories.0.Inventory.20000074",
                "Player.ListInventories.1.Inventory.170000054",
                "Player.ListInventories.6.Inventory.190000015",
                "Player.ListInventories.6.Inventory.190000099"
            }, errors.Select(e => e.Path).OrderBy(p => p, StringComparer.Ordinal));
            // A valid building ID in the building list: nothing at all, whatever the lists call it.
            Assert.DoesNotContain(issues, i => i.Path.EndsWith("20500047", StringComparison.Ordinal));
            Assert.DoesNotContain(issues, i => i.Path.EndsWith("40000001", StringComparison.Ordinal));

            string casita = errors.Single(e => e.Path.EndsWith("20000074", StringComparison.Ordinal)).Message;
            Assert.Contains("Mini-Casita (20000074) is a building sitting in your Furniture list", casita);
            Assert.Contains("from the game's code (version 1.26.2)", casita, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Tested in the game", casita);
            Assert.Contains("the Replace menu no longer opened for a path", casita);
            Assert.Contains("Your Buildings list has it too, so taking this entry out loses nothing", casita);

            string gown = errors.Single(e => e.Path.EndsWith("170000054", StringComparison.Ordinal)).Message;
            Assert.Contains("It is not in your Styles & Skins list yet, where it belongs. Check Save can move it there.", gown);

            // An ID the item lists don't know is named by its type.
            string unknown = errors.Single(e => e.Path.EndsWith("190000099", StringComparison.Ordinal)).Message;
            Assert.StartsWith("Photo Mode item (190000099) is a photo mode item sitting in your Touch of Magic list", unknown);

            Assert.True(JToken.DeepEquals(before, save));
        }

        [Fact]
        public async Task ASubtypeTheListDoesNotTake_IsAnError_ThatSaysItIsNotTested()
        {
            await LoadCatalogAsync();
            var save = Save(new JObject { ["0"] = List(FurnitureList, 40200507) });

            var issue = Assert.Single(SaveValidationModule.Analyze(save), i => i.Level == SaveIssueLevel.Error);
            Assert.Contains("of a kind (Landscaping) that your Furniture list doesn't take", issue.Message);
            Assert.Contains("None of your lists is meant for it", issue.Message);
            Assert.Contains("not tested", issue.Message);
        }

        /* ---------------- the repair ---------------- */

        [Fact]
        public async Task Repair_MovesWhatTheRightListLacks_RemovesTheRest_AndKeepsTheCopyInTheRightList()
        {
            await LoadCatalogAsync();
            var save = WrongSave();
            var tables = new Dictionary<string, System.Data.DataTable>();
            System.Data.DataTable TableOf(string key) =>
                tables.TryGetValue(key, out var t) ? t : tables[key] = ListInventoryModule.Map(save, key);

            var wrong = WrongListEntries.Find(save);
            var casita = wrong.Single(e => e.Id == 20000074);
            Assert.Equal(("0", "Furniture", "5", "Buildings", true),
                         (casita.ListKey, casita.ListLabel, casita.RightListKey, casita.RightListLabel, casita.AlsoInRightList));
            var frame = wrong.Single(e => e.Id == 190000015);
            Assert.Equal(("10", "Photo Mode", false, true), (frame.RightListKey, frame.RightListLabel, frame.AlsoInRightList, frame.WillMove));
            Assert.False(casita.WillMove);

            string question = WrongListEntries.RepairQuestion(wrong);
            Assert.Contains("• Mini-Casita (20000074) - in Furniture, belongs in Buildings (you have it there too)", question);
            Assert.Contains("• Ariel's Pink Gown (170000054) - in Wardrobe, belongs in Styles & Skins (will be moved there)", question);
            Assert.EndsWith("Do it? Nothing is written until you click Save Changes.", question);

            // The casita is only an extra copy; the gown and the two frames go where the game would have put them.
            Assert.Equal((3, 1), WrongListEntries.Repair(wrong, TableOf));
            Assert.Equal((0, 0), WrongListEntries.Repair(wrong, TableOf));   // already done: nothing twice
            // Nothing is written until Save Changes; then the tables go to the JSON as every other edit does.
            Assert.NotNull(save["Player"]!["ListInventories"]!["0"]!["Inventory"]!["20000074"]);
            foreach (var (key, table) in tables) ListInventoryModule.Save(save, key, table);

            var lists = save["Player"]!["ListInventories"]!;
            Assert.Null(lists["0"]!["Inventory"]!["20000074"]);
            Assert.NotNull(lists["0"]!["Inventory"]!["40000001"]);
            Assert.NotNull(lists["5"]!["Inventory"]!["20000074"]);      // the right list keeps its copy
            Assert.NotNull(lists["5"]!["Inventory"]!["20500047"]);
            Assert.Empty((JObject)lists["6"]!["Inventory"]!);
            Assert.Empty((JObject)lists["1"]!["Inventory"]!);
            Assert.Equal(1, lists["7"]!["Inventory"]!["170000054"]!["Amount"]!.Value<int>());   // moved, same amount
            Assert.NotNull(lists["10"]!["Inventory"]!["190000015"]);
            Assert.NotNull(lists["10"]!["Inventory"]!["190000099"]);
            Assert.Empty(WrongListEntries.Find(save));

            // The Save Changes summary names the lists that changed.
            var summary = SaveDiffModule.ReadableSummary(save, SaveDiffModule.Compare(WrongSave(), save, int.MaxValue).Paths);
            Assert.Contains(summary, s => s.Contains("Furniture"));
            Assert.Contains(summary, s => s.Contains("Touch of Magic"));
            Assert.DoesNotContain(summary, s => s.Contains("Buildings"));
        }

        [Fact]
        public void TheRepairQuestion_ListsAtMostFifteen()
        {
            var many = Enumerable.Range(0, 20).Select(i => new WrongListEntry
            {
                ListKey = "6", ListLabel = "Touch of Magic", Id = 190000000 + i, Name = "Frame", Fit = ListFit.WrongType,
                RightListKey = "10", RightListLabel = "Photo Mode", Path = "p"
            }).ToList();
            string question = WrongListEntries.RepairQuestion(many);
            Assert.Equal(15, question.Split('\n').Count(l => l.StartsWith("• ", StringComparison.Ordinal)));
            Assert.Contains("… and 5 more", question);
            Assert.StartsWith("20 item(s)", question);
        }

        /* ---------------- the quest-reward skin ---------------- */

        [Fact]
        public async Task JacksSantaSuit_OwnedBeforeItsQuest_IsACaution_AndAWarningWhenAdded()
        {
            await LoadCatalogAsync();
            var skins = JObject.Parse("""{ "CompatibleItemType": "ItemType_Skin" }""");
            var notDone = Save(new JObject { ["7"] = List(skins, 170000029) });
            var done = Save(new JObject { ["7"] = List(skins, 170000029) }, 2070000989);

            var caution = Assert.Single(SaveValidationModule.Analyze(notDone));
            Assert.Equal(SaveIssueLevel.Caution, caution.Level);
            Assert.Equal("Player.ListInventories.7.Inventory.170000029", caution.Path);
            Assert.Contains("Jack's Santa Suit (170000029)", caution.Message);
            Assert.Contains("\"Dreamlight Day\"", caution.Message);
            Assert.Contains("A player's save got stuck", caution.Message);
            Assert.Contains("version 1.26.2", caution.Message);
            Assert.Contains("a quest can't finish while one of its rewards can't be added", caution.Message);
            Assert.Contains("Not tested in the game by us", caution.Message);
            Assert.Empty(SaveValidationModule.Analyze(done));

            // Amount 0 is not owned.
            var zero = Save(new JObject { ["7"] = List(skins, 170000029) });
            zero["Player"]!["ListInventories"]!["7"]!["Inventory"]!["170000029"]!["Amount"] = 0;
            Assert.Empty(SaveValidationModule.Analyze(zero));

            var row = ItemDatabase.Find(170000029);
            Assert.Contains(ItemPlacement.RequirementWarnings(notDone, row), w => w.Contains("Dreamlight Day") && w.Contains("1.26.2"));
            Assert.DoesNotContain(ItemPlacement.RequirementWarnings(done, row), w => w.Contains("Dreamlight Day"));
            Assert.DoesNotContain(ItemPlacement.RequirementWarnings(notDone, ItemDatabase.Find(170000054)), w => w.Contains("quest"));
        }

        /* ---------------- real saves (skipped when the local files are missing) ---------------- */

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        private static async Task<bool> LoadRealListsAsync()
        {
            string dir = Path.Combine(RepoRoot(), "pliki_testowe", "lists-current");
            var files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.xlsx").OrderBy(f => f).ToList() : new List<string>();
            if (files.Count == 0) return false;
            var sources = files.Select(f => (f, f.Contains("Rubyelf", StringComparison.OrdinalIgnoreCase) ? 30 : 10));
            var (catalog, _) = await CatalogHarness.LoadAsync(sources, useCache: false);
            ItemDatabase.SetCatalog(catalog);
            return true;
        }

        private static JObject? ReadSave(string relative)
        {
            string path = Path.Combine(RepoRoot(), "pliki_testowe", relative);
            return File.Exists(path) && SaveDecoder.TryDecode(path, out var json, out _) ? json : null;
        }

        // The 12 photo frames in Y's Touch of Magic list: 190000015-022 and 190000025-028.
        private static readonly long[] YFrames = Enumerable.Range(15, 8).Concat(Enumerable.Range(25, 4)).Select(i => 190000000L + i).ToArray();
        // In Y's furniture list: Lush Tree and Plumeria Flower Path, Landscaping (402xxxxx) - the list doesn't name that subtype.
        private static readonly long[] YLandscaping = { 40200001, 40200507 };

        [Fact]
        public async Task RealSaves_GetExactlyTheWrongListErrorsTheGamesRuleGives()
        {
            var y = ReadSave(Path.Combine("saves", "y-1.26.json"));
            var main = ReadSave(Path.Combine("saves", "main-1.26.json"));
            var t2 = ReadSave(Path.Combine("game-test", "edited", "t2-all-wrong-lists.json"));
            if ((y == null && main == null && t2 == null) || !await LoadRealListsAsync())
            {
                _output.WriteLine("No local test saves or lists - skipped.");
                return;
            }

            static List<long> ListErrors(JObject save) => SaveValidationModule.Analyze(save)
                .Where(i => i.Level == SaveIssueLevel.Error && i.Path.StartsWith("Player.ListInventories", StringComparison.Ordinal))
                .Select(i => long.Parse(i.Path[(i.Path.LastIndexOf('.') + 1)..]))
                .OrderBy(i => i).ToList();

            void Report(string name, JObject save)
            {
                var issues = SaveValidationModule.Analyze(save);
                _output.WriteLine($"{name}: {issues.Count(i => i.Level == SaveIssueLevel.Error)} errors, " +
                                  $"{issues.Count(i => i.Level == SaveIssueLevel.Caution)} cautions, " +
                                  $"{issues.Count(i => i.Level == SaveIssueLevel.Info)} notes; list errors: {string.Join(", ", ListErrors(save))}");
                foreach (var issue in issues.Where(i => i.Path.StartsWith("Player.ListInventories", StringComparison.Ordinal)))
                    _output.WriteLine($"   {issue.Level} {issue.Path}: {issue.Message}");
            }

            if (y != null)
            {
                Report("y-1.26.json", y);
                Assert.Equal(YFrames.Concat(YLandscaping).OrderBy(i => i), ListErrors(y));
                Assert.DoesNotContain(SaveValidationModule.Analyze(y), i => i.Path.EndsWith(".20500047", StringComparison.Ordinal));
                Assert.Single(SaveValidationModule.Analyze(y), i => i.Level == SaveIssueLevel.Caution && i.Message.Contains("Dreamlight Day"));
            }
            if (main != null)
            {
                Report("main-1.26.json", main);
                Assert.DoesNotContain(SaveValidationModule.Analyze(main), i => i.Path.StartsWith("Player.ListInventories", StringComparison.Ordinal));
            }
            if (t2 != null)
            {
                Report("t2-all-wrong-lists.json", t2);
                var t2Extra = new long[] { 70000010, 70100005, 20000074, 170000054, 110800029 };
                Assert.Equal(YFrames.Concat(YLandscaping).Concat(t2Extra).OrderBy(i => i), ListErrors(t2));
            }
        }
    }
}

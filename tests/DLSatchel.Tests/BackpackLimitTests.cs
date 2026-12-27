using System.Linq;
using DDV_SaveEditor_G.Data;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    public class BackpackLimitTests
    {
        private const string BackpackPath = "Player.ContainerInventories.0";

        /// <summary>A backpack with the given Size/ExtraSize and items in the listed slot indexes.</summary>
        private static JObject Save(int size, int extraSize, params int[] occupied)
        {
            var inventory = new JArray();
            int count = occupied.Length == 0 ? 0 : occupied.Max() + 1;
            for (int i = 0; i < count; i++)
            {
                bool used = occupied.Contains(i);
                inventory.Add(new JObject
                {
                    ["ItemID"] = used ? 30000001 + i : 0,
                    ["Amount"] = used ? 1 : 0,
                    ["State"] = null
                });
            }
            return new JObject
            {
                ["Player"] = new JObject
                {
                    ["ContainerInventories"] = new JObject
                    {
                        ["0"] = new JObject { ["Size"] = size, ["ExtraSize"] = extraSize, ["Inventory"] = inventory }
                    }
                }
            };
        }

        private static SaveValidationIssue[] BackpackIssues(JObject save)
        {
            ItemDatabase.SetCatalog(ItemCatalog.Empty);
            return SaveValidationModule.Analyze(save).Where(issue => issue.Path == BackpackPath).ToArray();
        }

        [Fact]
        public void OverLimitBackpackIsReportedWithItemsBeyondSlot42()
        {
            var save = Save(49, 0, 0, 41, 42, 45, 48);
            var before = save.DeepClone();

            var issue = Assert.Single(BackpackIssues(save));

            Assert.Equal(SaveIssueLevel.Caution, issue.Level);
            Assert.Contains("set to 49 bought slots", issue.Message);
            Assert.Contains("3 item(s) are beyond slot 42", issue.Message);
            Assert.Equal("Backpack", SaveDiffModule.Describe(save, issue.Path));
            Assert.True(JToken.DeepEquals(before, save));
        }

        [Fact]
        public void OverLimitBackpackWithoutItemsBeyondSlot42StillWarns()
        {
            var issue = Assert.Single(BackpackIssues(Save(45, 0, 0, 10)));

            Assert.DoesNotContain("beyond slot 42:", issue.Message);
            Assert.Contains("Set the backpack to 42.", issue.Message);
        }

        [Theory]
        [InlineData(21)]
        [InlineData(35)]
        [InlineData(42)]
        public void BackpackAtOrBelowLimitIsNotReported(int size)
            => Assert.Empty(BackpackIssues(Save(size, 0, 0, size - 1)));

        [Fact]
        public void PetSlotsAreNotCountedAsBought()
        {
            // Game code (Profile.ResyncBackpackExtraSize): bought = Size - ExtraSize.
            Assert.Empty(BackpackIssues(Save(56, 14, 0)));
            Assert.Empty(BackpackIssues(Save(49, 7, 0)));
            Assert.Single(BackpackIssues(Save(56, 7, 0)));   // 49 bought
        }

        [Theory]
        [InlineData(42, 14, "counts as 28 bought slots (42 slots minus 14 from pets)", null)]
        [InlineData(30, 0, "counts as 30 bought slots", "makes it 28")]
        [InlineData(42, 43, "counts as -1 bought slots", "makes it 21")]
        public void SizesTheGameDoesNotHaveAreReported(int size, int extra, string text, string? rounded)
        {
            var issues = BackpackIssues(Save(size, extra, 0));
            if (rounded == null) { Assert.Empty(issues); return; }   // 28 is a real size: nothing to report
            var issue = Assert.Single(issues);
            Assert.Contains(text, issue.Message);
            Assert.Contains(rounded, issue.Message);
        }

        [Fact]
        public void BoughtSize_IsSizeMinusPetSlots_AndSettingItKeepsThePetSlots()
        {
            var save = Save(42, 14, 0);
            Assert.Equal(28, InventoryModule.GetBoughtSize(save));
            Assert.Equal(14, InventoryModule.GetPetBonusSlots(save));

            var table = InventoryModule.MapInventory(save)!;
            InventoryModule.SetBoughtSize(save, table, 42);

            var backpack = (JObject)save["Player"]!["ContainerInventories"]!["0"]!;
            Assert.Equal(56, (int)backpack["Size"]!);
            Assert.Equal(14, (int)backpack["ExtraSize"]!);
            Assert.Equal(42, InventoryModule.GetBoughtSize(save));
        }

        [Fact]
        public void SaveWithoutExtraSize_HasNoPetSlots()
        {
            var save = Save(35, 0, 0);
            ((JObject)save["Player"]!["ContainerInventories"]!["0"]!).Remove("ExtraSize");
            Assert.Equal(35, InventoryModule.GetBoughtSize(save));
        }

        [Theory]
        [InlineData(5, 21)]
        [InlineData(21, 21)]
        [InlineData(30, 28)]
        [InlineData(41, 35)]
        [InlineData(42, 42)]
        [InlineData(99, 42)]
        public void GameRoundsDownToItsOwnSizes(int bought, int expected)
            => Assert.Equal(expected, InventoryModule.GameRoundsTo(bought));
    }
}

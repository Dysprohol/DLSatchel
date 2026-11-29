using System.IO;
using System.Threading.Tasks;
using DDV.SaveEditor.Tests.TestData;
using DDV_SaveEditor_G.Modules;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// "Premium item (Don't craft more than one)" means "add only one" - the lists call adding "crafting".
    /// Read as "don't craft", it made the plaza and building skins look dangerous (forum, 1.5.5).
    /// </summary>
    public class OnlyOneNoteTests
    {
        private static async Task LoadAsync()
        {
            string directory = XlsxBuilder.NewTempDirectory();
            string dump = XlsxBuilder.WriteCsv(Path.Combine(directory, "dump.csv"),
                "ID,NAME,LOCALIZED_DISPLAY_NAME,TYPE\n" +
                "170300012,SceneAssets/Plaza!SpringSeason26PlazaSkin,Cherry Blossom Plaza,Skin\n" +
                "170300099,SceneAssets/Plaza!Test,Early Plaza,Skin\n" +
                "170300098,SceneAssets/Plaza!Test2,Unlock Plaza,Skin\n");
            string community = XlsxBuilder.WriteCsv(Path.Combine(directory, "Rubyelf.csv"),
                "Item ID,Name,Category,Notes\n" +
                "170300012,Cherry Blossom Plaza,Plaza/Castle Skin,Premium item (Don't craft more than one)\n" +
                "170300099,Early Plaza,Plaza/Castle Skin,DON'T CRAFT EARLY\n" +
                "170300098,Unlock Plaza,Plaza/Castle Skin,\"DON'T CRAFT MORE THAN ONE, ONLY CRAFT TO UNLOCK\"\n");
            var (catalog, _) = await CatalogHarness.LoadAsync((dump, 10), (community, 30));
            ItemDatabase.SetCatalog(catalog);
        }

        [Fact]
        public async Task OnlyOne_IsNotARisk()
        {
            await LoadAsync();
            Assert.Null(ItemPlacement.GetRiskWarning(ItemDatabase.Find("170300012")));
            Assert.Null(ItemPlacement.GetRiskWarning(ItemDatabase.Find("170300098")));
        }

        [Fact]
        public async Task DontCraftEarly_StillWarns()
        {
            await LoadAsync();
            Assert.Contains("do not craft", ItemPlacement.GetRiskWarning(ItemDatabase.Find("170300099")));
        }
    }
}

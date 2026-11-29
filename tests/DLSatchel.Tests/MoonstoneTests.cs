using System.IO;
using System.Threading.Tasks;
using DDV.SaveEditor.Tests.TestData;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// Moonstones (80100000) live online with the account. Tested in the game (1.26.2): a save with 1,700 came back
    /// from every run with the account's own 50, so adding them in the editor changes nothing - and it says so.
    /// </summary>
    public class MoonstoneTests
    {
        [Fact]
        public async Task AddingMoonstones_SaysTheGameReplacesThem_OtherCurrenciesDoNot()
        {
            string directory = XlsxBuilder.NewTempDirectory();
            string dump = XlsxBuilder.WriteCsv(Path.Combine(directory, "dump.csv"),
                "ID,NAME,LOCALIZED_DISPLAY_NAME,TYPE\n" +
                "80100000,HardCurrency,Moonstone,Currency\n" +
                "80000000,SoftCurrency,Star Coins,Currency\n");
            var (catalog, _) = await CatalogHarness.LoadAsync((dump, 10));
            ItemDatabase.SetCatalog(catalog);
            var save = JObject.Parse("""{ "Player": { "CurrencyAmounts": { "80100000": 50, "80000000": 10 } } }""");

            var moonstones = ItemPlacement.Resolve(save, "80100000");
            Assert.Equal(PlacementKind.Currency, moonstones.Kind);
            Assert.Null(moonstones.Problem);
            Assert.Contains("Tested in the game", moonstones.Warning);
            Assert.Contains("replaces the amount in your save", moonstones.Warning);

            var coins = ItemPlacement.Resolve(save, "80000000");
            Assert.Equal(PlacementKind.Currency, coins.Kind);
            Assert.Null(coins.Warning);
        }
    }
}

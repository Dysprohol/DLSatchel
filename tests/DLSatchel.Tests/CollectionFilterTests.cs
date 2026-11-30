using System.Data;
using System.Linq;
using DDV_SaveEditor_G.Modules;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>The Find box above "Your Collection" (asked for on the forum): an ID or part of a name.</summary>
    public class CollectionFilterTests
    {
        private static DataTable Furniture()
        {
            var table = new DataTable();
            table.Columns.Add("Item ID", typeof(long));
            table.Columns.Add("Name", typeof(string));
            table.Columns.Add("Localized Name", typeof(string));
            table.Columns.Add("Amount", typeof(int));
            table.Columns.Add("Category", typeof(string));
            table.Rows.Add(40001598L, "Default/99_NonIP!Memory", "Memory Frame", 1, "Furniture");
            table.Rows.Add(40001880L, "Default/999_TouchOf!Table", "Basic Large Table", 1, "Furniture");
            table.Rows.Add(20000074L, "House/Mirabel_House", "Mini-Casita", 1, "Furniture");
            table.Rows.Add(40100006L, "GroundAlteration/Road", "Brick [Road] 50% 'old'", 1156, "Furniture");
            return table;
        }

        private static long[] Shown(DataTable table, string text)
        {
            var view = new DataView(table) { RowFilter = CollectionFilter.Build(table, text) };
            return view.Cast<DataRowView>().Select(r => (long)r["Item ID"]).ToArray();
        }

        [Fact]
        public void AnIdOrPartOfIt_FindsTheRow()
        {
            var t = Furniture();
            Assert.Equal(new[] { 20000074L }, Shown(t, "20000074"));
            Assert.Equal(new[] { 40001598L, 40001880L }, Shown(t, "400018").Concat(Shown(t, "4000159")).OrderBy(i => i).ToArray());
            Assert.Equal(new[] { 20000074L }, Shown(t, " 20000074 "));   // spaces around are ignored
        }

        [Fact]
        public void PartOfAName_InAnyNameColumn_IgnoringCase()
        {
            var t = Furniture();
            Assert.Equal(new[] { 20000074L }, Shown(t, "casita"));
            Assert.Equal(new[] { 20000074L }, Shown(t, "mirabel"));     // internal name
            Assert.Equal(new[] { 40001880L }, Shown(t, "large table"));
        }

        [Fact]
        public void AmountsDoNotMatch_AndEmptyShowsEverything()
        {
            var t = Furniture();
            Assert.Empty(Shown(t, "1156"));                              // an amount, not an ID or name
            Assert.Equal(4, Shown(t, "").Length);
            Assert.Equal(4, Shown(t, "   ").Length);
            Assert.Equal(string.Empty, CollectionFilter.Build(null, "x"));
        }

        [Fact]
        public void Brackets_Percent_Stars_AndQuotes_AreTakenLiterally()
        {
            var t = Furniture();
            Assert.Equal(new[] { 40100006L }, Shown(t, "[Road]"));
            Assert.Equal(new[] { 40100006L }, Shown(t, "50%"));
            Assert.Equal(new[] { 40100006L }, Shown(t, "'old'"));
            Assert.Empty(Shown(t, "*"));
        }

        [Fact]
        public void OtherCollections_UseTheirOwnIdColumn()
        {
            var pets = new DataTable();
            pets.Columns.Add("Pet ID", typeof(long));
            pets.Columns.Add("Name", typeof(string));
            pets.Columns.Add("Localized Name", typeof(string));
            pets.Rows.Add(120000002L, "Pet/Rabbit!Rabbit01", "Classic Rabbit");
            pets.Rows.Add(120100139L, "Critter/Swamp!Axolotl05", "Onyx Axolotl");
            var view = new DataView(pets) { RowFilter = CollectionFilter.Build(pets, "120100139") };
            Assert.Equal("Onyx Axolotl", Assert.Single(view.Cast<DataRowView>())["Localized Name"]);
        }
    }
}

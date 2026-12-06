using System.Data;
using DDV_SaveEditor_G;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// A player typed "Flounder" and got "Enter a valid item ID": characters belong to no tab, so the
    /// list never showed them and the Item ID box stayed empty.
    /// </summary>
    public class CharacterSearchTests
    {
        private const string BackpackRule = "[KIND] = 'ActivityItem' AND [PLACEMENT] = 'Backpack'";

        private static DataTable Catalog()
        {
            var table = new DataTable { CaseSensitive = false };
            foreach (var column in new[] { "ID", "NAME", "LOCALIZED_DISPLAY_NAME", "TYPE", "KIND", "PLACEMENT", "SAFETY" })
                table.Columns.Add(column, typeof(string));
            table.Columns.Add("UNSAFE", typeof(bool));
            table.Columns.Add("IS_TEST", typeof(bool));
            table.Rows.Add("10000049", "LilMermaid!Flounder", "Flounder", "Character", "Unknown", "None", "CAUTION", false, false);
            table.Rows.Add("10000050", "LilMermaid!Sebastian", "Sebastian", "Character", "Unknown", "None", "CAUTION", false, false);
            table.Rows.Add("10000001", "Pirates!JackSparrow", "Captain Jack Sparrow", "Character", "Unknown", "None", "CAUTION", false, false);
            table.Rows.Add("200001", "Fish/Flounderish", "Apple", "ActivityItem", "ActivityItem", "Backpack", "SAFE", false, false);
            table.Rows.Add("200002", "Fish/Pear", "Pear", "ActivityItem", "ActivityItem", "Backpack", "SAFE", false, false);
            table.Rows.Add("200003", "Fish/Pear2", "Pear", "ActivityItem", "ActivityItem", "Backpack", "SAFE", false, false);
            return table;
        }

        private static string[] Ids(DataTable table, string filter)
        {
            var view = new DataView(table) { RowFilter = filter, Sort = "ID" };
            var ids = new string[view.Count];
            for (int i = 0; i < view.Count; i++) ids[i] = (string)view[i]["ID"];
            return ids;
        }

        [Fact]
        public void SearchingTheName_FindsTheCharacterInAnyTab()
        {
            var table = Catalog();
            Assert.Equal(new[] { "10000049", "200001" },
                Ids(table, MainWindow.BuildRowFilter("Flounder", "", BackpackRule, null, false, false, false)));
            Assert.Equal(new[] { "10000050" },
                Ids(table, MainWindow.BuildRowFilter("sebastian", "", BackpackRule, null, false, false, false)));
            Assert.Equal(new[] { "10000049" },
                Ids(table, MainWindow.BuildRowFilter("", "10000049", BackpackRule, null, false, false, false)));
        }

        [Fact]
        public void WithoutASearch_TheTabShowsOnlyItsOwnItems()
        {
            Assert.Equal(new[] { "200001", "200002", "200003" },
                Ids(Catalog(), MainWindow.BuildRowFilter("", "", BackpackRule, null, false, false, false)));
        }

        [Fact]
        public void OtherCharacters_StayOutOfTheTabs()
        {
            Assert.Empty(Ids(Catalog(), MainWindow.BuildRowFilter("Sparrow", "", BackpackRule, null, false, false, false)));
        }

        [Fact]
        public void HideCaution_StillHidesThem()
        {
            Assert.Equal(new[] { "200001" },
                Ids(Catalog(), MainWindow.BuildRowFilter("Flounder", "", BackpackRule, null, false, true, false)));
        }

        [Theory]
        [InlineData("10000049", 10000049L)]
        [InlineData(" Flounder ", 10000049L)]
        [InlineData("sebastian", 10000050L)]
        [InlineData("apple", 200001L)]
        public void ItemIdBox_TakesAnIdOrAnExactName(string typed, long expected)
        {
            Assert.Equal(expected, MainWindow.ItemIdFromText(typed, Catalog(), out _));
        }

        [Theory]
        [InlineData("", "Click an item in the list first")]
        [InlineData("Nemo", "No item is called \"Nemo\"")]
        [InlineData("Pear", "2 items are called \"Pear\"")]
        [InlineData("0", "Enter a valid item ID")]
        public void ItemIdBox_SaysWhatToDoWhenItCannotTell(string typed, string message)
        {
            Assert.Null(MainWindow.ItemIdFromText(typed, Catalog(), out string problem));
            Assert.Contains(message, problem);
        }
    }
}

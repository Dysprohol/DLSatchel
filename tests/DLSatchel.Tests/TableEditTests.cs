using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using DDV_SaveEditor_G;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// Typing into the collection tables, in a real window: wrong text never closes the editor, an Amount below 0
    /// is not taken, and the backpack's item columns can't be typed over (only Amount can).
    /// </summary>
    public class TableEditTests
    {
        private static void OnSta(Action action)
        {
            Exception? failure = null;
            var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        /// <summary>Types <paramref name="text"/> into the Amount cell and tries to commit it, as Enter does.</summary>
        private static (bool Committed, int Amount, object? NoteWhenRefused) TypeAmount(string text, Action<DataGrid>? setUp = null)
        {
            var table = new DataTable();
            table.Columns.Add("Item ID", typeof(long));
            table.Columns.Add("Amount", typeof(int));
            table.Rows.Add(40001598L, 1);
            table.AcceptChanges();
            var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, ItemsSource = table.DefaultView };
            grid.Columns.Add(new DataGridTextColumn { Header = "Item ID", Binding = new Binding("[Item ID]"), IsReadOnly = true });
            grid.Columns.Add(new DataGridTextColumn { Header = "Amount", Binding = new Binding("[Amount]") });
            DataGridAmounts.SetNoNegativeAmounts(grid, true);
            setUp?.Invoke(grid);
            var window = new Window
            {
                Content = grid, Left = -20000, Top = -20000, Width = 400, Height = 200,
                ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None
            };
            try
            {
                window.Show(); Pump();
                grid.CurrentCell = new DataGridCellInfo(grid.Items[0], grid.Columns[1]);
                grid.SelectedItem = grid.Items[0];
                grid.BeginEdit(); Pump();
                var box = Assert.IsType<TextBox>(grid.Columns[1].GetCellContent(grid.Items[0]));
                box.Text = text;
                bool committed = grid.CommitEdit(DataGridEditingUnit.Cell, true) && grid.CommitEdit(DataGridEditingUnit.Row, true);
                Pump();
                object? note = box.ToolTip;
                if (!committed)
                {
                    // The player fixes the number: it must still go in.
                    box.Text = "3";
                    Assert.True(grid.CommitEdit(DataGridEditingUnit.Cell, true) && grid.CommitEdit(DataGridEditingUnit.Row, true));
                    Assert.Equal(3, (int)table.Rows[0]["Amount"]);
                }
                Assert.Null(box.ToolTip);   // the note goes once the number is right
                return (committed, committed ? (int)table.Rows[0]["Amount"] : -999, note);
            }
            finally { window.Close(); }
        }

        [Fact]
        public void ANegativeAmount_IsNotTaken_AndAFixedOneIs()
        {
            OnSta(() =>
            {
                var (committed, _, note) = TypeAmount("-5");
                Assert.False(committed);
                Assert.Equal("Amount can't be below 0.", note);
            });
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("99999999999")]
        [InlineData("")]
        public void TextThatIsNotAnAmount_IsNotTaken_AndNothingCrashes(string text)
        {
            OnSta(() => Assert.False(TypeAmount(text).Committed));
        }

        [Theory]
        [InlineData("0", 0)]
        [InlineData(" 12 ", 12)]
        [InlineData("5000", 5000)]
        public void NormalAmounts_GoIn(string text, int expected)
        {
            OnSta(() =>
            {
                var (committed, amount, _) = TypeAmount(text);
                Assert.True(committed);
                Assert.Equal(expected, amount);
            });
        }

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        [Fact]
        public void TheAppWideStyle_SwitchesTheAmountGuardOn_AndTheBackpackOnlyLetsAmountBeTyped()
        {
            string app = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "App.xaml"));
            int style = app.IndexOf("<Style TargetType=\"DataGrid\">", StringComparison.Ordinal);
            Assert.Contains("<Setter Property=\"local:DataGridAmounts.NoNegativeAmounts\" Value=\"True\"/>",
                            app[style..app.IndexOf("</Style>", style, StringComparison.Ordinal)]);

            // Typing another ID into a backpack slot skipped every check of Add item (critters, characters…).
            string main = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.xaml"));
            int grid = main.IndexOf("Name=\"PlayerInventoryDataGrid\"", StringComparison.Ordinal);
            string columns = main[grid..main.IndexOf("</DataGrid.Columns>", grid, StringComparison.Ordinal)];
            var editable = columns.Split("<DataGridTextColumn").Skip(1)
                .Where(c => !c.Contains("IsReadOnly=\"True\"")).Select(c => c.Split("Header=\"")[1].Split('"')[0]).ToArray();
            Assert.Equal(new[] { "Amount" }, editable);
        }
    }
}

using System;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Data;
using DDV_SaveEditor_G;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// Clicking a column header in "Your Collection" crashed 1.5.5 ("type does not have property named
    /// '[Name]', so cannot sort data collection" - forum). A header click runs DataGrid.OnSorting; these
    /// tests run the same method on a real DataGrid over a DataTable, as the editor builds them.
    /// </summary>
    public class DataGridSortingTests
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

        private static (DataGrid Grid, DataGridColumn Name) CollectionGrid()
        {
            var table = new DataTable();
            table.Columns.Add("Item ID", typeof(long));
            table.Columns.Add("Name", typeof(string));
            table.Rows.Add(2L, "Basic Chair");
            table.Rows.Add(1L, "Memory Frame");
            table.Rows.Add(3L, "Apple Basket");
            var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, ItemsSource = table.DefaultView };
            grid.Columns.Add(new DataGridTextColumn { Header = "Item ID", Binding = new Binding("[Item ID]") });
            var name = new DataGridTextColumn { Header = "Name", Binding = new Binding("[Name]") };
            grid.Columns.Add(name);
            return (grid, name);
        }

        private static void ClickHeader(DataGrid grid, DataGridColumn column)
        {
            var onSorting = typeof(DataGrid).GetMethod("OnSorting", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try { onSorting.Invoke(grid, new object[] { new DataGridSortingEventArgs(column) }); }
            catch (TargetInvocationException ex) when (ex.InnerException != null) { ExceptionDispatchInfo.Capture(ex.InnerException).Throw(); }
        }

        private static string[] Names(DataGrid grid) =>
            grid.Items.Cast<DataRowView>().Select(r => (string)r["Name"]).ToArray();

        [Fact]
        public void WithoutTheFix_AHeaderClickFails_AsReported()
        {
            OnSta(() =>
            {
                var (grid, name) = CollectionGrid();
                var error = Assert.ThrowsAny<Exception>(() => ClickHeader(grid, name));
                Assert.Contains("[Name]", error.Message);
            });
        }

        [Fact]
        public void WithTheFix_AHeaderClickSortsTheCollection()
        {
            OnSta(() =>
            {
                var (grid, name) = CollectionGrid();
                DataGridSorting.Attach(grid);
                ClickHeader(grid, name);
                Assert.Equal(new[] { "Apple Basket", "Basic Chair", "Memory Frame" }, Names(grid));
                ClickHeader(grid, name);   // second click: descending
                Assert.Equal(new[] { "Memory Frame", "Basic Chair", "Apple Basket" }, Names(grid));
            });
        }
    }
}

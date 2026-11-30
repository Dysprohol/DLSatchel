using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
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

        /// <summary>
        /// The 1.5.6 fix waited for a Loaded class handler that WPF never raised for these grids, so in the real
        /// window nothing was attached and the crash came back (forum, 1.6.1). This runs a real window: the grid sits in
        /// a tab that is shown later, and nothing calls Attach by hand - only the style setter the app uses.
        /// </summary>
        [Fact]
        public void InARealWindow_TheStyleSetterAlone_MakesHeaderClicksSort()
        {
            OnSta(() =>
            {
                var (grid, name) = CollectionGrid();
                var style = new Style(typeof(DataGrid));
                style.Setters.Add(new Setter(DataGridSorting.PlainColumnNamesProperty, true));
                var tabs = new TabControl();
                tabs.Items.Add(new TabItem { Header = "first", Content = new TextBlock { Text = "x" } });
                tabs.Items.Add(new TabItem { Header = "collection", Content = grid });
                var window = new Window
                {
                    Content = tabs, Left = -20000, Top = -20000, Width = 400, Height = 300,
                    ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None
                };
                window.Resources.Add(typeof(DataGrid), style);
                try
                {
                    window.Show();
                    tabs.SelectedIndex = 1;
                    Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    Assert.True(grid.IsLoaded);
                    ClickHeader(grid, name);
                    Assert.Equal(new[] { "Apple Basket", "Basic Chair", "Memory Frame" }, Names(grid));
                }
                finally { window.Close(); }
            });
        }

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        [Fact]
        public void TheAppWideDataGridStyle_SetsIt()
        {
            string app = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "App.xaml"));
            int style = app.IndexOf("<Style TargetType=\"DataGrid\">", StringComparison.Ordinal);
            Assert.True(style >= 0, "App.xaml has no implicit DataGrid style");
            int end = app.IndexOf("</Style>", style, StringComparison.Ordinal);
            Assert.Contains("<Setter Property=\"local:DataGridSorting.PlainColumnNames\" Value=\"True\"/>", app[style..end]);
            // No DataGrid in the editor sets its own Style, which would replace the app-wide one.
            foreach (string xaml in Directory.GetFiles(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views"), "*.xaml"))
                foreach (string tag in File.ReadAllText(xaml).Split("<DataGrid ").Skip(1).Select(s => s[..s.IndexOf('>')]))
                    Assert.DoesNotContain("Style=", tag);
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

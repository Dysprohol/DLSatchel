using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DDV_SaveEditor_G
{
    /// <summary>
    /// The collection tables bind to DataTable columns by indexer ("[Item ID]"). WPF then sorts by the
    /// literal "[Item ID]", which a DataView doesn't know, and clicking a column header crashed the editor
    /// (forum, 1.5.5). Every DataGrid - also the ones built in code - sorts by the plain column name instead.
    /// </summary>
    internal static class DataGridSorting
    {
        public static void Register() =>
            EventManager.RegisterClassHandler(typeof(DataGrid), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((sender, _) => Attach((DataGrid)sender)));

        /// <summary>Loaded comes again after every tab switch, so the handler is never added twice.</summary>
        internal static void Attach(DataGrid grid)
        {
            grid.Sorting -= UsePlainColumnName;
            grid.Sorting += UsePlainColumnName;
        }

        private static void UsePlainColumnName(object sender, DataGridSortingEventArgs e)
        {
            string path = e.Column.SortMemberPath;
            if (string.IsNullOrEmpty(path) && e.Column is DataGridBoundColumn { Binding: Binding binding })
                path = binding.Path?.Path ?? "";
            if (path.Length > 2 && path[0] == '[' && path[^1] == ']')
                e.Column.SortMemberPath = path[1..^1];
        }
    }
}

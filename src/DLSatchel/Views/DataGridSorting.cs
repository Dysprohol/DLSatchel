using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DDV_SaveEditor_G
{
    /// <summary>
    /// The collection tables bind to DataTable columns by indexer ("[Item ID]"). WPF then sorts by the
    /// literal "[Item ID]", which a DataView doesn't know, and clicking a column header crashed the editor
    /// (forum, 1.5.5 and again 1.6.1). Every DataGrid gets PlainColumnNames = True from the app-wide DataGrid
    /// style (App.xaml) and then sorts by the plain column name instead.
    /// 1.5.6 hooked this to a class handler for Loaded, which WPF never raises for these grids - the fix
    /// never ran outside the tests. A style setter always applies.
    /// </summary>
    public static class DataGridSorting
    {
        public static readonly DependencyProperty PlainColumnNamesProperty = DependencyProperty.RegisterAttached(
            "PlainColumnNames", typeof(bool), typeof(DataGridSorting),
            new PropertyMetadata(false, (d, e) =>
            {
                if (d is not DataGrid grid) return;
                if ((bool)e.NewValue) Attach(grid);
                else grid.Sorting -= UsePlainColumnName;
            }));

        public static bool GetPlainColumnNames(DependencyObject element) => (bool)element.GetValue(PlainColumnNamesProperty);

        public static void SetPlainColumnNames(DependencyObject element, bool value) => element.SetValue(PlainColumnNamesProperty, value);

        /// <summary>Safe to call more than once: the handler is never added twice.</summary>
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

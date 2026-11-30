using System.Windows;
using System.Windows.Controls;

namespace DDV_SaveEditor_G
{
    /// <summary>
    /// An "Amount" typed below 0 in any table is not taken: the cell stays open with a note until the number is fixed
    /// or the edit is cancelled (Esc). Text that is not a number at all is already refused by the table itself.
    /// Switched on for every DataGrid by the app-wide DataGrid style (App.xaml), like DataGridSorting.
    /// </summary>
    public static class DataGridAmounts
    {
        internal const string BelowZero = "Amount can't be below 0.";

        public static readonly DependencyProperty NoNegativeAmountsProperty = DependencyProperty.RegisterAttached(
            "NoNegativeAmounts", typeof(bool), typeof(DataGridAmounts),
            new PropertyMetadata(false, (d, e) =>
            {
                if (d is not DataGrid grid) return;
                grid.CellEditEnding -= RefuseNegative;
                if ((bool)e.NewValue) grid.CellEditEnding += RefuseNegative;
            }));

        public static bool GetNoNegativeAmounts(DependencyObject element) => (bool)element.GetValue(NoNegativeAmountsProperty);

        public static void SetNoNegativeAmounts(DependencyObject element, bool value) => element.SetValue(NoNegativeAmountsProperty, value);

        private static void RefuseNegative(object? sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit || e.Column.Header as string != "Amount") return;
            if (e.EditingElement is not TextBox box) return;
            if (long.TryParse(box.Text.Trim(), out long value) && value < 0)
            {
                e.Cancel = true;
                box.ToolTip = BelowZero;
                box.SelectAll();
            }
            else if (box.ToolTip as string == BelowZero)
                box.ToolTip = null;
        }
    }
}

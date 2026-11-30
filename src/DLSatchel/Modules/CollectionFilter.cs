using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace DDV_SaveEditor_G.Modules
{
    /// <summary>
    /// The "Find" box above "Your Collection": shows only the rows whose ID or name contains what was typed.
    /// It only filters what is shown; nothing in the save changes.
    /// </summary>
    public static class CollectionFilter
    {
        /// <summary>
        /// A DataView.RowFilter for the table: the text inside any ID column ("Item ID", "Pet ID"…) or any text column
        /// (names, category). Empty text gives an empty filter (all rows).
        /// </summary>
        public static string Build(DataTable? table, string? text)
        {
            string needle = (text ?? "").Trim();
            if (table == null || needle.Length == 0) return string.Empty;

            var columns = table.Columns.Cast<DataColumn>()
                .Where(c => c.ColumnName.EndsWith("ID", StringComparison.OrdinalIgnoreCase) || c.DataType == typeof(string))
                .ToList();
            if (columns.Count == 0) return string.Empty;

            string pattern = EscapeLike(needle);
            var clauses = new List<string>();
            foreach (var column in columns)
            {
                string name = "[" + column.ColumnName.Replace("]", "\\]") + "]";
                clauses.Add(column.DataType == typeof(string)
                    ? $"{name} LIKE '%{pattern}%'"
                    : $"CONVERT({name}, 'System.String') LIKE '%{pattern}%'");
            }
            return string.Join(" OR ", clauses);
        }

        /// <summary>Quotes doubled; the LIKE wildcards * % [ ] taken literally.</summary>
        private static string EscapeLike(string value)
        {
            var sb = new System.Text.StringBuilder(value.Length + 8);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\'': sb.Append("''"); break;
                    case '[': sb.Append("[[]"); break;
                    case ']': sb.Append("[]]"); break;
                    case '*': sb.Append("[*]"); break;
                    case '%': sb.Append("[%]"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}

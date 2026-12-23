namespace Compiere.Util;

/// <summary>
/// A simple table of text cells used by the documentation converters.
/// Port of <c>org.compiere.util.TableTextConverter</c>.
/// </summary>
public class TableTextConverter
{
    private readonly List<List<string?>> rows;

    /// <summary>Creates an empty table.</summary>
    public TableTextConverter()
    {
        rows = [];
    }

    /// <summary>Creates a table, adding the column names as the first row when present.</summary>
    public TableTextConverter(List<string?>? columnNames)
        : this()
    {
        if (columnNames is not null && columnNames.Count > 0)
        {
            AddRow(columnNames);
        }
    }

    /// <summary>Adds a row.</summary>
    public void AddRow(List<string?> row) => rows.Add(row);

    /// <summary>The row at the index, or <see langword="null"/> when out of range.</summary>
    public List<string?>? GetRow(int index) => index >= rows.Count ? null : rows[index];

    /// <summary>The rows.</summary>
    public List<List<string?>> GetRows() => rows;

    /// <summary>The maximum cell length in a column (-1 when the table is empty).</summary>
    public int GetMaxColumnSize(int columnIndex)
    {
        if (rows.Count == 0)
        {
            return -1;
        }

        var maxSize = 0;
        foreach (var row in rows)
        {
            if (columnIndex >= row.Count)
            {
                continue;
            }

            var columnText = row[columnIndex];
            if (!Compiere.Util.Util.IsEmpty(columnText) && columnText!.Length > maxSize)
            {
                maxSize = columnText.Length;
            }
        }

        return maxSize;
    }
}

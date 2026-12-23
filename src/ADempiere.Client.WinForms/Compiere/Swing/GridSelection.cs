namespace Compiere.Swing;

/// <summary>
/// Selection helpers for the ported grids: WinForms refuses to make a <b>hidden</b> cell current
/// (<c>Current cell cannot be set to an invisible cell</c>) where Swing's <c>JTable</c> happily selects a row whose index column is
/// hidden. Java always selects a row, cell or column by index; a row is visible even when its first column is not, so every
/// index-based selection in the port has to go through these helpers.
/// </summary>
/// <remarks>
/// <para>Documented substitution: <c>JTable.setRowSelectionInterval(row, row)</c> selects a row without touching the current
/// cell, and <c>JTable.getSelectedRow()</c> answers even when no cell is current. WinForms couples both, so the port selects the
/// row through the first <b>visible</b> column, and falls back to clearing the current cell when the grid has no visible column
/// at all.</para>
/// <para>Every helper is a no-op for an out-of-range row/column, matching Swing (which throws for an invalid index, but the ported
/// callers all guard first â€” see the remarks of the callers; a silent no-op keeps the UI usable instead of crashing a window).
/// </para>
/// </remarks>
public static class GridSelection
{
    /// <summary>
    /// Makes a row current through its first visible column (the port of <c>setRowSelectionInterval</c>).
    /// </summary>
    /// <param name="grid">the grid.</param>
    /// <param name="row">the row index.</param>
    /// <returns><see langword="true"/> when a current cell was set.</returns>
    public static bool SelectRow(DataGridView? grid, int row)
    {
        if (grid is null || row < 0 || row >= grid.Rows.Count)
        {
            return false;
        }

        var column = FirstVisibleColumn(grid);
        if (column < 0)
        {
            //	Every column is hidden (a grid showing only its row-id): there is no cell to make current.
            return false;
        }

        return SetCurrentCell(grid, row, column);
    }

    /// <summary>
    /// Makes a cell current when it is visible (the port of <c>changeSelection(row, column, false, false)</c>).
    /// </summary>
    /// <param name="grid">the grid.</param>
    /// <param name="row">the row index.</param>
    /// <param name="column">the column index.</param>
    /// <returns><see langword="true"/> when a current cell was set.</returns>
    public static bool SelectCell(DataGridView? grid, int row, int column)
    {
        if (grid is null || row < 0 || row >= grid.Rows.Count || column < 0 || column >= grid.Columns.Count)
        {
            return false;
        }

        if (!grid.Columns[column].Visible)
        {
            //	Java selected the hidden column as well; WinForms cannot, so the row is selected through a visible one.
            return SelectRow(grid, row);
        }

        return SetCurrentCell(grid, row, column);
    }

    /// <summary>Returns the index of the first visible column, or -1.</summary>
    /// <param name="grid">the grid.</param>
    /// <returns>the column index, or -1.</returns>
    public static int FirstVisibleColumn(DataGridView? grid)
    {
        if (grid is null)
        {
            return -1;
        }

        for (var i = 0; i < grid.Columns.Count; i++)
        {
            if (grid.Columns[i].Visible)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Sets <see cref="DataGridView.CurrentCell"/>, restoring the previous cell when WinForms still refuses it (the grid is not
    /// visible yet during <c>APanel.InitPanel</c>, which is one of the cases WinForms rejects).
    /// </summary>
    /// <param name="grid">the grid.</param>
    /// <param name="row">the row index.</param>
    /// <param name="column">the column index.</param>
    /// <returns><see langword="true"/> when the cell became current.</returns>
    public static bool SetCurrentCell(DataGridView grid, int row, int column)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (row < 0 || row >= grid.Rows.Count || column < 0 || column >= grid.Columns.Count)
        {
            return false;
        }

        var previous = grid.CurrentCell;
        try
        {
            grid.CurrentCell = grid.Rows[row].Cells[column];
            return true;
        }
        catch (InvalidOperationException)
        {
            //	A grid that is not yet created/handle-bound cannot take a current cell; Java's selection is applied when the
            //	window is shown (the ported VTable re-applies it from its own selected row after the panel is active).
            try
            {
                grid.CurrentCell = previous;
            }
            catch (InvalidOperationException)
            {
                //	Nothing to restore.
            }

            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            //	WinForms rejects the cell with "columnIndex" when, during a reload (C_Order New: DataNew -> GridTable ->
            //	LoadRows -> SelectRow), the column cannot be resolved for the current cell yet. Java selects by row, so try
            //	another visible column and only give up when no cell can become current.
            for (var i = 0; i < grid.Columns.Count; i++)
            {
                if (i == column || !grid.Columns[i].Visible)
                {
                    continue;
                }

                try
                {
                    grid.CurrentCell = grid.Rows[row].Cells[i];
                    return true;
                }
                catch (Exception)
                {
                    //	try the next visible column
                }
            }

            return false;
        }
    }
}
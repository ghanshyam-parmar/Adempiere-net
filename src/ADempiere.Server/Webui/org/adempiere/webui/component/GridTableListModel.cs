using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridTableListModel</c> (227 J, partial): the list model over a GridTable
/// (paging + size). The ZK TableModelListener/renderer plumbing is not ported yet.
/// </summary>
public class GridTableListModel
{
    private readonly GridTable tableModel;
    private readonly int windowNo;

    /// <summary>The current page.</summary>
    public int Page { get; private set; }

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    /// <summary>Java ctor.</summary>
    public GridTableListModel(GridTable tableModel, int windowNo)
    {
        this.tableModel = tableModel;
        this.windowNo = windowNo;
    }

    /// <summary>Java <c>getElementAt(int rowIndex)</c>: the row index for a valid row, null otherwise.</summary>
    public object? getElementAt(int rowIndex) => rowIndex >= 0 && rowIndex < tableModel.GetRowCount() ? rowIndex : null;

    /// <summary>Java <c>setPage</c>.</summary>
    public void setPage(int pg) => Page = pg;

    /// <summary>Java <c>getPage</c>.</summary>
    public int getPage() => Page;

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void setPageSize(int pgSize) => pageSize = pgSize;

    /// <summary>Java <c>getPageSize</c>.</summary>
    public int getPageSize() => pageSize;

    /// <summary>Java <c>getSize</c>: the GridTable row count.</summary>
    public int getSize() => tableModel.GetRowCount();

    /// <summary>Java <c>updateComponent(int row)</c>.</summary>
    public void updateComponent(int row)
    {
    }

    /// <summary>Java <c>updateComponent(int fromRow, int toRow)</c>.</summary>
    public void updateComponent(int fromRow, int toRow)
    {
    }

    /// <summary>Java <c>setEditing(boolean)</c>.</summary>
    public void setEditing(bool b) => Editing = b;

    /// <summary>The editing flag.</summary>
    public bool Editing { get; private set; }

    /// <summary>Java <c>sort(Comparator cmpr, boolean ascending)</c>: sorts the grid table by the column of the comparator.</summary>
    public void sort(object? cmpr, bool ascending)
    {
        if (cmpr is IComparer<object?> comparer)
        {
            //	Java: tableModel.sort(columnIndex, ascending) - the GridTable sort is not ported
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent event)</c>: refreshes the visible page.</summary>
    public void tableChanged(object? eventArg)
    {
        updateComponent(0);
    }
}


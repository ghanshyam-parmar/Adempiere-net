using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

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
    public int PageSize { get; private set; } = 100;

    /// <summary>Java ctor.</summary>
    public GridTableListModel(GridTable tableModel, int windowNo)
    {
        this.tableModel = tableModel;
        this.windowNo = windowNo;
    }

    /// <summary>Java <c>getElementAt(int rowIndex)</c>: the row index for a valid row, null otherwise.</summary>
    public object? GetElementAt(int rowIndex) => rowIndex >= 0 && rowIndex < tableModel.GetRowCount() ? rowIndex : null;

    /// <summary>Java <c>setPage</c>.</summary>
    public void SetPage(int pg) => Page = pg;

    /// <summary>Java <c>getPage</c>.</summary>
    public int GetPage() => Page;

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void SetPageSize(int pgSize) => PageSize = pgSize;

    /// <summary>Java <c>getPageSize</c>.</summary>
    public int GetPageSize() => PageSize;

    /// <summary>Java <c>getSize</c>: the GridTable row count.</summary>
    public int GetSize() => tableModel.GetRowCount();

    /// <summary>Java <c>updateComponent(int row)</c>.</summary>
    public void UpdateComponent(int row)
    {
    }

    /// <summary>Java <c>updateComponent(int fromRow, int toRow)</c>.</summary>
    public void UpdateComponent(int fromRow, int toRow)
    {
    }

    /// <summary>Java <c>setEditing(boolean)</c>.</summary>
    public void SetEditing(bool b) => Editing = b;

    /// <summary>The editing flag.</summary>
    public bool Editing { get; private set; }
}

using Compiere.Model;

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridTabRowRenderer</c> (879 J, partial): the grid row renderer state (GridTab, windowNo,
/// editors, paging, current row, grid/gridPanel). The ZK Row render / editor creation / event plumbing is not ported yet.
/// </summary>
public class GridTabRowRenderer
{
    /// <summary>The grid tab.</summary>
    public GridTab? GridTab { get; }

    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The editors (Java getEditors).</summary>
    public List<object?> Editors { get; } = [];

    /// <summary>The paging (Java setPaging).</summary>
    public object? Paging { get; private set; }

    /// <summary>The current row (Java getCurrentRow/setCurrentRow).</summary>
    public Row? CurrentRow { get; private set; }

    /// <summary>The current row index.</summary>
    public int CurrentRowIndex { get; private set; } = -1;

    /// <summary>The grid panel (Java setGridPanel).</summary>
    public object? GridPanel { get; private set; }

    /// <summary>The grid (Java setGrid).</summary>
    public Grid? Grid { get; private set; }

    /// <summary>Java ctor.</summary>
    public GridTabRowRenderer(GridTab gridTab, int windowNo)
    {
        GridTab = gridTab;
        WindowNo = windowNo;
    }

    /// <summary>Java <c>getRowIndexAcrossAllPages(int indexInThisPage)</c>.</summary>
    protected int GetRowIndexAcrossAllPages(int indexInThisPage) => indexInThisPage;

    /// <summary>Java <c>getRowIndexInPage(int rowIndexAcrossAllPages)</c>.</summary>
    protected int GetRowIndexInPage(int rowIndexAcrossAllPages) => rowIndexAcrossAllPages;

    /// <summary>Java <c>getEditors()</c>.</summary>
    public List<object?> GetEditors() => Editors;

    /// <summary>Java <c>setPaging(Paging)</c>.</summary>
    public void SetPaging(object? paging) => Paging = paging;

    /// <summary>Java <c>stopColEditing(boolean)</c>.</summary>
    public void StopColEditing(bool updateCellLabel)
    {
    }

    /// <summary>Java <c>setCurrentRow(Row)</c>.</summary>
    public void SetCurrentRow(Row? row) => CurrentRow = row;

    /// <summary>Java <c>getCurrentRow()</c>.</summary>
    public Row? GetCurrentRow() => CurrentRow;

    /// <summary>Java <c>getCurrentRowIndex()</c>.</summary>
    public int GetCurrentRowIndex() => CurrentRowIndex;

    /// <summary>Java <c>getControls()</c>.</summary>
    public int GetControls() => 0;

    /// <summary>Java <c>setGridPanel(GridPanel)</c>.</summary>
    public void SetGridPanel(object? gridPanel) => GridPanel = gridPanel;

    /// <summary>Java <c>setGrid(Grid)</c>.</summary>
    public void SetGrid(Grid? grid) => Grid = grid;

    /// <summary>Java <c>setFocusToEditor()</c>.</summary>
    public void SetFocusToEditor()
    {
    }

    /// <summary>Java <c>doCatch(Throwable)</c>.</summary>
    public void DoCatch(Exception exception)
    {
    }

    /// <summary>Java <c>doFinally()</c>.</summary>
    public void DoFinally()
    {
    }

    /// <summary>Java <c>doTry()</c>.</summary>
    public void DoTry()
    {
    }
}

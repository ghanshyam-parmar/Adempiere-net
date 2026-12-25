using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridTabRowRenderer</c> (879 J, partial): the grid row renderer state (GridTab, windowNo,
/// editors, paging, current row, grid/gridPanel). The ZK Row render / editor creation / event plumbing is not ported yet.
/// </summary>
public class GridTabRowRenderer
{
    /// <summary>The grid tab.</summary>
    public GridTab? GridTab { get; }

    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The editors (Java getEditors).</summary>
    public List<object?> Editors { get; } = [];

    /// <summary>The paging (Java setPaging).</summary>
    public object? paging { get; private set; }

    /// <summary>The current row (Java getCurrentRow/setCurrentRow).</summary>
    public Row? currentRow { get; private set; }

    /// <summary>The current row index.</summary>
    public int currentRowIndex { get; private set; } = -1;

    /// <summary>The grid panel (Java setGridPanel).</summary>
    public object? gridPanel { get; private set; }

    /// <summary>The grid (Java setGrid).</summary>
    public Grid? Grid { get; private set; }

    /// <summary>Java ctor.</summary>
    public GridTabRowRenderer(GridTab gridTab, int windowNo)
    {
        GridTab = gridTab;
        this.windowNo = windowNo;
    }

    /// <summary>Java <c>getRowIndexAcrossAllPages(int indexInThisPage)</c>.</summary>
    protected int getRowIndexAcrossAllPages(int indexInThisPage) => indexInThisPage;

    /// <summary>Java <c>getRowIndexInPage(int rowIndexAcrossAllPages)</c>.</summary>
    protected int getRowIndexInPage(int rowIndexAcrossAllPages) => rowIndexAcrossAllPages;

    /// <summary>Java <c>getEditors()</c>.</summary>
    public List<object?> getEditors() => Editors;

    /// <summary>Java <c>setPaging(paging)</c>.</summary>
    public void setPaging(object? paging) => this.paging = paging;

    /// <summary>The editing state (Java editing).</summary>
    public bool editing { get; set; }

    /// <summary>Java <c>isEditing()</c>.</summary>
    public bool isEditing() => editing;

    /// <summary>Java <c>stopColEditing(boolean)</c>.</summary>
    public void stopColEditing(bool updateCellLabel)
    {
    }

    /// <summary>Java <c>setCurrentRow(Row)</c>.</summary>
    public void setCurrentRow(Row? row) => currentRow = row;

    /// <summary>Java <c>getCurrentRow()</c>.</summary>
    public Row? getCurrentRow() => currentRow;

    /// <summary>Java <c>getCurrentRowIndex()</c>.</summary>
    public int getCurrentRowIndex() => currentRowIndex;

    /// <summary>Java <c>getControls()</c>.</summary>
    public int getControls() => 0;

    /// <summary>Java <c>setGridPanel(gridPanel)</c>.</summary>
    public void setGridPanel(object? gridPanel) => this.gridPanel = gridPanel;

    /// <summary>Java <c>setGrid(Grid)</c>.</summary>
    public void setGrid(Grid? grid) => Grid = grid;

    /// <summary>Java <c>setFocusToEditor()</c>.</summary>
    public void setFocusToEditor()
    {
    }

    /// <summary>Java <c>doCatch(Throwable)</c>.</summary>
    public void doCatch(Exception exception)
    {
    }

    /// <summary>Java <c>doFinally()</c>.</summary>
    public void doFinally()
    {
    }

    /// <summary>Java <c>doTry()</c>.</summary>
    public void doTry()
    {
    }
}

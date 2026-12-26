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

    /// <summary>Java currentColumn.</summary>
    public int currentColumn { get; private set; }

    /// <summary>Java totalColumns.</summary>
    public int totalColumns { get; set; }

    /// <summary>Java currentDiv (Col).</summary>
    private Col? currentDiv;

    /// <summary>Java m_windowPanel.</summary>
    private org.adempiere.webui.panel.AbstractADWindowPanel? m_windowPanel;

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

    /// <summary>Java <c>getCurrentColumn()</c>.</summary>
    public int getCurrentColumn() => currentColumn;

    /// <summary>Java <c>setCurrentColumn(int col)</c>: sets the current column and grid tab current column, focuses the
    /// current div and opens the editor; false when out of range.</summary>
    public bool setCurrentColumn(int col)
    {
        if (GridTab is not null)
        {
            GridTab.SetCurrentCol(col);
        }

        if (col < 0)
        {
            return false;
        }

        if (col <= totalColumns)
        {
            currentColumn = col;
            currentDiv?.setFocus(false);
            editCurrentCol(false);
        }

        return true;
    }

    /// <summary>Java <c>getCurrentDiv()</c>.</summary>
    public Col? getCurrentDiv() => currentDiv;

    /// <summary>Java <c>setCurrentDiv(Col col)</c>: focuses the column and stores it.</summary>
    public void setCurrentDiv(Col col)
    {
        col.createAnchorInput();
        col.setFocus(true);
        currentDiv = col;
    }

    /// <summary>Java <c>getTotalColumns()</c>.</summary>
    public int getTotalColumns() => totalColumns;

    /// <summary>Java <c>isLastColumn()</c>: currentColumn == totalColumns.</summary>
    public bool isLastColumn() => currentColumn == totalColumns;

    /// <summary>Java <c>setADWindowPanel(AbstractADWindowPanel windowPanel)</c>.</summary>
    public void setADWindowPanel(org.adempiere.webui.panel.AbstractADWindowPanel? windowPanel) => m_windowPanel = windowPanel;

    /// <summary>Java <c>setCurrentRowOnPage(int rowIndexInPage)</c>: moves the grid tab to the row across all pages.</summary>
    public void setCurrentRowOnPage(int rowIndexInPage)
    {
        var currentRowInPage = getRowIndexInPage(currentRowIndex);
        if (rowIndexInPage != currentRowInPage && rowIndexInPage != -1 && GridTab is not null)
        {
            GridTab.SetCurrentRow(getRowIndexAcrossAllPages(rowIndexInPage));
            currentRowIndex = GridTab.GetCurrentRow();
        }
    }

    /// <summary>Java <c>showEditor()</c>: makes the current div editor visible and marks the renderer editing.</summary>
    public void showEditor()
    {
        if (currentDiv?.getEditor() is org.adempiere.webui.editor.WEditor editor)
        {
            if (!editor.isVisible())
            {
                editor.setVisible(true);
                currentDiv.setFocus(false);
                setFocusToEditor();
                editing = true;
            }
        }
    }

    /// <summary>Java <c>editCurrentCol(boolean showEditor)</c>: opens the editor of the current column when there are
    /// columns; the ZK editor-cell creation is not ported.</summary>
    public bool editCurrentCol(bool showEditor)
    {
        if (totalColumns > 0 && currentDiv is not null)
        {
            currentDiv.setFocus(true);
            return true;
        }

        return false;
    }

    /// <summary>Java <c>validCondition()</c>: evaluates the field conditions for the row div style (FieldCondition is
    /// not ported).</summary>
    public void validCondition()
    {
    }

    /// <summary>Java <c>newCell()</c>: creates the cell container (the ZK cell is not ported).</summary>
    public object? newCell(object? row) => null;

    /// <summary>Java <c>newRow()</c>: creates the row container (the ZK row is not ported).</summary>
    public object? newRow() => null;

    /// <summary>Java <c>onEvent(Event event)</c>: row click/double-click/key events (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>render(Row row, Object data)</c>: renders the row cells (the ZK grid render is not ported).</summary>
    public void render(object? row, object? data)
    {
    }
}

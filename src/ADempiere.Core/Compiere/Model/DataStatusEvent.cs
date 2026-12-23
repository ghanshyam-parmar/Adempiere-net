namespace Compiere.Model;

/// <summary>
/// Status event describing the state of a data grid (row counts, changes, messages).
/// Port of <c>org.compiere.model.DataStatusEvent</c>.
/// </summary>
/// <remarks>
/// Java extends <c>java.util.EventObject</c>; the port extends <see cref="EventArgs"/>, which is the C# event-payload
/// equivalent.
/// </remarks>
public sealed class DataStatusEvent : EventArgs
{
    private readonly int m_totalRows;
    private readonly bool m_changed;
    private readonly bool m_autoSave;
    private bool m_inserting;

    private string? m_AD_Message;
    private string? m_info;
    private bool m_isError;
    private bool m_isWarning;
    private bool m_confirmed;

    private bool m_allLoaded = true;
    private int m_loadedRows = -1;
    private int m_currentRow = -1;

    private int m_changedColumn = -1;
    private string? m_columnName;

    /// <summary>Creation timestamp.</summary>
    public DateTime? Created;

    /// <summary>Creating user.</summary>
    public int? CreatedBy;

    /// <summary>Update timestamp.</summary>
    public DateTime? Updated;

    /// <summary>Updating user.</summary>
    public int? UpdatedBy;

    /// <summary>Informational text.</summary>
    public string? Info;

    /// <summary>Table id.</summary>
    public int AD_Table_ID;

    /// <summary>Record id.</summary>
    public object? Record_ID;

    /// <summary>Creates a status event.</summary>
    public DataStatusEvent(object source1, int totalRows, bool changed, bool autoSave, bool inserting)
    {
        Source = source1;
        m_totalRows = totalRows;
        m_changed = changed;
        m_autoSave = autoSave;
        m_inserting = inserting;
    }

    /// <summary>The event source (Java's <c>EventObject.getSource()</c>).</summary>
    public object Source { get; }

    /// <summary>Marks the data as still loading.</summary>
    public void SetLoading(int loadedRows)
    {
        m_allLoaded = false;
        m_loadedRows = loadedRows;
    }

    /// <summary>Whether rows are still loading.</summary>
    public bool IsLoading() => !m_allLoaded;

    /// <summary>The number of loaded rows.</summary>
    public int GetLoadedRows() => m_loadedRows;

    /// <summary>Sets the current row.</summary>
    public void SetCurrentRow(int currentRow) => m_currentRow = currentRow;

    /// <summary>The current row.</summary>
    public int GetCurrentRow() => m_currentRow;

    /// <summary>The total number of rows.</summary>
    public int GetTotalRows() => m_totalRows;

    /// <summary>Sets the message info.</summary>
    public void SetInfo(string? adMessage, string? info, bool isError, bool isWarning)
    {
        m_AD_Message = adMessage;
        m_info = info;
        m_isError = isError;
        m_isWarning = isWarning;
    }

    /// <summary>Sets the inserting flag.</summary>
    public void SetInserting(bool inserting) => m_inserting = inserting;

    /// <summary>Whether a row is being inserted.</summary>
    public bool IsInserting() => m_inserting;

    /// <summary>The message code.</summary>
    public string? GetAD_Message() => m_AD_Message;

    /// <summary>The message text.</summary>
    public string? GetInfo() => m_info;

    /// <summary>Whether the message is an error.</summary>
    public bool IsError() => m_isError;

    /// <summary>Whether the message is a warning.</summary>
    public bool IsWarning() => m_isWarning;

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("DataStatusEvent - ");
        if (m_AD_Message is not null)
        {
            sb.Append(m_AD_Message);
        }

        if (m_info is not null)
        {
            sb.Append(' ').Append(m_info);
        }

        sb.Append(" : ").Append(GetMessage());
        return sb.ToString();
    }

    /// <summary>The compact status text (insert/change marker and row position).</summary>
    public string GetMessage()
    {
        var retValue = new System.Text.StringBuilder();
        if (m_inserting)
        {
            retValue.Append('+');
        }

        retValue.Append(m_changed ? (m_autoSave ? "*" : "?") : " ");

        // Current row.
        retValue.Append(m_totalRows == 0 ? m_currentRow : m_currentRow + 1);

        // Of.
        retValue.Append('/');
        if (m_allLoaded)
        {
            retValue.Append(m_totalRows);
        }
        else
        {
            retValue.Append(m_loadedRows).Append("->").Append(m_totalRows);
        }

        return retValue.ToString();
    }

    /// <summary>Whether the data changed.</summary>
    public bool IsChanged() => m_changed;

    /// <summary>Whether the current row is the first.</summary>
    public bool IsFirstRow() => m_totalRows == 0 || m_currentRow == 0;

    /// <summary>Whether the current row is the last.</summary>
    public bool IsLastRow() => m_totalRows == 0 || m_currentRow == m_totalRows - 1;

    /// <summary>Sets the changed column.</summary>
    public void SetChangedColumn(int col, string? columnName)
    {
        m_changedColumn = col;
        m_columnName = columnName;
    }

    /// <summary>The changed column index.</summary>
    public int GetChangedColumn() => m_changedColumn;

    /// <summary>The changed column name.</summary>
    public string? GetColumnName() => m_columnName;

    /// <summary>Sets the confirmed flag.</summary>
    public void SetConfirmed(bool confirmed) => m_confirmed = confirmed;

    /// <summary>Whether the change was confirmed.</summary>
    public bool IsConfirmed() => m_confirmed;
}

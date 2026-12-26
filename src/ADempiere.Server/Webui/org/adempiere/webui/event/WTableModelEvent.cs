namespace org.adempiere.webui.@event;

public class WTableModelEvent : ZkListDataEvent
{
    /// <summary>All rows.</summary>
    public const int ALL_ROWS = -1;

    /// <summary>All columns.</summary>
    public const int ALL_COLUMNS = -1;

    /// <summary>Header row.</summary>
    public const int HEADER_ROW = -1;

    /// <summary>The column.</summary>
    protected int m_column;
    private readonly int m_firstRow;
    private readonly int m_lastRow;
    private readonly object? m_source;

    /// <summary>The event source (Java <c>getSource()</c>: the ListModel whose rows changed).</summary>
    public object? getSource() => m_source;

    /// <summary>All rows changed. Java <c>WTableModelEvent(ListModel)</c>.</summary>
    public WTableModelEvent(object? source) : base(CONTENTS_CHANGED)
    {
        m_source = source;
        m_firstRow = 0;
        m_lastRow = int.MaxValue;
        m_column = ALL_COLUMNS;
    }

    /// <summary>One row. Java <c>WTableModelEvent(ListModel, int)</c>.</summary>
    public WTableModelEvent(object? source, int row) : base(CONTENTS_CHANGED)
    {
        m_source = source;
        m_firstRow = m_lastRow = row;
        m_column = ALL_COLUMNS;
    }

    /// <summary>One row/column. Java <c>WTableModelEvent(ListModel, int, int)</c>.</summary>
    public WTableModelEvent(object? source, int row, int column) : base(CONTENTS_CHANGED)
    {
        m_source = source;
        m_firstRow = m_lastRow = row;
        m_column = column;
    }

    /// <summary>An interval. Java <c>WTableModelEvent(ListModel, int, int, int, int)</c>.</summary>
    public WTableModelEvent(object? source, int firstRow, int lastRow, int column, int type) : base(type)
    {
        m_source = source;
        m_firstRow = firstRow;
        m_lastRow = lastRow;
        m_column = column;
    }

    /// <summary>The column.</summary>
    public int getColumn() => m_column;

    /// <summary>The first row.</summary>
    public int getFirstRow() => m_firstRow;

    /// <summary>The last row.</summary>
    public int getLastRow() => m_lastRow;

    /// <summary>The event type (Java <c>getType()</c>; renamed - <c>object.GetType()</c> exists in C#).</summary>
    public int getType() => Type;
}

/// <summary>Port of <c>WTableModelListener</c> (37 J).</summary>

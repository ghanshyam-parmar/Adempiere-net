namespace org.adempiere.webui.@event;

public class TableValueChangeEvent : ValueChangeEvent
{
    private readonly int m_row;
    private readonly int m_column;

    /// <summary>Creates the event.</summary>
    public TableValueChangeEvent(object? source, string? propertyName, object? newValue, object? oldValue, int row, int column)
        : base(source, propertyName, newValue, oldValue)
    {
        m_row = row;
        m_column = column;
    }

    /// <summary>The column.</summary>
    public int getColumn() => m_column;

    /// <summary>The row.</summary>
    public int getRow() => m_row;
}

/// <summary>Port of <c>TableValueChangeListener</c> (37 J).</summary>

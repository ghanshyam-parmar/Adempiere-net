namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.WTableColumn</c> (Java 254 lines): the table column descriptor. It holds
/// the width, minimum width (default 15), maximum width (default Integer.MAX_VALUE), preferred width, resizable flag
/// (default true), header value and column class. Both the width and the preferred width are clamped to
/// [minWidth, maxWidth] when set; setMinWidth raises the minimum to be >= 0 and then raises the width/preferred width
/// to the new minimum when they are smaller; setMaxWidth raises the maximum to be >= minWidth and then lowers the
/// width/preferred width to the new maximum when they are larger. The no-argument constructor creates a column of
/// width 75.
/// </summary>
public class WTableColumn
{
    /// <summary>The width (Java protected int width).</summary>
    protected int width;

    /// <summary>The minimum width (Java protected int minWidth).</summary>
    protected int minWidth;

    /// <summary>The preferred width (Java private int preferredWidth).</summary>
    private int preferredWidth;

    /// <summary>The maximum width (Java protected int maxWidth).</summary>
    protected int maxWidth;

    /// <summary>Resizable (Java protected boolean isResizable).</summary>
    protected bool isResizable;

    /// <summary>The header value (Java protected Object headerValue).</summary>
    protected object? headerValue;

    /// <summary>The column class (Java protected Class columnClass -> Type).</summary>
    protected Type? columnClass;

    /// <summary>Java <c>WTableColumn()</c>: creates a column of width 75.</summary>
    public WTableColumn() : this(75)
    {
    }

    /// <summary>Java <c>WTableColumn(int width)</c>: sets the width/preferred width and the defaults (min 15, max
    /// int.MaxValue, resizable, null header).</summary>
    public WTableColumn(int width)
    {
        this.width = width;
        preferredWidth = width;
        //	Set other instance variables to default values.
        minWidth = 15;
        maxWidth = int.MaxValue;
        isResizable = true;
        headerValue = null;
    }

    /// <summary>Java <c>setHeaderValue(Object)</c>.</summary>
    public void setHeaderValue(object? value)
    {
        headerValue = value;
    }

    /// <summary>Java <c>getHeaderValue()</c>.</summary>
    public object? getHeaderValue()
    {
        return headerValue;
    }

    /// <summary>Java <c>setWidth(int)</c>: clamps to [minWidth, maxWidth].</summary>
    public void setWidth(int value)
    {
        width = Math.Min(Math.Max(value, minWidth), maxWidth);
    }

    /// <summary>Java <c>getWidth()</c>.</summary>
    public int getWidth()
    {
        return width;
    }

    /// <summary>Java <c>setPreferredWidth(int)</c>: clamps to [minWidth, maxWidth].</summary>
    public void setPreferredWidth(int value)
    {
        preferredWidth = Math.Min(Math.Max(value, minWidth), maxWidth);
    }

    /// <summary>Java <c>getPreferredWidth()</c>.</summary>
    public int getPreferredWidth()
    {
        return preferredWidth;
    }

    /// <summary>Java <c>setMinWidth(int)</c>: the minimum is raised to >= 0, then the width and preferred width are
    /// raised to the new minimum when smaller.</summary>
    public void setMinWidth(int value)
    {
        minWidth = Math.Max(value, 0);
        if (width < minWidth)
        {
            setWidth(minWidth);
        }

        if (preferredWidth < minWidth)
        {
            setPreferredWidth(minWidth);
        }
    }

    /// <summary>Java <c>getMinWidth()</c>.</summary>
    public int getMinWidth()
    {
        return minWidth;
    }

    /// <summary>Java <c>setMaxWidth(int)</c>: the maximum is raised to >= minWidth, then the width and preferred width
    /// are lowered to the new maximum when larger.</summary>
    public void setMaxWidth(int value)
    {
        maxWidth = Math.Max(minWidth, value);
        if (width > maxWidth)
        {
            setWidth(maxWidth);
        }

        if (preferredWidth > maxWidth)
        {
            setPreferredWidth(maxWidth);
        }
    }

    /// <summary>Java <c>getMaxWidth()</c>.</summary>
    public int getMaxWidth()
    {
        return maxWidth;
    }

    /// <summary>Java <c>setResizable(boolean)</c>.</summary>
    public void setResizable(bool value)
    {
        isResizable = value;
    }

    /// <summary>Java <c>getResizable()</c>.</summary>
    public bool getResizable()
    {
        return isResizable;
    }

    /// <summary>Java <c>getColumnClass()</c>.</summary>
    public Type? getColumnClass()
    {
        return columnClass;
    }

    /// <summary>Java <c>setColumnClass(Class)</c>.</summary>
    public void setColumnClass(Type? value)
    {
        columnClass = value;
    }
}

namespace Adempiere.Server.Webui.Component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.WTableColumn</c> (275 J, partial): the table column descriptor
/// (width/min/max/preferred, resizable, header value, column class).
/// </summary>
public class WTableColumn
{
    /// <summary>The width (Java protected int width).</summary>
    protected int width;

    /// <summary>The minimum width.</summary>
    protected int minWidth;

    /// <summary>The maximum width.</summary>
    protected int maxWidth;

    /// <summary>Resizable (Java isResizable).</summary>
    protected bool isResizable;

    /// <summary>The header value (Java headerValue).</summary>
    protected object? headerValue;

    /// <summary>The column class (Java Class -> Type).</summary>
    protected Type? columnClass;

    /// <summary>Java <c>WTableColumn()</c>.</summary>
    public WTableColumn()
    {
    }

    /// <summary>Java <c>WTableColumn(int width)</c>.</summary>
    public WTableColumn(int width) => this.width = width;

    /// <summary>Java <c>setHeaderValue</c>.</summary>
    public void SetHeaderValue(object? value) => headerValue = value;

    /// <summary>Java <c>getHeaderValue</c>.</summary>
    public object? GetHeaderValue() => headerValue;

    /// <summary>Java <c>setWidth</c>.</summary>
    public void SetWidth(int value) => width = value;

    /// <summary>Java <c>getWidth</c>.</summary>
    public int GetWidth() => width;

    /// <summary>Java <c>setPreferredWidth</c>.</summary>
    public void SetPreferredWidth(int preferredWidth) => width = preferredWidth;

    /// <summary>Java <c>getPreferredWidth</c>.</summary>
    public int GetPreferredWidth() => width;

    /// <summary>Java <c>setMinWidth</c>.</summary>
    public void SetMinWidth(int value) => minWidth = value;

    /// <summary>Java <c>getMinWidth</c>.</summary>
    public int GetMinWidth() => minWidth;

    /// <summary>Java <c>setMaxWidth</c>.</summary>
    public void SetMaxWidth(int value) => maxWidth = value;

    /// <summary>Java <c>getMaxWidth</c>.</summary>
    public int GetMaxWidth() => maxWidth;

    /// <summary>Java <c>setResizable</c>.</summary>
    public void SetResizable(bool value) => isResizable = value;

    /// <summary>Java <c>getResizable</c>.</summary>
    public bool GetResizable() => isResizable;

    /// <summary>Java <c>getColumnClass</c>.</summary>
    public Type? GetColumnClass() => columnClass;

    /// <summary>Java <c>setColumnClass</c>.</summary>
    public void SetColumnClass(Type? value) => columnClass = value;
}

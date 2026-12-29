namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Rows</c> (65 J): ZK Rows with newRow / setNoStrip / insertBefore.</summary>
public class Rows
{
    private bool noStrip;

    /// <summary>The parent grid (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component parent)</c>: sets the parent and attaches to a ported parent's
    /// children.</summary>
    public void setParent(object? parent)
    {
        Parent = parent;
        if (parent is HtmlBasedComponent parentComponent && !parentComponent.Children.Contains(this))
        {
            parentComponent.appendChild(this);
        }
    }

    /// <summary>Java ZK <c>removeChild(Component)</c>.</summary>
    public bool removeChild(object? child)
    {
        if (child is null || !Children.Contains(child))
        {
            return false;
        }

        Children.Remove(child);
        return true;
    }

    /// <summary>Children (Java getChildren).</summary>
    public System.Collections.IList Children { get; } = new System.Collections.ArrayList();

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public System.Collections.IList getChildren() => Children;

    /// <summary>Java <c>newRow()</c>: a new Row appended to the children.</summary>
    public Row newRow()
    {
        var row = new Row();
        Children.Add(row);
        return row;
    }

    /// <summary>Java <c>setNoStrip(boolean)</c>: sets the style "border: none" on the rows when noStrip.</summary>
    public void setNoStrip(bool b)
    {
        noStrip = b;
        var style = noStrip ? "border: none" : null;
        foreach (var o in Children)
        {
            if (o is Row row)
            {
                row.Style = style;
            }
        }
    }

    /// <summary>Java <c>insertBefore(Component child, Component refChild)</c>: inserts the child before the reference row.</summary>
    public bool insertBefore(object? child, object? refChild)
    {
        if (child is null)
        {
            return false;
        }

        var index = refChild is null ? -1 : Children.IndexOf(refChild);
        if (index >= 0)
        {
            Children.Insert(index, child);
        }
        else
        {
            Children.Add(child);
        }

        return true;
    }

    /// <summary>Java ZK <c>appendChild(Component)</c>: appends a row (the Java code adds rows to Rows directly).</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }
}

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Rows</c> (65 J): ZK Rows with newRow / setNoStrip / insertBefore.</summary>
public class Rows
{
    private bool noStrip;

    /// <summary>Children (Java getChildren).</summary>
    public System.Collections.IList Children { get; } = new System.Collections.ArrayList();

    /// <summary>Java <c>newRow()</c>: a new Row appended to the children.</summary>
    public Row NewRow()
    {
        var row = new Row();
        Children.Add(row);
        return row;
    }

    /// <summary>Java <c>setNoStrip(boolean)</c>: sets the style "border: none" on the rows when noStrip.</summary>
    public void SetNoStrip(bool b)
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
}

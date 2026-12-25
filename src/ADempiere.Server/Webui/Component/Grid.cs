namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Grid</c> (179 J, partial): no-strip, newRows, odd-row sclass.</summary>
public class Grid
{
    /// <summary>Whether no-strip was set (Java makeNoStrip).</summary>
    public bool NoStrip { get; private set; }

    /// <summary>The rows (Java newRows).</summary>
    public Rows? Rows { get; private set; }

    /// <summary>The odd-row sclass (Java getOddRowSclass/setOddRowSclass).</summary>
    public string? OddRowSclass { get; set; }

    /// <summary>Java <c>makeNoStrip()</c>.</summary>
    public void MakeNoStrip() => NoStrip = true;

    /// <summary>Java <c>newRows()</c>.</summary>
    public Rows NewRows()
    {
        Rows = new Rows();
        return Rows;
    }
}

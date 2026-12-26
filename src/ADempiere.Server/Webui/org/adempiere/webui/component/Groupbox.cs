namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Groupbox</c> stand-in: a collapsible feature group with a <see cref="Caption"/>.</summary>
public class Groupbox : HtmlBasedComponent
{
    private Caption? caption;

    /// <summary>Java ZK <c>getCaption()</c>: the Caption child, if any.</summary>
    public Caption? getCaption() => caption;

    /// <summary>Java ZK <c>setCaption(Caption)</c>.</summary>
    public void setCaption(Caption? caption) => this.caption = caption;

    /// <summary>The mold (Java ZK <c>getMold()</c>/<c>setMold(String)</c>).</summary>
    public string? Mold { get; private set; }

    /// <summary>Legend (Java ZK <c>isLegend()</c>/<c>setLegend(boolean)</c>).</summary>
    public bool Legend { get; private set; } = true;

    /// <summary>Closable (Java ZK <c>isClosable()</c>/<c>setClosable(boolean)</c>).</summary>
    public bool Closable { get; private set; }

    /// <summary>Open (Java ZK <c>isOpen()</c>/<c>setOpen(boolean)</c>).</summary>
    public bool Open { get; private set; } = true;

    /// <summary>Content style (Java ZK <c>getContentStyle()</c>/<c>setContentStyle(String)</c>).</summary>
    public string? ContentStyle { get; private set; }

    /// <summary>Java ZK <c>setMold(String)</c>.</summary>
    public void setMold(string? mold) => Mold = mold;

    /// <summary>Java ZK <c>setLegend(boolean)</c>.</summary>
    public void setLegend(bool legend) => Legend = legend;

    /// <summary>Java ZK <c>setClosable(boolean)</c>.</summary>
    public void setClosable(bool closable) => Closable = closable;

    /// <summary>Java ZK <c>setOpen(boolean)</c>.</summary>
    public void setOpen(bool open) => Open = open;

    /// <summary>Java ZK <c>setContentStyle(String)</c>.</summary>
    public void setContentStyle(string? contentStyle) => ContentStyle = contentStyle;

    /// <summary>Java ZK <c>appendChild(Component)</c>: a Caption child also becomes the group's caption.</summary>
    public override void appendChild(object? child)
    {
        if (child is Caption childCaption)
        {
            caption = childCaption;
        }

        base.appendChild(child);
    }
}

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zkex.zul.West</c> stand-in: the west region of a <see cref="Borderlayout"/>.</summary>
public class West : HtmlBasedComponent
{
    /// <summary>Border (Java ZK <c>setBorder(String)</c>).</summary>
    public string? Border { get; private set; }

    /// <summary>Flex (Java ZK <c>setFlex(boolean)</c>).</summary>
    public bool Flex { get; private set; }

    /// <summary>Title (Java ZK <c>getTitle()</c>/<c>setTitle(String)</c>).</summary>
    public string? Title { get; private set; }

    /// <summary>Collapsible (Java ZK <c>isCollapsible()</c>/<c>setCollapsible(boolean)</c>).</summary>
    public bool Collapsible { get; private set; }

    /// <summary>Open (Java ZK <c>isOpen()</c>/<c>setOpen(boolean)</c>).</summary>
    public bool Open { get; private set; } = true;

    /// <summary>Splittable (Java ZK <c>setSplittable(boolean)</c>).</summary>
    public bool Splittable { get; private set; }

    /// <summary>Java ZK <c>setBorder(String)</c>.</summary>
    public void setBorder(string? border) => Border = border;

    /// <summary>Java ZK <c>setFlex(boolean)</c>.</summary>
    public void setFlex(bool flex) => Flex = flex;

    /// <summary>Java ZK <c>setTitle(String)</c>.</summary>
    public void setTitle(string? title) => Title = title;

    /// <summary>Java ZK <c>getTitle()</c>.</summary>
    public string? getTitle() => Title;

    /// <summary>Java ZK <c>setCollapsible(boolean)</c>.</summary>
    public void setCollapsible(bool collapsible) => Collapsible = collapsible;

    /// <summary>Java ZK <c>isCollapsible()</c>.</summary>
    public bool isCollapsible() => Collapsible;

    /// <summary>Java ZK <c>setOpen(boolean)</c>.</summary>
    public void setOpen(bool open) => Open = open;

    /// <summary>Java ZK <c>isOpen()</c>.</summary>
    public bool isOpen() => Open;

    /// <summary>Java ZK <c>setSplittable(boolean)</c>.</summary>
    public void setSplittable(bool splittable) => Splittable = splittable;

    /// <summary>Java ZK <c>isSplittable()</c>.</summary>
    public bool isSplittable() => Splittable;

    /// <summary>Autoscroll (Java ZK <c>setAutoscroll(boolean)</c>).</summary>
    public bool Autoscroll { get; private set; }

    /// <summary>Java ZK <c>setAutoscroll(boolean)</c>.</summary>
    public void setAutoscroll(bool autoscroll) => Autoscroll = autoscroll;

    /// <summary>Java ZK <c>setParent(Component)</c>: a <see cref="Borderlayout"/> parent registers this region in its
    /// west slot (the port's Borderlayout is not an <see cref="HtmlBasedComponent"/>).</summary>
    public new void setParent(object? parent)
    {
        base.setParent(parent);
        if (parent is Borderlayout borderlayout)
        {
            borderlayout.appendChild(this);
        }
    }
}

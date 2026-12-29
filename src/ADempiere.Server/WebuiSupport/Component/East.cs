namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>East</c> border-layout region (org.zkoss.zkex.zul.East) as used by the ported zkwebui classes: the
/// collapsible/splittable flags and the inherited width/style/children state of <see cref="HtmlBasedComponent"/>.
/// </summary>
public class East : HtmlBasedComponent
{
    /// <summary>Java ZK <c>isCollapsible()</c>/<c>setCollapsible(boolean)</c>.</summary>
    public bool Collapsible { get; private set; }

    /// <summary>Java ZK <c>setCollapsible(boolean)</c>.</summary>
    public void setCollapsible(bool collapsible) => Collapsible = collapsible;

    /// <summary>Java ZK <c>isCollapsible()</c>.</summary>
    public bool isCollapsible() => Collapsible;

    /// <summary>Java ZK <c>isSplittable()</c>/<c>setSplittable(boolean)</c>.</summary>
    public bool Splittable { get; private set; }

    /// <summary>Java ZK <c>setSplittable(boolean)</c>.</summary>
    public void setSplittable(bool splittable) => Splittable = splittable;

    /// <summary>Java ZK <c>isSplittable()</c>.</summary>
    public bool isSplittable() => Splittable;

    /// <summary>Java ZK <c>setAutoscroll(boolean)</c>.</summary>
    public bool Autoscroll { get; private set; }

    /// <summary>Java ZK <c>setAutoscroll(boolean)</c>.</summary>
    public void setAutoscroll(bool autoscroll) => Autoscroll = autoscroll;

    /// <summary>Java ZK <c>setFlex(boolean)</c>.</summary>
    public bool Flex { get; private set; }

    /// <summary>Java ZK <c>setFlex(boolean)</c>.</summary>
    public void setFlex(bool flex) => Flex = flex;

    /// <summary>Java ZK <c>getTitle()</c>/<c>setTitle(String)</c>.</summary>
    public string? Title { get; private set; }

    /// <summary>Java ZK <c>setTitle(String)</c>.</summary>
    public void setTitle(string? title) => Title = title;

    /// <summary>Java ZK <c>getTitle()</c>.</summary>
    public string? getTitle() => Title;

    /// <summary>Java ZK <c>setParent(Component)</c>: a <see cref="Borderlayout"/> parent registers this region in its
    /// east slot (the port's Borderlayout is not an <see cref="HtmlBasedComponent"/>).</summary>
    public new void setParent(object? parent)
    {
        base.setParent(parent);
        if (parent is Borderlayout borderlayout)
        {
            borderlayout.appendChild(this);
        }
    }
}

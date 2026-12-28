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
}

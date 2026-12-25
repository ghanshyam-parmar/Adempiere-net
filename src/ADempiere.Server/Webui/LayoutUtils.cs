namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.LayoutUtils</c> (75 J).</summary>
/// <remarks>
/// Java <c>sendDeferLayoutEvent</c> sends <c>ad_deferRenderBorderLayout('uuid', timeout);</c> through a ZK <c>AuScript</c>/<c>Clients.response</c>;
/// the port returns the JavaScript text (the caller evaluates it via JS interop). <c>makeRightAlign</c> wraps a Label into a
/// text-align:right Div - the port returns a <see cref="RightAlignedDiv"/> descriptor.
/// </remarks>
public static class LayoutUtils
{
    /// <summary>Builds the deferRenderBorderLayout script (Java <c>sendDeferLayoutEvent</c>).</summary>
    public static string sendDeferLayoutEvent(object? layout, int timeout)
    {
        var uuid = (layout as ILayoutComponent)?.Uuid ?? string.Empty;
        return "ad_deferRenderBorderLayout('" + uuid + "'," + timeout.ToString(System.Globalization.CultureInfo.InvariantCulture) + ");";
    }

    /// <summary>Adds a CSS class (Java <c>addSclass</c>).</summary>
    public static void addSclass(string? cls, ISclassComponent target)
    {
        if (!hasSclass(cls, target))
        {
            var sclass = target.GetSclass();
            target.SetSclass(sclass is null ? cls : sclass + " " + cls);
        }
    }

    /// <summary>Whether the class is present (Java <c>hasSclass</c>).</summary>
    public static bool hasSclass(string? cls, ISclassComponent target)
    {
        var sclass = target.GetSclass() ?? string.Empty;
        return cls is null || (" " + sclass + " ").Contains(" " + cls + " ", StringComparison.Ordinal);
    }

    /// <summary>Wraps a Label in a right-aligned Div descriptor (Java <c>makeRightAlign</c>).</summary>
    public static RightAlignedDiv makeRightAlign(object? label) => new(label);
}

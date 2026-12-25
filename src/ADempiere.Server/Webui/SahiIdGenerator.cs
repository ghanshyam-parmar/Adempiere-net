using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.SahiIdGenerator</c> (62 J): the zk_comp_N uuid generator.</summary>
public class SahiIdGenerator : IIdGenerator
{
    /// <inheritdoc />
    public string? nextComponentUuid(IDesktopAttributes desktop, object? comp)
    {
        var i = int.Parse((desktop.GetAttribute("Id_Num") ?? "0").ToString()!, System.Globalization.CultureInfo.InvariantCulture);
        i++; // Start from 1
        desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return "zk_comp_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public string? nextDesktopId(IDesktopAttributes desktop)
    {
        if (desktop.GetAttribute("Id_Num") is null)
        {
            desktop.SetAttribute("Id_Num", "0");
        }

        return null;
    }

    /// <inheritdoc />
    public string? nextPageUuid(object? page) => null;
}

using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.SahiIdGenerator_v1</c> (65 J): uses the zk_component_ID attribute when present.</summary>
public class SahiIdGenerator_v1 : IIdGenerator
{
    /// <inheritdoc />
    public string? nextComponentUuid(IDesktopAttributes desktop, object? comp)
    {
        var i = int.Parse((desktop.GetAttribute("Id_Num") ?? "0").ToString()!, System.Globalization.CultureInfo.InvariantCulture);
        i++; // Start from 1
        if (comp is IComponentAttributes attributes)
        {
            var id = attributes.GetAttribute("zk_component_ID") as string;
            if (!string.IsNullOrEmpty(id))
            {
                //	Java: desktop.getComponentByUuidIfAny(id) != null - uniqueness check; the port has no component registry.
                desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return id + "_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            var prefix = attributes.GetAttribute("zk_component_prefix") as string;
            if (string.IsNullOrEmpty(prefix))
            {
                prefix = "zk_comp_";
            }

            desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return prefix + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        desktop.SetAttribute("Id_Num", i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return "zk_comp_" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public string? nextDesktopId(IDesktopAttributes desktop) => new SahiIdGenerator().nextDesktopId(desktop);

    /// <inheritdoc />
    public string? nextPageUuid(object? page) => null;
}

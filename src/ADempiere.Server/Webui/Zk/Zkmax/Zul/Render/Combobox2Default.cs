namespace org.zkoss.zkmax.zul.render;

/// <summary>
/// Port of <c>org.zkoss.zkmax.zul.render.Combobox2Default</c> (Java 91 lines, partial/structural): the ZK combo-box renderer
/// (ComponentRenderer.render(Component, Writer)).
/// </summary>
public class Combobox2Default
{
    /// <summary>The combo-box model the renderer reads (Java <c>Combobox</c>): uuid, zclass, width, button visibility, inner attrs.</summary>
    public interface ICombobox
    {
        /// <summary>Java <c>getUuid()</c>.</summary>
        string? getUuid();

        /// <summary>Java <c>getZclass()</c>.</summary>
        string? getZclass();

        /// <summary>Java <c>getWidth()</c>.</summary>
        string? getWidth();

        /// <summary>Java <c>isButtonVisible()</c>.</summary>
        bool isButtonVisible();

        /// <summary>Java <c>getInnerAttrs()</c>.</summary>
        string? getInnerAttrs();

        /// <summary>Java <c>getOuterAttrs()</c>.</summary>
        string? getOuterAttrs();

        /// <summary>Java <c>writeChildren(SmartWriter)</c> - the rendered children markup.</summary>
        string? writeChildren();
    }

    /// <summary>Java <c>AEnv.isInternetExplorer()</c> substitute (default false in the port).</summary>
    public static bool InternetExplorer { get; set; }

    /// <summary>Java <c>render(Component comp, Writer out)</c>: the combobox mold markup.</summary>
    public void render(object? comp, TextWriter? output)
    {
        if (comp is not ICombobox self || output is null)
        {
            return;
        }

        var uuid = self.getUuid();
        var zcls = self.getZclass();
        var tableStyle = InternetExplorer ? "display:inline" : "display:inline-block";

        //	Java: strip a style attribute from the inner attrs, then force width:100%
        var inputAttrs = self.getInnerAttrs() ?? string.Empty;
        var styleIndex = inputAttrs.IndexOf("style", StringComparison.Ordinal);
        if (styleIndex >= 0)
        {
            inputAttrs = inputAttrs[..styleIndex];
        }

        inputAttrs = inputAttrs.Trim() + " style='width: 100%'";

        output.Write("<span id=\"");
        output.Write(uuid);
        output.Write("\"");
        output.Write(self.getOuterAttrs());
        output.Write(" z.type=\"zul.cb.Cmbox\" z.combo=\"true\">");
        output.Write("<table border='0' cellspacing='0' cellpadding='0'");
        output.Write(" width='");
        output.Write(self.getWidth());
        output.Write("'");
        output.Write(" style='");
        output.Write(tableStyle);
        output.Write("'>");
        output.Write("<tr style='white-space:nowrap; border:none");
        output.Write(self.getWidth());
        output.Write("'>");

        var width = self.getWidth();
        if (!string.IsNullOrWhiteSpace(width) && !string.Equals(width, "auto", StringComparison.Ordinal))
        {
            output.Write("<td style='width: 100%; border:none'>");
        }
        else
        {
            output.Write("<td style='width: auto; border:none'>");
        }

        output.Write("<input id=\"");
        output.Write(uuid);
        output.Write("!real\" autocomplete=\"off\"");
        output.Write(" class=\"");
        output.Write(zcls);
        output.Write("-inp\" ");
        output.Write(inputAttrs);
        output.Write("/></td><td style='width: 17px'><span id=\"");
        output.Write(uuid);
        output.Write("!btn\" class=\"");
        output.Write(zcls);
        output.Write("-btn\"");

        if (!self.isButtonVisible())
        {
            output.Write(" style=\"display:none\"");
        }
        else
        {
            output.Write(" style=\"margin-left:2px\"");
        }

        output.Write("><img class=\"");
        output.Write(zcls);
        output.Write("-img\" onmousedown=\"return false;\"");
        output.Write(" src=\"~./img/spacer.gif\"");
        output.Write("\"/></span></td></tr></table><div id=\"");
        output.Write(uuid);
        output.Write("!pp\" class=\"");
        output.Write(zcls);
        output.Write("-pp\" style=\"display:none\" tabindex=\"-1\">");
        output.Write("<table id=\"");
        output.Write(uuid);
        output.Write("!cave\" cellpadding=\"0\" cellspacing=\"0\">");
        output.Write(self.writeChildren());
        output.Write("</table></div></span>");
    }
}

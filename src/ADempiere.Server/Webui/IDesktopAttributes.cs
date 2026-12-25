using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Substitute for the two ZK attribute calls the id generators use (<c>Desktop.getAttribute/setAttribute</c>).</summary>
public interface IDesktopAttributes
{
    /// <summary>Java <c>Desktop.getAttribute(String)</c>.</summary>
    object? GetAttribute(string name);

    /// <summary>Java <c>Desktop.setAttribute(String, Object)</c>.</summary>
    void SetAttribute(string name, object? value);
}

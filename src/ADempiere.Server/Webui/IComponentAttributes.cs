using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Substitute for the ZK <c>Component</c> attribute access used by SahiIdGenerator_v1 (component attributes).</summary>
public interface IComponentAttributes
{
    /// <summary>Java <c>Component.getAttribute(String)</c>.</summary>
    object? GetAttribute(string name);
}

using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace org.adempiere.webui;

/// <summary>Substitute for <c>org.zkoss.zk.ui.util.IdGenerator</c>.</summary>
public interface IIdGenerator
{
    /// <summary>Java <c>nextComponentUuid(Desktop, Component)</c>.</summary>
    string? nextComponentUuid(IDesktopAttributes desktop, object? comp);

    /// <summary>Java <c>nextDesktopId(Desktop)</c>.</summary>
    string? nextDesktopId(IDesktopAttributes desktop);

    /// <summary>Java <c>nextPageUuid(Page)</c>.</summary>
    string? nextPageUuid(object? page);
}

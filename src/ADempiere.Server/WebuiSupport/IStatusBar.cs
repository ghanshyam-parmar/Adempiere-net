using Compiere.Model;

namespace Compiere.Apps;

/// <summary>
/// Port of <c>org.compiere.apps.IStatusBar</c> (Java 15 lines): the status-bar contract of a window/panel
/// (<see cref="org.adempiere.webui.panel.StatusBarPanel"/> implements it).
/// </summary>
/// <remarks>
/// The port's <c>ADempiere.Client</c> assembly also defines an <c>IStatusBar</c> (with PascalCase members) used by the
/// WinForms layer; the Server project does not reference that assembly, and the zkwebui class is strictly named, so the
/// Server keeps this Java-cased port of the same interface for the web UI status bar.
/// </remarks>
public interface IStatusBar
{
    /// <summary>Java <c>setStatusDB(String text)</c>.</summary>
    void setStatusDB(string? text);

    /// <summary>Java <c>setStatusDB(String text, DataStatusEvent dse)</c>.</summary>
    void setStatusDB(string? text, DataStatusEvent? dse);

    /// <summary>Java <c>setStatusLine(String text)</c>.</summary>
    void setStatusLine(string? text);

    /// <summary>Java <c>setStatusLine(String text, boolean error)</c>.</summary>
    void setStatusLine(string? text, bool error);

    /// <summary>Java <c>setInfo(String text)</c>.</summary>
    void setInfo(string? text);
}

using Compiere.Model;

namespace Compiere.Apps;

/// <summary>
/// Status bar contract of a window. Port of <c>org.compiere.apps.IStatusBar</c>.
/// </summary>
/// <remarks>
/// Java declares the five status methods that <c>APanel</c> calls on its <c>StatusBar</c>; the port keeps them, with the
/// <c>DataStatusEvent</c> carried through unchanged so the record-count display can be filled the way Java did.
/// </remarks>
public interface IStatusBar
{
    /// <summary>Sets the database/record status text (Java <c>setStatusDB(String)</c>).</summary>
    /// <param name="text">the text.</param>
    void SetStatusDB(string? text);

    /// <summary>Sets the database status from a status event (Java <c>setStatusDB(String, DataStatusEvent)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="dse">the status event.</param>
    void SetStatusDB(string? text, DataStatusEvent? dse);

    /// <summary>Sets the status line (Java <c>setStatusLine(String)</c>).</summary>
    /// <param name="text">the text.</param>
    void SetStatusLine(string? text);

    /// <summary>Sets the status line with an error flag (Java <c>setStatusLine(String, boolean)</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="error">whether it is an error.</param>
    void SetStatusLine(string? text, bool error);

    /// <summary>Sets the info text (Java <c>setInfo</c>).</summary>
    /// <param name="text">the text.</param>
    void SetInfo(string? text);
}
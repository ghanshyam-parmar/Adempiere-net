namespace Compiere.Grid;

/// <summary>
/// Contract of a "Create From" dialog. Port of <c>org.compiere.grid.ICreateFrom</c>.
/// </summary>
/// <remarks>
/// Java marks it <c>@Deprecated</c> (FR [ 114 ]: the Create-From UI became a form/dialog like the window-less dialogs) and
/// keeps only three methods; the port reproduces the interface with the same deprecation note.
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 114 ] - Create From UI replaced by a form dialog).")]
public interface ICreateFrom
{
    /// <summary>Whether the dialog initialised correctly (Java <c>isInitOK</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsInitOK();

    /// <summary>Shows the dialog (Java <c>showWindow</c>).</summary>
    void ShowWindow();

    /// <summary>Closes the dialog (Java <c>closeWindow</c>).</summary>
    void CloseWindow();
}
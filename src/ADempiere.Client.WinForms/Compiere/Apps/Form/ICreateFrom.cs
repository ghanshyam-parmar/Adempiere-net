using Compiere.MiniGrid;

namespace Compiere.Apps.Forms;

/// <summary>
/// Contract between the "Create From" panel (<see cref="VCreateFromPanel"/>) and the form/dialog that hosts it. Port of
/// <c>org.compiere.apps.form.ICreateFrom</c>.
/// </summary>
/// <remarks>
/// <para>This is <b>not</b> the obsolete <see cref="Compiere.Grid.ICreateFrom"/>: the grid one only has
/// <c>isInitOK</c>/<c>showWindow</c>/<c>closeWindow</c>, while this one carries the window number and the save/info hooks
/// that the panel calls (FR [ 114 ]).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>dispose()</c> → <see cref="IDisposable.Dispose"/>-shaped <see cref="Dispose"/>: the host is a
/// window, so closing it is disposing it. A host that derives from <see cref="System.Windows.Forms.Form"/> already
/// satisfies the member through <see cref="System.ComponentModel.Component.Dispose"/>.</item>
/// <item><c>save(IMiniTable, String)</c> → <see cref="Save(IMiniTable,string?)"/> with a nullable transaction name (the
/// port's <c>Trx</c> names are nullable).</item>
/// </list>
/// <para>The interface has no constant and no nested type in Java.</para>
/// </remarks>
public interface ICreateFrom
{
    /// <summary>The window number of the hosting form (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    int GetWindowNo();

    /// <summary>
    /// Prepares/refreshes the status information; returns <see langword="false"/> when the host does not use this
    /// (Java <c>info</c>).
    /// </summary>
    /// <returns>whether the host handled the info refresh.</returns>
    bool Info();

    /// <summary>
    /// Saves the rows selected in the panel's mini table (Java <c>save</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>whether the save succeeded.</returns>
    bool Save(IMiniTable miniTable, string? trxName);

    /// <summary>
    /// Closes the hosting form (Java <c>dispose</c>).
    /// </summary>
    void Dispose();
}

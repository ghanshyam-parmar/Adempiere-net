using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Contract of a process dialog: the screen operations and the parent/process accessors that
/// <c>ProcessPanel</c> and the process executor need from whichever dialog hosts them. Port of
/// <c>org.compiere.apps.IProcessDialog</c>.
/// </summary>
/// <remarks>
/// <para>The interface is ported exactly member for member: <see cref="PrintScreen"/>, <see cref="ValidateScreen"/>,
/// <see cref="ShowCenterScreen"/>, <see cref="Dispose"/>, <see cref="GetParentContainer"/>,
/// <see cref="GetParentProcess"/> and <see cref="IsEmbedded"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Object getParentContainer()</c> → <see cref="GetParentContainer"/> returning <see cref="object"/>: Java uses
/// <c>Object</c> because the parent may be a <c>Frame</c>, a <c>JDialog</c> or an embedded dialog panel.</item>
/// <item><c>ASyncProcess</c> → the ported <see cref="Compiere.Util.ASyncProcess"/>.</item>
/// <item><c>void dispose()</c> → <see cref="Dispose"/>. A WinForms <see cref="Form"/> already exposes
/// <see cref="IDisposable.Dispose"/> as a public member, so a dialog that derives from <see cref="Compiere.Swing.CDialog"/>
/// satisfies this interface member with its normal dispose — the same body the Java implementors got from
/// <c>CDialog.dispose()</c>. (The ported process dialogs do not exist yet; this contract is ported for the wave that ports
/// them.)</item>
/// <item>Every method returns <c>void</c> except the three accessors, exactly as in Java; XML doc comments name the Java
/// member each one reproduces.</item>
/// </list>
/// </remarks>
public interface IProcessDialog
{
    /// <summary>Prints the screen of the dialog (Java <c>printScreen</c>).</summary>
    void PrintScreen();

    /// <summary>Validates the fields of the screen (Java <c>validateScreen</c>).</summary>
    void ValidateScreen();

    /// <summary>Shows the dialog centred on the screen (Java <c>showCenterScreen</c>).</summary>
    void ShowCenterScreen();

    /// <summary>Disposes the dialog (Java <c>dispose</c>).</summary>
    void Dispose();

    /// <summary>The container that owns the dialog (Java <c>getParentContainer</c>).</summary>
    /// <returns>the parent container; <see langword="null"/> when the dialog has none.</returns>
    object? GetParentContainer();

    /// <summary>The parent process used for the waiting/unlock callbacks (Java <c>getParentProcess</c>).</summary>
    /// <returns>the parent process, or <see langword="null"/> when the dialog runs standalone.</returns>
    ASyncProcess? GetParentProcess();

    /// <summary>Whether the dialog is embedded in a panel rather than shown as a window (Java <c>isEmbedded</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsEmbedded();
}

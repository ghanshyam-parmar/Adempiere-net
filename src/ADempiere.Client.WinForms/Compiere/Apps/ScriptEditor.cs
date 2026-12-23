using Compiere.Model;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Entry point that opens the script editor matching the script language of the current window: the Groovy editor when the
/// window's <c>Value</c> starts with <c>groovy:</c>, the BeanShell editor otherwise. Port of
/// <c>org.compiere.apps.ScriptEditor</c>.
/// </summary>
/// <remarks>
/// <para>Everything that is not interpreter-dependent is ported unchanged: the two <c>start</c> overloads (the owner-less
/// one is Java's <c>@deprecated</c> 3.3.1 overload), the <see cref="Scriptlet"/> the BeanShell editor edits, the
/// <c>Value</c> lookup and the <c>groovy:</c> prefix test.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Frame owner</c> → <see cref="Form"/>; <see langword="null"/> means "no owner", exactly as Java's
/// <c>null</c>.</item>
/// <item>The <c>String</c> header/script parameters are nullable here: Java accepts <see langword="null"/> as well and the
/// editors treat it as an empty script (<see cref="GroovyEditor.SetScript"/> and <see cref="Scriptlet.SetScript"/>).</item>
/// <item><c>Env.getContext(Env.getCtx(), WindowNo, "Value")</c> → the ported
/// <see cref="Env.GetContext(IDictionary{string, object}, int, string)"/>; the context itself is
/// <see cref="Env.GetCtx"/>.</item>
/// <item>Both editors show themselves inside their constructor (Java's <c>AEnv.showCenterScreen</c>, after
/// <c>setModal</c>). The port keeps that call, so this method returns while the dialog is still open: Java's
/// <c>setVisible(true)</c> blocks on a modal dialog until it is closed, whereas the ported
/// <see cref="AEnv.ShowCenterScreen"/> only makes the form visible, so the returned text is the script the dialog was
/// opened with. The port keeps the Java call rather than change the constructor contract (a blocking caller has to use
/// <c>ShowDialog</c>).</item>
/// <item><c>@deprecated since 3.3.1</c> → <see cref="ObsoleteAttribute"/>, following the port's convention for Java
/// deprecated members.</item>
/// </list>
/// </remarks>
public class ScriptEditor
{
    /// <summary>
    /// Starts the script editor without an owner frame. Java's deprecated
    /// <c>start(String, String, boolean, int)</c>, kept for signature parity.
    /// </summary>
    /// <param name="header">the title.</param>
    /// <param name="script">the script code.</param>
    /// <param name="editable">ignored, as in Java (the Java overload passes it on and nobody reads it).</param>
    /// <param name="windowNo">the window number whose context is used.</param>
    /// <returns>the updated script.</returns>
    [Obsolete("Deprecated since 3.3.1: use Start(Form?, string?, string?, bool, int).")]
    public static string Start(string? header, string? script, bool editable, int windowNo)
        => Start(null, header, script, editable, windowNo);

    /// <summary>
    /// Starts the script editor for the script language of the given window (Java
    /// <c>start(Frame, String, String, boolean, int)</c>).
    /// </summary>
    /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
    /// <param name="header">the title.</param>
    /// <param name="script">the script code.</param>
    /// <param name="editable">ignored, as in Java.</param>
    /// <param name="windowNo">the window number whose context is used.</param>
    /// <returns>the updated script.</returns>
    public static string Start(Form? owner, string? header, string? script, bool editable, int windowNo)
    {
        var scr = new Scriptlet(Scriptlet.VARIABLE, script, Env.GetCtx(), windowNo);
        var value = Env.GetContext(Env.GetCtx(), windowNo, "Value");
        //	TODO: generic editor for jsr223 script
        if (value is not null && value.StartsWith("groovy:", StringComparison.Ordinal))
        {
            var gv = new GroovyEditor(owner, header, script, windowNo);
            return gv.GetScript();
        }
        else
        {
            //	Java keeps the editor in a local (BeanShellEditor se = ...); the dialog edits the Scriptlet in place, so
            //	the result is read from scr and not from the dialog.
            _ = new BeanShellEditor(owner, header, scr, windowNo);
            return scr.GetScript();
        }
    }
}

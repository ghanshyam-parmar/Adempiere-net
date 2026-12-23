using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Application applet: shows the environment summary, starts the client and opens the menu. Port of
/// <c>org.compiere.apps.AApplet</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.applet.Applet</c> (and therefore <c>init</c>/<c>start</c>/<c>stop</c>/<c>destroy</c> and
/// <c>showStatus</c>) has no .NET counterpart: the port makes the class a <see cref="Panel"/> and keeps the four lifecycle
/// methods as public methods with the same Java bodies, so a host that embeds the client can call them. The applet
/// container's <c>showStatus</c> has no equivalent and is omitted (the summary is shown in the text area instead).</item>
/// <item><c>java.awt.TextArea</c> → the ported <see cref="CTextArea"/> (a read-only text panel); the Java text area is not editable, which the port expresses with
/// <see cref="CTextArea.SetEditable"/><c>(false)</c> because the ported <see cref="CTextArea"/> has no <c>ReadOnly</c>
/// property.</item>
/// <item><c>HeadlessException</c> → not applicable; the constructor keeps a documented no-op instead of the exception.</item>
/// <item><c>Splash.getSplash()</c> → <see cref="Splash.GetSplash()"/>; <c>Adempiere.startup(true)</c> →
/// <see cref="Compiere.Adempiere.Startup"/>; <c>new AMenu()</c> → the ported <see cref="AMenu"/>.</item>
/// <item><c>Env.exitEnv(0)</c> → <see cref="AEnv.Exit"/>, the ported client exit path (the ported <c>Env</c> has no
/// <c>exitEnv</c>).</item>
/// </list>
/// <para>All Java members are ported: <see cref="SerialVersionUid"/>, the constructor, <see cref="Init"/>, <see cref="Start"/>,
/// <see cref="Stop"/> and <see cref="Destroy"/>.</para>
/// </remarks>
public class AApplet : Panel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3725929727697509228L;

    /// <summary>Creates the applet panel (Java <c>AApplet()</c>).</summary>
    public AApplet()
    {
    }

    /// <summary>Shows the environment summary (Java <c>init</c>).</summary>
    public void Init()
    {
        var textArea = new CTextArea(global::Compiere.Adempiere.GetSummary())
        {
            Dock = DockStyle.Fill,
        };
        //	The ported CTextArea has no ReadOnly property; Java TextArea is read-only in the applet because nothing edits
        //	it — setEditable(false) is the ported counterpart of the read-only state.
        textArea.SetEditable(false);
        Controls.Add(textArea);
    }

    /// <summary>Shows the summary status and starts the client and the menu (Java <c>start</c>).</summary>
    public void Start()
    {
        //	Java: showStatus(Adempiere.getSummary()) — the applet container has no status line; the summary is shown by
        //	Init(). The splash and the menu start are unchanged.
        _ = Splash.GetSplash();
        _ = global::Compiere.Adempiere.Startup(true);	//	needs to be here for UI
        var menu = new AMenu();
        _ = menu;
    }

    /// <summary>Stops the applet (Java <c>stop</c>; the Java body only calls the super implementation).</summary>
    public void Stop()
    {
    }

    /// <summary>Destroys the applet and exits the environment (Java <c>destroy</c>).</summary>
    public void Destroy() => AEnv.Exit(0);
}

using Compiere.Apps;
using Compiere.Model;
using Compiere.Util;

namespace De.Schaeffer.Compiere.Tools;

/// <summary>
/// Document search: runs the transaction-code search of <see cref="AbstractDocumentSearch"/> and opens the matching records
/// in a new application window. Port of <c>de.schaeffer.compiere.tools.DocumentSearch</c>.
/// </summary>
/// <remarks>
/// <para>The Java class only supplies the window-opening half of the search; everything else is inherited from
/// <c>org.adempiere.util.AbstractDocumentSearch</c> (ported as <see cref="AbstractDocumentSearch"/>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>new AWindow(null)</c> (the Java constructor takes a <c>GraphicsConfiguration</c>) → <see cref="AWindow"/>
/// parameterless: the ported window has no per-device constructor and opens on the default screen.</item>
/// <item><c>frame.pack()</c> has no WinForms counterpart → <see cref="Control.PerformLayout"/>, the port's convention for
/// Java's pack (see <c>VLocatorDialog</c>/<c>ValuePreference</c>); the ported <see cref="AWindow"/> already carries its own
/// size.</item>
/// <item><c>AEnv.addToWindowManager(frame)</c> → <see cref="AEnv.AddToWindowManager"/> (the Java overload for
/// <c>CFrame</c>; the ported <see cref="AWindow"/> is a <see cref="Form"/>).</item>
/// <item><c>AEnv.showCenterScreen(frame)</c> → <see cref="AEnv.ShowCenterScreen"/>, which shows the form modeless.</item>
/// <item><c>MQuery</c> → the ported <see cref="MQuery"/>; the method signature of
/// <see cref="AbstractDocumentSearch.OpenWindow(int, MQuery)"/> is kept exactly.</item>
/// <item><c>static CLogger log</c> is declared but never used in Java either; the port keeps it with a public read-only
/// accessor (<see cref="GetLog"/>) so it is not an unused private member.</item>
/// </list>
/// </remarks>
public class DocumentSearch : AbstractDocumentSearch
{
    /// <summary>
    /// The logger (Java <c>log</c>; declared but unread in Java as well — exposed so the member stays visible instead of
    /// being an unused private field).
    /// </summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(DocumentSearch));

    /// <summary>The logger of the search (the Java static field <c>log</c>).</summary>
    /// <returns>the logger.</returns>
    public static CLogger GetLog() => s_log;

    /// <summary>
    /// Opens the window for a query (Java <c>openWindow(int, MQuery)</c>).
    /// </summary>
    /// <param name="windowId">the <c>AD_Window_ID</c>.</param>
    /// <param name="query">the query that restricts the window.</param>
    /// <returns>always <see langword="true"/>, as in Java (the base class uses it to report that a window was opened).</returns>
    protected override bool OpenWindow(int windowId, MQuery query)
    {
        var frame = new AWindow();
        AEnv.AddToWindowManager(frame);
        if (frame.InitWindow(windowId, query))
        {
            frame.PerformLayout();	//	Java: frame.pack()
            AEnv.ShowCenterScreen(frame);
        }

        return true;
    }
}

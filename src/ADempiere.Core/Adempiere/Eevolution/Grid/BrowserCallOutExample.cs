using Compiere.Model;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// Example Browser CallOut implementation for the Smart Browser grid: prints the field/value arguments it receives and
/// writes a value into a row.
/// Port of <c>org.eevolution.grid.BrowserCallOutExample</c> (49 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.eevolution.grid</c> → C# namespace <c>Adempiere.Eevolution.Grid</c> (the mapping the port already
/// uses for the sibling <c>BrowserRow</c>, whose summary states "not <c>Adempiere.Grid</c>"), so its eventual home is
/// <c>Adempiere\Eevolution\Grid\BrowserCallOutExample.cs</c>.</para>
/// <para><b>Documented gap — the base class <c>org.eevolution.grid.BrowserCallOutEngine</c> (146 Java lines) is not
/// ported.</b> The Java class extends it (<c>extends BrowserCallOutEngine</c>, which itself extends
/// <c>org.compiere.model.CalloutEngine</c> and implements <c>BrowserCallOut</c>), so this port cannot declare the base
/// type. Nothing in this example's own body needs it: the ported
/// <see cref="BrowserRow"/> and <see cref="GridField"/> provide <c>GetValue()</c>/<c>GetOldValue()</c> and
/// <c>SetValue(string, object?)</c>, and the only inherited member the Java class uses at run time is the reflective
/// callout dispatcher — <c>BrowserCallOutEngine.start(Properties, String, int, BrowserRow, GridField, Object, Object,
/// int, int)</c>, which is how the Java grid invokes <see cref="MethodExample"/>. Because that dispatcher and
/// <c>BrowserCallOut</c> are absent, this class is <b>not invokable as a callout in the current port</b>; the
/// <see cref="BrowserRow"/> callout loop looks up a <c>Start</c>/<c>start</c> method with that eight-argument signature
/// on the callout class, and this class intentionally declares only the example method (adding a <c>Start</c> here would
/// duplicate the missing engine). When <c>BrowserCallOutEngine</c> is ported, add
/// <c>: BrowserCallOutEngine</c> to this class and nothing else changes.</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>? (the parameter is part of the callout signature and is not read in the body, exactly as in
/// Java).</item>
/// <item><c>Object value</c>/<c>Object oldValue</c> → <see cref="object"/>?.</item>
/// <item><c>java.math.BigDecimal</c> → <see cref="decimal"/>; <c>new BigDecimal(9999.33)</c> →
/// <c>new decimal(9999.33)</c> (same double-to-decimal construction).</item>
/// <item><c>System.out.println</c> → <see cref="Console"/>.WriteLine; the two lines of Java comments (the commented-out
/// <c>field.setValue</c>/<c>row.setValueOfColumn</c> calls and the BR [ 268 ] note) are not reproduced as code.</item>
/// <item>Java <c>methodExample</c> → <see cref="MethodExample"/>: the port's members are PascalCase and its reflective
/// callout lookup (<c>CalloutEngine.GetMethod</c>) tries the Java name first and then its PascalCase form, so a callout
/// definition naming <c>methodExample</c> still resolves. The parameter names are kept for signature parity.</item>
/// </list>
/// <para><b>Omitted Java member</b>: the trailing unused <c>static CLogger log = CLogger.getCLogger(BrowserCallOutExample.class)</c>
/// is omitted (house rule: no unused members). It is never referenced by the Java class, so nothing is lost; restoring it
/// would not change behaviour.</para>
/// </remarks>
public class BrowserCallOutExample
{
    /// <summary>
    /// Example callout method: logs the new/old value and the field values, then writes a fixed value into the row.
    /// </summary>
    /// <param name="ctx">Context (not read by Java either; kept for the callout signature).</param>
    /// <param name="WindowNo">Current window number (not read by Java either; kept for signature parity).</param>
    /// <param name="row">The browser row being processed.</param>
    /// <param name="field">The model field being processed.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="currentRow">The current row index (not read by Java either; kept for signature parity).</param>
    /// <param name="currentColumn">The current column index (not read by Java either; kept for signature parity).</param>
    /// <returns>An empty string, i.e. "no error" (the callout contract).</returns>
    public string MethodExample(IDictionary<string, object?> ctx, int WindowNo, BrowserRow row, GridField field,
        object? value, object? oldValue, int currentRow, int currentColumn)
    {
        Console.WriteLine("Hi! this is a example of implementation callouts");

        Console.WriteLine("This is a Value for :" + value);
        Console.WriteLine("This is a Old Value :" + oldValue);
        Console.WriteLine("This is a Value for GridField:" + field.GetValue());
        Console.WriteLine("This is a Old Value for GridField:" + field.GetOldValue());

        //	BR [ 268 ]
        row.SetValue("SO_CreditUsed", new decimal(9999.33));
        return "";
    }
}

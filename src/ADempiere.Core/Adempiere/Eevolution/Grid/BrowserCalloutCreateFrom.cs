using Compiere.Model;
using Compiere.Model.Product;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// Create-From browser callout: derives the movement quantity from the entered quantity and its UOM.
/// Port of <c>org.compiere.model.BrowserCalloutCreateFrom</c> (68 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <c>Adempiere.Eevolution.Grid</c>, because the class extends the browser
/// engine (<see cref="BrowserCallOutEngine"/>) whose Java package is <c>org.eevolution.grid</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// its eventual home is <c>Adempiere\Eevolution\Grid\BrowserCalloutCreateFrom.cs</c> (Java keeps it in
/// <c>org.compiere.model</c> only because that package held the Smart Browse model before FR [327]; the engine it
/// extends lives in <c>org.eevolution.grid</c>).</para>
/// <para><b>Ported members</b> (Java line ranges): the class (32) and <c>quantity</c> (46-67). The Java class has no
/// state, no constructor and no other member; nothing is omitted. It is the process callout for the
/// "Create From" Smart Browse (FR [327], M_InOut): when the quantity, product or UOM changes, it converts the entered
/// quantity to the product UOM and writes it to <c>CF_MovementQty</c>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?; <c>Object</c> → <see cref="object"/>?; the Java method <c>quantity</c> is PascalCased to
/// <see cref="Quantity"/>; a callout definition naming <c>BrowserCalloutCreateFrom.quantity</c> still resolves because
/// <see cref="BrowserCallOutEngine.GetMethod"/> also tries the PascalCase form.</item>
/// <item><c>(Integer) row.getValue(...)</c> → explicit <c>(int?)</c> conversion (the same unboxing cast, and the same
/// failure for a value of another type); <c>(BigDecimal)</c> → <c>(decimal?)</c>. The null-guards that follow are
/// reproduced one-to-one, and the guarded values are then handed to the conversion with
/// <see cref="Nullable{T}.GetValueOrDefault()"/> instead of a nullable <c>.Value</c> access (house rule).</item>
/// <item><c>Env.ZERO</c> → <c>0m</c>: the ported <see cref="Compiere.Util.Env"/> declares no <c>ZERO</c> constant (the
/// same substitution the ported <c>CalloutEngine</c> and <c>MUOMConversion</c> document).</item>
/// <item><c>MUOMConversion.convertProductFrom</c> → <see cref="MUOMConversion.ConvertProductFrom"/>; <c>row.getValue</c>
/// / <c>row.setValue</c> → <see cref="BrowserRow.GetValue(string)"/> / <see cref="BrowserRow.SetValue(string,object?)"/>
/// of the ported browser row (BR [268] accessors).</item>
/// <item>The five parameters Java does not read (<c>field</c>, <c>value</c>, <c>oldValue</c>, <c>currentRow</c>,
/// <c>currentColumn</c>) are kept: they are the eight-argument browser-callout signature that
/// <see cref="BrowserCallOutEngine.Start"/> requires.</item>
/// </list>
/// <para><b>Rebase note</b>: the ported <c>BrowserCallOutExample</c> is the only other browser callout on disk and
/// still documents the missing engine; this class is the reference implementation of the pattern once the engine and
/// <c>BrowserCallOut</c> are integrated.</para>
/// </remarks>
public class BrowserCalloutCreateFrom : BrowserCallOutEngine
{
    /// <summary>
    /// Changes the movement quantity from the entered quantity and UOM (Java <c>quantity</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Current window number (not read, as in Java).</param>
    /// <param name="row">Browser row.</param>
    /// <param name="field">Model field (not read, as in Java).</param>
    /// <param name="value">The new value (not read: the Java body reads the row values instead).</param>
    /// <param name="oldValue">The old value (not read, as in Java).</param>
    /// <param name="currentRow">Current row index (not read, as in Java).</param>
    /// <param name="currentColumn">Current column index (not read, as in Java).</param>
    /// <returns><c>""</c>, i.e. "no error" (the callout contract).</returns>
    public string Quantity(IDictionary<string, object?> ctx, int WindowNo, BrowserRow row,
        GridField field, object? value, object? oldValue, int currentRow, int currentColumn)
    {
        //	Get Values
        var productId = (int?)row.GetValue("CF_M_Product_ID");
        var uomId = (int?)row.GetValue("CF_C_UOM_ID");
        var quantity = (decimal?)row.GetValue("CF_QtyEntered");
        //	Validate
        if (productId is null || productId == 0
            || uomId is null || uomId == 0
            || quantity is null)
        {
            return "";
        }

        //	Convert
        var movementQuantity = MUOMConversion.ConvertProductFrom(ctx, productId.GetValueOrDefault(),
            uomId.GetValueOrDefault(), quantity);
        //	Set Default
        if (movementQuantity is null)
        {
            movementQuantity = 0m;
        }

        //	Set Value
        row.SetValue("CF_MovementQty", movementQuantity);
        return "";
    }
}

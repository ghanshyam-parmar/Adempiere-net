using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Product UOM Conversion.
/// Port of <c>org.compiere.process.ProductUOMConvert</c> (111 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>
/// for the three id parameters; <c>(BigDecimal)para[i].getParameter()</c> → the ported
/// <see cref="ProcessInfoParameter.GetParameterAsBigDecimal()"/> (nullable, as Java's parameter may be null).</item>
/// <item><c>Env.ZERO.compareTo(p_Qty) == 0</c> → <c>p_Qty == 0m</c> (the nullable comparison is lifted; no
/// <c>.Value</c> access, per the house rule).</item>
/// <item><c>MProduct.get(ctx, id)</c> → the ported <see cref="MProduct.Get(IDictionary{string,object?}, int)"/>; the
/// port returns a nullable product where Java returned a non-null one, so the result is null-forgiven (<c>!</c>) —
/// the very next line would throw a <c>NullReferenceException</c> exactly where Java throws its
/// <c>NullPointerException</c>.</item>
/// <item><c>product.getM_Product_ID()</c>/<c>getC_UOM_ID()</c> → the generated <c>M_Product_ID</c>/<c>C_UOM_ID</c>
/// properties; <c>MUOMConversion.getProductConversions(...)</c> →
/// <see cref="MUOMConversion.GetProductConversions(IDictionary{string,object?}, int)"/>;
/// <c>conversions[i].get_C_UOM_To_ID()</c>/<c>getDivideRate()</c> → the generated <c>C_UOM_To_ID</c>/<c>DivideRate</c>
/// properties; <c>MUOM.get(ctx, id)</c> → <see cref="MUOM.Get(IDictionary{string,object?}, int)"/>;
/// <c>uomTo.getStdPrecision()</c> → the generated <c>StdPrecision</c> property.</item>
/// <item><c>BigDecimal.divide(divisor, scale, RoundingMode.HALF_UP)</c> → <see cref="Math.Round(decimal, int, MidpointRounding)"/>
/// with <see cref="MidpointRounding.AwayFromZero"/> (the house mapping of HALF_UP, see the sibling ports); the same two
/// scales are used (the UOM standard precision and 6).</item>
/// <item><c>AdempiereUserError</c> → the ported <see cref="AdempiereUserError"/> with the same messages;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>; the Java <c>throws Exception</c> declaration has no C#
/// counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the four parameter fields, <c>prepare()</c> and <c>doIt()</c>).
/// The trailing "Set to Beta / Not completed yet" return is kept verbatim, as in Java.</para>
/// </remarks>
public class ProductUOMConvert : SvrProcess
{
    /// <summary>Product From.</summary>
    private int p_M_Product_ID = 0;

    /// <summary>Product To.</summary>
    private int p_M_Product_To_ID = 0;

    /// <summary>Locator.</summary>
    private int p_M_Locator_ID = 0;

    /// <summary>Quantity.</summary>
    private decimal? p_Qty = null;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if (string.Equals(name, "M_Product_ID", StringComparison.Ordinal))
                p_M_Product_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "M_Product_To_ID", StringComparison.Ordinal))
                p_M_Product_To_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "M_Locator_ID", StringComparison.Ordinal))
                p_M_Locator_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "Qty", StringComparison.Ordinal))
                p_Qty = para[i].GetParameterAsBigDecimal();
            else
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
        }
    } //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        if (p_M_Product_ID == 0 || p_M_Product_To_ID == 0
            || p_M_Locator_ID == 0
            || p_Qty is null || p_Qty == 0m)
            throw new AdempiereUserError("Invalid Parameter");
        //
        var product = MProduct.Get(GetCtx(), p_M_Product_ID)!;
        var productTo = MProduct.Get(GetCtx(), p_M_Product_To_ID)!;
        log.Info("Product=" + product + ", ProductTo=" + productTo
            + ", M_Locator_ID=" + p_M_Locator_ID + ", Qty=" + p_Qty);

        var conversions = MUOMConversion.GetProductConversions(GetCtx(), product.M_Product_ID);
        MUOMConversion? conversion = null;
        for (var i = 0; i < conversions.Length; i++)
        {
            if (conversions[i].C_UOM_To_ID == productTo.C_UOM_ID)
                conversion = conversions[i];
        }
        if (conversion is null)
            throw new AdempiereUserError("@NotFound@: @C_UOM_Conversion_ID@");

        var uomTo = MUOM.Get(GetCtx(), productTo.C_UOM_ID);
        var divideRate = conversion.DivideRate ?? 0m;
        var qtyTo = Math.Round((p_Qty ?? 0m) / divideRate, uomTo.StdPrecision, MidpointRounding.AwayFromZero);
        var qtyTo6 = Math.Round((p_Qty ?? 0m) / divideRate, 6, MidpointRounding.AwayFromZero);
        if (qtyTo != qtyTo6)
            throw new AdempiereUserError("@StdPrecision@: " + qtyTo + " <> " + qtyTo6
                + " (" + p_Qty + "/" + conversion.DivideRate + ")");
        log.Info(conversion + " -> " + qtyTo);

        //	Set to Beta
        return "Not completed yet";
    } //	doIt
}

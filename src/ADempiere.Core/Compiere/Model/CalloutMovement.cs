using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Inventory Movement Callouts (Java <c>org.compiere.model.CalloutMovement</c>, 135 Java lines; Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>product</c>/<c>qty</c>/<c>locator</c> names held by <c>AD_Column.Callout</c> dispatch to <see cref="Product"/>,
/// <see cref="Qty"/> and <see cref="Locator"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer M_Product_ID = (Integer) value</c> → <c>value as int?</c>: the Java cast NPEs on a null
/// value, while the Java guard already treats it as "nothing selected"; the port keeps the guard without the NPE (the
/// same substitution the ported <see cref="CalloutColumn"/> documents).</description></item>
/// <item><description><c>(BigDecimal)value</c> → <c>value as decimal?</c>; the private
/// <c>checkQtyAvailable(..., BigDecimal MovementQty)</c> keeps a <see cref="decimal"/>? parameter, so the Java
/// "if null get from context 'MovementQty'" branch is unchanged.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls; the
/// window-context helper below carries the remaining Java body (the same approach the ported
/// <see cref="CalloutInOut"/>/<see cref="CalloutInvoice"/> take). <c>Env.ZERO</c> is written as <c>0m</c> (the ported
/// <see cref="Env"/> declares no <c>ZERO</c>).</description></item>
/// <item><description><c>MProduct.get(...)</c> → <see cref="MProduct.Get(IDictionary{string,object?},int)"/>;
/// <c>product.isStocked()</c> is the generated <see cref="X_M_Product"/>.<c>IsStocked</c> flag string in the port, so it
/// is compared with <c>"Y"</c>.</description></item>
/// <item><description><c>MStorage.getQtyAvailable(...)</c> → <see cref="MStorage.GetQtyAvailable(int,int,int,int,string?)"/>
/// (nullable <see cref="decimal"/>?); the Java <c>available == null ? Env.ZERO</c> fallback is kept.
/// <c>available.signum() == 0</c> → <c>available == 0m</c>; <c>available.toString()</c> →
/// <see cref="decimal.ToString(IFormatProvider)"/> with the invariant culture (Java <c>BigDecimal.toString</c> is
/// locale-independent).</description></item>
/// <item><description><b>Null MovementQty</b>: Java's <c>available.compareTo(MovementQty)</c> throws an NPE when the tab
/// has no quantity; the port keeps the lifted comparison (<c>available &lt; movementQty</c>), which is
/// <see langword="false"/> for a null quantity — the same outcome as "not less than" for every non-null value, and no
/// nullable <c>.Value</c> access is needed.</description></item>
/// <item><description><c>mTab.fireDataStatusEEvent(message, info, isError)</c> → the ported
/// <see cref="GridTab.FireDataStatusEEvent(string,string,bool)"/> with the identical arguments.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutMovement : CalloutEngine
{
    /// <summary>
    /// Product modified - sets the attribute set instance and checks the available quantity (Java <c>product</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>M_Product_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var mProductId = value as int?;
        if (mProductId is not { } productId || productId == 0)
        {
            return "";
        }
        //	Set Attribute
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_Product_ID") == productId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID") != 0)
        {
            mTab.SetValue("M_AttributeSetInstance_ID",
                Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID"));
        }
        else
        {
            mTab.SetValue("M_AttributeSetInstance_ID", null);
        }

        CheckQtyAvailable(ctx, mTab, windowNo, productId, null);
        return "";
    } //  Product

    // Begin Armen 2006/10/01
    /// <summary>
    /// Movement Line - MovementQty modified, called from <c>MovementQty</c> (Java <c>qty</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>MovementQty</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Qty(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        CheckQtyAvailable(ctx, mTab, windowNo, mProductId, value as decimal?);
        //
        return "";
    } //  Qty

    /// <summary>
    /// Movement Line - Locator modified (Java <c>locator</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>M_Locator_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Locator(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (value is null)
        {
            return "";
        }
        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        CheckQtyAvailable(ctx, mTab, windowNo, mProductId, null);
        return "";
    }

    /// <summary>
    /// Checks the available quantity (Java private <c>checkQtyAvailable</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mProductId">Product id.</param>
    /// <param name="movementQty">Movement qty (when null it is read from the tab column <c>MovementQty</c>).</param>
    private void CheckQtyAvailable(IDictionary<string, object?> ctx, GridTab mTab, int windowNo, int mProductId,
        decimal? movementQty)
    {
        // Begin Armen 2006/10/01
        if (mProductId != 0)
        {
            var product = MProduct.Get(ctx, mProductId)!;
            if (product.IsStocked == "Y")
            {
                if (movementQty is null)
                {
                    movementQty = mTab.GetValue("MovementQty") as decimal?;
                }
                var mLocatorId = GetContextAsInt(ctx, windowNo, "M_Locator_ID");
                // If no locator, don't check anything and assume is ok
                if (mLocatorId <= 0)
                {
                    return;
                }
                var mAttributeSetInstanceId = GetContextAsInt(ctx, windowNo, "M_AttributeSetInstance_ID");
                var available = MStorage.GetQtyAvailable(0, mLocatorId, mProductId, mAttributeSetInstanceId, null);
                if (available is null)
                {
                    available = 0m;
                }
                var availableQty = available ?? 0m;
                if (availableQty == 0m)
                {
                    mTab.FireDataStatusEEvent("NoQtyAvailable", "0", false);
                }
                else if (availableQty < movementQty)
                {
                    mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                        availableQty.ToString(CultureInfo.InvariantCulture), false);
                }
            }
        }
        // End Armen
    }

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

}

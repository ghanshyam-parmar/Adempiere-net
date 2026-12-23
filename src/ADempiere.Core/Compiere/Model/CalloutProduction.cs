using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Production Callouts (Java <c>org.compiere.model.CalloutProduction</c>, 71 Java lines; Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the <c>product</c>
/// method named by the <c>M_ProductionPlan.M_Product_ID</c> column dispatches to <see cref="Product"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer M_Product_ID = (Integer) value</c> → <c>value as int?</c>: the Java cast NPEs on a null
/// value, while the Java guard already treats it as "nothing selected"; the port keeps the guard without the NPE (the
/// same substitution the ported <see cref="CalloutColumn"/> documents).</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls (the
/// same approach the ported <see cref="CalloutInOut"/>/<see cref="CalloutInvoice"/> take).</description></item>
/// <item><description><c>Env.getContextAsInt(...) == M_Product_ID.intValue()</c> compares the returned <c>int</c> with the
/// unboxed value unchanged.</description></item>
/// <item><description><c>MProduct.get(ctx, …)</c> → <see cref="MProduct.Get(IDictionary{string,object?},int)"/> (nullable);
/// the Java <c>product != null</c> guard is kept as-is. <c>product.getM_Locator_ID()</c> is the generated
/// <see cref="X_M_Product"/>.<c>M_Locator_ID</c> property.</description></item>
/// <item><description><c>mTab.setValue("M_AttributeSetInstance_ID", Integer.valueOf(...))</c> → the same <c>int</c> value;
/// <c>mTab.setValue("M_AttributeSetInstance_ID", null)</c> is kept unchanged.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutProduction : CalloutEngine
{
    /// <summary>
    /// Product modified - sets the attribute set instance and the locator (Java <c>product</c>).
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

        var product = MProduct.Get(ctx, productId);
        if (product is not null)
        {
            if (product.M_Locator_ID > 0)
            {
                mTab.SetValue("M_Locator_ID", product.M_Locator_ID);
            }
        }

        return "";
    } //  Product

}

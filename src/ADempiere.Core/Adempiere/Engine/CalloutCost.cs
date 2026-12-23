using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Cost Callout: validates the costing method of the account schema against the costing method of its cost type.
/// Line-for-line port of <c>org.adempiere.engine.CalloutCost</c> (56 Java lines); Java package
/// <c>org.adempiere.engine</c> → C# namespace <see cref="Adempiere.Engine"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>), whose
/// <see cref="CalloutEngine.Start"/> dispatches the <c>AD_Column.Callout</c> method name to
/// <see cref="ValidateCostingMethod"/> (Java <c>validateCostingMethod</c>; the port's member name is PascalCase and
/// <see cref="CalloutEngine.GetMethod"/> accepts both forms, as documented there).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?.</description></item>
/// <item><description><c>GridTabWrapper.create(mTab, I_C_AcctSchema.class)</c> → the ported interface-proxy helper
/// <see cref="GridTabWrapper.Create{T}(object?)"/> closed over <see cref="I_C_AcctSchema"/> (the C# runtime requires the
/// wrapped type to be an interface; see the <see cref="GridTabWrapper"/> remarks).</description></item>
/// <item><description><c>as.getM_CostType()</c>: the generated foreign-key navigation getter is not emitted by the C#
/// generator (only <c>M_CostType_ID</c>). The Java getter loads the referenced PO for that id through
/// <c>MTable.get(getCtx(), I_M_CostType.Table_Name).getPO(id, get_TrxName())</c>, where <c>getCtx()</c> is
/// <c>Env.getCtx()</c> and <c>get_TrxName()</c> is <see langword="null"/>; the port loads the same model through the
/// cached <see cref="MCostType.Get(IDictionary{string,object?},int)"/> (same global context, same null
/// transaction).</description></item>
/// <item><description><c>isCalloutActive()</c> → <see cref="CalloutEngine.IsCalloutActive()"/> (protected);
/// <c>mTab.fireDataStatusEEvent("", msg, false)</c> →
/// <see cref="GridTab.FireDataStatusEEvent(string,string,bool)"/>.</description></item>
/// <item><description>Java's <c>as.getCostingMethod().equals(...)</c> throws <c>NullPointerException</c> when the schema
/// has no costing method; the null-forgiving operator on <see cref="I_C_AcctSchema.CostingMethod"/> keeps that
/// behaviour (the callout engine converts the exception to the callout error message).</description></item>
/// </list>
/// </remarks>
public class CalloutCost : CalloutEngine
{
    /// <summary>
    /// Validate cost type with costing method (Java <c>validateCostingMethod</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string ValidateCostingMethod(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab,
        GridField gridField, object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var acctSchema = GridTabWrapper.Create<I_C_AcctSchema>(gridTab)!;
        var costType = MCostType.Get(Env.GetCtx(), acctSchema.M_CostType_ID);
        if (!acctSchema.CostingMethod!.Equals(costType.CostingMethod))
        {
            gridTab.FireDataStatusEEvent("",
                "The Costing method defined in Cost Type not match with the Costing Method defined in Account Schema",
                false);
        }

        return "";
    }
}

using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Sales Opportunity callout.
/// Line-for-line port of <c>org.compiere.model.CalloutOpportunity</c> (61 Java lines), Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends CalloutEngine</c>; the ported <see cref="CalloutEngine"/> is the base, so
/// the <c>salesStage</c> method recorded on <c>AD_Column.Callout</c> dispatches to <see cref="SalesStage"/> (Java
/// lowerCamelCase -> port PascalCase).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>int C_SalesStage_ID = (Integer) value</c> -> <c>value as int? ?? 0</c>; the Java body has
/// already proved <c>value != null</c>, and the non-null <c>?? 0</c> value replaces the unboxing without taking a
/// nullable <c>.Value</c>.</description></item>
/// <item><description><c>BigDecimal</c> -> <see cref="decimal"/>?; <c>DB.getSQLValueBD(null, sql, id)</c> ->
/// <see cref="DB.GetSQLValueBDEx"/> (the ported name) with the same null trxName and positional parameter. The Java
/// <c>probability != null</c> guard is kept as <c>is not null</c>, so the nullable value is never unboxed through
/// <c>.Value</c>.</description></item>
/// <item><description><c>mTab.setValue("Probability", probability)</c> is the ported
/// <see cref="GridTab.SetValue(string?, object?)"/> with the identical column name and value.</description></item>
/// </list>
/// </remarks>
public class CalloutOpportunity : CalloutEngine
{
    /// <summary>
    /// Update probability based on sales stage (Java <c>salesStage</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current window number.</param>
    /// <param name="mTab">model tab.</param>
    /// <param name="mField">model field.</param>
    /// <param name="value">the new value (the C_SalesStage_ID).</param>
    /// <returns>error message or <c>""</c>.</returns>
    public string SalesStage(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var cSalesStageId = value as int? ?? 0;

        var sql = "SELECT Probability FROM C_SalesStage WHERE C_SalesStage_ID = ?";
        var probability = DB.GetSQLValueBDEx(null, sql, cSalesStageId);
        if (probability is not null)
        {
            mTab.SetValue("Probability", probability);
        }

        return "";
    }

}   //  CalloutOpportunity

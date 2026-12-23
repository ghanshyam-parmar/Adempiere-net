using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// RMA Callouts.
/// Line-for-line port of <c>org.adempiere.model.CalloutRMA</c> (60 Java lines), Java package
/// <c>org.adempiere.model</c> -> C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends CalloutEngine</c>; the ported <see cref="CalloutEngine"/> is the base, so
/// the inherited <see cref="CalloutEngine.Start"/> dispatch resolves the <c>docType</c> method recorded on
/// <c>AD_Column.Callout</c> to <see cref="DocType"/> (Java lowerCamelCase -> port PascalCase).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer C_DocType_ID = (Integer) value</c> -> <c>as int?</c> plus the same null/zero guard;
/// the guarded body never takes a nullable <c>.Value</c>.</description></item>
/// <item><description><c>DB.getSQLValueString(null, sql, C_DocType_ID)</c> -> <see cref="DB.GetSQLValueStringEx"/>
/// with the same null trxName and positional parameter (the ported DB exposes only the <c>Ex</c> form).</description></item>
/// <item><description><c>"Y".equals(docSOTrx)</c> is kept as <c>"Y".Equals(docSOTrx)</c>; a NULL result is
/// <see langword="false"/>, exactly as in Java, and the boolean is written to the tab unchanged.</description></item>
/// </list>
/// </remarks>
public class CalloutRMA : CalloutEngine
{
    /// <summary>
    /// docType - set document properties based on document type (Java <c>docType</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current window number.</param>
    /// <param name="mTab">model tab.</param>
    /// <param name="mField">model field.</param>
    /// <param name="value">the new value (the C_DocType_ID).</param>
    /// <returns>error message or <c>""</c>.</returns>
    public string DocType(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cDocTypeId = value as int?;
        if (cDocTypeId is not { } docTypeId || docTypeId == 0)
        {
            return "";
        }

        var sql = "SELECT d.IsSoTrx "
            + "FROM C_DocType d WHERE C_DocType_ID=?";

        var docSOTrx = DB.GetSQLValueStringEx(null, sql, docTypeId);

        var isSOTrx = "Y".Equals(docSOTrx);

        mTab.SetValue("IsSOTrx", isSOTrx);

        return "";
    }
}

using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Model;

/// <summary>
/// Field definition model.
/// Port of <c>org.spin.model.MADFieldDefinition</c> (73 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.model</c> → C# namespace <see cref="Adempiere.Spin.Model"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; the generated base class <c>X_AD_FieldDefinition</c> →
/// <see cref="X_AD_FieldDefinition"/>; <c>java.util.ArrayList</c>/<c>List</c> → <see cref="List{T}"/>;
/// <c>Env.getCtx()</c> → <see cref="Env.GetCtx()"/>; <c>get_TrxName()</c> → <see cref="PO.Get_TrxName"/>;
/// <c>serialVersionUID</c> has no C# counterpart and is omitted.</para>
/// <para><c>getConditions()</c> keeps its Java name and maps <c>Query.setParameters/setOrderBy/list</c> to
/// <see cref="Query.SetParameters"/>/<see cref="Query.SetOrderBy"/>/<see cref="Query.List{T}"/> with the generic
/// argument supplied explicitly because the ported <c>Query</c> is generic only on the terminal call. The
/// <c>MADFieldCondition.COLUMNNAME_AD_FieldCondition_ID</c> constant is the inherited
/// <see cref="X_AD_FieldCondition.COLUMNNAME_AD_FieldCondition_ID"/> (static members are reachable through the
/// derived type name, exactly as in Java).</para>
/// <para><c>getGroupCondition()</c> is kept verbatim: it returns an empty list, the Java body being entirely
/// commented out.</para>
/// </remarks>
public class MADFieldDefinition : X_AD_FieldDefinition
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_FieldDefinition_ID">Field definition id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADFieldDefinition(IDictionary<string, object?> ctx, int AD_FieldDefinition_ID, string? trxName)
        : base(ctx, AD_FieldDefinition_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADFieldDefinition(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get the conditions of this definition.
    /// </summary>
    /// <returns>The field conditions, ordered by id.</returns>
    public List<MADFieldCondition> GetConditions()
    {
        List<MADFieldCondition> list = new Query(Env.GetCtx(), I_AD_FieldCondition.Table_Name,
                I_AD_FieldCondition.COLUMNNAME_AD_FieldDefinition_ID + "=?", Get_TrxName())
            .SetParameters(AD_FieldDefinition_ID)
            .SetOrderBy(MADFieldCondition.COLUMNNAME_AD_FieldCondition_ID)
            .List<MADFieldCondition>();
        return list;
    }

    /// <summary>
    /// Get the group condition (Java returns an empty list; the body is commented out in Java).
    /// </summary>
    /// <returns>An empty list.</returns>
    public List<string> GetGroupCondition()
    {
        var list = new List<string>();
        //  Display
        return list;
    }
}

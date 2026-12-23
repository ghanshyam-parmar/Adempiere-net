using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Commission group (groups commissions, which have lines).
/// Port of <c>org.compiere.model.MCommissionGroup</c> (92 lines).
/// </summary>
/// <remarks>
/// <para>Java -&gt; C# substitutions: <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.util.List</c> -&gt;
/// <see cref="List{T}"/>; <c>I_C_Commission.COLUMNNAME_*</c> is the generated
/// <see cref="X_C_Commission.COLUMNNAME_C_BPartner_ID"/>.</para>
/// </remarks>
public class MCommissionGroup : X_C_CommissionGroup
{
    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionGroupId">Commission group or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionGroup(IDictionary<string, object?> ctx, int cCommissionGroupId, string? trxName = null)
        : base(ctx, cCommissionGroupId, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionGroup(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Commission lines.</summary>
    private List<MCommission>? lines;

    /// <summary>Get the lines of the group.</summary>
    /// <param name="whereClause">Additional where clause, or <see langword="null"/>.</param>
    /// <returns>Active commissions of this group, ordered by business partner.</returns>
    public List<MCommission> GetLines(string? whereClause)
    {
        var whereClauseFinal = "C_CommissionGroup_ID=? ";
        if (whereClause is not null)
        {
            whereClauseFinal += whereClause;
        }

        return new Query(GetCtx(), X_C_Commission.Table_Name, whereClauseFinal, Get_TrxName())
            .SetParameters(C_CommissionGroup_ID)
            .SetOrderBy(X_C_Commission.COLUMNNAME_C_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .List<MCommission>();
    }

    /// <summary>Get the lines of the group, optionally reloading them.</summary>
    /// <param name="requery">Whether to reload.</param>
    /// <returns>The cached lines.</returns>
    public List<MCommission> GetLines(bool requery)
    {
        var linesLocal = lines;
        if (linesLocal is null || linesLocal.Count == 0 || requery)
        {
            linesLocal = GetLines(null);
            lines = linesLocal;
        }

        return linesLocal;
    }	//	getLines
}

using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// POS Terminal definition.
/// Line-for-line port of <c>org.compiere.model.MPOS</c> (176 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>Integer.valueOf</c> → the <see cref="int"/> cache key; the inherited Java <c>log</c> field → the private
/// <see cref="Log"/> logger (no instance logger on <see cref="PO"/>).</para>
/// <para>Generated-base substitution: <c>C_POS.IsModifyPrice</c> is a <c>"Y"</c>/<c>"N"</c> flag column in this port
/// (the generated property is <c>string?</c>), so the constructor writes <c>"N"</c> for Java's
/// <c>setIsModifyPrice(false)</c>. The generated <c>Name</c>, <c>C_BPartnerCashTrx_ID</c> and <c>AD_Org_ID</c>
/// properties are used unchanged.</para>
/// <para>Absent classes: none. <c>MCashBook</c>/<c>MWarehouse</c> are ported (<c>Compiere.Model</c>) and
/// <c>MBPartner</c> is ported (<c>Compiere.Model.Documents</c>), so <see cref="BeforeSave"/> and
/// <see cref="GetBPartner"/> use the real models. Java dereferences <c>MWarehouse.get(...)</c> without a null test (a
/// <c>NullPointerException</c> when the warehouse id is unknown); the port passes the nullable result through the
/// null-forgiving operator so the same failure surfaces. <c>MBPartner.getBPartnerCashTrx</c> is nullable in this port
/// (the same record load), so <see cref="m_template"/> and <see cref="GetBPartner"/> are nullable.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the commented-out constructor
/// setters (kept as comments). <c>toString()</c> returns <c>getName()</c>; C# <see cref="object.ToString"/> cannot
/// return <c>null</c>, so the port returns <c>Name ?? ""</c> (the substitution the sibling <c>MLot</c> documents for the
/// same Java pattern).</para>
/// <para>Callers that can now be rebased: the <c>X_C_POS</c> substitutions documented in <c>MBPartner</c>/
/// <c>MBPartner</c> tests can use <see cref="Get"/>/<see cref="GetAll"/>/<see cref="GetByOrganization"/> and
/// <see cref="GetBPartner"/> instead of constructing the generated row directly.</para>
/// </remarks>
public class MPOS : X_C_POS
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPOS));

    /// <summary>Get POS from Cache.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_POS_ID">id.</param>
    /// <returns>MPOS.</returns>
    public static MPOS Get(IDictionary<string, object?> ctx, int C_POS_ID)
    {
        var key = C_POS_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MPOS(ctx, C_POS_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Get POSes for passed argument.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="field">column.</param>
    /// <param name="id">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>list of POS.</returns>
    public static List<MPOS> GetAll(IDictionary<string, object?> ctx, string field, int id, string? trxName)
    {
        var whereClause = field + "=?";
        return new Query(ctx, Table_Name, whereClause, trxName)
            .SetParameters(id)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_Name)
            .List<MPOS>();
    }

    /// <summary>Get POSes of an organization.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="orgId">organization.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>list of POS.</returns>
    public static List<MPOS> GetByOrganization(IDictionary<string, object?> ctx, int orgId, string? trxName)
    {
        return new Query(ctx, Table_Name, "AD_Org_ID = ?", trxName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(orgId)
            .SetOrderBy(COLUMNNAME_Name)
            .List<MPOS>();
    }

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MPOS> s_cache = new("C_POS", 20);

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_POS_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MPOS(IDictionary<string, object?> ctx, int C_POS_ID, string? trxName)
        : base(ctx, C_POS_ID, trxName)
    {
        if (C_POS_ID == 0)
        {
            //	Name = null;
            //	SalesRep_ID = 0;
            //	C_CashBook_ID = 0;
            //	M_PriceList_ID = 0;
            IsModifyPrice = "N"; //	setIsModifyPrice (false)
            //	M_Warehouse_ID = 0;
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MPOS(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Cash Business Partner.</summary>
    private MBPartner? m_template;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Org Consistency
        if (newRecord
            || Is_ValueChanged(COLUMNNAME_C_CashBook_ID) || Is_ValueChanged(COLUMNNAME_M_Warehouse_ID))
        {
            var cb = MCashBook.Get(GetCtx(), C_CashBook_ID, Get_TrxName());
            if (cb.AD_Org_ID != AD_Org_ID)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@AD_Org_ID@: @C_CashBook_ID@"));
                return false;
            }

            var wh = MWarehouse.Get(GetCtx(), M_Warehouse_ID, Get_TrxName())!;
            if (wh.AD_Org_ID != AD_Org_ID)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@AD_Org_ID@: @M_Warehouse_ID@"));
                return false;
            }
        }

        return true;
    }

    /// <summary>Get default Cash BPartner.</summary>
    /// <returns>BPartner.</returns>
    public MBPartner? GetBPartner()
    {
        if (m_template is null)
        {
            if (C_BPartnerCashTrx_ID == 0)
            {
                m_template = MBPartner.GetBPartnerCashTrx(GetCtx(), AD_Client_ID);
            }
            else
            {
                m_template = new MBPartner(GetCtx(), C_BPartnerCashTrx_ID, Get_TrxName());
            }

            Log.Fine("getBPartner - " + m_template);
        }

        return m_template;
    }

    /// <inheritdoc />
    public override string ToString() => Name ?? ""; //	toString -> getName()
}

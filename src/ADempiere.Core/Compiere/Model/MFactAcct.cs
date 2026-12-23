using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Accounting fact (posting line) of a document.
/// Port of <c>org.compiere.model.MFactAcct</c>.
/// </summary>
public class MFactAcct : X_Fact_Acct
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MFactAcct));

    /// <summary>Deletes the facts of a document, swallowing the database error.</summary>
    public static int Delete(int adTableId, int recordId, string? trxName)
    {
        try
        {
            return DeleteEx(adTableId, recordId, trxName);
        }
        catch (DBException e)
        {
            s_log.Log(LogLevel.Severe, "failed: AD_Table_ID=" + adTableId + ", Record_ID" + recordId, e);
            return -1;
        }
    }

    /// <summary>Deletes the facts of a document.</summary>
    public static int DeleteEx(int adTableId, int recordId, string? trxName)
    {
        const string Sql = "DELETE Fact_Acct WHERE AD_Table_ID=? AND Record_ID=?";
        var no = DB.ExecuteUpdateEx(Sql, [adTableId, recordId], trxName);
        s_log.Fine("delete - AD_Table_ID=" + adTableId + ", Record_ID=" + recordId + " - #" + no);
        return no;
    }

    /// <summary>Loads a fact by ID.</summary>
    public MFactAcct(IDictionary<string, object?> ctx, int factAcctId, string? trxName = null)
        : base(ctx, factAcctId, trxName)
    {
    }

    /// <summary>Creates a fact from the current reader row.</summary>
    public MFactAcct(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MFactAcct[");
        sb.Append(GetID()).Append("-Acct=").Append(Account_ID)
            .Append(",Dr=").Append(AmtSourceDr).Append('|').Append(AmtAcctDr)
            .Append(",Cr=").Append(AmtSourceCr).Append('|').Append(AmtAcctCr)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>The account combination of this fact (created when missing).</summary>
    public MAccount? GetMAccount()
    {
        var acct = MAccount.Get(GetCtx(), AD_Client_ID, AD_Org_ID,
            C_AcctSchema_ID, Account_ID, C_SubAcct_ID,
            M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID,
            C_LocFrom_ID, C_LocTo_ID, C_SalesRegion_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            User1_ID, User2_ID, User3_ID, User4_ID,
            UserElement1_ID, UserElement2_ID, Get_TrxName());
        if (acct is not null && acct.GetID() == 0)
        {
            acct.SaveEx();
        }

        return acct;
    }
}

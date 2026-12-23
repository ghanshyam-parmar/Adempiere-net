using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Reset (delete) Allocations.
/// Port of <c>org.compiere.process.AllocationReset</c> (214 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>ProcessInfoParameter[]</c> loop → <see cref="ProcessInfoParameter"/>; Java's
/// <c>if (para[i].getParameter() == null) ; else if (…)</c> empty then-branch becomes an empty braced block (an empty
/// statement is CS0642). <c>"Y".equals(para[i].getParameter())</c> → <see cref="string.Equals(object?)"/>.</item>
/// <item><c>(Timestamp)para[i].getParameter()</c>/<c>getParameter_To()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp()"/>/<see cref="ProcessInfoParameter.GetParameterToAsTimestamp()"/>.</item>
/// <item><c>MAllocationHdr.Table_ID</c> → <see cref="X_C_AllocationHdr.Table_ID"/> (the generated table-id constant);
/// <c>getTable_ID()</c>/<c>getRecord_ID()</c> → <see cref="SvrProcess.GetTable_ID()"/>/<see cref="SvrProcess.GetRecord_ID()"/>.</item>
/// <item><c>Msg.parseTranslation(ctx, …)</c> → <see cref="Msg.ParseTranslation(IDictionary{string,object?}, string?)"/>;
/// <c>AdempiereUserError</c> → <see cref="AdempiereUserError"/>.</item>
/// <item><c>Trx.get(Trx.createTrxName(…), true)</c> → <see cref="Trx.Get(string, bool)"/> (nullable in the port, so the
/// field is assigned with the port's usual <c>?? throw new SystemException(…)</c> guard); <c>getTrxName()</c> →
/// <see cref="Trx.TrxName"/>; <c>commit()</c>/<c>rollback()</c>/<c>close()</c> → <see cref="Trx.Commit()"/>/
/// <see cref="Trx.Rollback()"/>/<see cref="Trx.Close()"/>.</item>
/// <item><c>MAllocationHdr.delete(boolean, String)</c> → the hereditary <see cref="PO.Delete(bool, string?)"/>: the port's
/// <see cref="MAllocationHdr"/> performs the Java override's work in its <c>beforeDelete()</c> hook (accounting delete,
/// deactivate, line delete), which the inherited delete invokes with the force flag. The header is constructed with the
/// transaction name, so its hooks run in the same transaction Java's override uses.</item>
/// <item><c>new MAllocationHdr(ctx, rs, trxName)</c> → the ported
/// <see cref="MAllocationHdr(IDictionary{string,object?}, System.Data.Common.DbDataReader, string?)"/> reader constructor;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>DB.prepareStatement(sql, trxName)</c> + conditional
/// <c>setInt/setTimestamp</c> calls → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with the
/// same positional values bound at prepare time.</item>
/// <item><c>Env.getAD_Client_ID(ctx)</c> → <see cref="Env.GetAD_Client_ID(IDictionary{string,object?})"/>.</item>
/// <item><c>catch (Exception e) { log.log(Level.SEVERE, sql, e); m_trx.rollback(); }</c> → the same, with
/// <see cref="LogLevel.Severe"/>; <c>DB.close(rs, pstmt)</c> is performed by the <c>using</c> declarations.</item>
/// <item><c>log.info/fine</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>.</item>
/// </list>
/// <para>Omitted Java members: the private <c>setBPartner()</c> helper. Its Java body consists of a commented-out SQL
/// block only (no executable statement), and the process never calls it, so there is nothing to port; the SQL sample is
/// preserved as a C# comment above the transaction helper below.</para>
/// </remarks>
public class AllocationReset : SvrProcess
{
    /// <summary>BP Group.</summary>
    private int p_C_BP_Group_ID;

    /// <summary>BPartner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>Date Acct From.</summary>
    private DateTime? p_DateAcct_From;

    /// <summary>Date Acct To.</summary>
    private DateTime? p_DateAcct_To;

    /// <summary>Allocation directly.</summary>
    private int p_C_AllocationHdr_ID;

    /// <summary>All Allocations.</summary>
    private bool p_AllAllocations;

    /// <summary>Transaction.</summary>
    private Trx m_trx = null!;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            log.Fine("prepare - " + para[i]);
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java's empty statement: a parameter without a value is ignored.
            }
            else if ("C_BP_Group_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BPartner_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if ("C_AllocationHdr_ID".Equals(name, StringComparison.Ordinal))
            {
                p_C_AllocationHdr_ID = para[i].GetParameterAsInt();
            }
            else if ("DateAcct".Equals(name, StringComparison.Ordinal))
            {
                p_DateAcct_From = para[i].GetParameterAsTimestamp();
                p_DateAcct_To = para[i].GetParameterToAsTimestamp();
            }
            else if ("AllAllocations".Equals(name, StringComparison.Ordinal))
            {
                p_AllAllocations = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        if (!p_AllAllocations && GetTable_ID() == X_C_AllocationHdr.Table_ID && GetRecord_ID() > 0)
        {
            p_C_AllocationHdr_ID = GetRecord_ID();
        }
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_BP_Group_ID=" + p_C_BP_Group_ID + ", C_BPartner_ID=" + p_C_BPartner_ID
            + ", DateAcct= " + p_DateAcct_From + " - " + p_DateAcct_To
            + ", C_AllocationHdr_ID=" + p_C_AllocationHdr_ID
            + ", AllAllocations=" + p_AllAllocations);

        if (p_C_AllocationHdr_ID == 0 && !p_AllAllocations)
        {
            throw new AdempiereUserError(Msg.ParseTranslation(GetCtx(), "@Mandatory@: @C_AllocationHdr_ID@"));
        }

        m_trx = Trx.Get(Trx.CreateTrxName("AllocReset"), true)
                ?? throw new SystemException("Cannot create transaction");
        var count = 0;

        if (p_C_AllocationHdr_ID != 0)
        {
            var hdr = new MAllocationHdr(GetCtx(), p_C_AllocationHdr_ID, m_trx.TrxName);
            if (Delete(hdr))
            {
                count++;
            }
            m_trx.Close();
            return "@Deleted@ #" + count;
        }

        //	Selection
        var sql = new StringBuilder("SELECT * FROM C_AllocationHdr ah "
            + "WHERE EXISTS (SELECT * FROM C_AllocationLine al "
                + "WHERE ah.C_AllocationHdr_ID=al.C_AllocationHdr_ID");
        if (p_C_BPartner_ID != 0)
        {
            sql.Append(" AND al.C_BPartner_ID=?");
        }
        else if (p_C_BP_Group_ID != 0)
        {
            sql.Append(" AND EXISTS (SELECT * FROM C_BPartner bp "
                    + "WHERE bp.C_BPartner_ID=al.C_BPartner_ID AND bp.C_BP_Group_ID=?)");
        }
        else
        {
            sql.Append(" AND AD_Client_ID=?");
        }
        if (p_DateAcct_From is not null)
        {
            sql.Append(" AND TRIM(ah.DateAcct) >= ?");
        }
        if (p_DateAcct_To is not null)
        {
            sql.Append(" AND TRIM(ah.DateAcct) <= ?");
        }
        //	Do not delete Cash Trx
        sql.Append(" AND al.C_CashLine_ID IS NULL)");
        //	Open Period
        sql.Append(" AND EXISTS (SELECT * FROM C_Period p"
            + " INNER JOIN C_PeriodControl pc ON (p.C_Period_ID=pc.C_Period_ID AND pc.DocBaseType='CMA') "
            + "WHERE ah.DateAcct BETWEEN p.StartDate AND p.EndDate)");
        //
        try
        {
            var parameters = new List<object?>();
            if (p_C_BPartner_ID != 0)
            {
                parameters.Add(p_C_BPartner_ID);
            }
            else if (p_C_BP_Group_ID != 0)
            {
                parameters.Add(p_C_BP_Group_ID);
            }
            else
            {
                parameters.Add(Env.GetAD_Client_ID(GetCtx()));
            }
            if (p_DateAcct_From is { } dateAcctFrom)
            {
                parameters.Add(dateAcctFrom);
            }
            if (p_DateAcct_To is { } dateAcctTo)
            {
                parameters.Add(dateAcctTo);
            }

            using var preparedStatement = DB.PrepareStatement(sql.ToString(), parameters, m_trx.TrxName);
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var hdr = new MAllocationHdr(GetCtx(), resultSet, m_trx.TrxName);
                if (Delete(hdr))
                {
                    count++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            m_trx.Rollback();
        }
        m_trx.Close();
        return "@Deleted@ #" + count;
    }	//	doIt

    /// <summary>
    /// Deletes an allocation header inside the reset transaction.
    /// </summary>
    /// <remarks>
    /// The Java <c>setBPartner()</c> helper is omitted: its body is the commented-out SQL below only and nothing calls
    /// it.
    /// <code>
    /// UPDATE C_AllocationLine al
    /// SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_Payment p WHERE al.C_Payment_ID=p.C_Payment_ID)
    /// WHERE C_BPartner_ID IS NULL AND C_Payment_ID IS NOT NULL;
    /// UPDATE C_AllocationLine al
    /// SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_Invoice i WHERE al.C_Invoice_ID=i.C_Invoice_ID)
    /// WHERE C_BPartner_ID IS NULL AND C_Invoice_ID IS NOT NULL;
    /// UPDATE C_AllocationLine al
    /// SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_Order o WHERE al.C_Order_ID=o.C_Order_ID)
    /// WHERE C_BPartner_ID IS NULL AND C_Order_ID IS NOT NULL;
    /// COMMIT
    /// </code>
    /// </remarks>
    /// <param name="hdr">Allocation header.</param>
    /// <returns>Whether the delete was committed.</returns>
    private bool Delete(MAllocationHdr hdr)
    {
        //	m_trx.start();
        var success = false;
        if (hdr.Delete(true, m_trx.TrxName))
        {
            log.Fine(hdr.ToString());
            success = true;
        }
        if (success)
        {
            success = m_trx.Commit();
        }
        else
        {
            m_trx.Rollback();
        }
        return success;
    }	//	delete

}	//	AllocationReset

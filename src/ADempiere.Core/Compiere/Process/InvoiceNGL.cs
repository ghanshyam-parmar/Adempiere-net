using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Invoice Not realized Gain &amp; Loss.
/// The actual data shown is T_InvoiceGL_v.
/// Port of <c>org.compiere.process.InvoiceNGL</c> (363 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>List&lt;X_T_InvoiceGL&gt;</c> → <see cref="List{T}"/>; <c>StringBuffer</c> →
/// <see cref="string"/> concatenation (the Java class uses plain <c>String</c> here).</para>
/// <para><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>;
/// <c>DB.TO_DATE(ts, true)</c> → <see cref="DB.To_Date(DateTime, bool)"/>; <c>DB.TO_STRING</c> is not used here.</para>
/// <para><c>CLogMgt.isLevelFiner()</c> is not ported: <see cref="CLogMgt"/> exposes <see cref="CLogMgt.IsLevelFinest"/>
/// only (see its remarks), while the same question - "is the configured level at most FINER?" - is exactly
/// <see cref="CLogMgt.IsEnabled(LogLevel)"/> with <see cref="LogLevel.Finer"/> (its contract is
/// <c>candidate &gt;= level</c>), so that call is used instead of changing the log level semantics.
/// <c>log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</para>
/// <para>The Java <c>ProcessInfoParameter</c> loop keeps its shape; the casts
/// <c>(String)para[i].getParameter()</c> become the ported <see cref="ProcessInfoParameter.GetParameterAsString"/>
/// (the substitution used by the ported import processes), and the timestamp cast becomes
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp"/>.</para>
/// <para>Substitutions for model members that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MJournal.setC_AcctSchema_ID(int)</c> is private in the ported <see cref="MJournal"/> (the generated C#
/// property is getter-only), so the same column is written with the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> - the convention already used by the ported
/// <c>Adempiere.Process.GenerateNotRealizedGainLoss</c>. <c>setC_Currency_ID</c>, <c>setC_ConversionType_ID</c>,
/// <c>setGL_Category_ID</c> and <c>setDescription</c> exist as generated properties and are used as properties.</item>
/// <item><c>MJournalLine.setAmtAcctDr</c>/<c>setAmtAcctCr</c> are getter-only in the ported generated class, so those
/// two columns are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> while <c>AmtSourceDr</c> /
/// <c>AmtSourceCr</c> are the generated settable properties (again the convention of
/// <c>GenerateNotRealizedGainLoss</c>).</item>
/// <item><c>MAcctSchemaDefault.get</c> returns <see langword="null"/> when the schema has no default accounts, where
/// Java dereferences the result; the port keeps the dereference point by throwing the same "not found" error as the
/// sibling <c>GenerateNotRealizedGainLoss</c> port.</item>
/// <item><c>MAccount.get(client, org, schema, ...)</c> and <c>MAccount.get(fa)</c> are nullable in the ported
/// <see cref="MAccount"/>; Java dereferences them, so the <c>!</c> keeps the NullPointerException at the same place.</item>
/// <item><c>MGLCategory.getDefaultSystem</c> never returns <see langword="null"/> (it creates the default system
/// category), so - exactly as in Java - the <c>if (cat == null)</c> fallback to the document type's GL category is
/// unreachable; it is kept because the Java code has it, and the ported <see cref="MGLCategory"/> value is declared
/// nullable so the branch stays meaningful to the compiler.</item>
/// <item><c>List.size()</c> → <see cref="List{T}.Count"/>; <c>signum() == 0</c> → comparison with <c>0m</c>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</item>
/// </list>
/// </remarks>
public class InvoiceNGL : SvrProcess
{
    /// <summary>Mandatory Acct Schema.</summary>
    private int p_C_AcctSchema_ID;

    /// <summary>Mandatory Conversion Type.</summary>
    private int p_C_ConversionTypeReval_ID;

    /// <summary>Revaluation Date.</summary>
    private DateTime? p_DateReval;

    /// <summary>Only AP/AR Transactions.</summary>
    private string? p_APAR = "A";

    /// <summary>Only AP.</summary>
    private const string ONLY_AP = "P";

    /// <summary>Only AR.</summary>
    private const string ONLY_AR = "R";

    /// <summary>Report all Currencies.</summary>
    private bool p_IsAllCurrencies;

    /// <summary>Optional Invoice Currency.</summary>
    private int p_C_Currency_ID;

    /// <summary>GL Document Type.</summary>
    private int p_C_DocTypeReval_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
                continue;
            }

            if (name == "C_AcctSchema_ID")
            {
                p_C_AcctSchema_ID = parameter.GetParameterAsInt();
            }
            else if (name == "C_ConversionTypeReval_ID")
            {
                p_C_ConversionTypeReval_ID = parameter.GetParameterAsInt();
            }
            else if (name == "DateReval")
            {
                p_DateReval = parameter.GetParameterAsTimestamp();
            }
            else if (name == "APAR")
            {
                p_APAR = parameter.GetParameterAsString();
            }
            else if (name == "IsAllCurrencies")
            {
                p_IsAllCurrencies = "Y" == parameter.GetParameterAsString();
            }
            else if (name == "C_Currency_ID")
            {
                p_C_Currency_ID = parameter.GetParameterAsInt();
            }
            else if (name == "C_DocTypeReval_ID")
            {
                p_C_DocTypeReval_ID = parameter.GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        if (p_IsAllCurrencies)
        {
            p_C_Currency_ID = 0;
        }

        log.Info("C_AcctSchema_ID=" + p_C_AcctSchema_ID
                                    + ",C_ConversionTypeReval_ID=" + p_C_ConversionTypeReval_ID
                                    + ",DateReval=" + p_DateReval
                                    + ", APAR=" + p_APAR
                                    + ", IsAllCurrencies=" + p_IsAllCurrencies
                                    + ",C_Currency_ID=" + p_C_Currency_ID
                                    + ", C_DocType_ID=" + p_C_DocTypeReval_ID);

        //	Parameter
        if (p_DateReval is null)
        {
            p_DateReval = DateTime.Now;
        }

        //  Java uses p_DateReval (just assigned above) in the SQL below; the non-null local keeps that contract.
        var dateReval = p_DateReval.GetValueOrDefault();

        //	Delete - just to be sure
        var sql = "DELETE T_InvoiceGL WHERE AD_PInstance_ID=" + GetAD_PInstance_ID();
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Info("Deleted #" + no);
        }

        //	Insert Trx
        var dateStr = DB.To_Date(dateReval, true);
        sql = "INSERT INTO T_InvoiceGL (t_invoicegl_id , AD_Client_ID, AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
              + " AD_PInstance_ID, C_Invoice_ID, GrandTotal, OpenAmt, "
              + " Fact_Acct_ID, AmtSourceBalance, AmtAcctBalance, "
              + " AmtRevalDr, AmtRevalCr, C_DocTypeReval_ID, IsAllCurrencies, "
              + " DateReval, C_ConversionTypeReval_ID, AmtRevalDrDiff, AmtRevalCrDiff, APAR, UUID) "
              //	--
              + "SELECT nextidfunc(1144,'Y') ,i.AD_Client_ID, i.AD_Org_ID, i.IsActive, i.Created,i.CreatedBy, i.Updated,i.UpdatedBy,"
              + GetAD_PInstance_ID() + ", i.C_Invoice_ID, i.GrandTotal, invoiceOpen(i.C_Invoice_ID, 0), "
              + " fa.Fact_Acct_ID, fa.AmtSourceDr-fa.AmtSourceCr, fa.AmtAcctDr-fa.AmtAcctCr, "
              //	AmtRevalDr, AmtRevalCr,
              + " currencyConvert(fa.AmtSourceDr, i.C_Currency_ID, a.C_Currency_ID, " + dateStr + ", "
              + p_C_ConversionTypeReval_ID + ", i.AD_Client_ID, i.AD_Org_ID),"
              + " currencyConvert(fa.AmtSourceCr, i.C_Currency_ID, a.C_Currency_ID, " + dateStr + ", "
              + p_C_ConversionTypeReval_ID + ", i.AD_Client_ID, i.AD_Org_ID),"
              + (p_C_DocTypeReval_ID == 0 ? "NULL" : p_C_DocTypeReval_ID.ToString()) + ", "
              + (p_IsAllCurrencies ? "'Y'," : "'N',")
              + dateStr + ", " + p_C_ConversionTypeReval_ID + ", 0, 0, '" + p_APAR + "', getUUID() "
              //
              + "FROM C_Invoice_v i"
              + " INNER JOIN Fact_Acct fa ON (fa.AD_Table_ID=318 AND fa.Record_ID=i.C_Invoice_ID"
              + " AND (i.GrandTotal=fa.AmtSourceDr OR i.GrandTotal=fa.AmtSourceCr))"
              + " INNER JOIN C_AcctSchema a ON (fa.C_AcctSchema_ID=a.C_AcctSchema_ID) "
              + "WHERE i.IsPaid='N'"
              + " AND EXISTS (SELECT * FROM C_ElementValue ev "
              + "WHERE ev.C_ElementValue_ID=fa.Account_ID AND (ev.AccountType='A' OR ev.AccountType='L'))"
              + " AND fa.C_AcctSchema_ID=" + p_C_AcctSchema_ID;
        if (!p_IsAllCurrencies)
        {
            sql += " AND i.C_Currency_ID<>a.C_Currency_ID";
        }

        if (ONLY_AR == p_APAR)
        {
            sql += " AND i.IsSOTrx='Y'";
        }
        else if (ONLY_AP == p_APAR)
        {
            sql += " AND i.IsSOTrx='N'";
        }

        if (!p_IsAllCurrencies && p_C_Currency_ID != 0)
        {
            sql += " AND i.C_Currency_ID=" + p_C_Currency_ID;
        }

        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Inserted #" + no);
        }
        else if (CLogMgt.IsEnabled(LogLevel.Finer))
        {
            log.Warning("Inserted #" + no + " - " + sql);
        }
        else
        {
            log.Warning("Inserted #" + no);
        }

        //	Calculate Difference
        sql = "UPDATE T_InvoiceGL gl "
              + "SET (AmtRevalDrDiff,AmtRevalCrDiff)="
              + "(SELECT gl.AmtRevalDr-fa.AmtAcctDr, gl.AmtRevalCr-fa.AmtAcctCr "
              + "FROM Fact_Acct fa "
              + "WHERE gl.Fact_Acct_ID=fa.Fact_Acct_ID) "
              + "WHERE AD_PInstance_ID=" + GetAD_PInstance_ID();
        var noT = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (noT > 0)
        {
            log.Config("Difference #" + noT);
        }

        //	Percentage
        sql = "UPDATE T_InvoiceGL SET Percent = 100 "
              + "WHERE GrandTotal=OpenAmt AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Info("Not Paid #" + no);
        }

        sql = "UPDATE T_InvoiceGL SET Percent = ROUND(OpenAmt*100/GrandTotal,6) "
              + "WHERE GrandTotal<>OpenAmt AND GrandTotal <> 0 AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Info("Partial Paid #" + no);
        }

        sql = "UPDATE T_InvoiceGL SET AmtRevalDr = AmtRevalDr * Percent/100,"
              + " AmtRevalCr = AmtRevalCr * Percent/100,"
              + " AmtRevalDrDiff = AmtRevalDrDiff * Percent/100,"
              + " AmtRevalCrDiff = AmtRevalCrDiff * Percent/100 "
              + "WHERE Percent <> 100 AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Config("Partial Calc #" + no);
        }

        //	Create Document
        var info = "";
        if (p_C_DocTypeReval_ID != 0)
        {
            if (p_C_Currency_ID != 0)
            {
                log.Warning("Can create Journal only for all currencies");
            }
            else
            {
                info = CreateGLJournal();
            }
        }

        return "#" + noT + info;
    }	//	doIt

    /// <summary>
    /// Create GL Journal.
    /// </summary>
    /// <returns>document info.</returns>
    private string CreateGLJournal()
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query
        const string whereClause = "AD_PInstance_ID=?";
        List<X_T_InvoiceGL> list = new Query(GetCtx(), X_T_InvoiceGL.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetAD_PInstance_ID())
            .SetOrderBy("AD_Org_ID")
            .List<X_T_InvoiceGL>();
        //FR: [ 2214883 ] Remove SQL code and Replace for Query

        if (list.Count == 0)
        {
            return " - No Records found";
        }

        //
        var acctSchema = MAcctSchema.Get(GetCtx(), p_C_AcctSchema_ID);
        var asDefaultAccts = MAcctSchemaDefault.Get(GetCtx(), p_C_AcctSchema_ID)
                             ?? throw new AdempiereException("@C_AcctSchema_Default@ @NotFound@");
        MGLCategory? cat = MGLCategory.GetDefaultSystem(GetCtx());
        if (cat is null)
        {
            var docType = MDocType.Get(GetCtx(), p_C_DocTypeReval_ID);
            cat = MGLCategory.Get(GetCtx(), docType.GL_Category_ID);
        }

        //
        var batch = new MJournalBatch(GetCtx(), 0, Get_TrxName());
        batch.Description = GetName();
        batch.C_DocType_ID = p_C_DocTypeReval_ID;
        batch.DateDoc = DateTime.Now;
        batch.SetDateAcct(p_DateReval);
        batch.C_Currency_ID = acctSchema.C_Currency_ID;
        if (!batch.Save())
        {
            return " - Could not create Batch";
        }

        //
        MJournal? journal = null;
        var drTotal = 0m;
        var crTotal = 0m;
        var AD_Org_ID = 0;
        for (var i = 0; i < list.Count; i++)
        {
            var gl = list[i];
            if ((gl.AmtRevalDrDiff ?? 0m) == 0m && (gl.AmtRevalCrDiff ?? 0m) == 0m)
            {
                continue;
            }

            var invoice = new MInvoice(GetCtx(), gl.C_Invoice_ID, null);
            if (invoice.C_Currency_ID == acctSchema.C_Currency_ID)
            {
                continue;
            }

            //
            if (journal is null)
            {
                journal = new MJournal(batch);
                //  The ported MJournal keeps its C_AcctSchema_ID setter private; see the type remarks.
                journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_AcctSchema_ID, acctSchema.C_AcctSchema_ID);
                journal.C_Currency_ID = acctSchema.C_Currency_ID;
                journal.C_ConversionType_ID = p_C_ConversionTypeReval_ID;
                var org = MOrg.Get(GetCtx(), gl.AD_Org_ID);
                journal.Description = GetName() + " - " + org.Name;
                journal.GL_Category_ID = cat.GL_Category_ID;
                if (!journal.Save())
                {
                    return " - Could not create Journal";
                }
            }

            //
            var line = new MJournalLine(journal);
            line.Line = (i + 1) * 10;
            line.Description = invoice.GetSummary();
            //
            var fa = new MFactAcct(GetCtx(), gl.Fact_Acct_ID, null);
            line.SetC_ValidCombination_ID(MAccount.Get(fa)!);
            var dr = gl.AmtRevalDrDiff ?? 0m;
            var cr = gl.AmtRevalCrDiff ?? 0m;
            drTotal += dr;
            crTotal += cr;
            line.AmtSourceDr = dr;
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, dr);
            line.AmtSourceCr = cr;
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, cr);
            line.SaveEx();
            //
            if (AD_Org_ID == 0)		//	invoice org id
            {
                AD_Org_ID = gl.AD_Org_ID;
            }

            //	Change in Org
            if (AD_Org_ID != gl.AD_Org_ID)
            {
                CreateBalancing(asDefaultAccts, journal, drTotal, crTotal, AD_Org_ID, (i + 1) * 10);
                //
                AD_Org_ID = gl.AD_Org_ID;
                drTotal = 0m;
                crTotal = 0m;
                journal = null;
            }
        }

        CreateBalancing(asDefaultAccts, journal, drTotal, crTotal, AD_Org_ID, (list.Count + 1) * 10);

        return " - " + batch.GetDocumentNo() + " #" + list.Count;
    }	//	createGLJournal

    /// <summary>
    /// Create Balancing Entry.
    /// </summary>
    /// <param name="acctSchemaDefault">acct schema default accounts.</param>
    /// <param name="journal">journal.</param>
    /// <param name="debitTotal">dr.</param>
    /// <param name="creditTotal">cr.</param>
    /// <param name="orgId">org.</param>
    /// <param name="lineNo">base line no.</param>
    private void CreateBalancing(MAcctSchemaDefault acctSchemaDefault, MJournal? journal,
        decimal debitTotal, decimal creditTotal, int orgId, int lineNo)
    {
        if (journal is null)
        {
            throw new ArgumentException("Jornal is null");
        }

        //		CR Entry = Gain
        if (debitTotal != 0m)
        {
            var line = new MJournalLine(journal);
            line.Line = lineNo + 1;
            var baseAccount = MAccount.GetValidCombination(GetCtx(), acctSchemaDefault.UnrealizedGain_Acct,
                Get_TrxName());
            var acct = MAccount.Get(GetCtx(), acctSchemaDefault.AD_Client_ID, orgId,
                acctSchemaDefault.C_AcctSchema_ID, baseAccount.Account_ID, baseAccount.C_SubAcct_ID,
                baseAccount.M_Product_ID, baseAccount.C_BPartner_ID, baseAccount.AD_OrgTrx_ID,
                baseAccount.C_LocFrom_ID, baseAccount.C_LocTo_ID, baseAccount.C_SalesRegion_ID,
                baseAccount.C_Project_ID, baseAccount.C_Campaign_ID, baseAccount.C_Activity_ID,
                baseAccount.User1_ID, baseAccount.User2_ID, baseAccount.User3_ID, baseAccount.User4_ID,
                baseAccount.UserElement1_ID, baseAccount.UserElement2_ID, Get_TrxName())!;
            line.Description = Msg.GetElement(GetCtx(), "UnrealizedGain_Acct");
            line.SetC_ValidCombination_ID(acct.C_ValidCombination_ID);
            line.AmtSourceCr = debitTotal;
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, debitTotal);
            line.SaveEx();
        }

        //	DR Entry = Loss
        if (creditTotal != 0m)
        {
            var line = new MJournalLine(journal);
            line.Line = lineNo + 2;
            var baseAccount = MAccount.GetValidCombination(GetCtx(), acctSchemaDefault.UnrealizedLoss_Acct,
                Get_TrxName());
            var acct = MAccount.Get(GetCtx(), acctSchemaDefault.AD_Client_ID, orgId,
                acctSchemaDefault.C_AcctSchema_ID, baseAccount.Account_ID, baseAccount.C_SubAcct_ID,
                baseAccount.M_Product_ID, baseAccount.C_BPartner_ID, baseAccount.AD_OrgTrx_ID,
                baseAccount.C_LocFrom_ID, baseAccount.C_LocTo_ID, baseAccount.C_SalesRegion_ID,
                baseAccount.C_Project_ID, baseAccount.C_Campaign_ID, baseAccount.C_Activity_ID,
                baseAccount.User1_ID, baseAccount.User2_ID, baseAccount.User3_ID, baseAccount.User4_ID,
                baseAccount.UserElement1_ID, baseAccount.UserElement2_ID, Get_TrxName())!;
            line.Description = Msg.GetElement(GetCtx(), "UnrealizedLoss_Acct");
            line.SetC_ValidCombination_ID(acct.C_ValidCombination_ID);
            line.AmtSourceDr = creditTotal;
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, creditTotal);
            line.SaveEx();
        }
    }	//	createBalancing
}	//	InvoiceNGL

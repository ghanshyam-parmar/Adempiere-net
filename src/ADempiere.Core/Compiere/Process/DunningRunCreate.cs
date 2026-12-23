using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Dunning Run Entries/Lines.
/// Port of <c>org.compiere.process.DunningRunCreate</c> (527 lines) and of its generated parent
/// <c>org.compiere.process.DunningRunCreateAbstract</c> (217 lines).
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>SQLException</c> catches → <see cref="Exception"/> (no checked
/// exceptions); <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>DunningRunCreateAbstract</c> is not ported. Its generated parameter names/constants and getters/setters
/// are reduced to the private fields read by <see cref="Prepare"/> (only the getters are used by this process), and
/// the parameter names are inlined as literals. The generated process id/value/name accessors are unused by the
/// process and are therefore not carried (unused members).</item>
/// <item><c>MDunningRun</c> is not ported. The run is a generated <see cref="X_C_DunningRun"/>; the Java constructor
/// defaults (<c>DunningDate=now</c>, <c>Processed=false</c> when ID is 0) are reproduced in
/// <see cref="NewDunningRun"/>. Columns the generated class emits getter-only (<c>C_Dunning_ID</c>,
/// <c>C_DunningLevel_ID</c>, <c>AD_Org_ID</c>) are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>
/// (the public equivalent of Java's <c>set_Value</c>). <c>getLevels()</c> → <see cref="GetLevels"/>,
/// <c>getEntries(boolean)</c>/<c>getEntries(boolean, boolean)</c> → <see cref="GetEntries"/>, <c>getEntry(...)</c> →
/// <see cref="GetEntry"/>, <c>deleteEntries(boolean)</c> → <see cref="DeleteEntries"/>. Java's in-object caches for
/// levels/entries are not reproduced: the queries are re-run, which is what Java's <c>requery=true</c> path does.</item>
/// <item><c>MDunningRunEntry</c> is not ported. The entry is a generated <see cref="X_C_DunningRunEntry"/>; the Java
/// constructor defaults (<c>Amt=0</c>, <c>Qty=0</c>, <c>Processed=false</c>, client/org and run from the parent) are
/// reproduced in <see cref="NewDunningRunEntry"/>, and <c>setBPartner(MBPartner, boolean)</c> is reproduced in
/// <see cref="SetEntryBPartner"/> (same location/user selection; the no-address failure is raised as described in
/// the exception note below).
/// <c>hasInvoices()</c> → <see cref="HasInvoices"/>; <c>getLines(boolean)</c> → <see cref="GetLines"/>. The Java
/// <c>beforeSave</c> hook (marking lines processed, credit stop / payment term on the partner) only runs when the
/// entry is saved with <c>Processed='Y'</c>, which this process never does, so it is not reproduced.</item>
/// <item><c>MDunningRunLine</c> is not ported. The line is a generated <see cref="X_C_DunningRunLine"/>; the Java
/// constructor defaults are reproduced in <see cref="NewDunningRunLine"/>; <c>setInvoice(int,...)</c>,
/// <c>setPayment(...)</c> and <c>setFee(...)</c> become <see cref="SetLineInvoice"/>,
/// <see cref="SetLinePayment"/> and <see cref="SetLineFee"/>; the Java <c>beforeSave</c> body is reproduced in
/// <see cref="BeforeSaveDunningRunLine"/> and the <c>afterSave</c>/<c>afterDelete</c> entry roll-up
/// (<c>updateEntry</c>) in <see cref="UpdateDunningRunEntry"/>, which <see cref="SaveDunningRunLine"/> runs after the
/// save exactly where Java's hook runs. The <c>Processed</c> branch of <c>beforeSave</c> (collection status on the
/// invoice) is not reproduced for the same reason as the entry hook: this process saves unprocessed lines only.
/// The Java lazily-cached <c>currencyFromId</c>/<c>currencyToId</c> fields are re-derived from the saved line
/// (<see cref="GetCurrencyFrom"/>/<see cref="GetCurrencyTo"/>) instead of being kept on the object.</item>
/// <item><c>MBPartner</c>/<c>MBPartnerLocation</c> are not ported: <see cref="X_C_BPartner"/> and
/// <see cref="X_C_BPartner_Location"/> are used. <c>MBPartner.get(ctx, C_BPartner_ID)</c> is reproduced by
/// <see cref="GetPartnerName"/> with the same where clause (<c>C_BPartner_ID=? AND AD_Client_ID=?</c>);
/// <c>getLocations(false)</c> is reproduced by <see cref="GetPartnerLocations"/>
/// (<c>C_BPartner_ID=? AND IsActive='Y' ORDER BY C_BPartner_Location_ID</c>, the Java query verbatim).</item>
/// <item><c>BPartnerNoAddressException</c> takes an <c>I_C_BPartner</c>, which the generated
/// <see cref="X_C_BPartner"/> does not implement, so the no-address failure is raised as an
/// <see cref="AdempiereException"/> with the <c>@BPartnerNoAddress@</c> message code (the convention already used by
/// the ported <c>MOrder</c>/<c>MInvoice</c>); the two Java <c>catch (BPartnerNoAddressException)</c> blocks
/// consequently catch <see cref="AdempiereException"/>.</item>
/// <item><c>MConversionRate</c> is on disk (in <c>Compiere.Model.Cost</c>) and is used unchanged by the line setters
/// and by <see cref="BeforeSaveDunningRunLine"/>.</item>
/// <item><c>MInvoice</c>/<c>MPayment</c> are on disk; <c>MInvoice.get(ctx, id).getDocumentInfo()</c> and
/// <c>new MPayment(ctx, id, null).getDocumentInfo()</c> are the ported members.</item>
/// <item><c>ModelValidationEngine</c> is not involved here; <c>I_C_Dunning</c> is only used for its table name.</item>
/// </list>
/// </para>
/// </remarks>
public class DunningRunCreate : SvrProcess
{
    /// <summary>Number of entries created.</summary>
    private int entries;

    /// <summary>Parameter value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter value for Include Disputed.</summary>
    private bool isIncludeInDispute;

    /// <summary>Parameter value for Only Sales Invoices.</summary>
    private bool isOnlySOTrx;

    /// <summary>Parameter value for Default Sales Rep.</summary>
    private int salesRepId;

    /// <summary>Parameter value for Dunning Currency.</summary>
    private int currencyId;

    /// <summary>Parameter value for Include All Currencies.</summary>
    private bool isAllCurrencies;

    /// <summary>Parameter value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter value for Dunning Date.</summary>
    private DateTime? dunningDate;

    /// <summary>Parameter value for Dunning.</summary>
    private int dunningId;

    /// <summary>Parameter value for Dunning Level.</summary>
    private int dunningLevelId;

    /// <summary>
    /// Prepare - the body of <c>DunningRunCreateAbstract.prepare()</c>.
    /// </summary>
    protected override void Prepare()
    {
        orgId = GetParameterAsInt("AD_Org_ID");
        isIncludeInDispute = GetParameterAsBoolean("IncludeInDispute");
        isOnlySOTrx = GetParameterAsBoolean("OnlySOTrx");
        salesRepId = GetParameterAsInt("SalesRep_ID");
        currencyId = GetParameterAsInt("C_Currency_ID");
        isAllCurrencies = GetParameterAsBoolean("IsAllCurrencies");
        bPartnerId = GetParameterAsInt("C_BPartner_ID");
        bPGroupId = GetParameterAsInt("C_BP_Group_ID");
        dunningDate = GetParameterAsTimestamp("DunningDate");
        dunningId = GetParameterAsInt("C_Dunning_ID");
        dunningLevelId = GetParameterAsInt("C_DunningLevel_ID");
    }

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_DunningRun_ID=" + GetRecord_ID()
                 + ", Dispute=" + isIncludeInDispute
                 + ", C_BP_Group_ID=" + bPGroupId
                 + ", C_BPartner_ID=" + bPartnerId);
        if (GetRecord_ID() != 0)
        {
            var dunningRun = new X_C_DunningRun(GetCtx(), GetRecord_ID(), Get_TrxName());
            ProcessDunningRun(new MDunning(GetCtx(), dunningId, Get_TrxName()), dunningRun);
        }
        else
        {
            if (dunningId != 0)
            {
                var dunningRun = NewDunningRun();
                ProcessDunningRun(new MDunning(GetCtx(), dunningId, Get_TrxName()), dunningRun);
            }
            else
            {
                foreach (var dunning in new Query(
                             GetCtx(),
                             I_C_Dunning.Table_Name,
                             null,
                             Get_TrxName())
                         .SetOnlyActiveRecords(true)
                         .SetClient_ID()
                         .List<MDunning>())
                {
                    ProcessDunningRun(dunning, NewDunningRun());
                }
            }
        }

        //	
        return "@C_DunningRunEntry_ID@ #" + entries;
    }   //	doIt

    /// <summary>
    /// Process dunning run.
    /// </summary>
    /// <param name="dunning">Dunning configuration.</param>
    /// <param name="dunningRun">Dunning run.</param>
    private void ProcessDunningRun(MDunning dunning, X_C_DunningRun dunningRun)
    {
        if (dunningRun.C_DunningRun_ID == 0)
        {
            //	Set Date
            if (dunningDate is null)
            {
                dunningRun.DunningDate = DateTime.Now;
            }
        }

        //	set dunning
        if (dunning.C_Dunning_ID != 0)
        {
            dunningRun.Set_ValueOfColumn(X_C_DunningRun.COLUMNNAME_C_Dunning_ID, dunning.C_Dunning_ID);
        }

        //	set dunning level
        if (dunningLevelId != 0)
        {
            dunningRun.Set_ValueOfColumn(X_C_DunningRun.COLUMNNAME_C_DunningLevel_ID, dunningLevelId);
            if (dunning.C_Dunning_ID == 0)
            {
                var level = new MDunningLevel(GetCtx(), dunningLevelId, Get_TrxName());
                dunningRun.Set_ValueOfColumn(X_C_DunningRun.COLUMNNAME_C_Dunning_ID, level.C_Dunning_ID);
            }
        }

        //	set dunning date
        if (dunningDate is not null)
        {
            dunningRun.DunningDate = dunningDate;
        }

        //	Set org
        if (orgId != 0)
        {
            dunningRun.Set_ValueOfColumn(X_C_DunningRun.COLUMNNAME_AD_Org_ID, orgId);
        }

        //	Save if exists changes
        dunningRun.SaveEx();
        DeleteEntries(dunningRun, true);
        //
        foreach (var level in GetLevels(dunningRun))
        {
            AddInvoices(dunningRun, level);
            if (level.IsIncludePayments == "Y")
            {
                AddPayments(dunningRun, level);
            }

            //	
            if (level.ChargeFee == "Y")
            {
                AddFees(dunningRun, level);
            }

            // we need to check whether this is a statement or not and some other rules
            CheckDunningEntry(dunningRun, level);
        }

        var localEntries = DB.GetSQLValue(Get_TrxName(),
            "SELECT COUNT(*) FROM C_DunningRunEntry WHERE C_DunningRun_ID=?", dunningRun.C_DunningRun_ID);

        entries += localEntries;
        AddLog("@C_DunningRunEntry_ID@ #" + localEntries);
    }

    /**************************************************************************
     * 	Add Invoices to Run
     *  @param level  the Dunning level
     *  @return no of invoices
     */
    private int AddInvoices(X_C_DunningRun run, MDunningLevel level)
    {
        var count = 0;
        var sql = new StringBuilder("SELECT i.C_Invoice_ID, i.C_Currency_ID,"
                                    + " i.GrandTotal*i.MultiplierAP,"
                                    + " invoiceOpen(i.C_Invoice_ID,i.C_InvoicePaySchedule_ID)*MultiplierAP,"
                                    + " COALESCE(daysBetween(?,ips.DueDate),paymentTermDueDays(i.C_PaymentTerm_ID,i.DateInvoiced,?))," // ##1/2
                                    + " i.IsInDispute, i.C_BPartner_ID, i.C_InvoicePaySchedule_ID, i.C_Order_ID "
                                    + "FROM C_Invoice_v i "
                                    + " LEFT OUTER JOIN C_InvoicePaySchedule ips ON (i.C_InvoicePaySchedule_ID=ips.C_InvoicePaySchedule_ID) "
                                    + "WHERE i.IsPaid='N' AND i.AD_Client_ID=?"	//	##3
                                    + " AND i.DocStatus IN ('CO','CL')"
                                    + " AND (i.DunningGrace IS NULL OR i.DunningGrace<?) "
                                    //	Only BP(Group) with Dunning defined
                                    + " AND EXISTS (SELECT 1 FROM C_DunningLevel dl "
                                    + "WHERE dl.C_DunningLevel_ID=?"	//	##4
                                    + " AND dl.C_Dunning_ID IN "
                                    + "(SELECT COALESCE(bp.C_Dunning_ID, bpg.C_Dunning_ID) "
                                    + "FROM C_BPartner bp"
                                    + " INNER JOIN C_BP_Group bpg ON (bp.C_BP_Group_ID=bpg.C_BP_Group_ID) "
                                    + "WHERE i.C_BPartner_ID=bp.C_BPartner_ID" +
                                    " AND (bp.DunningGrace IS NULL OR bp.DunningGrace<?)))");
        if (bPartnerId != 0)
        {
            sql.Append(" AND i.C_BPartner_ID=?");	//	##5
        }
        else if (bPGroupId != 0)
        {
            sql.Append(" AND EXISTS (SELECT * FROM C_BPartner bp "
                       + "WHERE i.C_BPartner_ID=bp.C_BPartner_ID AND bp.C_BP_Group_ID=?)");	//	##5
        }

        if (isOnlySOTrx)
        {
            sql.Append(" AND i.IsSOTrx='Y'");
        }

        if (!isAllCurrencies)
        {
            sql.Append(" AND i.C_Currency_ID=").Append(currencyId);
        }

        if (orgId != 0)
        {
            sql.Append(" AND i.AD_Org_ID=").Append(orgId);
        }

        // if sequentially we must check for other levels with smaller days for
        // which this invoice is not yet included!
        if (level.GetParent().CreateLevelsSequentially == "Y")
        {
            // Build a list of all topmost Dunning Levels
            var sqlAppend = new StringBuilder();
            foreach (var element in level.GetPreviousLevels() ?? new List<MDunningLevel>())
            {
                sqlAppend.Append(" AND EXISTS(SELECT 1 FROM C_DunningRunLine dl ")
                    .Append("				WHERE dl.C_Invoice_ID = i.C_Invoice_ID ")
                    .Append("				AND EXISTS(SELECT 1 FROM C_DunningRunEntry de ")
                    .Append("				WHERE de.C_DunningRunEntry_ID = dl.C_DunningRunEntry_ID ")
                    .Append("				AND EXISTS(SELECT 1 FROM C_DunningRunEntry dee ")
                    .Append("							WHERE dee.C_DunningRun_ID = de.C_DunningRun_ID ")
                    .Append("							AND dee.C_DunningLevel_ID=").Append(element.C_DunningLevel_ID).Append(")) ")
                    .Append("	AND dl.Processed <> 'N')");
            }

            sql.Append(sqlAppend);
        }

        var daysAfterDue = level.DaysAfterDue ?? 0m;
        var daysBetweenDunning = level.DaysBetweenDunning;

        try
        {
            var parameters = new List<object?>
            {
                run.DunningDate,
                run.DunningDate,
                run.AD_Client_ID,
                run.DunningDate,
                level.C_DunningLevel_ID,
                run.DunningDate
            };
            if (bPartnerId != 0)
            {
                parameters.Add(bPartnerId);
            }
            else if (bPGroupId != 0)
            {
                parameters.Add(bPGroupId);
            }

            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var invoiceId = ReadInt(rs, 0);
                var foundCurrencyId = ReadInt(rs, 1);
                var grandTotal = ReadDecimal(rs, 2);
                var open = ReadDecimal(rs, 3);
                var daysDue = ReadInt(rs, 4);
                var isInDispute = ReadString(rs, 5) == "Y";
                var foundBPartnerId = ReadInt(rs, 6);
                var invoicePayScheduleId = ReadInt(rs, 7);
                var orderId = ReadInt(rs, 8);
                log.Fine("DaysAfterDue: " + (int)daysAfterDue + " isShowAllDue: " + level.IsShowAllDue);
                log.Fine("C_Invoice_ID - DaysDue - GrandTotal: " + invoiceId + " - " + daysDue + " - " + grandTotal);
                log.Fine("C_InvoicePaySchedule_ID: " + invoicePayScheduleId);
                //
                // Check for Dispute
                if (!isIncludeInDispute && isInDispute)
                {
                    continue;
                }

                // Check the day again based on rulesets
                if (daysDue > 0 && daysDue < (int)daysAfterDue && level.IsShowAllDue != "Y")
                {
                    continue;
                }

                // Check for an open amount
                if ((open ?? 0m) == 0m)
                {
                    continue;
                }

                //
                var timesDunned = 0;
                var daysAfterLast = 0;
                if (level.IsRange == "Y")
                {
                    //	if it don't have days from to
                    if (level.DaysFrom == 0 && level.DaysTo == 0 && level.IsShowAllDue != "Y")
                    {
                        continue;
                    }

                    //	Days due are < that Days due from
                    if (daysDue < level.DaysFrom && level.IsShowAllDue != "Y")
                    {
                        continue;
                    }

                    //	Days due are > that days to
                    if (daysDue > level.DaysTo && level.DaysTo != 0 && level.IsShowAllDue != "Y")
                    {
                        continue;
                    }
                }
                else
                {
                    var values = GetDunningTime(run.C_DunningRun_ID, invoiceId);
                    timesDunned = values[0];
                    daysAfterLast = values[1];
                    // Ensure that Daysbetween Dunning is enforced
                    // Ensure Not ShowAllDue and Not ShowNotDue is selected
                    // PROBLEM: If you have ShowAll activated then DaysBetweenDunning is not working, because we don't know whether
                    //          there is something which we really must Dunn.
                    if (daysBetweenDunning != 0 && timesDunned > 0 && daysAfterLast < daysBetweenDunning
                        && level.IsShowAllDue != "Y" && level.IsShowNotDue != "Y")
                    {
                        continue;
                    }

                    // We don't want to show non due documents
                    if (daysDue < 0 && level.IsShowNotDue != "Y")
                    {
                        continue;
                    }

                    // We will minus the timesDunned if this is the DaysBetweenDunning is not fullfilled.
                    // Remember in checkup later we must reset them!
                    // See also checkDunningEntry()
                    if (daysAfterLast < daysBetweenDunning)
                    {
                        timesDunned = timesDunned * -1;
                    }
                }

                //
                if (CreateInvoiceLine(run, invoiceId, invoicePayScheduleId, foundCurrencyId, grandTotal, open,
                        daysDue, isInDispute, foundBPartnerId,
                        timesDunned, daysAfterLast, level.C_DunningLevel_ID, orderId))
                {
                    count++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "addInvoices", e);
            GetProcessInfo().AddLog(GetProcessInfo().GetAD_PInstance_ID(), null, null, e.Message);
        }

        return count;
    }   //	addInvoices

    /// <summary>
    /// Get from dunning time.
    /// </summary>
    /// <param name="dunningRunId">Dunning run.</param>
    /// <param name="invoiceId">Invoice.</param>
    /// <returns>count and days between.</returns>
    private int[] GetDunningTime(int dunningRunId, int invoiceId)
    {
        var values = new int[] { 0, 0 };
        // ensure that we do only dunn what's not yet dunned, so we lookup the max of last Dunn Date which was processed
        const string sql = "SELECT COUNT(*), COALESCE(DAYSBETWEEN(MAX(dr2.DunningDate), MAX(dr.DunningDate)),0)"
                           + "FROM C_DunningRun dr2, C_DunningRun dr"
                           + " INNER JOIN C_DunningRunEntry dre ON (dr.C_DunningRun_ID=dre.C_DunningRun_ID)"
                           + " INNER JOIN C_DunningRunLine drl ON (dre.C_DunningRunEntry_ID=drl.C_DunningRunEntry_ID) "
                           + "WHERE dr2.C_DunningRun_ID=? AND drl.C_Invoice_ID=?"; // ##1 ##2
        using (var pstmt = DB.PrepareStatement(sql, new object?[] { dunningRunId, invoiceId }, Get_TrxName()))
        using (var rs = pstmt.ExecuteReader())
        {
            if (rs.Read())
            {
                values[0] = ReadInt(rs, 0);
                values[1] = ReadInt(rs, 1);
            }
        }

        //	
        return values;
    }

    /// <summary>
    /// Create Invoice Line.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="invoicePayScheduleId">Invoice pay schedule.</param>
    /// <param name="currencyId">Currency of the invoice.</param>
    /// <param name="grandTotal">Grand total.</param>
    /// <param name="open">Open amount.</param>
    /// <param name="daysDue">Days due.</param>
    /// <param name="isInDispute">Disputed.</param>
    /// <param name="bPartnerId">Business partner.</param>
    /// <param name="timesDunned">Times dunned.</param>
    /// <param name="daysAfterLast">Days after last dunning.</param>
    /// <param name="dunningLevelId">Dunning level.</param>
    /// <param name="orderId">Order reference.</param>
    /// <returns>Whether the line was created.</returns>
    private bool CreateInvoiceLine(X_C_DunningRun run, int invoiceId, int invoicePayScheduleId, int currencyId,
        decimal? grandTotal, decimal? open,
        int daysDue, bool isInDispute,
        int bPartnerId, int timesDunned, int daysAfterLast, int dunningLevelId, int orderId)
    {
        X_C_DunningRunEntry entry;
        try
        {
            entry = GetEntry(run, bPartnerId, currencyId, salesRepId, dunningLevelId);
        }
        catch (AdempiereException)
        {
            //	Java catches BPartnerNoAddressException; the port raises that condition as an AdempiereException
            //	because the exception type requires I_C_BPartner (see the type remarks).
            var msg = "@Skip@ @C_Invoice_ID@ " + MInvoice.get(GetCtx(), invoiceId).GetDocumentInfo()
                                                       + ", @C_BPartner_ID@ " + GetPartnerName(bPartnerId)
                                                       + " @No@ @IsActive@ @C_BPartner_Location_ID@";
            GetProcessInfo().AddLog(GetProcessInfo().GetAD_PInstance_ID(), null, null, msg);
            return false;
        }

        if (entry.GetID() == 0)
        {
            entry.SaveEx();
        }

        //
        var line = NewDunningRunLine(entry);
        SetLineInvoice(line, invoiceId, currencyId, grandTotal, open,
            0m, daysDue, isInDispute, timesDunned,
            daysAfterLast, orderId);
        line.C_InvoicePaySchedule_ID = invoicePayScheduleId;
        if (orderId != 0)
        {
            line.C_Order_ID = orderId;
        }

        SaveDunningRunLine(line);
        return true;
    }   //	createInvoiceLine

    /**************************************************************************
     * 	Add Payments to Run
     *  @param level  the Dunning level
     *	@return no of payments
     */
    private int AddPayments(X_C_DunningRun run, MDunningLevel level)
    {
        var sql = new StringBuilder("SELECT p.C_Payment_ID, p.C_Currency_ID, p.PayAmt,"
                                    + " paymentAvailable(p.C_Payment_ID), p.C_BPartner_ID, p.C_Order_ID "
                                    + "FROM C_Payment_v p "
                                    + "WHERE AD_Client_ID=?"	//	##1
                                    + " AND IsAllocated='N' AND C_BPartner_ID IS NOT NULL"
                                    + " AND C_Charge_ID IS NULL"
                                    + " AND DocStatus IN ('CO','CL')"
                                    //	Only BP(Group) with Dunning defined
                                    + " AND EXISTS (SELECT 1 FROM C_DunningLevel dl "
                                    + "WHERE dl.C_DunningLevel_ID=?"	//	//	##2
                                    + " AND dl.C_Dunning_ID IN "
                                    + "(SELECT COALESCE(bp.C_Dunning_ID, bpg.C_Dunning_ID) "
                                    + "FROM C_BPartner bp"
                                    + " INNER JOIN C_BP_Group bpg ON (bp.C_BP_Group_ID=bpg.C_BP_Group_ID) "
                                    + "WHERE p.C_BPartner_ID=bp.C_BPartner_ID))");
        if (bPartnerId != 0)
        {
            sql.Append(" AND C_BPartner_ID=?");	//	##3
        }
        else if (bPGroupId != 0)
        {
            sql.Append(" AND EXISTS (SELECT * FROM C_BPartner bp "
                       + "WHERE p.C_BPartner_ID=bp.C_BPartner_ID AND bp.C_BP_Group_ID=?)");	//	##3
        }

        // If it is not a statement we will add lines only if InvoiceLines exists,
        // because we do not want to dunn for money we owe the customer!
        if (level.IsStatement != "Y")
        {
            sql.Append(" AND C_BPartner_ID IN (SELECT C_BPartner_ID FROM C_DunningRunEntry WHERE C_DunningRun_ID=")
                .Append(run.C_DunningRun_ID).Append(')');
        }

        // show only receipts / if only Sales
        if (isOnlySOTrx)
        {
            sql.Append(" AND IsReceipt='Y'");
        }

        if (orgId != 0)
        {
            sql.Append(" AND p.AD_Org_ID=").Append(orgId);
        }

        var count = 0;
        try
        {
            var parameters = new List<object?> { GetAD_Client_ID(), level.C_DunningLevel_ID };
            if (bPartnerId != 0)
            {
                parameters.Add(bPartnerId);
            }
            else if (bPGroupId != 0)
            {
                parameters.Add(bPGroupId);
            }

            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var paymentId = ReadInt(rs, 0);
                var foundCurrencyId = ReadInt(rs, 1);
                var payAmt = ReadDecimal(rs, 2) ?? 0m;
                var openAmt = ReadDecimal(rs, 3) ?? 0m;
                var foundBPartnerId = ReadInt(rs, 4);
                var orderId = ReadInt(rs, 5);
                //
                if (openAmt == 0m)
                {
                    continue;
                }

                //
                if (CreatePaymentLine(run, paymentId, foundCurrencyId, -payAmt, -openAmt,
                        foundBPartnerId, level.C_DunningLevel_ID, orderId))
                {
                    count++;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            GetProcessInfo().AddLog(GetProcessInfo().GetAD_PInstance_ID(), null, null, e.Message);
        }

        return count;
    }   //	addPayments

    /// <summary>
    /// Create Payment Line.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="paymentId">Payment.</param>
    /// <param name="currencyId">Currency of the payment.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="openAmt">Open amount.</param>
    /// <param name="bPartnerId">Business partner.</param>
    /// <param name="dunningLevelId">Dunning level.</param>
    /// <param name="orderId">Order reference.</param>
    /// <returns>Whether the line was created.</returns>
    private bool CreatePaymentLine(X_C_DunningRun run, int paymentId, int currencyId,
        decimal? payAmt, decimal? openAmt, int bPartnerId, int dunningLevelId, int orderId)
    {
        X_C_DunningRunEntry entry;
        try
        {
            entry = GetEntry(run, bPartnerId, currencyId, salesRepId, dunningLevelId);
        }
        catch (AdempiereException)
        {
            //	Java catches BPartnerNoAddressException; the port raises that condition as an AdempiereException
            //	because the exception type requires I_C_BPartner (see the type remarks).
            var payment = new MPayment(GetCtx(), paymentId, null);
            var msg = "@Skip@ @C_Payment_ID@ " + payment.GetDocumentInfo()
                                                 + ", @C_BPartner_ID@ " + GetPartnerName(bPartnerId)
                                                 + " @No@ @IsActive@ @C_BPartner_Location_ID@";
            GetProcessInfo().AddLog(GetProcessInfo().GetAD_PInstance_ID(), null, null, msg);
            return false;
        }

        if (entry.GetID() == 0)
        {
            entry.SaveEx();
        }

        //
        var line = NewDunningRunLine(entry);
        SetLinePayment(line, paymentId, currencyId, payAmt, openAmt, orderId);
        SaveDunningRunLine(line);
        return true;
    }   //	createPaymentLine

    /// <summary>
    /// Add Fees for every line.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="level">Dunning level.</param>
    private void AddFees(X_C_DunningRun run, MDunningLevel level)
    {
        // Only add a fee if it contains InvoiceLines and is not a statement
        var onlyInvoices = level.IsStatement == "Y";
        var runEntries = GetEntries(run, onlyInvoices);
        foreach (var entry in runEntries)
        {
            if (level.IsShowAllDue == "Y" && level.IsShowNotDue == "Y" && (entry.Amt ?? 0m) < 0m)
            {
                // showing all the invoices and the amount of the entry is negative - don't generate a fee
                continue;
            }

            var line = NewDunningRunLine(entry);
            SetLineFee(line, currencyId, level.FeeAmt);
            SaveDunningRunLine(line);
            entry.Qty = (entry.Qty ?? 0m) - 1m;
        }
    }   //	addFees

    /// <summary>
    /// Check the dunning run.
    /// 1) Check for following Rule: ShowAll should produce only a record if at least one new line is found.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="level">Dunning level.</param>
    private void CheckDunningEntry(X_C_DunningRun run, MDunningLevel level)
    {
        // Check rule 1)
        if (level.IsShowAllDue != "Y")
        {
            return;
        }

        foreach (var entry in GetEntries(run, false))
        {
            // We start with saying we delete this entry as long as we don't find something new
            var entryDelete = true;
            foreach (var line in GetLines(entry, true))
            {
                if (line.TimesDunned < 0)
                {
                    // We clean up the *-1 from line 255
                    line.TimesDunned = line.TimesDunned * -1;
                    SaveDunningRunLine(line);
                }
                else
                {
                    // We found something new, so we would not save anything...
                    entryDelete = false;
                }
            }

            if (entryDelete)
            {
                entry.Delete(false);
            }
        }
    }   //	checkDunningEntry

    /// <summary>
    /// Creates a run with the defaults of <c>MDunningRun(ctx, 0, trxName)</c>.
    /// </summary>
    /// <returns>The new run, unsaved.</returns>
    private X_C_DunningRun NewDunningRun()
    {
        var run = new X_C_DunningRun(GetCtx(), 0, Get_TrxName());
        //	setC_DunningLevel_ID (0);
        run.DunningDate = DateTime.Now;
        run.Processed = "N";   //	setProcessed (false)
        return run;
    }

    /// <summary>
    /// Reads the levels of the run with the queries of <c>MDunningRun.getLevels()</c>.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <returns>The active levels, ordered by <c>DaysAfterDue DESC, C_DunningLevel_ID</c>.</returns>
    private List<MDunningLevel> GetLevels(X_C_DunningRun run)
    {
        if (run.C_DunningLevel_ID > 0)
        {
            // just one level
            return new Query(
                    GetCtx(),
                    I_C_DunningLevel.Table_Name,
                    "C_Dunning_ID=? AND C_DunningLevel_ID=?",
                    Get_TrxName())
                .SetOnlyActiveRecords(true)
                .SetParameters(run.C_Dunning_ID, run.C_DunningLevel_ID)
                .SetOrderBy("DaysAfterDue DESC, C_DunningLevel_ID")
                .List<MDunningLevel>();
        }

        // all levels of the dun
        return new Query(
                GetCtx(),
                I_C_DunningLevel.Table_Name,
                "C_Dunning_ID=?",
                Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(run.C_Dunning_ID)
            .SetOrderBy("DaysAfterDue DESC, C_DunningLevel_ID")
            .List<MDunningLevel>();
    }

    /// <summary>
    /// Reads the entries with the query of <c>MDunningRun.getEntries(boolean, boolean)</c>.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="onlyInvoices">Only entries that have invoice lines.</param>
    /// <returns>The active entries.</returns>
    private List<X_C_DunningRunEntry> GetEntries(X_C_DunningRun run, bool onlyInvoices)
    {
        //	Search Dunning Run Entry
        var runEntries = new Query(
                GetCtx(),
                I_C_DunningRunEntry.Table_Name,
                "C_DunningRun_ID=?",
                Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(run.C_DunningRun_ID)
            .SetOrderBy("C_DunningLevel_ID, C_DunningRunEntry_ID")
            .List<X_C_DunningRunEntry>();
        if (!onlyInvoices)
        {
            return runEntries;
        }

        var filtered = new List<X_C_DunningRunEntry>();
        foreach (var entry in runEntries)
        {
            if (HasInvoices(entry))
            {
                filtered.Add(entry);
            }
        }

        return filtered;
    }   //	getEntries

    /// <summary>
    /// Deletes all entries with the semantics of <c>MDunningRun.deleteEntries(boolean)</c>.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="force">Delete also processed records.</param>
    /// <returns>Whether no entries are left.</returns>
    private bool DeleteEntries(X_C_DunningRun run, bool force)
    {
        foreach (var entry in GetEntries(run, false))
        {
            entry.DeleteEx(force, Get_TrxName());
        }

        var ok = GetEntries(run, false).Count == 0;
        return ok;
    }   //	deleteEntries

    /// <summary>
    /// Get/Create Entry for BPartner with the semantics of <c>MDunningRun.getEntry(...)</c>.
    /// </summary>
    /// <param name="run">Dunning run.</param>
    /// <param name="bPartnerId">Business partner.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="salesRepIdValue">Sales rep.</param>
    /// <param name="dunningLevelIdValue">Dunning level.</param>
    /// <returns>The existing or new entry.</returns>
    /// <exception cref="AdempiereException">The partner has no location (Java <c>BPartnerNoAddressException</c>; see the type remarks).</exception>
    private X_C_DunningRunEntry GetEntry(X_C_DunningRun run, int bPartnerId, int currencyId,
        int salesRepIdValue, int dunningLevelIdValue)
    {
        // TODO: Related BP
        var bPartnerRelatedId = bPartnerId;
        //
        foreach (var entry in GetEntries(run, false))
        {
            if (entry.C_BPartner_ID == bPartnerRelatedId
                && entry.C_DunningLevel_ID == dunningLevelIdValue)
            {
                return entry;
            }
        }

        //	New Entry
        var runEntry = NewDunningRunEntry(run);
        var bp = new X_C_BPartner(GetCtx(), bPartnerRelatedId, Get_TrxName());
        SetEntryBPartner(runEntry, bp, true);	//	AR hardcoded
        //
        if (runEntry.SalesRep_ID == 0)
        {
            runEntry.SalesRep_ID = salesRepIdValue;
        }

        runEntry.C_Currency_ID = currencyId;
        runEntry.Set_ValueOfColumn(X_C_DunningRunEntry.COLUMNNAME_C_DunningLevel_ID, dunningLevelIdValue);
        //
        return runEntry;
    }   //	getEntry

    /// <summary>
    /// Creates an entry with the defaults of <c>MDunningRunEntry(MDunningRun)</c>.
    /// </summary>
    /// <param name="parent">Parent run.</param>
    /// <returns>The new entry, unsaved.</returns>
    private X_C_DunningRunEntry NewDunningRunEntry(X_C_DunningRun parent)
    {
        var entry = new X_C_DunningRunEntry(GetCtx(), 0, parent.Get_TrxName());
        entry.SetClientOrg(parent);
        entry.Set_ValueOfColumn(X_C_DunningRunEntry.COLUMNNAME_C_DunningRun_ID, parent.C_DunningRun_ID);
        entry.Amt = 0m;
        entry.Qty = 0m;
        entry.Processed = "N";   //	setProcessed (false)
        return entry;
    }

    /// <summary>
    /// Sets the business partner of an entry with the semantics of <c>MDunningRunEntry.setBPartner(...)</c>.
    /// </summary>
    /// <param name="entry">Entry.</param>
    /// <param name="bp">Business partner.</param>
    /// <param name="isSOTrxValue">Sales transaction.</param>
    /// <exception cref="AdempiereException">The partner has no location (Java <c>BPartnerNoAddressException</c>; see the type remarks).</exception>
    private void SetEntryBPartner(X_C_DunningRunEntry entry, X_C_BPartner bp, bool isSOTrxValue)
    {
        entry.C_BPartner_ID = bp.C_BPartner_ID;
        var locations = GetPartnerLocations(bp.C_BPartner_ID);
        //	Location
        if (locations.Count == 1)
        {
            entry.C_BPartner_Location_ID = locations[0].C_BPartner_Location_ID;
        }
        else
        {
            X_C_BPartner_Location? firstActive = null;
            X_C_BPartner_Location? firstBillTo = null;
            foreach (var location in locations)
            {
                if (location.IsActive != "Y")
                {
                    continue;
                }

                firstActive ??= location;
                if ((location.IsPayFrom == "Y" && isSOTrxValue)
                    || (location.IsRemitTo == "Y" && !isSOTrxValue))
                {
                    entry.C_BPartner_Location_ID = location.C_BPartner_Location_ID;
                    break;
                }

                if (firstBillTo is null && location.IsBillTo == "Y")
                {
                    firstBillTo = location;
                }
            }

            // If IsPayFrom or isRemitTo is not found among the BP Locations, check IsBillTo
            // if that isn't available, we should use any active location
            if (entry.C_BPartner_Location_ID == 0)
            {
                if (firstBillTo is not null)
                {
                    entry.C_BPartner_Location_ID = firstBillTo.C_BPartner_Location_ID;
                }
                else if (firstActive is not null)
                {
                    var msg = "@C_BPartner_ID@ " + bp.Name;
                    if (isSOTrxValue)
                    {
                        msg += " @No@ @IsPayFrom@";
                    }
                    else
                    {
                        msg += " @No@ @IsRemitTo@";
                    }

                    msg += " & @IsBillTo@";
                    log.Info(msg);
                    entry.C_BPartner_Location_ID = firstActive.C_BPartner_Location_ID;
                }
            }
        }

        if (entry.C_BPartner_Location_ID == 0)
        {
            //	Java throws BPartnerNoAddressException; that class takes I_C_BPartner, which the generated row does
            //	not implement, so the same message code is raised as an AdempiereException (the convention already
            //	used by the ported MOrder/MInvoice).
            throw new AdempiereException("@BPartnerNoAddress@ - " + bp.Value + "_" + bp.Name);
        }

        //	User with location
        var users = MUser.GetOfBPartner(GetCtx(), bp.C_BPartner_ID, Get_TrxName());
        if (users.Length == 1)
        {
            entry.AD_User_ID = users[0].AD_User_ID;
        }
        else
        {
            foreach (var user in users)
            {
                if (user.C_BPartner_Location_ID == entry.C_BPartner_Location_ID)
                {
                    entry.AD_User_ID = user.AD_User_ID;
                    break;
                }
            }
        }

        //
        var bpSalesRepId = bp.SalesRep_ID;
        if (bpSalesRepId != 0)
        {
            entry.SalesRep_ID = bpSalesRepId;
        }
    }   //	setBPartner

    /// <summary>
    /// Reads the locations with the query of <c>MBPartner.getLocations(false)</c>.
    /// </summary>
    /// <param name="bPartnerId">Business partner.</param>
    /// <returns>The active locations, ordered by <c>C_BPartner_Location_ID</c>.</returns>
    private List<X_C_BPartner_Location> GetPartnerLocations(int bPartnerId)
        => new Query(GetCtx(), I_C_BPartner_Location.Table_Name,
                "C_BPartner_ID=? AND IsActive='Y'", Get_TrxName())
            .SetParameters(bPartnerId)
            .SetOrderBy("C_BPartner_Location_ID")
            .List<X_C_BPartner_Location>();

    /// <summary>
    /// Reads the partner name with the query of <c>MBPartner.get(ctx, C_BPartner_ID)</c>.
    /// </summary>
    /// <param name="bPartnerId">Business partner.</param>
    /// <returns>The name, or <see langword="null"/> when the partner does not exist.</returns>
    private string? GetPartnerName(int bPartnerId)
        => new Query(GetCtx(), I_C_BPartner.Table_Name, "C_BPartner_ID=? AND AD_Client_ID=?", null)
            .SetParameters(bPartnerId, Env.GetAD_Client_ID(GetCtx()))
            .First<X_C_BPartner>()?.Name;

    /// <summary>
    /// Whether the entry has invoice lines (<c>MDunningRunEntry.hasInvoices()</c>).
    /// </summary>
    /// <param name="entry">Entry.</param>
    /// <returns>Whether at least one line has an invoice.</returns>
    private bool HasInvoices(X_C_DunningRunEntry entry)
    {
        const string sql = "SELECT COUNT(*) FROM C_DunningRunLine WHERE C_DunningRunEntry_ID=? AND C_Invoice_ID IS NOT NULL";
        return DB.GetSQLValue(Get_TrxName(), sql, entry.C_DunningRunEntry_ID) > 0;
    }   //	hasInvoices

    /// <summary>
    /// Reads the lines of an entry with the query of <c>MDunningRunEntry.getLines(boolean)</c>.
    /// </summary>
    /// <param name="entry">Entry.</param>
    /// <param name="onlyInvoices">Only lines with invoices.</param>
    /// <returns>The active lines.</returns>
    private List<X_C_DunningRunLine> GetLines(X_C_DunningRunEntry entry, bool onlyInvoices)
    {
        var whereClause = "C_DunningRunEntry_ID=?";
        if (onlyInvoices)
        {
            whereClause += " AND C_Invoice_ID IS NOT NULL";
        }

        //	
        return new Query(
                GetCtx(),
                I_C_DunningRunLine.Table_Name,
                whereClause,
                Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(entry.C_DunningRunEntry_ID)
            .List<X_C_DunningRunLine>();
    }   //	getLines

    /// <summary>
    /// Creates a line with the defaults of <c>MDunningRunLine(MDunningRunEntry)</c>.
    /// </summary>
    /// <param name="parent">Parent entry.</param>
    /// <returns>The new line, unsaved.</returns>
    private X_C_DunningRunLine NewDunningRunLine(X_C_DunningRunEntry parent)
    {
        var line = new X_C_DunningRunLine(GetCtx(), 0, parent.Get_TrxName());
        line.SetClientOrg(parent);
        line.Set_ValueOfColumn(X_C_DunningRunLine.COLUMNNAME_C_DunningRunEntry_ID, parent.C_DunningRunEntry_ID);
        //
        line.Amt = 0m;
        line.OpenAmt = 0m;
        line.ConvertedAmt = 0m;
        line.FeeAmt = 0m;
        line.InterestAmt = 0m;
        line.TotalAmt = 0m;
        line.DaysDue = 0;
        line.TimesDunned = 0;
        line.IsInDispute = "N";   //	setIsInDispute (false)
        line.Processed = "N";     //	setProcessed (false)
        return line;
    }

    /// <summary>
    /// Reproduces <c>MDunningRunLine.setInvoice(int, int, BigDecimal, BigDecimal, BigDecimal, int, boolean, int, int, int)</c>.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="currencyId">Currency of the invoice.</param>
    /// <param name="grandTotal">Grand total.</param>
    /// <param name="open">Open amount.</param>
    /// <param name="feeAmount">Fee amount.</param>
    /// <param name="daysDue">Days due.</param>
    /// <param name="isInDispute">Disputed.</param>
    /// <param name="timesDunned">Times dunned.</param>
    /// <param name="daysAfterLast">Days after last (not used by Java).</param>
    /// <param name="orderId">Order reference.</param>
    private void SetLineInvoice(X_C_DunningRunLine line, int invoiceId, int currencyId,
        decimal? grandTotal, decimal? open,
        decimal? feeAmount,
        int daysDue, bool isInDispute,
        int timesDunned, int daysAfterLast, int orderId)
    {
        line.C_Invoice_ID = invoiceId;
        line.Amt = grandTotal;
        line.OpenAmt = open;
        line.FeeAmt = feeAmount;
        line.ConvertedAmt = MConversionRate.Convert(GetCtx(), line.OpenAmt,
            currencyId, GetCurrencyTo(line), line.GetAD_Client_ID(), line.GetAD_Org_ID());
        line.IsInDispute = isInDispute ? "Y" : "N";
        line.DaysDue = daysDue;
        line.TimesDunned = timesDunned;
        if (orderId != 0)
        {
            line.C_Order_ID = orderId;
        }
    }   //	setInvoice

    /// <summary>
    /// Reproduces <c>MDunningRunLine.setPayment(int, int, BigDecimal, BigDecimal, int)</c>.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <param name="paymentId">Payment.</param>
    /// <param name="currencyId">Currency of the payment.</param>
    /// <param name="payAmt">Payment amount.</param>
    /// <param name="openAmt">Open amount.</param>
    /// <param name="orderId">Order reference.</param>
    private void SetLinePayment(X_C_DunningRunLine line, int paymentId, int currencyId,
        decimal? payAmt, decimal? openAmt, int orderId)
    {
        line.C_Payment_ID = paymentId;
        line.Amt = payAmt;
        line.OpenAmt = openAmt;
        line.ConvertedAmt = MConversionRate.Convert(GetCtx(), line.OpenAmt,
            currencyId, GetCurrencyTo(line), GetRunDate(line), 0,
            line.GetAD_Client_ID(), line.GetAD_Org_ID());
        //	Set Order
        if (orderId != 0)
        {
            line.C_Order_ID = orderId;
        }
    }   //	setPayment

    /// <summary>
    /// Reproduces <c>MDunningRunLine.setFee(int, BigDecimal)</c>.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <param name="c_Currency_ID">Currency of the fee.</param>
    /// <param name="feeAmount">Fee amount.</param>
    private void SetLineFee(X_C_DunningRunLine line, int c_Currency_ID, decimal? feeAmount)
    {
        line.Amt = feeAmount;
        line.OpenAmt = feeAmount;
        line.FeeAmt = feeAmount;
        line.ConvertedAmt = MConversionRate.Convert(GetCtx(), line.OpenAmt,
            c_Currency_ID, GetCurrencyTo(line), line.GetAD_Client_ID(), line.GetAD_Org_ID());
    }   //	setFee

    /// <summary>
    /// Reproduces the lazy <c>MDunningRunLine.getC_CurrencyTo_ID()</c> (currency of the parent entry).
    /// </summary>
    /// <param name="line">Line.</param>
    /// <returns>The currency to convert to.</returns>
    private int GetCurrencyTo(X_C_DunningRunLine line)
        => line.C_DunningRunEntry_ID == 0
            ? 0
            : new X_C_DunningRunEntry(GetCtx(), line.C_DunningRunEntry_ID, Get_TrxName()).C_Currency_ID;

    /// <summary>
    /// Reproduces the lazy <c>MDunningRunLine.getC_CurrencyFrom_ID()</c> (invoice or payment currency).
    /// </summary>
    /// <param name="line">Line.</param>
    /// <returns>The currency to convert from.</returns>
    private int GetCurrencyFrom(X_C_DunningRunLine line)
    {
        if (line.C_Invoice_ID != 0)
        {
            return MInvoice.get(GetCtx(), line.C_Invoice_ID).C_Currency_ID;
        }

        if (line.C_Payment_ID != 0)
        {
            return new MPayment(GetCtx(), line.C_Payment_ID, Get_TrxName()).C_Currency_ID;
        }

        return 0;
    }   //	getC_CurrencyFrom_ID

    /// <summary>
    /// The dunning date of the run the line belongs to (used by <c>setPayment</c>).
    /// </summary>
    /// <param name="line">Line.</param>
    /// <returns>The run's dunning date.</returns>
    private DateTime? GetRunDate(X_C_DunningRunLine line)
    {
        var entryId = line.C_DunningRunEntry_ID;
        if (entryId == 0)
        {
            return null;
        }

        var entry = new X_C_DunningRunEntry(GetCtx(), entryId, Get_TrxName());
        return new X_C_DunningRun(GetCtx(), entry.C_DunningRun_ID, Get_TrxName()).DunningDate;
    }

    /// <summary>
    /// Saves a line with the model hooks of <c>MDunningRunLine</c> (<c>beforeSave</c> and <c>afterSave</c>).
    /// </summary>
    /// <param name="line">Line.</param>
    private void SaveDunningRunLine(X_C_DunningRunLine line)
    {
        BeforeSaveDunningRunLine(line);
        line.SaveEx();
        UpdateDunningRunEntry(line.C_DunningRunEntry_ID);
    }

    /// <summary>
    /// Reproduces <c>MDunningRunLine.beforeSave(boolean)</c>.
    /// </summary>
    /// <remarks>
    /// The Java <c>Processed</c> branch (setting the invoice's collection status) is not reachable from this process
    /// and is therefore not reproduced; see the type remarks. A null <c>ConvertedAmt</c> is treated as zero here
    /// where Java would throw a <see cref="NullReferenceException"/> on <c>compareTo</c>.
    /// </remarks>
    /// <param name="line">Line.</param>
    private void BeforeSaveDunningRunLine(X_C_DunningRunLine line)
    {
        //	Set Amt
        if (line.C_Invoice_ID == 0 && line.C_Payment_ID == 0)
        {
            line.Amt = 0m;
            line.OpenAmt = 0m;
        }

        //	Converted Amt
        if ((line.OpenAmt ?? 0m) == 0m)
        {
            line.ConvertedAmt = 0m;
        }
        else if ((line.ConvertedAmt ?? 0m) == 0m)
        {
            line.ConvertedAmt = MConversionRate.Convert(GetCtx(), line.OpenAmt,
                GetCurrencyFrom(line), GetCurrencyTo(line),
                line.GetAD_Client_ID(), line.GetAD_Org_ID());
        }

        //	Total
        line.TotalAmt = (line.ConvertedAmt ?? 0m) + (line.FeeAmt ?? 0m) + (line.InterestAmt ?? 0m);
    }   //	beforeSave

    /// <summary>
    /// Reproduces <c>MDunningRunLine.updateEntry()</c> (the roll-up from the lines to the entry).
    /// </summary>
    /// <param name="dunningRunEntryId">Entry.</param>
    private void UpdateDunningRunEntry(int dunningRunEntryId)
    {
        // we do not count the fee line as an item, but it sum it up.
        var sql = "UPDATE C_DunningRunEntry e "
                  + "SET Amt=NVL((SELECT SUM(ConvertedAmt)+SUM(FeeAmt)+SUM(InterestAmt)"
                  + " FROM C_DunningRunLine l "
                  + "WHERE e.C_DunningRunEntry_ID=l.C_DunningRunEntry_ID), 0), "
                  + "QTY=(SELECT COUNT(*)"
                  + " FROM C_DunningRunLine l "
                  + "WHERE e.C_DunningRunEntry_ID=l.C_DunningRunEntry_ID "
                  + " AND (NOT C_Invoice_ID IS NULL OR NOT C_Payment_ID IS NULL))"
                  + " WHERE C_DunningRunEntry_ID=" + dunningRunEntryId;

        DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
    }   //	updateEntry

    /// <summary>
    /// Reads a column as integer, with JDBC <c>ResultSet.getInt(int)</c> semantics (null → 0).
    /// </summary>
    /// <param name="reader">Reader.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value.</returns>
    private static int ReadInt(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads a column as decimal, with JDBC <c>ResultSet.getBigDecimal(int)</c> semantics (null → null).
    /// </summary>
    /// <param name="reader">Reader.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value.</returns>
    private static decimal? ReadDecimal(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads a column as text, with JDBC <c>ResultSet.getString(int)</c> semantics (null → null).
    /// </summary>
    /// <param name="reader">Reader.</param>
    /// <param name="ordinal">Zero-based column ordinal.</param>
    /// <returns>The value.</returns>
    private static string? ReadString(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
}   //	DunningRunCreate

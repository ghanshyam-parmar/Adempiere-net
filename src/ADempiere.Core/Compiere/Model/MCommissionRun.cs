using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_CommissionRun exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Commission Run.
/// Port of <c>org.compiere.model.MCommissionRun</c> (1,899 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage3</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage3/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.sql.PreparedStatement</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The <c>DOCBASISTYPE_*</c>/<c>FREQUENCYTYPE_*</c> reference-list constants come from the ported
/// <see cref="MCommission"/> (Java reads them from <c>MCommission</c> too). The generated <c>DocAction</c>/
/// <c>DocStatus</c> document constants are not emitted by the C# generator, so
/// <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/> are used, the same values Java's
/// <c>DocumentEngine</c>/<c>DocAction</c> references resolve to.</description></item>
/// <item><description>The generated Java <c>X_C_CommissionRun</c> setters for <c>GrandTotal</c> are read-only in the C#
/// base (the dictionary marks those columns non-updateable), so <c>setGrandTotal</c> is written as
/// <c>Set_Value(...)</c>, which is exactly what the generated Java setter does.</description></item>
/// <item><description><c>Language.getLoginLanguage().getLocale()</c> only feeds the <c>GregorianCalendar</c> that
/// <c>setStartEndDate</c> uses for pure date arithmetic, so the port uses <see cref="DateTime"/> with the same
/// field-by-field operations.</description></item>
/// <item><description><c>createPDF()</c>/<c>createPDF(File)</c> return a file in Java but the file body returns
/// <see langword="null"/> (ReportEngine is commented out), so the ported members return a path
/// string/<see langword="null"/> and create nothing. <c>serialVersionUID</c> is omitted.</description></item>
/// <item><description><c>DB.getSQLValueBD</c> -&gt; <see cref="DB.GetSQLValueBDEx"/>; <c>DB.TO_NUMBER(value,
/// DisplayType.Amount)</c> -&gt; the private <see cref="To_Number"/> helper (the database-dialect formatter lives on the
/// provider class, which is not reachable from the static <see cref="DB"/> slice); the result is the same invariant
/// decimal text PostgreSQL's <c>TO_NUMBER</c> emits.</description></item>
/// <item><description>Result-set getters by column name -&gt; the private <see cref="GetInt"/>/<see cref="GetBigDecimal"/>/
/// <see cref="GetTimestamp"/>/<see cref="GetString"/> helpers, which keep JDBC's null behaviour (0/0/null).</description></item>
/// <item><description><c>MView</c> is not on disk: <c>MView.getSQLFromView(viewId, trxName)</c> is reproduced by the
/// private <see cref="GetSQLFromView"/> over the generated <see cref="X_AD_View_Definition"/>/
/// <see cref="X_AD_View_Column"/> rows (active definitions ordered by <c>SeqNo</c>, then their active columns), the same
/// data <c>MView</c>/<c>MViewDefinition</c>/<c>MViewColumn</c> read.</description></item>
/// </list>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><description><c>DB.getDocumentNo</c> is not ported: <c>setDefiniteDocumentNo</c> keeps the overwrite-date
/// behaviour but cannot assign a definite document number when <c>IsOverwriteSeqOnComplete</c> is set (a warning is
/// logged instead).</description></item>
/// <item><description><c>Env.parseContext</c> is not part of the ported <c>Env</c> slice (the same gap
/// <c>MLookup</c> documents): the custom-basis view SQL and where clause are used unparsed, so <c>@...@</c> context
/// tokens are not resolved.</description></item>
/// <item><description><c>MCommissionGroup.getFrequencyType()</c> comes from <c>X_C_CommissionGroup</c>, whose
/// <c>FrequencyType</c> column is not in this dictionary's generated class; the value is therefore read generically and
/// is <see langword="null"/> when the column is absent (which falls back to the monthly period).</description></item>
/// <item><description><c>ModelValidationEngine.get().fireDocValidate(...)</c> is not ported (only the
/// <c>ModelValidator</c> interface exists), so every <c>TIMING_*</c> hook is omitted; the methods keep Java's
/// "no validator message" (null) path.</description></item>
/// </list>
/// </remarks>
public class MCommissionRun : X_C_CommissionRun, DocActionInterface, DocOptions
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCommissionRun));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCommissionRunId">Id (0 creates a new run).</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionRun(IDictionary<string, object?> ctx, int cCommissionRunId, string? trxName)
        : base(ctx, cCommissionRunId, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MCommissionRun(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="commission">Parent commission.</param>
    public MCommissionRun(MCommission commission)
        : this(commission.GetCtx(), 0, commission.Get_TrxName())
    {
        SetClientOrg(commission);
        C_Commission_ID = commission.C_Commission_ID;
    }	//	MCommissionRun

    /// <summary>Get Amounts.</summary>
    /// <returns>Array of amounts.</returns>
    public MCommissionAmt[] GetAmts()
    {
        var whereClause = MCommissionAmt.COLUMNNAME_C_CommissionRun_ID + "=?";
        var list = new Query(GetCtx(), MCommissionAmt.Table_Name, whereClause, Get_TrxName())
            .SetParameters(C_CommissionRun_ID)
            .List<MCommissionAmt>();
        //	Convert
        return [.. list];
    }	//	getAmts

    /// <summary>Update From Amt.</summary>
    public void UpdateFromAmt()
    {
        var grandTotal = 0m;
        foreach (var amt in GetAmts())
        {
            grandTotal += amt.CommissionAmt ?? 0m;
        }

        Set_Value("GrandTotal", grandTotal); //	Java's setGrandTotal (the generated C# property is read-only).
    }	//	updateFromAmt

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        return docType.Name + " " + DocumentNo;
    }	//	getDocumentInfo

    /// <summary>Create PDF.</summary>
    /// <returns>Path or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out), so
    /// no file is created.</remarks>
    public string? CreatePDF()
    {
        //	Java's temp file is only an argument for the commented-out ReportEngine call.
        return null;
    }	//	getPDF

    /// <summary>Create PDF file.</summary>
    /// <param name="file">Output file.</param>
    /// <returns>File if success.</returns>
    public string? CreatePDF(string? file)
    {
        _ = file;
        return null; //	ReportEngine is commented out in Java as well.
    }	//	createPDF

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }	//	processIt

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info("unlockIt - " + ToString());
        //	setProcessing(false);
        return true;
    }	//	unlockIt

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        s_log.Info("invalidateIt - " + ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }	//	invalidateIt

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        s_log.Info(ToString());
        //	ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE) is not ported.
        m_processMsg = null;
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var docType = MDocType.Get(GetCtx(), C_DocType_ID);

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateDoc, docType.DocBaseType, AD_Org_ID))
        {
            m_processMsg = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Create Commission Movements
        if (DocStatus == DocActionInterface.STATUS_Drafted
            || DocStatus == DocActionInterface.STATUS_Invalid
            || (DocStatus == DocActionInterface.STATUS_InProgress && IsReCalculate == "Y"))
        {
            try
            {
                CreateMovements();
            }
            catch (Exception e)
            {
                m_processMsg = e.Message;
                return DocActionInterface.STATUS_Invalid;
            }

            //	Add up Amounts
            //	ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE) is not ported.
            m_processMsg = null;
            if (m_processMsg is not null)
            {
                return DocActionInterface.STATUS_Invalid;
            }
        }

        m_justPrepared = true;
        if (!DocActionInterface.ACTION_Complete.Equals(DocAction))
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }	//	prepareIt

    /// <summary>Delete Current Movements.</summary>
    private void DeleteMovements()
    {
        // RE-Process, delete old movements
        var no = DB.ExecuteUpdateEx("DELETE FROM C_CommissionAmt c "
                                    + "WHERE C_CommissionRun_ID = ?", new object?[] { C_CommissionRun_ID }, Get_TrxName());
        s_log.Info("C_CommissionAmt deleted #" + no);
    }

    /// <summary>Create Commission Movements.</summary>
    /// <exception cref="AdempiereException">When no commission or group is configured.</exception>
    private void CreateMovements()
    {
        string? frequencyType = null;
        var commissionList = new List<MCommission>();

        //	Verify for commission(s) to process
        if (C_Commission_ID != 0)
        {
            var commission = new MCommission(GetCtx(), C_Commission_ID, Get_TrxName());
            if (commission.IsActive == "Y")
            {
                commissionList.Add(commission);
                frequencyType = commission.FrequencyType;
            }
        }
        else if (C_CommissionGroup_ID != 0)
        {
            var group = new MCommissionGroup(GetCtx(), C_CommissionGroup_ID, Get_TrxName());
            commissionList = group.GetLines(null);
            //	MCommissionGroup.getFrequencyType() is inherited from X_C_CommissionGroup, whose FrequencyType column is
            //	not part of this dictionary's generated class - see the type remarks.
            frequencyType = group.Get_ValueAsString("FrequencyType");
            if (string.IsNullOrEmpty(frequencyType))
            {
                frequencyType = null;
            }
        }

        //	Verify if a commission or group configured exists
        if (commissionList.Count == 0)
        {
            throw new AdempiereException("@NoCommissionDefined@");
        }

        // Delete old movements only when we can start
        DeleteMovements();

        //	Set Start and End
        SetStartEndDate(frequencyType);
        s_log.Info("StartDate = " + StartDate + ", EndDate = " + EndDate);

        //	Iterate for each commission definition and  Sales Representative
        foreach (var commission in commissionList)
        {
            foreach (var salesRep in commission.GetSalesRepsOfCommission())
            {
                ProcessCommissionLine(salesRep, commission);
                if (commission.IsAllowRMA == "Y")
                {
                    // TODO: process devolutions which are not in the invoice lines
                }
            }
        }

        SaveEx();
    }

    /// <summary>Is custom commission.</summary>
    /// <param name="docBasisType">Document basis type.</param>
    /// <returns>True when the basis is not one of the standard ones.</returns>
    private static bool IsCustom(string? docBasisType)
    {
        if (global::Compiere.Util.Util.IsEmpty(docBasisType))
        {
            return false;
        }

        //	Validate with other
        if (MCommission.DOCBASISTYPE_Order.Equals(docBasisType)
            || MCommission.DOCBASISTYPE_Invoice.Equals(docBasisType)
            || MCommission.DOCBASISTYPE_Receipt.Equals(docBasisType)
            || MCommission.DOCBASISTYPE_ForecastVsInvoice.Equals(docBasisType)
            || MCommission.DOCBASISTYPE_ForecastVsOrder.Equals(docBasisType))
        {
            return false;
        }

        //
        return true;
    }

    /// <summary>Create Commission Detail.</summary>
    /// <param name="sql">SQL statement.</param>
    /// <param name="commission">Parent.</param>
    /// <param name="line">Commission line (unused, as in Java).</param>
    /// <param name="commissionAmt">Commission amount.</param>
    /// <param name="commissionType">Commission type.</param>
    private void CreateDetail(string sql, MCommission commission, MCommissionLine line, MCommissionAmt commissionAmt,
        MCommissionType? commissionType)
    {
        _ = line;
        var language = Env.GetAD_Language(GetCtx());
        var invoiceLineId = 0;
        var orderLineId = 0;
        var qtyReturned = 0m;
        //	Java binds the parameters explicitly; the port builds the same ordered list.
        var parameters = new List<object?> { GetAD_Client_ID(), StartDate, EndDate };
        if (MCommission.DOCBASISTYPE_Receipt.Equals(commission.DocBasisType)
            && commission.IsTotallyPaid == "Y")
        {
            // Last payment must be within commission period
            parameters.Add(EndDate);
            parameters.Add(StartDate);
            parameters.Add(EndDate);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var columnName = GetColumnName("C_InvoiceLine_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    invoiceLineId = GetInt(reader, "C_InvoiceLine_ID");
                }

                //	For all
                int currencyId;
                decimal? amount;
                decimal? quantity;
                string? reference;
                string? info;
                DateTime? date;

                //
                if (IsCustom(commission.DocBasisType))
                {
                    currencyId = GetInt(reader, commissionType!.GetCurrencyColumnName());
                    amount = GetBigDecimal(reader, commissionType!.GetAmountColumnName());
                    quantity = GetBigDecimal(reader, commissionType!.GetQuantityColumnName());
                    date = GetTimestamp(reader, commissionType!.GetDateDocColumnName());
                    //	For not mandatory
                    columnName = GetColumnName("Reference", commissionType);
                    reference = string.IsNullOrEmpty(columnName) ? null : GetString(reader, columnName);
                    columnName = GetColumnName("Info", commissionType);
                    info = string.IsNullOrEmpty(columnName) ? null : GetString(reader, columnName);
                    //	Order Line
                    columnName = GetColumnName("C_OrderLine_ID", commissionType);
                    if (!global::Compiere.Util.Util.IsEmpty(columnName))
                    {
                        orderLineId = GetInt(reader, columnName);
                    }
                }
                else
                {
                    currencyId = GetInt(reader, "C_Currency_ID");
                    amount = GetBigDecimal(reader, "Amt");
                    quantity = GetBigDecimal(reader, "Qty");
                    date = GetTimestamp(reader, "DateDoc");
                    //	For not mandatory
                    reference = GetString(reader, "Reference");
                    info = GetString(reader, "Info");
                    orderLineId = GetInt(reader, "C_OrderLine_ID");
                    invoiceLineId = GetInt(reader, "C_InvoiceLine_ID");
                }

                //	Validate
                if (quantity is null)
                {
                    quantity = 0m;
                }

                if (amount is null)
                {
                    amount = 0m;
                }

                //	CommissionAmount, C_Currency_ID, Amt, Qty,
                var commissionDetail = new MCommissionDetail(commissionAmt, currencyId, amount, quantity);
                //	Set Max Percentage
                //	C_OrderLine_ID, C_InvoiceLine_ID,
                commissionDetail.SetLineIDs(orderLineId, invoiceLineId);

                //	Reference, Info,
                if (!global::Compiere.Util.Util.IsEmpty(reference))
                {
                    commissionDetail.Reference = Msg.Translate(language, "Payment") + "_"
                                                 + Msg.Translate(language, "Invoice") + ": " + reference;
                }

                if (!global::Compiere.Util.Util.IsEmpty(info))
                {
                    commissionDetail.Info = Msg.Translate(language, "ProductValue") + ": " + info;
                }

                //	Convert
                commissionDetail.SetConvertedAmt(date);
                //	Calculate commission by line
                commissionDetail.CalculateCommission();
                commissionDetail.SaveEx();
                //	Not Custom
                if (!IsCustom(commission.DocBasisType))
                {
                    // Check for RMAs
                    if (commission.IsAllowRMA == "Y")
                    {
                        qtyReturned = ReturnedItemsQty(invoiceLineId);
                        if (qtyReturned.CompareTo(0m) == 1)
                        {
                            // There has been RMA(s) for this Invoice Line
                            // Create one (!) Commission Detail to compensate for all RMAs.
                            var compensationCD = MCommissionDetail.Copy(GetCtx(), commissionDetail, Get_TrxName());
                            compensationCD.Info = Msg.Translate(language, "CompensationFor") + " "
                                                  + commissionDetail.Info
                                                  + " (" + Msg.Translate(language, "QtyReturned") + ": " + qtyReturned
                                                  + "), ";
                            compensationCD.CorrectForRMA(qtyReturned);
                            compensationCD.SaveEx();
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException(e.Message, e);
        }
    }	//	createDetail

    /// <summary>Find quantity of items returned for this Invoice Line.</summary>
    /// <param name="cInvoiceLineId">Invoice line.</param>
    /// <returns>Quantity of items returned.</returns>
    private decimal ReturnedItemsQty(int cInvoiceLineId)
    {
        var qtyReturned = 0m;
        var sql = new StringBuilder();

        sql.Append("SELECT iol2.movementqty, i.documentno as invoice, rma.documentno as rma, io.documentno as io "
                   + " FROM C_InvoiceLine il "
                   + " INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID AND i.DocStatus NOT IN ('DR', 'IP', 'VO', 'RE') ) "
                   + " INNER JOIN M_InOutLine iol1 ON (il.C_OrderLine_ID=iol1.C_OrderLine_ID) "
                   + " INNER JOIN M_RMALine rmal ON (iol1.M_InOutLine_ID=rmal.M_InOutLine_ID) "
                   + " INNER JOIN M_RMA rma ON (rmal.M_RMA_ID=rma.M_RMA_ID AND rma.DocStatus NOT IN ('DR', 'IP', 'VO', 'RE') ) "
                   + " INNER JOIN M_InOutLine iol2 ON (rmal.M_RMALine_ID=iol2.M_RMALine_ID) "
                   + " INNER JOIN M_InOut io ON (iol2.M_InOut_ID=io.M_InOut_ID AND io.DocStatus NOT IN ('DR', 'IP', 'VO', 'RE') ) "
                   + " WHERE il.C_InvoiceLine_ID=" + cInvoiceLineId
                   + " AND i.AD_Client_ID = ? "
                   + " AND i.IsSOTrx='Y'");

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), new object?[] { GetAD_Client_ID() }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                qtyReturned = qtyReturned + (GetBigDecimal(reader, 1) ?? 0m);
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("System Error: " + e.Message, e);
        }

        return qtyReturned;
    }  // returnedItemsQty

    /// <summary>Get Percentage.</summary>
    /// <param name="commission">Commission.</param>
    /// <param name="isPercentageFromPrice">Based in price list and invoiced.</param>
    /// <param name="sqlWhere">Where clause.</param>
    /// <returns>Percentage, or <see langword="null"/> when the basis is not a forecast one.</returns>
    private decimal? GetAmountPercentage(MCommission commission, bool isPercentageFromPrice, StringBuilder sqlWhere)
    {
        if (!MCommission.DOCBASISTYPE_ForecastVsInvoice.Equals(commission.DocBasisType)
            && !MCommission.DOCBASISTYPE_ForecastVsOrder.Equals(commission.DocBasisType))
        {
            return null;
        }

        //
        var sql = new StringBuilder();
        if (MCommission.DOCBASISTYPE_ForecastVsInvoice.Equals(commission.DocBasisType))
        {
            if (!isPercentageFromPrice)
            {
                sql.Append("SELECT ((SUM(l.QtyInvoiced) / MAX(fl.ForecastQty)) * 100) "
                           + "FROM C_Invoice h "
                           + "INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                           + "INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                           + "				pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                           + "				FROM M_Forecast f "
                           + "				INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID)"
                           + "				INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID)"
                           + "				GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate"
                           + ") fl ON(fl.M_Product_ID = l.M_Product_ID AND fl.SalesRep_ID = h.SalesRep_ID) "
                           + "WHERE h.AD_Client_ID = ? "
                           + "AND h.DocStatus IN('CO', 'CL') "
                           + "AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate "
                           + "AND h.DateInvoiced BETWEEN ? AND ?");
            }
            else
            {
                sql.Append("SELECT ((SUM(linenetamtrealinvoiceline(l.c_Invoiceline_ID)) / MAX(fl.ForecastAmt)) * 100) "
                           + "FROM C_Invoice h "
                           + "INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                           + "INNER JOIN (SELECT f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, "
                           + "				pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                           + "				FROM RV_M_Forecast f "
                           + "				INNER JOIN PP_Period pd ON(pd.PP_Period_ID = f.PP_Period_ID)"
                           + "				GROUP BY f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate"
                           + ") fl ON(fl.M_Product_ID = l.M_Product_ID AND fl.SalesRep_ID = h.SalesRep_ID) "
                           + "WHERE h.AD_Client_ID = ? "
                           + "AND h.DocStatus IN('CO', 'CL') "
                           + "AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate "
                           + "AND h.DateInvoiced BETWEEN ? AND ?");
            }
        }
        else if (MCommission.DOCBASISTYPE_ForecastVsOrder.Equals(commission.DocBasisType))
        {
            if (!isPercentageFromPrice)
            {
                sql.Append("SELECT ((SUM(l.QtyOrdered) / MAX(fl.ForecastQty)) * 100) "
                           + "FROM C_Order h "
                           + "INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID) "
                           + "INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                           + "				pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                           + "				FROM M_Forecast f "
                           + "				INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID)"
                           + "				INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID)"
                           + "				GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate"
                           + ") fl ON(fl.M_Product_ID = l.M_Product_ID AND fl.SalesRep_ID = h.SalesRep_ID) "
                           + "WHERE h.AD_Client_ID = ? "
                           + "AND h.DocStatus IN('CO', 'CL') "
                           + "AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate "
                           + "AND h.DateOrdered BETWEEN ? AND ?");
            }
            else
            {
                sql.Append("SELECT ((SUM(linenetamtrealorderline(l.c_Invoiceline_ID)) / MAX(fl.ForecastAmt)) * 100) "
                           + "FROM C_Order h "
                           + "INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID) "
                           + "INNER JOIN (SELECT f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, "
                           + "				pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                           + "				FROM RV_M_Forecast f "
                           + "				INNER JOIN PP_Period pd ON(pd.PP_Period_ID = f.PP_Period_ID)"
                           + "				GROUP BY f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate"
                           + ") fl ON(fl.M_Product_ID = l.M_Product_ID AND fl.SalesRep_ID = h.SalesRep_ID) "
                           + "WHERE h.AD_Client_ID = ? "
                           + "AND h.DocStatus IN('CO', 'CL') "
                           + "AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate "
                           + "AND h.DateOrdered BETWEEN ? AND ?");
            }
        }

        sql.Append(sqlWhere);
        //	parameters
        var parameters = new List<object?>
        {
            GetAD_Client_ID(),
            StartDate,
            EndDate
        };
        if (commission.IsTotallyPaid == "Y")
        {
            // Last payment must be within commission period
            parameters.Add(EndDate);
            parameters.Add(EndDate);
            parameters.Add(EndDate);
        }

        //	Get
        var percentage = DB.GetSQLValueBDEx(Get_TrxName(), sql.ToString(), [.. parameters]);
        //
        return percentage;
    }

    /// <summary>Process lines.</summary>
    /// <param name="salesRep">Sales representative.</param>
    /// <param name="commission">Commission.</param>
    /// <returns>Result message.</returns>
    private string ProcessCommissionLine(MBPartner salesRep, MCommission commission)
    {
        //
        var commissionLines = commission.GetLines();
        List<int> salesRegion;
        foreach (var commissionLine in commissionLines)
        {
            salesRegion = [];
            var commissionAmt = new MCommissionAmt(this, commissionLine.C_CommissionLine_ID);
            commissionAmt.C_BPartner_ID = salesRep.C_BPartner_ID;
            commissionAmt.SaveEx();
            //
            var sql = new StringBuilder();
            var sqlWhere = new StringBuilder();
            MCommissionType? commissionType = null;
            if (MCommission.DOCBASISTYPE_Receipt.Equals(commission.DocBasisType))
            {
                string sqlAppend;
                if (commission.IsTotallyPaid == "Y")
                {
                    // Last payment must be within commission period
                    sqlAppend = " AND (p.DateTrx <= ? OR p.DateTrx <= ?) AND InvoiceopenToDate(h.C_Invoice_ID, null, ?) = 0 AND maxPayDate(h.c_Invoice_ID) BETWEEN ? AND ? ";
                }
                else
                {
                    sqlAppend = " AND p.DateTrx BETWEEN ? AND ? ";
                }

                if (commission.ListDetails == "Y")
                {
                    //	the view must be change
                    sql.Append("SELECT h.C_Currency_ID,"
                               + " (linenetamtrealinvoiceline(l.c_Invoiceline_ID) * (Currencyconvert(al.Amount + al.DisCountAmt + al.WriteOffAmt, p.C_Currency_ID, h.C_Currency_ID, p.DateTrx, h.C_ConversionType_ID, al.AD_Client_ID, al.AD_Org_ID)/h.GrandTotal)) AS Amt,"
                               + " (l.QtyInvoiced*Currencyconvert(al.Amount + al.DisCountAmt + al.WriteOffAmt, p.C_Currency_ID, h.C_Currency_ID, p.DateTrx, h.C_ConversionType_ID, al.AD_Client_ID, al.AD_Org_ID)/h.GrandTotal) AS Qty,"
                               + " NULL, l.C_InvoiceLine_ID, l.C_OrderLine_ID, (p.DocumentNo || '_' || h.DocumentNo) AS Reference,"
                               + " COALESCE(prd.Value,l.Description) AS Info, h.DateInvoiced AS DateDoc "
                               + "FROM C_Payment p"
                               + " INNER JOIN C_AllocationLine al ON (p.C_Payment_ID=al.C_Payment_ID)"
                               + " INNER JOIN C_Invoice h ON (al.C_Invoice_ID = h.C_Invoice_ID)"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE p.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND p.AD_Client_ID = ? "
                               + " AND al.C_Charge_ID IS NULL "
                               + sqlAppend);
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, "
                               + "SUM(linenetamtrealinvoiceline(l.c_Invoiceline_ID) *(Currencyconvert(al.Amount + al.DisCountAmt + al.WriteOffAmt, p.C_Currency_ID, h.C_Currency_ID, p.DateTrx, h.C_ConversionType_ID, al.AD_Client_ID, al.AD_Org_ID)/h.GrandTotal)) AS Amt,"
                               + " SUM(l.QtyInvoiced*Currencyconvert(al.Amount + al.DisCountAmt + al.WriteOffAmt, p.C_Currency_ID, h.C_Currency_ID, p.DateTrx, h.C_ConversionType_ID, al.AD_Client_ID, al.AD_Org_ID)/h.GrandTotal) AS Qty,"
                               + " NULL, NULL AS C_InvoiceLine_ID, NULL AS C_OrderLine_ID, NULL AS Reference, NULL AS Info, MAX(h.DateInvoiced) AS DateDoc "
                               + "FROM C_Payment p"
                               + " INNER JOIN C_AllocationLine al ON (p.C_Payment_ID=al.C_Payment_ID)"
                               + " INNER JOIN C_Invoice h ON (al.C_Invoice_ID = h.C_Invoice_ID)"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + "WHERE p.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND p.AD_Client_ID = ? "
                               + " AND al.C_Charge_ID IS NULL "
                               + sqlAppend);
                }

                //	Days Due: obtain days due either from payment term or from invoice date
                if (commissionLine.DaysFrom != 0)
                {
                    var transactionDate = "p.DateTrx";
                    if (commission.IsTotallyPaid == "Y")
                    {
                        transactionDate = "maxPayDate(h.c_Invoice_ID)";
                    }

                    if (commission.IsDaysDueFromPaymentTerm == "Y")
                    {
                        sqlWhere.Append(" AND paymenttermduedays(h.C_PaymentTerm_ID, h.DateInvoiced, " + transactionDate
                                        + ") >= ").Append(commissionLine.DaysFrom);
                    }
                    else
                    {
                        sqlWhere.Append(" AND daysbetween(" + transactionDate + ", h.DateInvoiced) >= ")
                            .Append(commissionLine.DaysFrom);
                    }
                }

                if (commissionLine.DaysTo != 0)
                {
                    var transactionDate = "p.DateTrx";
                    if (commission.IsTotallyPaid == "Y")
                    {
                        transactionDate = "maxPayDate(h.c_Invoice_ID)";
                    }

                    if (commission.IsDaysDueFromPaymentTerm == "Y")
                    {
                        sqlWhere.Append(" AND paymenttermduedays(h.C_PaymentTerm_ID, h.DateInvoiced, " + transactionDate
                                        + ") <= ").Append(commissionLine.DaysTo);
                    }
                    else
                    {
                        sqlWhere.Append(" AND daysbetween(" + transactionDate + ", h.DateInvoiced) <= ")
                            .Append(commissionLine.DaysTo);
                    }
                }
            }
            else if (MCommission.DOCBASISTYPE_Order.Equals(commission.DocBasisType)
                     || MCommission.DOCBASISTYPE_ForecastVsOrder.Equals(commission.DocBasisType))
            {
                if (commission.ListDetails == "Y")
                {
                    sql.Append("SELECT h.C_Currency_ID, linenetamtrealorderline(l.c_OrderLine_ID) AS Amt, l.QtyOrdered AS Qty, "
                               + "l.C_OrderLine_ID, NULL AS C_InvoiceLine_ID, h.DocumentNo AS Reference,"
                               + " COALESCE(prd.Value,l.Description) AS Info,h.DateOrdered AS DateDoc "
                               + "FROM C_Order h"
                               + " INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID)"
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateOrdered BETWEEN ? AND ?");
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, SUM(linenetamtrealorderline(l.c_OrderLine_ID)) AS Amt,"
                               + " SUM(l.QtyOrdered) AS Qty, "
                               + "NULL AS C_OrderLine_ID, NULL AS C_InvoiceLine_ID, NULL AS Reference, NULL AS Info, MAX(h.DateOrdered) AS DateDoc "
                               + "FROM C_Order h"
                               + " INNER JOIN C_OrderLine l ON (h.C_Order_ID = l.C_Order_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateOrdered BETWEEN ? AND ?");
                }
            }
            else if (MCommission.DOCBASISTYPE_Invoice.Equals(commission.DocBasisType)
                     || MCommission.DOCBASISTYPE_ForecastVsInvoice.Equals(commission.DocBasisType))
            {	//	Invoice Basis
                if (commission.ListDetails == "Y")
                {
                    sql.Append("SELECT h.C_Currency_ID, linenetamtrealinvoiceline(l.c_Invoiceline_ID) AS Amt, l.QtyInvoiced AS Qty, "
                               + "NULL AS C_OrderLine_ID, l.C_InvoiceLine_ID, h.DocumentNo AS Reference,"
                               + " COALESCE(prd.Value,l.Description) AS Info,h.DateInvoiced AS DateDoc "
                               + "FROM C_Invoice h"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID)"
                               + " LEFT OUTER JOIN M_Product prd ON (l.M_Product_ID = prd.M_Product_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateInvoiced BETWEEN ? AND ?");
                }
                else
                {
                    sql.Append("SELECT h.C_Currency_ID, SUM(linenetamtrealinvoiceline(l.c_Invoiceline_ID)) AS Amt,"
                               + " SUM(l.QtyInvoiced) AS Qty, "
                               + "NULL AS C_OrderLine_ID, NULL AS C_InvoiceLine_ID, NULL AS Reference, NULL AS Info, MAX(h.DateInvoiced) AS DateDoc "
                               + "FROM C_Invoice h"
                               + " INNER JOIN C_InvoiceLine l ON (h.C_Invoice_ID = l.C_Invoice_ID) "
                               + "WHERE h.DocStatus IN ('CL','CO')"
                               + " AND h.IsSOTrx='Y'"
                               + " AND h.AD_Client_ID = ?"
                               + " AND h.DateInvoiced BETWEEN ? AND ?");
                }

                //	Dunning Level
                if (commissionLine.C_DunningLevel_ID != 0)
                {
                    sqlWhere.Append(" AND h.C_DunningLevel_ID=").Append(commissionLine.C_DunningLevel_ID);
                }

                //	Collection Status
                if (commissionLine.InvoiceCollectionType is not null)
                {
                    sqlWhere.Append(" AND h.InvoiceCollectionType='").Append(commissionLine.InvoiceCollectionType)
                        .Append("'");
                }
            }
            else if (IsCustom(commission.DocBasisType))
            {
                commissionType = MCommissionType.GetById(GetCtx(), commission.C_CommissionType_ID, Get_TrxName());
                if (commissionType is null)
                {
                    throw new AdempiereException("@C_CommissionType_ID@ @NotFound@");
                }

                //	Muhahahaha
                var sqlView = GetSQLFromView(commissionType.AD_View_ID, Get_TrxName());
                //	Env.parseContext(getCtx(), 0, sqlView, false, false) is not ported - see the type remarks.
                sql.Append(sqlView);
                //	For where Clause
                if (!global::Compiere.Util.Util.IsEmpty(commissionType.WhereClause))
                {
                    var whereClauseView = commissionType.WhereClause;
                    //	Env.parseContext(getCtx(), 0, commissionType.getWhereClause(), false, false) is not ported.
                    if (!global::Compiere.Util.Util.IsEmpty(whereClauseView))
                    {
                        sqlWhere.Append(whereClauseView);
                    }
                }

                //	Add Client
                var columnName = GetSQLColumnName("AD_Client_ID", commissionType);
                if (sqlWhere.Length > 0)
                {
                    sqlWhere.Append(" AND ");
                }
                else
                {
                    sqlWhere.Append(" WHERE ");
                }

                sqlWhere.Append(columnName).Append("=?");
                //	For Currency
                columnName = commissionType.GetSQLCurrencyColumnName();
                if (global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    throw new AdempiereException("@C_CommissionType_ID@ @C_Currency_ID@ @AD_Column_ID@ @NotFound@");
                }

                //	For Quantity
                columnName = commissionType.GetSQLQuantityColumnName();
                if (global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    throw new AdempiereException("@C_CommissionType_ID@ @Qty@ @AD_Column_ID@ @NotFound@");
                }

                //	For Amount
                columnName = commissionType.GetSQLAmountColumnName();
                if (global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    throw new AdempiereException("@C_CommissionType_ID@ @Amount@ @AD_Column_ID@ @NotFound@");
                }

                //	For Date Doc
                columnName = commissionType.GetSQLDateDocColumnName();
                if (global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    throw new AdempiereException("@C_CommissionType_ID@ @DateDoc@ @AD_Column_ID@ @NotFound@");
                }

                sqlWhere.Append(" AND ").Append(columnName).Append(">=?");
                sqlWhere.Append(" AND ").Append(columnName).Append("<=?");
            }

            //	For Forecast
            if (MCommission.DOCBASISTYPE_ForecastVsInvoice.Equals(commission.DocBasisType))
            {	//	For Invoices
                if (commissionLine.IsPercentageFromPrice != "Y")
                {	//	Based in variation from Quantity on forecast [SUM(QtyInvoiced) / ForecastQty]
                    if (commissionLine.MinCompliance is { } minComplianceInvoice
                        && minComplianceInvoice.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Invoice i "
                                   + "INNER JOIN C_InvoiceLine il ON(il.C_Invoice_ID = i.C_Invoice_ID)	"
                                   + "INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                                   + "		FROM M_Forecast f "
                                   + "		INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID) "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "		WHERE f.IsActive = 'Y' "
                                   + "		AND fl.IsActive = 'Y' "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastQty "
                                   + "HAVING(((SUM(il.QtyInvoiced) / fl.ForecastQty) * 100) >= "
                                   + To_Number(minComplianceInvoice, DisplayType.Amount));
                        //	For Max Compliance
                        if (commissionLine.MaxCompliance is { } maxComplianceInvoice
                            && maxComplianceInvoice.CompareTo(0m) > 0)
                        {
                            sql.Append(" AND ((SUM(il.QtyInvoiced) / fl.ForecastQty) * 100) <= "
                                       + To_Number(maxComplianceInvoice, DisplayType.Amount) + ")");
                        }
                        else
                        {
                            sql.Append(")");
                        }

                        //	Last
                        sql.Append(")");
                    }
                    else if (commissionLine.MaxCompliance is { } maxOnlyInvoice
                             && maxOnlyInvoice.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Invoice i "
                                   + "INNER JOIN C_InvoiceLine il ON(il.C_Invoice_ID = i.C_Invoice_ID)	"
                                   + "	INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                                   + "		FROM M_Forecast f "
                                   + "		INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID) "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "		WHERE f.IsActive = 'Y' "
                                   + "		AND fl.IsActive = 'Y' "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastQty "
                                   + "HAVING(((SUM(il.QtyInvoiced) / fl.ForecastQty) * 100) <= "
                                   + To_Number(maxOnlyInvoice, DisplayType.Amount) + ")"
                                   + ")");
                    }
                }
                else
                {	//	Based in variation from Price on forecast [SUM(lineNetAmt) / (ForecastQty * PriceList)]
                    if (commissionLine.MinCompliance is { } minCompliancePriceInvoice
                        && minCompliancePriceInvoice.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Invoice i "
                                   + "INNER JOIN C_InvoiceLine il ON(il.C_Invoice_ID = i.C_Invoice_ID)	"
                                   + "INNER JOIN (SELECT f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                                   + "		FROM RV_M_Forecast f "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = f.PP_Period_ID) "
                                   + "	    GROUP BY f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastAmt "
                                   + "HAVING(((SUM(linenetamtrealinvoiceline(il.c_Invoiceline_ID)) / fl.ForecastAmt) * 100) >= "
                                   + To_Number(minCompliancePriceInvoice, DisplayType.Amount));
                        //	For Max Compliance
                        if (commissionLine.MaxCompliance is { } maxCompliancePriceInvoice
                            && maxCompliancePriceInvoice.CompareTo(0m) > 0)
                        {
                            sql.Append(" AND ((SUM(linenetamtrealinvoiceline(il.c_Invoiceline_ID)) / fl.ForecastAmt) * 100) <= "
                                       + To_Number(maxCompliancePriceInvoice, DisplayType.Amount) + ")");
                        }
                        else
                        {
                            sql.Append(")");
                        }

                        //	Last
                        sql.Append(")");
                    }
                    else if (commissionLine.MaxCompliance is { } maxOnlyPriceInvoice
                             && maxOnlyPriceInvoice.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Invoice i "
                                   + "INNER JOIN C_InvoiceLine il ON(il.C_Invoice_ID = i.C_Invoice_ID)	"
                                   + "	INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                                   + "		FROM RV_M_Forecast f "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateInvoiced BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastAmt "
                                   + "HAVING(((SUM(linenetamtrealinvoiceline(il.c_Invoiceline_ID)) / fl.ForecastAmt) * 100) <= "
                                   + To_Number(maxOnlyPriceInvoice, DisplayType.Amount) + ")"
                                   + ")");
                    }
                }
            }
            else if (MCommission.DOCBASISTYPE_ForecastVsOrder.Equals(commission.DocBasisType))
            {	//	For Orders
                if (commissionLine.IsPercentageFromPrice != "Y")
                {	//	Based in variation from Quantity on forecast [SUM(QtyInvoiced) / ForecastQty]
                    if (commissionLine.MinCompliance is { } minComplianceOrder
                        && minComplianceOrder.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Order i "
                                   + "INNER JOIN C_OrderLine il ON(il.C_Order_ID = i.C_Order_ID)	"
                                   + "INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                                   + "		FROM M_Forecast f "
                                   + "		INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID) "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "		WHERE f.IsActive = 'Y' "
                                   + "		AND fl.IsActive = 'Y' "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateOrdered BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastQty "
                                   + "HAVING(((SUM(il.QtyOrdered) / fl.ForecastQty) * 100) >= "
                                   + To_Number(minComplianceOrder, DisplayType.Amount));
                        //	For Max Compliance
                        if (commissionLine.MaxCompliance is { } maxComplianceOrder
                            && maxComplianceOrder.CompareTo(0m) > 0)
                        {
                            sql.Append(" AND ((SUM(il.QtyOrdered) / fl.ForecastQty) * 100) <= "
                                       + To_Number(maxComplianceOrder, DisplayType.Amount) + ")");
                        }
                        else
                        {
                            sql.Append(")");
                        }

                        //	Last
                        sql.Append(")");
                    }
                    else if (commissionLine.MaxCompliance is { } maxOnlyOrder
                             && maxOnlyOrder.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Order i "
                                   + "INNER JOIN C_OrderLine il ON(il.C_Order_ID = i.C_Order_ID)	"
                                   + "	INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(fl.Qty) ForecastQty "
                                   + "		FROM M_Forecast f "
                                   + "		INNER JOIN M_ForecastLine fl ON(fl.M_Forecast_ID = f.M_Forecast_ID) "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "		WHERE f.IsActive = 'Y' "
                                   + "		AND fl.IsActive = 'Y' "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateOrdered BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastQty "
                                   + "HAVING(((SUM(il.QtyOrdered) / fl.ForecastQty) * 100) <= "
                                   + To_Number(maxOnlyOrder, DisplayType.Amount) + ")"
                                   + ")");
                    }
                }
                else
                {	//	Based in variation from Price on forecast [SUM(lineNetAmt) / (ForecastQty * PriceList)]
                    if (commissionLine.MinCompliance is { } minCompliancePriceOrder
                        && minCompliancePriceOrder.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Order i "
                                   + "INNER JOIN C_OrderLine il ON(il.C_Order_ID = i.C_Order_ID)	"
                                   + "INNER JOIN (SELECT f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                                   + "		FROM RV_M_Forecast f "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = f.PP_Period_ID) "
                                   + "	    GROUP BY f.M_Product_ID, f.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateOrdered BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastAmt "
                                   + "HAVING(((SUM(linenetamtrealorderline(il.C_Orderline_ID)) / fl.ForecastAmt) * 100) >= "
                                   + To_Number(minCompliancePriceOrder, DisplayType.Amount));
                        //	For Max Compliance
                        if (commissionLine.MaxCompliance is { } maxCompliancePriceOrder
                            && maxCompliancePriceOrder.CompareTo(0m) > 0)
                        {
                            sql.Append(" AND ((SUM(linenetamtrealorderline(il.C_Orderline_ID)) / fl.ForecastAmt) * 100) <= "
                                       + To_Number(maxCompliancePriceOrder, DisplayType.Amount) + ")");
                        }
                        else
                        {
                            sql.Append(")");
                        }

                        //	Last
                        sql.Append(")");
                    }
                    else if (commissionLine.MaxCompliance is { } maxOnlyPriceOrder
                             && maxOnlyPriceOrder.CompareTo(0m) > 0)
                    {
                        sql.Append(" AND EXISTS(SELECT 1 "
                                   + "FROM C_Order i "
                                   + "INNER JOIN C_OrderLine il ON(il.C_Order_ID = i.C_Order_ID)	"
                                   + "	INNER JOIN (SELECT fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, "
                                   + "	            pd.Name, pd.StartDate, pd.EndDate, SUM(f.Qty * f.PriceList) ForecastAmt "
                                   + "		FROM RV_M_Forecast f "
                                   + "		INNER JOIN PP_Period pd ON(pd.PP_Period_ID = fl.PP_Period_ID) "
                                   + "	    GROUP BY fl.M_Product_ID, fl.SalesRep_ID, pd.PP_Period_ID, pd.Name, pd.StartDate, pd.EndDate "
                                   + "	) fl ON(fl.M_Product_ID = il.M_Product_ID AND fl.SalesRep_ID = i.SalesRep_ID "
                                   + "	        AND i.DateOrdered BETWEEN fl.StartDate AND fl.EndDate"
                                   + "			AND h.DateOrdered BETWEEN fl.StartDate AND fl.EndDate) "
                                   + "WHERE il.M_Product_ID = l.M_Product_ID "
                                   + "AND i.DocStatus IN('CL','CO') "
                                   + "AND i.SalesRep_ID = h.SalesRep_ID "
                                   + "GROUP BY l.M_Product_ID, fl.ForecastAmt "
                                   + "HAVING(((SUM(linenetamtrealorderline(il.C_Orderline_ID)) / fl.ForecastAmt) * 100) <= "
                                   + To_Number(maxOnlyPriceOrder, DisplayType.Amount) + ")"
                                   + ")");
                    }
                }
            }

            //	CommissionOrders/Invoices
            if (commissionLine.CommissionOrders == "Y")
            {
                var users = MUser.GetOfBPartner(GetCtx(), salesRep.C_BPartner_ID, Get_TrxName());
                if (users.Length == 0)
                {
                    continue;
                }

                //
                var columnName = GetSQLColumnName("h.SalesRep_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    if (users.Length == 1)
                    {
                        var salesRepId = users[0].AD_User_ID;
                        sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(salesRepId);
                    }
                    else
                    {
                        s_log.Warning("Not 1 User/Contact for C_BPartner_ID="
                                      + salesRep.C_BPartner_ID + " but " + users.Length);
                        sqlWhere.Append(" AND EXISTS(SELECT 1 FROM AD_User u WHERE u.AD_User_ID = " + columnName
                                        + " AND u.C_BPartner_ID=")
                            .Append(salesRep.C_BPartner_ID).Append(')');
                    }
                }
            }

            //	Organization
            if (commissionLine.Org_ID != 0)
            {
                var columnName = GetSQLColumnName("h.AD_Org_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(commissionLine.Org_ID);
                }
            }

            //	BPartner
            if (commissionLine.C_BPartner_ID != 0)
            {
                var columnName = GetSQLColumnName("h.C_BPartner_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(commissionLine.C_BPartner_ID);
                }
            }

            //	BPartner Group
            if (commissionLine.C_BP_Group_ID != 0)
            {
                var columnName = GetSQLColumnName("C_BPartner_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM C_BPartner "
                                    + "						WHERE C_BPartner.C_BPartner_ID = " + columnName + " "
                                    + "						AND C_BP_Group_ID=").Append(commissionLine.C_BP_Group_ID)
                        .Append(')');
                }
            }

            //	Sales Region
            if (commissionLine.C_SalesRegion_ID != 0)
            {
                var columnName = GetSQLColumnName("l.C_Order_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND (h.C_BPartner_Location_ID IN "
                                    + "(SELECT C_BPartner_Location_ID FROM C_BPartner_Location WHERE C_SalesRegion_ID ")
                        .Append(GetSalesRegionClause(salesRegion, commissionLine.C_SalesRegion_ID))
                        .Append(")")
                        .Append(" OR EXISTS(SELECT 1 FROM C_Order o "
                                + "					INNER JOIN C_BPartner_Location bpl ON(bpl.C_BPartner_Location_ID = o.C_BPartner_Location_ID)"
                                + "					WHERE o.C_Order_ID = " + columnName + " "
                                + "					AND bpl.C_SalesRegion_ID "
                                + GetSalesRegionClause(salesRegion, commissionLine.C_SalesRegion_ID) + "))");
                }
            }

            //	Product
            if (commissionLine.M_Product_ID != 0)
            {
                var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(commissionLine.M_Product_ID);
                }
            }

            //	Product Category
            if (commissionLine.M_Product_Category_ID != 0)
            {
                var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM M_Product "
                                    + "					WHERE M_Product.M_Product_ID = " + columnName + " "
                                    + "					AND M_Product_Category_ID=")
                        .Append(commissionLine.M_Product_Category_ID).Append(')');
                }
            }

            //	Product Group
            if (commissionLine.M_Product_Group_ID != 0)
            {
                var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM M_Product "
                                    + "					WHERE M_Product.M_Product_ID = " + columnName + " "
                                    + "					AND M_Product_Group_ID=")
                        .Append(commissionLine.M_Product_Group_ID).Append(')');
                }
            }

            //	Product Class
            if (commissionLine.M_Product_Class_ID != 0)
            {
                var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM M_Product "
                                    + "					WHERE M_Product.M_Product_ID = " + columnName + " "
                                    + "					AND M_Product_Class_ID=")
                        .Append(commissionLine.M_Product_Class_ID).Append(')');
                }
            }

            //	Product Classification
            if (commissionLine.M_Product_Classification_ID != 0)
            {
                var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM M_Product "
                                    + "					WHERE M_Product.M_Product_ID = " + columnName + " "
                                    + "					AND M_Product_Classification_ID =")
                        .Append(commissionLine.M_Product_Classification_ID).Append(')');
                }
            }

            //	Project
            if (commissionLine.C_Project_ID != 0)
            {
                var columnName = GetSQLColumnName("l.C_Project_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(commissionLine.C_Project_ID);
                }
            }

            //	Campaign
            if (commissionLine.C_Campaign_ID != 0)
            {
                var columnName = GetSQLColumnName("l.C_Campaign_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=').Append(commissionLine.C_Campaign_ID);
                }
            }

            //	Channel
            if (commissionLine.C_Channel_ID != 0)
            {
                var columnName = GetSQLColumnName("l.C_Campaign_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND EXISTS(SELECT 1 FROM C_Campaign "
                                    + "					WHERE C_Campaign_ID = " + columnName + " "
                                    + "					AND C_Campaign.C_Channel_ID=")
                        .Append(commissionLine.C_Channel_ID).Append(')');
                }
            }

            //	Payment Rule
            if (commissionLine.PaymentRule is not null)
            {
                var columnName = GetSQLColumnName("h.PaymentRule", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=')
                        .Append(commissionLine.PaymentRule).Append('\'');
                }
            }

            //	Payment Term
            if (commissionLine.C_PaymentTerm_ID != 0)
            {
                var columnName = GetSQLColumnName("h.C_PaymentTerm_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=')
                        .Append(commissionLine.C_PaymentTerm_ID);
                }
            }

            //	For contract
            if (commissionLine.Get_ValueAsInt(commissionLine.GetColumnIndex("S_Contract_ID")) != 0)
            {
                var columnName = GetSQLColumnName("h.S_Contract_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sqlWhere.Append(" AND ").Append(columnName).Append('=')
                        .Append(commissionLine.Get_ValueAsInt(commissionLine.GetColumnIndex("S_Contract_ID")));
                }
            }

            //
            sqlWhere.Append(GetExclusionWhere(commission.DocBasisType, commissionLine, commissionLines,
                commissionType));
            if (IsCustom(commission.DocBasisType))
            {
                if (commission.ListDetails != "Y")
                {
                    var columnName = GetSQLColumnName("h.C_Currency_ID", commissionType);
                    if (!global::Compiere.Util.Util.IsEmpty(columnName))
                    {
                        sqlWhere.Append(" ORDER BY ").Append(columnName);
                    }
                }
            }
            else
            {
                if (commission.ListDetails != "Y")
                {
                    sqlWhere.Append(" GROUP BY ").Append("h.C_Currency_ID");
                }
            }

            //	Add Where Clause
            sql.Append(sqlWhere);
            s_log.Fine("Line=" + commissionLine.Line + " - " + sql);
            //	Get Max Percentage
            commissionAmt.Percentage = GetAmountPercentage(commission, commissionLine.IsPercentageFromPrice == "Y",
                sqlWhere);
            commissionAmt.MaxPercentage = commissionLine.MaxPercentage;
            // Here the actual calculation is performed
            CreateDetail(sql.ToString(), commission, commissionLine, commissionAmt, commissionType);
            if (commissionAmt.GetDetails().Length == 0)
            {
                commissionAmt.DeleteEx(true, Get_TrxName());
            }
            else
            {
                commissionAmt.UpdateCommissionAmount();
                commissionAmt.SaveEx();
            }
        }	//	for all commission lines

        //	Save Last Run
        commission.SetDateLastRun(DateDoc);
        commission.SaveEx();
        return "@C_CommissionRun_ID@ = " + DocumentNo
               + " - " + Description;
    }	//	processLine

    /// <summary>Get Column Name from Commission Type for make where clause.</summary>
    /// <param name="defaultColumnName">Default column name.</param>
    /// <param name="commissionType">Commission type, or <see langword="null"/>.</param>
    /// <returns>SQL column name.</returns>
    private string? GetSQLColumnName(string? defaultColumnName, MCommissionType? commissionType)
    {
        if (commissionType is null)
        {
            return defaultColumnName;
        }

        if (defaultColumnName is not null)
        {
            var lastDot = defaultColumnName.LastIndexOf('.');
            if (lastDot > 0)
            {
                defaultColumnName = defaultColumnName[(lastDot + 1)..];
            }
        }

        //
        return commissionType.GetSQLColumnName(defaultColumnName ?? "");
    }

    /// <summary>Get Column Name from Commission Type for get result.</summary>
    /// <param name="defaultColumnName">Default column name.</param>
    /// <param name="commissionType">Commission type, or <see langword="null"/>.</param>
    /// <returns>Column name.</returns>
    private string? GetColumnName(string? defaultColumnName, MCommissionType? commissionType)
    {
        if (commissionType is null)
        {
            return defaultColumnName;
        }

        if (defaultColumnName is not null)
        {
            var lastDot = defaultColumnName.LastIndexOf('.');
            if (lastDot > 0)
            {
                defaultColumnName = defaultColumnName[(lastDot + 1)..];
            }
        }

        //
        return commissionType.GetColumnName(defaultColumnName ?? "");
    }

    /// <summary>Load Child from Sales Region.</summary>
    /// <param name="salesRegionList">List to fill.</param>
    /// <param name="salesRegionId">Sales region.</param>
    private void LoadSalesRegion(List<int> salesRegionList, int salesRegionId)
    {
        var mTreeId = MTree.GetDefaultTreeIdFromTableName(GetAD_Client_ID(), X_C_SalesRegion.Table_Name);
        const string sql = "SELECT tn.Node_ID AS C_SalesRegion_ID " +
                           "FROM AD_Tree t " +
                           "INNER JOIN AD_TreeNode tn ON(t.AD_Tree_ID = tn.AD_Tree_ID) " +
                           "WHERE t.AD_Tree_ID = ? AND tn.Parent_ID = ?";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { mTreeId, salesRegionId }, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var salesRegion = new MSalesRegion(GetCtx(), GetInt(reader, "C_SalesRegion_ID"), Get_TrxName());
                if (salesRegion.C_SalesRegion_ID <= 0)
                {
                    continue;
                }

                if (salesRegion.IsSummary != "Y")
                {	//	Fill
                    salesRegionList.Add(salesRegion.C_SalesRegion_ID);
                }
                else
                {	//	Reload
                    LoadSalesRegion(salesRegionList, salesRegion.C_SalesRegion_ID);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>Get Where clause for Sales Region.</summary>
    /// <param name="salesRegionList">Sales region list.</param>
    /// <param name="salesRegionId">Sales region.</param>
    /// <returns>SQL clause.</returns>
    private string GetSalesRegionClause(List<int> salesRegionList, int salesRegionId)
    {
        //	Reload
        if (salesRegionList.Count == 0)
        {
            //	Load Sales Region
            LoadSalesRegion(salesRegionList, salesRegionId);
        }

        //
        var srClause = new StringBuilder();
        //	Valid Count
        if (salesRegionList.Count == 0)
        {
            srClause.Append("= " + salesRegionId);
        }
        else
        {
            srClause = new StringBuilder("IN(");
            for (var i = 0; i < salesRegionList.Count; i++)
            {
                //	Add separator
                if (i > 0)
                {
                    srClause.Append(", ");
                }

                //	Add Value
                srClause.Append(salesRegionList[i]);
            }

            //	Add last
            srClause.Append(')');
        }

        return srClause.ToString();
    }

    /// <summary>Exclusion Where.</summary>
    /// <param name="docBasisType">Document basis type.</param>
    /// <param name="currentLine">Current line.</param>
    /// <param name="lines">All lines.</param>
    /// <param name="commissionType">Commission type, or <see langword="null"/>.</param>
    /// <returns>SQL clause.</returns>
    private string GetExclusionWhere(string? docBasisType, MCommissionLine currentLine, MCommissionLine[] lines,
        MCommissionType? commissionType)
    {
        //	Array of values
        List<int> orgId = [];
        List<int> bPartnerId = [];
        List<int> bPGroupId = [];
        List<int> salesRegionId = [];
        List<int> productId = [];
        List<int> productCategoryId = [];
        List<int> productGroupId = [];
        List<int> productClassId = [];
        List<int> productClassificationId = [];
        List<int> projectId = [];
        List<int> campaignId = [];
        List<int> channelId = [];
        List<string> paymentRule = [];
        //	For Invoice
        List<int> dunningLevelId = [];
        List<string> invoiceCollectionType = [];
        //
        foreach (var line in lines)
        {
            //	ignore current line
            if (line.C_CommissionLine_ID == currentLine.C_CommissionLine_ID)
            {
                continue;
            }

            //	Do it
            //	Organization
            if (currentLine.Org_ID == 0
                && line.Org_ID != 0)
            {
                orgId.Add(line.Org_ID);
            }

            //	BPartner
            if (currentLine.C_BPartner_ID == 0
                && line.C_BPartner_ID != 0)
            {
                bPartnerId.Add(line.C_BPartner_ID);
            }

            //	BPartner Group
            if (currentLine.C_BP_Group_ID == 0
                && line.C_BP_Group_ID != 0)
            {
                bPGroupId.Add(line.C_BP_Group_ID);
            }

            //	Sales Region
            if (currentLine.C_SalesRegion_ID == 0
                && line.C_SalesRegion_ID != 0)
            {
                salesRegionId.Add(line.C_SalesRegion_ID);
            }

            //	Product
            if (currentLine.M_Product_ID == 0
                && line.M_Product_ID != 0)
            {
                productId.Add(line.M_Product_ID);
            }

            //	Product Category
            if (currentLine.M_Product_Category_ID == 0
                && line.M_Product_Category_ID != 0)
            {
                productCategoryId.Add(line.M_Product_Category_ID);
            }

            //	Product Group
            if (currentLine.M_Product_Group_ID == 0
                && line.M_Product_Group_ID != 0)
            {
                productGroupId.Add(line.M_Product_Group_ID);
            }

            //	Product Class
            if (currentLine.M_Product_Class_ID == 0
                && line.M_Product_Class_ID != 0)
            {
                productClassId.Add(line.M_Product_Class_ID);
            }

            //	Product Classification
            if (currentLine.M_Product_Classification_ID == 0
                && line.M_Product_Classification_ID != 0)
            {
                productClassificationId.Add(line.M_Product_Classification_ID);
            }

            //	Payment Rule
            if (currentLine.PaymentRule is null
                && line.PaymentRule is not null)
            {
                paymentRule.Add(line.PaymentRule);
            }

            //	Project
            if (currentLine.C_Project_ID == 0
                && line.C_Project_ID != 0)
            {
                projectId.Add(line.C_Project_ID);
            }

            //	Campaign
            if (currentLine.C_Campaign_ID == 0
                && line.C_Campaign_ID != 0)
            {
                campaignId.Add(line.C_Campaign_ID);
            }

            //	Channel
            if (currentLine.C_Channel_ID == 0
                && line.C_Channel_ID != 0)
            {
                channelId.Add(line.C_Channel_ID);
            }

            //	Only for invoice
            if (MCommission.DOCBASISTYPE_Invoice.Equals(docBasisType))
            {
                //	Dunning Level
                if (currentLine.C_DunningLevel_ID == 0
                    && line.C_DunningLevel_ID != 0)
                {
                    dunningLevelId.Add(line.C_DunningLevel_ID);
                }

                //	Collection status
                if (currentLine.InvoiceCollectionType is null
                    && line.InvoiceCollectionType is not null)
                {
                    invoiceCollectionType.Add(line.InvoiceCollectionType);
                }
            }
        }

        //	Process Values
        var sql = new StringBuilder();
        //	Organization
        if (orgId.Count != 0
            && currentLine.AD_Org_ID == 0)
        {
            var columnName = GetSQLColumnName("h.AD_Org_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(orgId));
            }
        }

        //	BPartner
        if (bPartnerId.Count != 0
            && currentLine.C_BPartner_ID == 0)
        {
            var columnName = GetSQLColumnName("h.C_BPartner_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(bPartnerId));
            }
        }

        //	BPartner Group
        if (bPGroupId.Count != 0
            && currentLine.C_BPartner_ID == 0
            && currentLine.C_BP_Group_ID == 0)
        {
            var columnName = GetSQLColumnName("h.C_BPartner_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM C_BPartner bp "
                           + "		WHERE bp.C_BPartner_ID = " + columnName + " "
                           + "		AND bp.C_BP_Group_ID NOT IN").Append(ToInList(bPGroupId)).Append(')');
            }
        }

        //	Sales Region
        if (salesRegionId.Count != 0
            && currentLine.C_SalesRegion_ID == 0)
        {
            var columnName = GetSQLColumnName("h.C_BPartner_Location_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM C_BPartner_Location l "
                           + "		WHERE l.C_BPartner_Location_ID = " + columnName + " "
                           + "		AND C_SalesRegion_ID NOT IN").Append(ToInList(salesRegionId)).Append(')');
            }
        }

        //	Product
        if (productId.Count != 0
            && currentLine.M_Product_ID == 0)
        {
            var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(productId)).Append(')');
            }
        }

        //	Product Category
        if (productCategoryId.Count != 0
            && currentLine.M_Product_ID == 0
            && currentLine.M_Product_Category_ID == 0)
        {
            var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM M_Product p "
                           + "		WHERE p.M_Product_ID = " + columnName + " "
                           + "		AND M_Product_Category_ID NOT IN").Append(ToInList(productCategoryId)).Append(')');
            }
        }

        //	Product Group
        if (productGroupId.Count != 0
            && currentLine.M_Product_ID == 0
            && currentLine.M_Product_Group_ID == 0)
        {
            var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM M_Product p "
                           + "		WHERE p.M_Product_ID = " + columnName + " "
                           + "		AND M_Product_Group_ID NOT IN").Append(ToInList(productGroupId)).Append(')');
            }
        }

        //	Product Class
        if (productClassId.Count != 0
            && currentLine.M_Product_ID == 0
            && currentLine.M_Product_Class_ID == 0)
        {
            var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM M_Product p "
                           + "		WHERE p.M_Product_ID = " + columnName + " "
                           + "		AND M_Product_Class_ID NOT IN").Append(ToInList(productClassId)).Append(')');
            }
        }

        //	Classification
        if (productClassificationId.Count != 0
            && currentLine.M_Product_ID == 0
            && currentLine.M_Product_Classification_ID == 0)
        {
            var columnName = GetSQLColumnName("l.M_Product_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS"
                           + "(SELECT 1 FROM M_Product p "
                           + "		WHERE p.M_Product_ID = " + columnName + " "
                           + "		AND M_Product_Classification_ID NOT IN").Append(ToInList(productClassificationId))
                    .Append(')');
            }
        }

        //	Project
        if (projectId.Count != 0
            && currentLine.C_Project_ID == 0)
        {
            var columnName = GetSQLColumnName("l.C_Project_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(projectId)).Append(')');
            }
        }

        //	Campaign
        if (campaignId.Count != 0
            && currentLine.C_Campaign_ID == 0)
        {
            var columnName = GetSQLColumnName("l.C_Campaign_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(campaignId)).Append(')');
            }
        }

        //	Channel
        if (channelId.Count != 0)
        {
            var columnName = GetSQLColumnName("l.C_Campaign_ID", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND EXISTS(SELECT 1 FROM C_Campaign "
                           + "					WHERE C_Campaign.C_Campaign_ID = " + columnName + " "
                           + "					AND C_Campaign.C_Channel_ID NOT IN").Append(ToInList(channelId)).Append(')');
            }
        }

        //	Payment Rule
        if (paymentRule.Count != 0
            && global::Compiere.Util.Util.IsEmpty(currentLine.PaymentRule))
        {
            var columnName = GetSQLColumnName("h.PaymentRule", commissionType);
            if (!global::Compiere.Util.Util.IsEmpty(columnName))
            {
                sql.Append(" AND ").Append(columnName).Append(" NOT IN('").Append(ToInStringList(paymentRule)).Append(')');
            }
        }

        //	Only for invoice
        if (MCommission.DOCBASISTYPE_Invoice.Equals(docBasisType))
        {
            //	Dunning Level
            if (dunningLevelId.Count != 0
                && currentLine.C_DunningLevel_ID == 0)
            {
                var columnName = GetSQLColumnName("h.C_DunningLevel_ID", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sql.Append(" AND ").Append(columnName).Append(" NOT IN").Append(ToInList(dunningLevelId))
                        .Append(')');
                }
            }

            //	Collection Status
            if (invoiceCollectionType.Count != 0
                && global::Compiere.Util.Util.IsEmpty(currentLine.InvoiceCollectionType))
            {
                var columnName = GetSQLColumnName("h.InvoiceCollectionType", commissionType);
                if (!global::Compiere.Util.Util.IsEmpty(columnName))
                {
                    sql.Append(" AND ").Append(columnName).Append(" NOT IN('")
                        .Append(ToInStringList(invoiceCollectionType)).Append(')');
                }
            }
        }

        //
        return sql.ToString();
    }

    /// <summary>Set Start and End Date.</summary>
    /// <param name="frequencyType">Frequency type of the commission.</param>
    private void SetStartEndDate(string? frequencyType)
    {
        //	If Recalculate flag is false and Start and End Date are filled then it is not recalculated
        if ((StartDate is not null
             && EndDate is not null)
            || IsReCalculate != "Y")
        {
            return;
        }

        //	Java zeroes the time of the document date in the GregorianCalendar.
        var cal = (DateDoc ?? DateTime.Now).Date;
        //	Yearly
        if (MCommission.FREQUENCYTYPE_Yearly.Equals(frequencyType))
        {
            cal = new DateTime(cal.Year, 1, 1);
            StartDate = cal;
            //
            cal = cal.AddYears(1).AddDays(-1);
        }
        //	Six-monthly
        else if (MCommission.FREQUENCYTYPE_Six_Monthly.Equals(frequencyType))
        {
            // first six-monthly
            if (cal.Month <= 6)
            {
                cal = new DateTime(cal.Year, 1, 1);
                StartDate = cal;
            }
            // second six-monthly
            else
            {
                cal = new DateTime(cal.Year, 7, 1);
                StartDate = cal;
            }
            //
            cal = cal.AddMonths(6).AddDays(-1);
        }
        //	Quarterly
        else if (MCommission.FREQUENCYTYPE_Quarterly.Equals(frequencyType))
        {
            int startMonth;
            if (cal.Month < 4)
            {
                startMonth = 1;
            }
            else if (cal.Month < 7)
            {
                startMonth = 4;
            }
            else if (cal.Month < 10)
            {
                startMonth = 7;
            }
            else
            {
                startMonth = 10;
            }

            cal = new DateTime(cal.Year, startMonth, 1);
            StartDate = cal;
            //
            cal = cal.AddMonths(3).AddDays(-1);
        }
        //	Weekly
        else if (MCommission.FREQUENCYTYPE_Weekly.Equals(frequencyType))
        {
            //	Java sets DAY_OF_WEEK to SUNDAY.
            cal = cal.AddDays(-(int)cal.DayOfWeek);
            StartDate = cal;
            //
            cal = cal.AddDays(7);
        }
        //	Biweekly
        else if (MCommission.FREQUENCYTYPE_Biweekly.Equals(frequencyType))
        {
            var dayOfMonth = cal.Day;
            // first biweekly
            if (dayOfMonth <= 15)
            {
                cal = new DateTime(cal.Year, cal.Month, 1);
                StartDate = cal;
                //
                cal = new DateTime(cal.Year, cal.Month, 15);
            }
            // second biweekly
            else
            {
                cal = new DateTime(cal.Year, cal.Month, 16);
                StartDate = cal;
                //
                cal = new DateTime(cal.Year, cal.Month, 1).AddMonths(1).AddDays(-1);
            }
        }
        //	Monthly
        else
        {
            cal = new DateTime(cal.Year, cal.Month, 1);
            StartDate = cal;
            //
            cal = cal.AddMonths(1).AddDays(-1);
        }

        EndDate = cal;

        s_log.Fine("setStartEndDate = " + StartDate + " - " + EndDate);
    }	//	setStartEndDate

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        s_log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    }	//	approveIt

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        s_log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    }	//	rejectIt

    /// <summary>Complete Document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (!DocActionInterface.STATUS_InProgress.Equals(status))
            {
                return status;
            }
        }

        //	ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE) is not ported.
        m_processMsg = null;
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        s_log.Info(ToString());
        //
        //	User Validation: ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE)
        //	is not ported, so Java's non-null "valid" branch cannot be reached.
        //	Set Definitive Document No
        SetDefiniteDocumentNo();

        Processed = "Y";
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }	//	completeIt

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsOverwriteDateOnComplete == "Y")
        {
            StartDate = DateTime.Now;
        }

        if (docType.IsOverwriteSeqOnComplete == "Y")
        {
            //	Java reads p_info.getColumnIndex(C_DocType_ID/C_DocTypeTarget_ID) and calls DB.getDocumentNo(...);
            //	DB.getDocumentNo is not ported, so the definite number cannot be assigned.
            s_log.Warning("IsOverwriteSeqOnComplete is set but DB.getDocumentNo is not ported - number not overwritten");
        }
    }

    /// <summary>Void Document. Same as Close.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        s_log.Info("voidIt - " + ToString());
        // Before Void: ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID) is not ported.
        string? processMsg = null;
        if (processMsg is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed.Equals(DocStatus)
            || DocActionInterface.STATUS_Reversed.Equals(DocStatus)
            || DocActionInterface.STATUS_Voided.Equals(DocStatus))
        {
            processMsg = "Document Closed: " + DocStatus;
            _ = processMsg;
            return false;
        }

        //
        Processed = "Y";
        DocStatus = DocActionInterface.STATUS_Voided; // need to set & save docstatus to be able to check it in MHRProcess.voidIt()
        SaveEx();
        // After Void: ModelValidationEngine.get().fireDocValidate(this, ModelValidator.TIMING_AFTER_VOID) is not ported.
        return true;
    }	//	voidIt

    /// <summary>Close Document. Cancel not delivered Quantities.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        s_log.Info("closeIt - " + ToString());

        //	Close Not delivered Qty
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }	//	closeIt

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
    public bool ReverseCorrectIt()
    {
        s_log.Info("reverseCorrectIt - " + ToString());
        return false;
    }	//	reverseCorrectionIt

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        s_log.Info("reverseAccrualIt - " + ToString());
        return false;
    }	//	reverseAccrualIt

    /// <summary>Re-activate.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        s_log.Info("reActivateIt - " + ToString());
        DeleteMovements();
        Processed = "N";
        return true;
    }	//	reActivateIt

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	sb.append(": ").append(Msg.translate(getCtx(),"TotalLines"))...
        //	 - Description
        if (Description is not null && Description.Length > 0)
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }	//	getSummary

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMsg;
    }	//	getProcessMsg

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        //	return getSalesRep_ID();
        return 0;
    }	//	getDoc_User_ID

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return null;	//	getTotalLines();
    }	//	getApprovalAmt

    /// <summary>Get Document Currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        //	MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID());
        //	return pl.getC_Currency_ID();
        return 0;
    }	//	getC_Currency_ID

    /// <inheritdoc />
    public int CustomizeValidActions(string? docStatus, object? processing,
        string? orderType, string? isSoTrx, int adTableId,
        string?[]? docAction, string?[]? options, int index)
    {
        var target = options!; //	Java throws a NullPointerException when the array is null.
        if (DocActionInterface.STATUS_Completed.Equals(docStatus))
        {
            //	Reactivate
            target[index++] = DocActionInterface.ACTION_ReActivate;
            //	Void
            target[index++] = DocActionInterface.ACTION_Void;
            //	Close
            target[index++] = DocActionInterface.ACTION_Close;
        }
        else if (DocActionInterface.STATUS_InProgress.Equals(docStatus)
                 || DocActionInterface.STATUS_Drafted.Equals(docStatus))
        {
            //	Prepare
            target[index++] = DocActionInterface.ACTION_Prepare;
            //	Complete
            target[index++] = DocActionInterface.ACTION_Complete;
            //	Void
            target[index++] = DocActionInterface.ACTION_Void;
        }

        return index;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MCCommissionRun[")
            .Append(GetSummary()).Append(']');
        return sb.ToString();
    }

    /// <summary>Get commission amount.</summary>
    /// <returns>Amount rows of this run, ordered by business partner.</returns>
    public List<MCommissionAmt> GetCommissionAmtList()
    {
        return new Query(GetCtx(), MCommissionAmt.Table_Name,
                MCommissionAmt.COLUMNNAME_C_CommissionRun_ID + " = ?",
                Get_TrxName())
            .SetParameters(C_CommissionRun_ID)
            .SetOrderBy(MCommissionAmt.COLUMNNAME_C_BPartner_ID)
            .List<MCommissionAmt>();
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>Builds the SELECT of a view definition (Java <c>MView.getSQLFromView(viewId, trxName)</c>).</summary>
    /// <remarks><c>MView</c>/<c>MViewDefinition</c>/<c>MViewColumn</c> are not on disk; the query is built from the
    /// generated <see cref="X_AD_View_Definition"/>/<see cref="X_AD_View_Column"/> rows exactly as
    /// <c>MView.getSQLFromView</c> does.</remarks>
    /// <param name="viewId">AD_View_ID.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>SELECT statement.</returns>
    private static string GetSQLFromView(int viewId, string? trxName)
    {
        const string ColumnNameForAlias = X_AD_View_Column.COLUMNNAME_ColumnName;
        var sql = new StringBuilder();
        var joins = new StringBuilder();
        var cols = new StringBuilder();
        var from = string.Empty;

        sql.Append("SELECT ");
        var co = false;
        foreach (var definition in new Query(Env.GetCtx(), X_AD_View_Definition.Table_Name,
                     X_AD_View_Definition.COLUMNNAME_AD_View_ID + "=?", null)
                 .SetParameters(viewId)
                 .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo)
                 .SetOnlyActiveRecords(true)
                 .List<X_AD_View_Definition>())
        {
            var columns = new Query(Env.GetCtx(), X_AD_View_Column.Table_Name,
                    X_AD_View_Column.COLUMNNAME_AD_View_Definition_ID + "=?", trxName)
                .SetParameters(definition.GetID())
                .SetOnlyActiveRecords(true)
                .List<X_AD_View_Column>();

            foreach (var column in columns)
            {
                if (co)
                {
                    cols.Append(',');
                }

                if (!global::Compiere.Util.Util.IsEmpty(column.ColumnSQL))
                {
                    cols.Append(column.ColumnSQL);
                    co = true;
                }
                else if (!global::Compiere.Util.Util.IsEmpty(column.ColumnName))
                {
                    cols.Append(definition.TableAlias + "." + column.ColumnName);
                    co = true;
                }

                //	Add Alias
                cols.Append(" AS \"" + column.Get_ValueAsString(ColumnNameForAlias) + "\"");
            }

            var table = new MTable(Env.GetCtx(), definition.AD_Table_ID, null);

            if (!global::Compiere.Util.Util.IsEmpty(definition.JoinClause))
            {
                var joinClause = definition.JoinClause;
                joins.Append(' ').Append(joinClause).Append(' ');
            }
            else
            {
                from = table.GetTableName() + " " + definition.TableAlias;
            }
        }

        sql.Append(cols).Append(" FROM ").Append(from).Append(' ')
            .Append(joins);

        return sql.ToString();
    }

    /// <summary>Formats a number as an SQL literal (Java <c>DB.TO_NUMBER(value, displayType)</c>).</summary>
    /// <param name="number">Number.</param>
    /// <param name="displayType">Display type.</param>
    /// <returns>SQL literal.</returns>
    private static string To_Number(decimal? number, int displayType)
    {
        if (number is null)
        {
            return "NULL";
        }

        var result = number ?? 0m; //	the null case returned above
        var scale = DisplayType.GetDefaultPrecision(displayType);
        if (scale > Scale(result))
        {
            try
            {
                result = Math.Round(result, scale, MidpointRounding.AwayFromZero);
            }
            catch
            {
                // JavaScript's BigDecimal.setScale can throw too; keep the value as-is.
            }
        }

        return result.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The scale of a decimal (Java <c>BigDecimal.scale()</c>).</summary>
    /// <param name="value">Value.</param>
    /// <returns>Number of decimal digits.</returns>
    private static int Scale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    /// <summary>Renders an int list the way Java's <c>List.toString()</c> does.</summary>
    /// <param name="values">Values.</param>
    /// <returns>List text with <c>[ ]</c>, then replaced by <c>( )</c> for <c>NOT IN</c>.</returns>
    private static string ToInList(List<int> values)
        => ("[" + string.Join(", ", values) + "]").Replace('[', '(').Replace(']', ')');

    /// <summary>Renders a string list the way Java's <c>List.toString()</c> does, then in the Java quote form.</summary>
    /// <param name="values">Values.</param>
    /// <returns>List text ready for a <c>NOT IN('...')</c> clause.</returns>
    private static string ToInStringList(List<string> values)
        => ("[" + string.Join(", ", values) + "]").Replace('[', ' ').Replace(']', ')').Replace(",", ",'");

    /// <summary>Reads an int column by name (JDBC <c>rs.getInt(String)</c>).</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Value, or 0 when null/missing.</returns>
    private static int GetInt(DbDataReader reader, string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return 0;
        }

        var ordinal = FindOrdinal(reader, columnName);
        return ordinal < 0 || reader.IsDBNull(ordinal)
            ? 0
            : Convert.ToInt32(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a decimal column by name (JDBC <c>rs.getBigDecimal(String)</c>).</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Value, or <see langword="null"/> when null/missing.</returns>
    private static decimal? GetBigDecimal(DbDataReader reader, string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return null;
        }

        var ordinal = FindOrdinal(reader, columnName);
        return ordinal < 0 || reader.IsDBNull(ordinal)
            ? null
            : Convert.ToDecimal(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a decimal column by ordinal (JDBC <c>rs.getBigDecimal(int)</c>).</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="ordinal">Ordinal.</param>
    /// <returns>Value, or <see langword="null"/> when null.</returns>
    private static decimal? GetBigDecimal(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : Convert.ToDecimal(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Reads a timestamp column by name (JDBC <c>rs.getTimestamp(String)</c>).</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Value, or <see langword="null"/> when null/missing.</returns>
    private static DateTime? GetTimestamp(DbDataReader reader, string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return null;
        }

        var ordinal = FindOrdinal(reader, columnName);
        return ordinal < 0 || reader.IsDBNull(ordinal)
            ? null
            : Convert.ToDateTime(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a string column by name (JDBC <c>rs.getString(String)</c>).</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Value, or <see langword="null"/> when null/missing.</returns>
    private static string? GetString(DbDataReader reader, string? columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return null;
        }

        var ordinal = FindOrdinal(reader, columnName);
        return ordinal < 0 || reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    /// <summary>Finds a column ordinal, or -1 when the select has no such column.</summary>
    /// <param name="reader">Reader.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Ordinal or -1.</returns>
    private static int FindOrdinal(DbDataReader reader, string columnName)
    {
        try
        {
            return reader.GetOrdinal(columnName);
        }
        catch (IndexOutOfRangeException)
        {
            return -1;
        }
    }

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_C_CommissionRun; the ported bases do not, so they are
    // provided here (same block as the MPaySelection/MAllocationHdr/MPayment ports).

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docActionValue">Document action.</param>
    public void SetDocAction(string? docActionValue) => DocAction = docActionValue;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the value logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}

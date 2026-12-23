using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Distribution.
/// Port of <c>org.compiere.process.DistributionRun</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>. <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c>
/// (the port's <see cref="Env"/> has no such constants).
/// <para>
/// Substitutions for model classes that are not ported to disk:
/// <list type="bullet">
/// <item><c>MDistributionRun</c> → the generated <see cref="X_M_DistributionRun"/> (the run's own typed accessors) plus
/// the private <c>GetLines()</c>, which reproduces <c>MDistributionRun.getLines(boolean)</c>'s SQL and reader
/// construction verbatim. The Java cache path (<c>reload == false</c>) is not reproduced because the only Java caller
/// passes <c>true</c>.</item>
/// <item><c>MBPartner</c> → <see cref="X_C_BPartner"/>. <c>getAD_OrgBP_ID_Int()</c> → <see cref="X_C_BPartner.AD_OrgBP_ID"/>;
/// <c>getLocations(false)</c> → <c>GetPartnerLocations()</c> (C_BPartner_Location query);
/// <c>getContacts(false)</c> → <c>GetPartnerContacts()</c> (AD_User query).</item>
/// <item><c>MOrder</c>/<c>MOrderLine</c> → <see cref="X_C_Order"/>/<see cref="X_C_OrderLine"/> in
/// <c>CreateOrders()</c>. <c>MOrder.setBPartner</c> is ported as <c>SetBusinessPartner(X_C_Order, X_C_BPartner)</c>;
/// <c>MOrderLine</c>'s constructor is reproduced by <c>SetOrderLineParent</c>; <c>setProduct()</c> is reduced to the
/// product column and <c>setPrice()</c> is omitted (see the gap note in <c>CreateOrders</c>), because both are
/// MOrderLine pricing/UOM logic that does not exist on disk. The Java constants
/// <c>MDocType.DOCBASETYPE_DistributionOrder</c> ("DOO"), <c>MOrder.DELIVERYRULE_Availability</c> ("A"),
/// <c>MOrder.DELIVERYVIARULE_Delivery</c> ("D") and <c>MOrder.PRIORITYRULE_Medium</c> ("5") are declared here with the
/// Java values.</item>
/// <item><c>MOrder.COLUMNNAME_*</c>/<c>MOrder.Table_Name</c> in the consolidation query are read from
/// <see cref="X_C_Order"/>; the Java cast of that C_Order row to <c>X_DD_Order</c> is reproduced with an explicit
/// downcast through <see cref="PO"/>, so it fails at the same point Java fails (ClassCastException).</item>
/// <item><c>MProduct.getMMPolicy()</c> is not involved here; <see cref="MProduct"/> exists on disk.</item>
/// <item>The Java field <c>p_M_DistributionList_ID</c> is assigned in <c>prepare()</c> but never read, so it is not
/// carried (unused member).</item>
/// </list>
/// </para>
/// </remarks>
public class DistributionRun : SvrProcess
{
    /// <summary>Document base type of a distribution order (Java's <c>MDocType.DOCBASETYPE_DistributionOrder</c>).</summary>
    private const string DocBaseTypeDistributionOrder = "DOO";

    /// <summary>Delivery rule "Availability" (Java's <c>MOrder.DELIVERYRULE_Availability</c>).</summary>
    private const string DeliveryRuleAvailability = "A";

    /// <summary>Delivery via rule "Delivery" (Java's <c>MOrder.DELIVERYVIARULE_Delivery</c>).</summary>
    private const string DeliveryViaRuleDelivery = "D";

    /// <summary>Priority rule "Medium" (Java's <c>MOrder.PRIORITYRULE_Medium</c>).</summary>
    private const string PriorityRuleMedium = "5";

    /// <summary>The Run to execute.</summary>
    private int p_M_DistributionRun_ID;

    /// <summary>Date Promised.</summary>
    private DateTime? p_DatePromised;

    /// <summary>Document Type.</summary>
    private int p_C_DocType_ID;

    /// <summary>Test Mode.</summary>
    private bool p_IsTest;

    /// <summary>Warehouse to Distribution Order.</summary>
    private int p_M_Warehouse_ID;

    /// <summary>Consolidate Document.</summary>
    private bool p_ConsolidateDocument;

    /// <summary>Distribute Based in DRP Demand.</summary>
    private bool p_BasedInDamnd;

    /// <summary>Distribution Run.</summary>
    private X_M_DistributionRun m_run = null!;

    /// <summary>Distribution Run Lines.</summary>
    private MDistributionRunLine[] m_runLines = [];

    /// <summary>Distribution Run Details.</summary>
    private MDistributionRunDetail[] m_details = [];

    /// <summary>Date Ordered.</summary>
    private DateTime? m_DateOrdered;

    /// <summary>Orders Created.</summary>
    private int m_counter;

    /// <summary>Document Type.</summary>
    private MDocType m_docType = null!;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	log.fine("prepare - " + para[i]);
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do.
            }
            else if (name == "C_DocType_ID")
            {
                p_C_DocType_ID = para[i].GetParameterAsInt();
                m_docType = new MDocType(GetCtx(), p_C_DocType_ID, Get_TrxName());
            }
            else if (name == "DatePromised")
            {
                p_DatePromised = para[i].GetParameterAsTimestamp();
                //p_DatePromised_To = (Timestamp)para[i].getParameter_To();
            }
            else if (name == "IsTest")
            {
                p_IsTest = para[i].GetParameterAsBoolean();
            }
            else if (m_docType!.DocBaseType == DocBaseTypeDistributionOrder & name == "M_Warehouse_ID")
            {
                p_M_Warehouse_ID = para[i].GetParameterAsInt();
            }
            else if (m_docType!.DocBaseType == DocBaseTypeDistributionOrder & name == "ConsolidateDocument")
            {
                p_ConsolidateDocument = para[i].GetParameterAsBoolean();
            }
            else if (m_docType!.DocBaseType == DocBaseTypeDistributionOrder & name == "M_DistributionList_ID")
            {
                //	Java stores the parameter in p_M_DistributionList_ID, which is never read.
            }
            else if (m_docType!.DocBaseType == DocBaseTypeDistributionOrder & name == "IsRequiredDRP")
            {
                p_BasedInDamnd = para[i].GetParameterAsBoolean();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        p_M_DistributionRun_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("M_DistributionRun_ID=" + p_M_DistributionRun_ID
                                               + ", C_DocType_ID=" + p_C_DocType_ID
                                               + ", DatePromised=" + p_DatePromised
                                               + ", Test=" + p_IsTest);
        //	Distribution Run
        if (p_M_DistributionRun_ID == 0)
        {
            throw new ArgumentException("No Distribution Run ID");
        }

        m_run = new X_M_DistributionRun(GetCtx(), p_M_DistributionRun_ID, Get_TrxName());
        if (m_run.GetID() == 0)
        {
            throw new Exception("Distribution Run not found -  M_DistributionRun_ID=" + p_M_DistributionRun_ID);
        }

        m_runLines = GetLines();
        if (m_runLines.Length == 0)
        {
            throw new Exception("No active, non-zero Distribution Run Lines found");
        }

        //	Document Type
        if (p_C_DocType_ID == 0)
        {
            throw new ArgumentException("No Document Type ID");
        }

        m_docType = new MDocType(GetCtx(), p_C_DocType_ID, null);	//	outside trx
        if (m_docType.GetID() == 0)
        {
            throw new Exception("Document Type not found -  C_DocType_ID=" + p_C_DocType_ID);
        }

        //
        m_DateOrdered = DateTime.Now;
        if (p_DatePromised is null)
        {
            p_DatePromised = m_DateOrdered;
        }

        if (m_docType.DocBaseType == DocBaseTypeDistributionOrder & p_M_Warehouse_ID > 0)
        {
            if (p_BasedInDamnd)
            {
                if (InsertDetailsDistributionDemand() == 0)
                {
                    throw new Exception("No Lines");
                }
            }
            else	//	Create Temp Lines
            {
                if (InsertDetailsDistribution() == 0)
                {
                    throw new Exception("No Lines");
                }
            }
        }
        else
        {
            //	Create Temp Lines
            if (InsertDetails() == 0)
            {
                throw new Exception("No Lines");
            }
        }

        //	Order By Distribution Run Line
        m_details = MDistributionRunDetail.Get(GetCtx(), p_M_DistributionRun_ID, false, Get_TrxName());
        //	First Run -- Add & Round
        AddAllocations();

        //	Do Allocation
        var loops = 0;
        while (!IsAllocationEqTotal())
        {
            AdjustAllocation();
            AddAllocations();
            if (++loops > 10)
            {
                throw new Exception("Loop detected - more than 10 Allocation attempts");
            }
        }

        //	Order By Business Partner
        m_details = MDistributionRunDetail.Get(GetCtx(), p_M_DistributionRun_ID, true, Get_TrxName());

        //Implement Distribution Order
        if (m_docType.DocBaseType == DocBaseTypeDistributionOrder)
        {
            DistributionOrders();
        }
        else
        {
            //	Create Orders
            CreateOrders();
        }

        return "@Created@ #" + m_counter;
    }   //	doIt

    /// <summary>
    /// Returns the active, non-zero lines of the run.
    /// </summary>
    /// <returns>The run lines.</returns>
    /// <remarks>
    /// Port of <c>MDistributionRun.getLines(boolean)</c>, whose class is not on disk. The Java cache branch is omitted:
    /// the only caller in this process passes <c>reload = true</c>.
    /// </remarks>
    private MDistributionRunLine[] GetLines()
    {
        const string Sql = "SELECT * FROM M_DistributionRunLine "
                           + "WHERE M_DistributionRun_ID=? AND IsActive='Y' AND TotalQty IS NOT NULL AND TotalQty<> 0 ORDER BY Line";
        var list = new List<MDistributionRunLine>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { m_run.M_DistributionRun_ID }, m_run.Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MDistributionRunLine(m_run.GetCtx(), reader, m_run.Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }   //	getLines

    /// <summary>
    /// Insert Details.
    /// </summary>
    /// <returns>Number of rows inserted.</returns>
    private int InsertDetails()
    {
        //	Handle NULL
        var sql = "UPDATE M_DistributionRunLine SET MinQty = 0 WHERE MinQty IS NULL AND M_DistributionRun_ID=?";
        var no = DB.ExecuteUpdateEx(sql, new object?[] { p_M_DistributionRun_ID }, Get_TrxName());
        sql = "UPDATE M_DistributionListLine SET MinQty = 0 WHERE MinQty IS NULL";
        no = DB.ExecuteUpdateEx(sql, Get_TrxName());
        //	Total Ratio
        sql = "UPDATE M_DistributionList l "
              + "SET RatioTotal = (SELECT SUM(Ratio) FROM M_DistributionListLine ll "
              + " WHERE l.M_DistributionList_ID=ll.M_DistributionList_ID) "
              + "WHERE EXISTS (SELECT * FROM M_DistributionRunLine rl"
              + " WHERE l.M_DistributionList_ID=rl.M_DistributionList_ID"
              + " AND rl.M_DistributionRun_ID=?)";
        no = DB.ExecuteUpdateEx(sql, new object?[] { p_M_DistributionRun_ID }, Get_TrxName());

        //	Delete Old
        sql = "DELETE FROM T_DistributionRunDetail WHERE M_DistributionRun_ID=?";
        no = DB.ExecuteUpdateEx(sql, new object?[] { p_M_DistributionRun_ID }, Get_TrxName());
        log.Fine("insertDetails - deleted #" + no);
        //	Insert New
        sql = "INSERT INTO T_DistributionRunDetail "
              + "(M_DistributionRun_ID, M_DistributionRunLine_ID, M_DistributionList_ID, M_DistributionListLine_ID,"
              + "AD_Client_ID,AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
              + "C_BPartner_ID, C_BPartner_Location_ID, M_Product_ID,"
              + "Ratio, MinQty, Qty) "
              //
              + "SELECT rl.M_DistributionRun_ID, rl.M_DistributionRunLine_ID,"
              + "ll.M_DistributionList_ID, ll.M_DistributionListLine_ID, "
              + "rl.AD_Client_ID,rl.AD_Org_ID, rl.IsActive, rl.Created,rl.CreatedBy, rl.Updated,rl.UpdatedBy,"
              + "ll.C_BPartner_ID, ll.C_BPartner_Location_ID, rl.M_Product_ID, "
              + "ll.Ratio, "
              + "CASE WHEN rl.MinQty > ll.MinQty THEN rl.MinQty ELSE ll.MinQty END, "
              + "(ll.Ratio/l.RatioTotal*rl.TotalQty)"
              + "FROM M_DistributionRunLine rl"
              + " INNER JOIN M_DistributionList l ON (rl.M_DistributionList_ID=l.M_DistributionList_ID)"
              + " INNER JOIN M_DistributionListLine ll ON (rl.M_DistributionList_ID=ll.M_DistributionList_ID) "
              + "WHERE rl.M_DistributionRun_ID=?"
              + " AND l.RatioTotal<>0 AND rl.IsActive='Y' AND ll.IsActive='Y'";
        no = DB.ExecuteUpdateEx(sql, new object?[] { p_M_DistributionRun_ID }, Get_TrxName());
        log.Fine("inserted #" + no);
        return no;
    }   //	insertDetails

    /// <summary>
    /// Add up Allocations.
    /// </summary>
    private void AddAllocations()
    {
        //	Reset
        for (var j = 0; j < m_runLines.Length; j++)
        {
            var runLine = m_runLines[j];
            runLine.ResetCalculations();
        }

        //	Add Up
        for (var i = 0; i < m_details.Length; i++)
        {
            var detail = m_details[i];
            for (var j = 0; j < m_runLines.Length; j++)
            {
                var runLine = m_runLines[j];
                if (runLine.M_DistributionRunLine_ID == detail.M_DistributionRunLine_ID)
                {
                    //	Round
                    detail.Round(runLine.GetUOMPrecision());
                    //	Add
                    runLine.AddActualMin(detail.MinQty);
                    runLine.AddActualQty(detail.Qty);
                    runLine.AddActualAllocation(detail.GetActualAllocation());
                    runLine.SetMaxAllocation(detail.GetActualAllocation(), false);
                    //
                    log.Fine("RunLine=" + runLine.Line
                                           + ": BP_ID=" + detail.C_BPartner_ID
                                           + ", Min=" + detail.MinQty
                                           + ", Qty=" + detail.Qty
                                           + ", Allocation=" + detail.GetActualAllocation());
                    continue;
                }
            }
        }	//	for all detail lines

        //	Info
        for (var j = 0; j < m_runLines.Length; j++)
        {
            var runLine = m_runLines[j];
            log.Fine("Run - " + runLine.GetInfo());
        }
    }   //	addAllocations

    /// <summary>
    /// Is Allocation Equals Total.
    /// </summary>
    /// <returns><see langword="true"/> if allocation equals total.</returns>
    /// <exception cref="Exception">When the sum of the minimum quantities exceeds the total quantity.</exception>
    private bool IsAllocationEqTotal()
    {
        var allocationEqTotal = true;
        //	Check total min qty & delta
        for (var j = 0; j < m_runLines.Length; j++)
        {
            var runLine = m_runLines[j];
            if (runLine.IsActualMinGtTotal())
            {
                throw new Exception("Line " + runLine.Line
                                           + " Sum of Min Qty=" + runLine.GetActualMin()
                                           + " is greater than Total Qty=" + runLine.TotalQty);
            }

            if (allocationEqTotal && !runLine.IsActualAllocationEqTotal())
            {
                allocationEqTotal = false;
            }
        }	//	for all run lines

        log.Info("=" + allocationEqTotal);
        return allocationEqTotal;
    }   //	isAllocationEqTotal

    /// <summary>
    /// Adjust Allocation.
    /// </summary>
    private void AdjustAllocation()
    {
        for (var j = 0; j < m_runLines.Length; j++)
        {
            AdjustAllocation(j);
        }
    }   //	adjustAllocation

    /// <summary>
    /// Adjust Run Line Allocation.
    /// </summary>
    /// <param name="index">Run line index.</param>
    private void AdjustAllocation(int index)
    {
        var runLine = m_runLines[index];
        var difference = runLine.GetActualAllocationDiff() ?? 0m;
        if (difference == 0m)
        {
            return;
        }

        //	Adjust when difference is -1->1 or last difference is the same
        var adjustBiggest = Math.Abs(difference) <= 1m
                            || Math.Abs(difference) == Math.Abs(runLine.GetLastDifference() ?? 0m);
        log.Fine("Line=" + runLine.Line
                          + ", Diff=" + difference + ", Adjust=" + adjustBiggest);
        //	Adjust Biggest Amount
        if (adjustBiggest)
        {
            for (var i = 0; i < m_details.Length; i++)
            {
                var detail = m_details[i];
                if (runLine.M_DistributionRunLine_ID == detail.M_DistributionRunLine_ID)
                {
                    log.Fine("Biggest - DetailAllocation=" + detail.GetActualAllocation()
                                                          + ", MaxAllocation=" + runLine.GetMaxAllocation()
                                                          + ", Qty Difference=" + difference);
                    if (detail.GetActualAllocation() == (runLine.GetMaxAllocation() ?? 0m)
                        && detail.IsCanAdjust())
                    {
                        detail.AdjustQty(difference);
                        detail.SaveEx();
                        return;
                    }
                }
            }	//	for all detail lines

            throw new Exception("Cannot adjust Difference = " + difference
                                                                 + " - You need to change Total Qty or Min Qty");
        }
        else	//	Distibute
        {
            //	New Total Ratio
            var ratioTotal = 0m;
            for (var i = 0; i < m_details.Length; i++)
            {
                var detail = m_details[i];
                if (runLine.M_DistributionRunLine_ID == detail.M_DistributionRunLine_ID)
                {
                    if (detail.IsCanAdjust())
                    {
                        ratioTotal = ratioTotal + (detail.Ratio ?? 0m);
                    }
                }
            }

            if (ratioTotal == 0m)
            {
                throw new Exception("Cannot distribute Difference = " + difference
                                                                      + " - You need to change Total Qty or Min Qty");
            }

            //	Distribute
            for (var i = 0; i < m_details.Length; i++)
            {
                var detail = m_details[i];
                if (runLine.M_DistributionRunLine_ID == detail.M_DistributionRunLine_ID)
                {
                    if (detail.IsCanAdjust())
                    {
                        //	Java: multiply(difference).divide(ratioTotal, RoundingMode.HALF_UP) - the decimal
                        //	division keeps the dividend's scale.
                        var diffRatio = (detail.Ratio ?? 0m) * difference / ratioTotal;
                        log.Fine("Detail=" + detail
                                            + ", Allocation=" + detail.GetActualAllocation()
                                            + ", DiffRatio=" + diffRatio);
                        detail.AdjustQty(diffRatio);
                        detail.SaveEx();
                    }
                }
            }
        }

        runLine.SetLastDifference(difference);
    }   //	adjustAllocation

    /// <summary>
    /// Create Orders.
    /// </summary>
    /// <returns><see langword="true"/> if created.</returns>
    /// <remarks>
    /// Substitutions: <c>MBPartner</c> → <see cref="X_C_BPartner"/>, <c>MOrder</c> → <see cref="X_C_Order"/>,
    /// <c>MOrderLine</c> → <see cref="X_C_OrderLine"/>.
    /// <para>
    /// Gaps (all MOrder/MOrderLine behaviour that does not exist on disk): <c>MOrder</c>'s constructor/beforeSave
    /// defaults (document numbering, organisation defaults, prices lists validation) and <c>MOrderLine.setPrice()</c>
    /// (price-list lookup, tax, UOM conversion) are not reproduced; the created order lines therefore carry quantities
    /// but no computed price, and <c>MOrderLine.setProduct()</c> is reduced to the product column instead of also
    /// setting the UOM and tax. The Java exceptions <c>BPartnerNoShipToAddressException</c> /
    /// <c>BPartnerNoBillToAddressException</c> take an <c>I_C_BPartner</c> argument in this port; the equivalent
    /// message code is thrown as an <see cref="AdempiereException"/> instead.
    /// </para>
    /// </remarks>
    private bool CreateOrders()
    {
        //	Get Counter Org/BP
        var runAD_Org_ID = m_run.AD_Org_ID;
        if (runAD_Org_ID == 0)
        {
            runAD_Org_ID = Env.GetAD_Org_ID(GetCtx());
        }

        var runOrg = MOrg.Get(GetCtx(), runAD_Org_ID);
        var runC_BPartner_ID = runOrg.GetLinkedC_BPartner_ID(Get_TrxName());
        var counter = !IsCreateSingleOrder()         //	no single Order
                      && runC_BPartner_ID > 0         //	Org linked to BP
                      && m_docType.IsSOTrx != "Y";    //	PO
        var runBPartner = counter ? new X_C_BPartner(GetCtx(), runC_BPartner_ID, Get_TrxName()) : null;
        if (!counter || runBPartner is null || runBPartner.GetID() != runC_BPartner_ID)
        {
            counter = false;
        }

        if (counter)
        {
            log.Info("RunBP=" + runBPartner
                               + " - " + m_docType);
        }

        log.Info("Single=" + IsCreateSingleOrder()
                            + " - " + m_docType + ",SO=" + (m_docType.IsSOTrx == "Y"));
        log.Fine("Counter=" + counter
                            + ",C_BPartner_ID=" + runC_BPartner_ID + "," + runBPartner);
        //
        X_C_BPartner? bp = null;
        X_C_Order? singleOrder = null;
        MProduct? product = null;
        //	Consolidated Order
        if (IsCreateSingleOrder())
        {
            bp = new X_C_BPartner(GetCtx(), m_run.C_BPartner_ID, Get_TrxName());
            if (bp.GetID() == 0)
            {
                throw new ArgumentException("Business Partner not found - C_BPartner_ID=" + m_run.C_BPartner_ID);
            }

            //
            if (!p_IsTest)
            {
                singleOrder = new X_C_Order(GetCtx(), 0, Get_TrxName());
                singleOrder.C_DocTypeTarget_ID = m_docType.C_DocType_ID;
                singleOrder.Set_ValueOfColumn(X_C_Order.COLUMNNAME_C_DocType_ID, m_docType.C_DocType_ID);
                singleOrder.IsSOTrx = m_docType.IsSOTrx;
                SetBusinessPartner(singleOrder, bp);
                if (m_run.C_BPartner_Location_ID != 0)
                {
                    singleOrder.C_BPartner_Location_ID = m_run.C_BPartner_Location_ID;
                }

                singleOrder.DateOrdered = m_DateOrdered;
                singleOrder.DatePromised = p_DatePromised;
                if (!singleOrder.Save())
                {
                    log.Log(LogLevel.Severe, "Order not saved");
                    return false;
                }

                m_counter++;
            }
        }

        var lastC_BPartner_ID = 0;
        var lastC_BPartner_Location_ID = 0;
        X_C_Order? order = null;
        //	For all lines
        for (var i = 0; i < m_details.Length; i++)
        {
            var detail = m_details[i];

            //	Create Order Header
            if (IsCreateSingleOrder())
            {
                order = singleOrder;
            }
            //	New Business Partner
            else if (lastC_BPartner_ID != detail.C_BPartner_ID
                     || lastC_BPartner_Location_ID != detail.C_BPartner_Location_ID)
            {
                //	finish order
                order = null;
            }

            lastC_BPartner_ID = detail.C_BPartner_ID;
            lastC_BPartner_Location_ID = detail.C_BPartner_Location_ID;

            //	New Order
            if (order is null)
            {
                bp = new X_C_BPartner(GetCtx(), detail.C_BPartner_ID, Get_TrxName());
                if (!p_IsTest)
                {
                    order = new X_C_Order(GetCtx(), 0, Get_TrxName());
                    order.C_DocTypeTarget_ID = m_docType.C_DocType_ID;
                    order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_C_DocType_ID, m_docType.C_DocType_ID);
                    order.IsSOTrx = m_docType.IsSOTrx;
                    //	Counter Doc
                    if (counter && GetOrgBpId(bp) > 0)
                    {
                        log.Fine("Counter - From_BPOrg=" + bp.AD_OrgBP_ID
                                                            + "-" + bp + ", To_BP=" + runBPartner);
                        order.Set_ValueOfColumn("AD_Org_ID", GetOrgBpId(bp));
                        var oi = MOrgInfo.Get(GetCtx(), GetOrgBpId(bp), Get_TrxName())!;
                        if (oi.M_Warehouse_ID > 0)
                        {
                            order.M_Warehouse_ID = oi.M_Warehouse_ID;
                        }

                        SetBusinessPartner(order, runBPartner);
                    }
                    else	//	normal
                    {
                        log.Fine("From_Org=" + runAD_Org_ID
                                              + ", To_BP=" + bp);
                        order.AD_Org_ID = runAD_Org_ID;
                        SetBusinessPartner(order, bp);
                        if (detail.C_BPartner_Location_ID != 0)
                        {
                            order.C_BPartner_Location_ID = detail.C_BPartner_Location_ID;
                        }
                    }

                    order.DateOrdered = m_DateOrdered;
                    order.DatePromised = p_DatePromised;
                    if (!order.Save())
                    {
                        log.Log(LogLevel.Severe, "Order not saved");
                        return false;
                    }
                }
            }

            //	Line
            if (product is null || product.M_Product_ID != detail.M_Product_ID)
            {
                product = MProduct.Get(GetCtx(), detail.M_Product_ID);
            }

            if (p_IsTest)
            {
                AddLog(0, null, detail.GetActualAllocation(),
                    bp!.Name + " - " + product?.Name);
                continue;
            }

            //	Create Order Line
            var line = new X_C_OrderLine(GetCtx(), 0, Get_TrxName());
            SetOrderLineParent(line, order!);
            if (counter && GetOrgBpId(bp!) > 0)
            {
                //	don't overwrite counter doc
            }
            else	//	normal - optionally overwrite
            {
                line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_BPartner_ID, detail.C_BPartner_ID);
                if (detail.C_BPartner_Location_ID != 0)
                {
                    line.C_BPartner_Location_ID = detail.C_BPartner_Location_ID;
                }
            }

            //
            line.M_Product_ID = product!.M_Product_ID;
            line.QtyEntered = detail.GetActualAllocation();
            line.QtyOrdered = detail.GetActualAllocation();
            //	line.setPrice(); - gap: MOrderLine price-list/tax/UOM logic is not ported (see remarks).
            if (!line.Save())
            {
                log.Log(LogLevel.Severe, "OrderLine not saved");
                return false;
            }

            AddLog(0, null, detail.GetActualAllocation(), order!.DocumentNo
                                                         + ": " + (bp?.Name ?? "") + " - " + (product?.Name ?? ""));
        }

        //	finish order
        order = null;

        return true;
    }   //	createOrders

    /// <summary>
    /// Insert Details.
    /// </summary>
    /// <returns>Number of rows inserted.</returns>
    private int InsertDetailsDistributionDemand()
    {
        //	Handle NULL
        var sql = "UPDATE M_DistributionRunLine SET MinQty = 0 WHERE MinQty IS NULL";
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        sql = "UPDATE M_DistributionListLine SET MinQty = 0 WHERE MinQty IS NULL";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        //	Delete Old
        sql = "DELETE FROM T_DistributionRunDetail WHERE M_DistributionRun_ID="
              + p_M_DistributionRun_ID;
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        log.Fine("insertDetails - deleted #" + no);

        //	Insert New
        sql = "INSERT INTO T_DistributionRunDetail "
              + "(M_DistributionRun_ID, M_DistributionRunLine_ID, M_DistributionList_ID, M_DistributionListLine_ID,"
              + "AD_Client_ID,AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
              + "C_BPartner_ID, C_BPartner_Location_ID, M_Product_ID,"
              + "Ratio, MinQty, Qty) "
              + "SELECT MAX(rl.M_DistributionRun_ID), MAX(rl.M_DistributionRunLine_ID),MAX(ll.M_DistributionList_ID), MAX(ll.M_DistributionListLine_ID), "
              + "MAX(rl.AD_Client_ID),MAX(rl.AD_Org_ID), MAX(rl.IsActive), MAX(rl.Created),MAX(rl.CreatedBy), MAX(rl.Updated),MAX(rl.UpdatedBy), "
              + "MAX(ll.C_BPartner_ID), MAX(ll.C_BPartner_Location_ID), MAX(rl.M_Product_ID),"
              // Ration for this process is equal QtyToDeliver
              + "COALESCE (SUM(ol.QtyOrdered-ol.QtyDelivered-TargetQty), 0) , "
              // Min Qty for this process is equal to TargetQty
              + " 0 , 0 FROM M_DistributionRunLine rl "
              + "INNER JOIN M_DistributionList l ON (rl.M_DistributionList_ID=l.M_DistributionList_ID) "
              + "INNER JOIN M_DistributionListLine ll ON (rl.M_DistributionList_ID=ll.M_DistributionList_ID) "
              + "INNER JOIN DD_Order o ON (o.C_BPartner_ID=ll.C_BPartner_ID AND o.DocStatus IN ('DR','IN')) "
              + "INNER JOIN DD_OrderLine ol ON (ol.DD_Order_ID=o.DD_Order_ID AND ol.M_Product_ID=rl.M_Product_ID) "
              + "INNER JOIN M_Locator loc ON (loc.M_Locator_ID=ol.M_Locator_ID AND loc.M_Warehouse_ID=" + p_M_Warehouse_ID + ") "
              + "WHERE rl.M_DistributionRun_ID=" + p_M_DistributionRun_ID + " AND rl.IsActive='Y' AND ll.IsActive='Y' AND ol.DatePromised <= " + DatePromisedSql()
              + " GROUP BY o.M_Shipper_ID , ll.C_BPartner_ID, ol.M_Product_ID";
        //+ " BETWEEN "+ DB.TO_DATE(p_DatePromised)  +" AND "+ DB.TO_DATE(p_DatePromised_To)
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        var records = new Query(GetCtx(),
                X_T_DistributionRunDetail.Table_Name,
                MDistributionRunDetail.COLUMNNAME_M_DistributionRun_ID + "=?",
                Get_TrxName()).SetParameters(new object?[] { p_M_DistributionRun_ID }).List<MDistributionRunDetail>();

        foreach (var record in records)
        {
            var drl = (MDistributionRunLine)MTable.Get(GetCtx(), X_M_DistributionRunLine.Table_ID)!
                .GetPO(record.M_DistributionRunLine_ID, Get_TrxName())!;
            var product = MProduct.Get(GetCtx(), record.M_Product_ID)!;
            var ration = record.Ratio ?? 0m;
            var totalration = GetQtyDemand(record.M_Product_ID) ?? 0m;
            log.Info("Value:" + product.Value);
            log.Info("Product:" + product.Name);
            log.Info("Qty To Deliver:" + record.Ratio);
            log.Info("Qty Target:" + record.MinQty);
            log.Info("Qty Total Available:" + drl.TotalQty);
            log.Info("Qty Total Demand:" + totalration);
            var factor = Math.Round(ration / totalration, 12, MidpointRounding.AwayFromZero);
            record.Qty = (drl.TotalQty ?? 0m) * factor;
            record.SaveEx();
        }

        log.Fine("inserted #" + no);
        return no;
    }   //	insertDetails

    /// <summary>
    /// Returns the demanded quantity of a product.
    /// </summary>
    /// <param name="M_Product_ID">Product.</param>
    /// <returns>The summed demand, or <c>0</c> when the query fails.</returns>
    private decimal? GetQtyDemand(int M_Product_ID)
    {
        var sql = new System.Text.StringBuilder("SELECT SUM (QtyOrdered-QtyDelivered-TargetQty)  FROM DD_OrderLine ol INNER JOIN M_Locator l ON (l.M_Locator_ID=ol.M_Locator_ID) INNER JOIN DD_Order o ON (o.DD_Order_ID=ol.DD_Order_ID) ");
        //sql.append(" WHERE o.DocStatus IN ('DR','IN') AND ol.DatePromised BETWEEN ? AND ? AND l.M_Warehouse_ID=? AND ol.M_Product_ID=? GROUP BY M_Product_ID, l.M_Warehouse_ID");
        sql.Append(" WHERE o.DocStatus IN ('DR','IN') AND ol.DatePromised <= ? AND l.M_Warehouse_ID=? AND ol.M_Product_ID=? GROUP BY M_Product_ID, l.M_Warehouse_ID");

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(),
                new object?[] { p_DatePromised, p_M_Warehouse_ID, M_Product_ID }, Get_TrxName());
            //	Java's finally closes the reader/statement; the using declarations do that here.
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                return reader.IsDBNull(0) ? null : reader.GetDecimal(0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "doIt - " + sql, e);
            return 0m;
        }

        return 0m;
    }

    /// <summary>
    /// Insert Details.
    /// </summary>
    /// <returns>Number of rows inserted.</returns>
    private int InsertDetailsDistribution()
    {
        //	Handle NULL
        var sql = "UPDATE M_DistributionRunLine SET MinQty = 0 WHERE MinQty IS NULL";
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        sql = "UPDATE M_DistributionListLine SET MinQty = 0 WHERE MinQty IS NULL";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        //	Delete Old
        sql = "DELETE FROM T_DistributionRunDetail WHERE M_DistributionRun_ID="
              + p_M_DistributionRun_ID;
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        log.Fine("insertDetails - deleted #" + no);

        //	Insert New
        sql = "INSERT INTO T_DistributionRunDetail "
              + "(M_DistributionRun_ID, M_DistributionRunLine_ID, M_DistributionList_ID, M_DistributionListLine_ID,"
              + "AD_Client_ID,AD_Org_ID, IsActive, Created,CreatedBy, Updated,UpdatedBy,"
              + "C_BPartner_ID, C_BPartner_Location_ID, M_Product_ID,"
              + "Ratio, MinQty, Qty) "
              + "SELECT rl.M_DistributionRun_ID, rl.M_DistributionRunLine_ID,ll.M_DistributionList_ID, ll.M_DistributionListLine_ID, "
              + "rl.AD_Client_ID,rl.AD_Org_ID, rl.IsActive, rl.Created,rl.CreatedBy, rl.Updated,rl.UpdatedBy, "
              + "ll.C_BPartner_ID, ll.C_BPartner_Location_ID, rl.M_Product_ID, 0 , "
              + "ol.TargetQty AS MinQty , 0 FROM M_DistributionRunLine rl "
              + "INNER JOIN M_DistributionList l ON (rl.M_DistributionList_ID=l.M_DistributionList_ID) "
              + "INNER JOIN M_DistributionListLine ll ON (rl.M_DistributionList_ID=ll.M_DistributionList_ID) "
              + "INNER JOIN DD_Order o ON (o.C_BPartner_ID=ll.C_BPartner_ID) "
              + "INNER JOIN DD_OrderLine ol ON (ol.DD_Order_ID=o.DD_Order_ID AND ol.M_Product_ID=rl.M_Product_ID) AND ol.DatePromised"
              //+ " BETWEEN " + DB.TO_DATE(p_DatePromised)  +" AND "+ DB.TO_DATE(p_DatePromised_To)
              + "<=" + DatePromisedSql()
              + " INNER JOIN M_Locator loc ON (loc.M_Locator_ID=ol.M_Locator_ID AND loc.M_Warehouse_ID=" + p_M_Warehouse_ID + ") "
              + " WHERE rl.M_DistributionRun_ID=" + p_M_DistributionRun_ID + " AND l.RatioTotal<>0 AND rl.IsActive='Y' AND ll.IsActive='Y'";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        var query = MTable.Get(GetCtx(), X_T_DistributionRunDetail.Table_ID)!
            .CreateQuery(MDistributionRunDetail.COLUMNNAME_M_DistributionRun_ID + "=?", Get_TrxName());
        query.SetParameters(p_M_DistributionRun_ID);

        var records = query.List<MDistributionRunDetail>();

        foreach (var record in records)
        {
            var total_ration = DB.GetSQLValueBDEx(Get_TrxName(),
                "SELECT SUM(Ratio) FROM T_DistributionRunDetail WHERE M_DistributionRun_ID=? AND M_Product_ID=? GROUP BY  M_Product_ID",
                p_M_DistributionRun_ID, record.M_Product_ID);
            var drl = (MDistributionRunLine)MTable.Get(GetCtx(), X_M_DistributionRunLine.Table_ID)!
                .GetPO(record.M_DistributionRunLine_ID, Get_TrxName())!;
            var ration = record.Ratio ?? 0m;
            //	Java: ration.divide(total_ration, RoundingMode.HALF_UP) - a null sum throws in Java too.
            var factor = ration / (total_ration ?? 0m);
            record.Qty = factor * (drl.TotalQty ?? 0m);
            record.SaveEx();
        }

        log.Fine("inserted #" + no);
        return no;
    }   //	insertDetails

    /// <summary>
    /// Create Orders.
    /// </summary>
    /// <returns><see langword="true"/> if created.</returns>
    private bool DistributionOrders()
    {
        //The Quantity Available is distribute with respect to Distribution Order Demand
        if (p_BasedInDamnd)
        {
            var M_Warehouse_ID = 0;
            if (p_M_Warehouse_ID <= 0)
            {
            var oiSourceA = MOrgInfo.Get(GetCtx(), m_run.AD_Org_ID, Get_TrxName())!;
            var mSourceA = MWarehouse.Get(GetCtx(), oiSourceA.M_Warehouse_ID)!;
            if (mSourceA.GetID() == 0)
                {
                    throw new AdempiereException("Do not exist Defautl Warehouse Source");
                }

                M_Warehouse_ID = mSourceA.M_Warehouse_ID;
            }
            else
            {
                M_Warehouse_ID = p_M_Warehouse_ID;
            }

            //			For all lines
            for (var i = 0; i < m_details.Length; i++)
            {
                var detail = m_details[i];

                var distributionOrderLine = new Query(GetCtx(), X_DD_OrderLine.Table_Name, "M_Product_ID = ? AND DatePromised <= ?"
                        + " AND EXISTS(SELECT 1 FROM DD_Order o WHERE o.DD_Order_ID = DD_OrderLine.DD_Order_ID AND o.DocStatus IN('DR','IN') AND o.C_BPartner_ID = ?)"
                        + " AND EXISTS(SELECT 1 FROM M_Locator l WHERE l.M_Locator_ID = DD_OrderLine.M_Locator_ID AND l.M_Warehouse_ID = ?)", Get_TrxName())
                    .SetParameters(detail.M_Product_ID, p_DatePromised, detail.C_BPartner_ID, M_Warehouse_ID)
                    .First<X_DD_OrderLine>();
                if (distributionOrderLine is not null)
                {
                    distributionOrderLine.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_M_Product_ID, detail.M_Product_ID);
                    var targetQuantity = distributionOrderLine.TargetQty ?? 0m;
                    distributionOrderLine.ConfirmedQty = targetQuantity + detail.GetActualAllocation();
                    if (p_M_Warehouse_ID > 0)
                    {
                        distributionOrderLine.Description = Msg.Translate(GetCtx(), "PlannedQty");
                    }
                    else
                    {
                        distributionOrderLine.Description = m_run.Name;
                    }

                    distributionOrderLine.SaveEx();
                }
            }

            return true;
        }

        //		Get Counter Org/BP
        var runAD_Org_ID = m_run.AD_Org_ID;
        if (runAD_Org_ID == 0)
        {
            runAD_Org_ID = Env.GetAD_Org_ID(GetCtx());
        }

        var runOrg = MOrg.Get(GetCtx(), runAD_Org_ID);
        var runC_BPartner_ID = runOrg.GetLinkedC_BPartner_ID(Get_TrxName());
        var counter = !IsCreateSingleOrder()         //	no single Order
                      && runC_BPartner_ID > 0         //	Org linked to BP
                      && m_docType.IsSOTrx != "Y";    //	PO
        var runBPartner = counter ? new X_C_BPartner(GetCtx(), runC_BPartner_ID, Get_TrxName()) : null;
        if (!counter || runBPartner is null || runBPartner.GetID() != runC_BPartner_ID)
        {
            counter = false;
        }

        if (counter)
        {
            log.Info("RunBP=" + runBPartner
                               + " - " + m_docType);
        }

        log.Info("Single=" + IsCreateSingleOrder()
                            + " - " + m_docType + ",SO=" + (m_docType.IsSOTrx == "Y"));
        log.Fine("Counter=" + counter
                            + ",C_BPartner_ID=" + runC_BPartner_ID + "," + runBPartner);
        //
        X_C_BPartner? bp = null;
        X_DD_Order? singleOrder = null;
        MProduct? product = null;

        MWarehouse m_source;
        MLocator? m_locator;
        MWarehouse? m_target;
        MLocator? m_locator_to;
        MWarehouse[] ws;

        var oiSourceB = MOrgInfo.Get(GetCtx(), m_run.AD_Org_ID, Get_TrxName())!;
        var sourceWarehouse = MWarehouse.Get(GetCtx(), oiSourceB.M_Warehouse_ID)!;
        if (sourceWarehouse.GetID() == 0)
        {
            throw new AdempiereException("Do not exist Defautl Warehouse Source");
        }

        m_source = sourceWarehouse;

        m_locator = MLocator.GetDefault(m_source);

        //get the warehouse in transit
        ws = MWarehouse.GetInTransitForOrg(GetCtx(), m_source.AD_Org_ID);

        if (ws.Length == 0)
        {
            throw new AdempiereException("Warehouse Intransit do not found");
        }

        //	Consolidated Single Order
        if (IsCreateSingleOrder())
        {
            bp = new X_C_BPartner(GetCtx(), m_run.C_BPartner_ID, Get_TrxName());
            if (bp.GetID() == 0)
            {
                throw new ArgumentException("Business Partner not found - C_BPartner_ID=" + m_run.C_BPartner_ID);
            }

            //
            if (!p_IsTest)
            {
                singleOrder = new X_DD_Order(GetCtx(), 0, Get_TrxName());
                singleOrder.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_C_DocType_ID, m_docType.C_DocType_ID);
                singleOrder.IsSOTrx = m_docType.IsSOTrx;
                SetBusinessPartner(singleOrder, bp);
                if (m_run.C_BPartner_Location_ID != 0)
                {
                    singleOrder.C_BPartner_Location_ID = m_run.C_BPartner_Location_ID;
                }

                singleOrder.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_DateOrdered, m_DateOrdered);
                singleOrder.DatePromised = p_DatePromised;
                singleOrder.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_M_Warehouse_ID, ws[0].M_Warehouse_ID);
                singleOrder.SaveEx();
                m_counter++;
            }
        }

        var lastC_BPartner_ID = 0;
        var lastC_BPartner_Location_ID = 0;
        X_DD_Order? order = null;

        //	For all lines
        for (var i = 0; i < m_details.Length; i++)
        {
            var detail = m_details[i];

            //	Create Order Header
            if (IsCreateSingleOrder())
            {
                order = singleOrder;
            }
            //	New Business Partner
            else if (lastC_BPartner_ID != detail.C_BPartner_ID
                     || lastC_BPartner_Location_ID != detail.C_BPartner_Location_ID)
            {
                //	finish order
                order = null;
            }

            lastC_BPartner_ID = detail.C_BPartner_ID;
            lastC_BPartner_Location_ID = detail.C_BPartner_Location_ID;

            bp = new X_C_BPartner(GetCtx(), detail.C_BPartner_ID, Get_TrxName());
            var oi_target = MOrgInfo.Get(GetCtx(), GetOrgBpId(bp), Get_TrxName())!;
            m_target = MWarehouse.Get(GetCtx(), oi_target.M_Warehouse_ID)!;
            if (m_target.GetID() == 0)
            {
                throw new AdempiereException("Do not exist Default Warehouse Target");
            }

            m_locator_to = MLocator.GetDefault(m_target);

            if (m_locator is null || m_locator_to is null)
            {
                throw new AdempiereException("Do not exist default Locator for Warehouses");
            }

            if (p_ConsolidateDocument)
            {
                var whereClause = "DocStatus IN ('DR','IN') AND AD_Org_ID=" + bp.AD_OrgBP_ID + " AND " +
                                  X_C_Order.COLUMNNAME_C_BPartner_ID + "=? AND " +
                                  X_C_Order.COLUMNNAME_M_Warehouse_ID + "=?  AND " +
                                  X_C_Order.COLUMNNAME_DatePromised + "<=? ";

                //	Java queries C_Order (MOrder.Table_Name) and casts the row to X_DD_Order, which throws a
                //	ClassCastException; the downcast through PO reproduces that failure point.
                order = CastToDistributionOrder(
                    new Query(GetCtx(), X_C_Order.Table_Name, whereClause, Get_TrxName())
                        .SetParameters(new object?[] { lastC_BPartner_ID, ws[0].M_Warehouse_ID, p_DatePromised })
                        .SetOrderBy(X_C_Order.COLUMNNAME_DatePromised + " DESC")
                        .First<X_C_Order>());
            }

            //	New Order
            if (order is null)
            {
                if (!p_IsTest)
                {
                    order = new X_DD_Order(GetCtx(), 0, Get_TrxName());
                    order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_AD_Org_ID, bp.AD_OrgBP_ID);
                    order.IsSOTrx = m_docType.IsSOTrx;

                    //	Counter Doc
                    if (counter && GetOrgBpId(bp) > 0)
                    {
                        log.Fine("Counter - From_BPOrg=" + bp.AD_OrgBP_ID
                                                            + "-" + bp + ", To_BP=" + runBPartner);
                        order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_AD_Org_ID, bp.AD_OrgBP_ID);
                        if (ws[0].M_Warehouse_ID > 0)
                        {
                            order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_M_Warehouse_ID, ws[0].M_Warehouse_ID);
                        }

                        SetBusinessPartner(order, runBPartner);
                    }
                    else	//	normal
                    {
                        log.Fine("From_Org=" + runAD_Org_ID
                                              + ", To_BP=" + bp);
                        order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_AD_Org_ID, bp.AD_OrgBP_ID);
                        SetBusinessPartner(order, bp);
                        if (detail.C_BPartner_Location_ID != 0)
                        {
                            order.C_BPartner_Location_ID = detail.C_BPartner_Location_ID;
                        }
                    }

                    order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_M_Warehouse_ID, ws[0].M_Warehouse_ID);
                    order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_DateOrdered, m_DateOrdered);
                    order.DatePromised = p_DatePromised;
                    order.IsInDispute = "N";
                    order.IsInTransit = "N";
                    order.SaveEx();
                }
            }

            //	Line
            if (product is null || product.M_Product_ID != detail.M_Product_ID)
            {
                product = MProduct.Get(GetCtx(), detail.M_Product_ID);
            }

            if (p_IsTest)
            {
                AddLog(0, null, detail.GetActualAllocation(),
                    bp.Name + " - " + product?.Name);
                continue;
            }

            if (p_ConsolidateDocument)
            {
                var sql = "SELECT DD_OrderLine_ID FROM DD_OrderLine ol INNER JOIN DD_Order o ON (o.DD_Order_ID=ol.DD_Order_ID) WHERE o.DocStatus IN ('DR','IN') AND o.C_BPartner_ID = ? AND M_Product_ID=? AND  ol.M_Locator_ID=?  AND ol.DatePromised <= ?";
                var DD_OrderLine_ID = DB.GetSQLValueEx(Get_TrxName(), sql, new object?[] { detail.C_BPartner_ID, product!.M_Product_ID, m_locator.M_Locator_ID, p_DatePromised });
                if (DD_OrderLine_ID <= 0)
                {
                    var line = GetDistributionOrderLineInstanceFromParent(order!);
                    line.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_AD_Org_ID, bp.AD_OrgBP_ID);
                    line.M_Locator_ID = m_locator.M_Locator_ID;
                    line.M_LocatorTo_ID = m_locator_to.M_Locator_ID;
                    line.IsInvoiced = "N";
                    line.M_Product_ID = product!.M_Product_ID;
                    var QtyAllocation = detail.GetActualAllocation();
                    line.QtyEntered = QtyAllocation;
                    line.QtyOrdered = QtyAllocation;
                    line.TargetQty = 0m;
                    var Description = "";
                    if (m_run.Name is not null)
                    {
                        Description = Description + m_run.Name;
                    }

                    line.Description = Description + " " + Msg.Translate(GetCtx(), "Qty") + " = " + QtyAllocation + " ";
                    //line.setConfirmedQty(QtyAllocation);
                    line.SaveEx();
                }
                else
                {
                    var line = new X_DD_OrderLine(GetCtx(), DD_OrderLine_ID, Get_TrxName());
                    var QtyAllocation = detail.GetActualAllocation();
                    var Description = line.Description;
                    if (Description is null)
                    {
                        Description = "";
                    }

                    if (m_run.Name is not null)
                    {
                        Description = Description + m_run.Name;
                    }

                    line.Description = Description + " " + Msg.Translate(GetCtx(), "Qty") + " = " + QtyAllocation + " ";
                    var quantityentered = line.QtyEntered ?? 0m;
                    line.QtyEntered = quantityentered + QtyAllocation;
                    line.QtyOrdered = quantityentered + QtyAllocation;
                    //line.setConfirmedQty(line.getConfirmedQty().add( QtyAllocation));
                    line.SaveEx();
                }
            }
            else
            {
                //	Create Order Line
                var line = GetDistributionOrderLineInstanceFromParent(order!);
                if (counter && GetOrgBpId(bp) > 0)
                {
                    //	don't overwrite counter doc
                }
                /*else	//	normal - optionally overwrite
                {
                    line.setC_BPartner_ID(detail.getC_BPartner_ID());
                    if (detail.getC_BPartner_Location_ID() != 0)
                        line.setC_BPartner_Location_ID(detail.getC_BPartner_Location_ID());
                }*/
                //
                line.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_AD_Org_ID, bp.AD_OrgBP_ID);
                line.M_Locator_ID = m_locator.M_Locator_ID;
                line.M_LocatorTo_ID = m_locator_to.M_Locator_ID;
                line.IsInvoiced = "N";
                line.M_Product_ID = product!.M_Product_ID;
                line.QtyEntered = detail.GetActualAllocation();
                line.QtyOrdered = detail.GetActualAllocation();
                line.TargetQty = 0m;
                var Description = "";
                if (m_run.Name is not null)
                {
                    Description = Description + m_run.Name;
                }

                line.Description = Description + " " + Msg.Translate(GetCtx(), "Qty") + " = " + detail.GetActualAllocation() + " ";
                line.SaveEx();
            }

            AddLog(0, null, detail.GetActualAllocation(), order!.Get_Value("DocumentNo")
                                                         + ": " + bp.Name + " - " + product?.Name);
        }

        //	finish order
        order = null;
        return true;
    }

    /// <summary>
    /// Set Business Partner Reference.
    /// </summary>
    /// <param name="referenceToSet">Distribution order to set.</param>
    /// <param name="bp">Business partner.</param>
    /// <remarks>
    /// The Java payment-term and price-list assignments into the local <c>ii</c> are dead stores (the value is never
    /// used again) and are omitted. <c>MOrder</c>/<c>MBPartner</c> do not exist on disk, so the partner locations and
    /// contacts come from <c>GetPartnerLocations</c>/<c>GetPartnerContacts</c>.
    /// </remarks>
    private void SetBusinessPartner(X_DD_Order referenceToSet, X_C_BPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        referenceToSet.C_BPartner_ID = bp.C_BPartner_ID;
        //	Default Delivery/Via Rule
        var ss = bp.DeliveryRule;
        if (ss is not null)
        {
            referenceToSet.DeliveryRule = ss;
        }

        ss = bp.DeliveryViaRule;
        if (ss is not null)
        {
            referenceToSet.DeliveryViaRule = ss;
        }

        if (referenceToSet.SalesRep_ID == 0)
        {
            var ii = Env.GetAD_User_ID(referenceToSet.GetCtx());
            if (ii != 0)
            {
                referenceToSet.SalesRep_ID = ii;
            }
        }

        var partnerLocations = GetPartnerLocations(bp);
        // search the Ship To Location - the last ship-to, else the first location
        X_C_BPartner_Location? partnerLocation = null;
        foreach (var pl in partnerLocations)
        {
            if (pl.IsShipTo == "Y")
            {
                partnerLocation = pl;
            }
        }

        if (partnerLocation is null)
        {
            if (partnerLocations.Count == 0)
            {
                throw new AdempiereException("@IsShipTo@ @NotFound@");
            }

            partnerLocation = partnerLocations[0];
        }

        referenceToSet.C_BPartner_Location_ID = partnerLocation.C_BPartner_Location_ID;
        //
        var contacts = GetPartnerContacts(bp);
        if (contacts.Count > 0)
        {
            referenceToSet.AD_User_ID = contacts[0].AD_User_ID;
        }
    }

    /// <summary>
    /// Set Business Partner Defaults &amp; Details.
    /// </summary>
    /// <param name="order">Order to set.</param>
    /// <param name="bp">Business partner.</param>
    /// <remarks>
    /// Port of <c>MOrder.setBPartner(MBPartner)</c> against the generated <see cref="X_C_Order"/> (MOrder is not on
    /// disk). Java's <c>BPartnerNoShipToAddressException</c>/<c>BPartnerNoBillToAddressException</c> take an
    /// <c>I_C_BPartner</c>, which the generated class does not implement, so the equivalent message codes are thrown as
    /// <see cref="AdempiereException"/>.
    /// </remarks>
    private void SetBusinessPartner(X_C_Order order, X_C_BPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        order.C_BPartner_ID = bp.C_BPartner_ID;
        //	Defaults Payment Term
        var ii = 0;
        if (order.IsSOTrx == "Y")
        {
            ii = bp.C_PaymentTerm_ID;
        }
        else
        {
            ii = bp.PO_PaymentTerm_ID;
        }

        if (ii != 0)
        {
            order.C_PaymentTerm_ID = ii;
        }

        //	Default Price List
        if (order.IsSOTrx == "Y")
        {
            ii = bp.M_PriceList_ID;
        }
        else
        {
            ii = bp.PO_PriceList_ID;
        }

        if (ii != 0)
        {
            order.M_PriceList_ID = ii;
        }

        //	Default Delivery/Via Rule
        var ss = bp.DeliveryRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.DeliveryRule = ss;
        }

        ss = bp.DeliveryViaRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.DeliveryViaRule = ss;
        }

        //	Default Invoice/Payment Rule
        ss = bp.InvoiceRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.InvoiceRule = ss;
        }

        ss = bp.PaymentRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.PaymentRule = ss;
        }

        //	Sales Rep
        ii = bp.SalesRep_ID;
        if (ii != 0)
        {
            order.SalesRep_ID = ii;
        }

        //	Discount
        order.IsDiscountPrinted = bp.IsDiscountPrinted;
        //	Set Locations
        var locs = GetPartnerLocations(bp);
        foreach (var loc in locs)
        {
            if (loc.IsShipTo == "Y")
            {
                order.C_BPartner_Location_ID = loc.C_BPartner_Location_ID;
            }

            if (loc.IsBillTo == "Y")
            {
                order.Bill_Location_ID = loc.C_BPartner_Location_ID;
            }
        }

        //	set to first
        if (order.C_BPartner_Location_ID == 0 && locs.Count > 0)
        {
            order.C_BPartner_Location_ID = locs[0].C_BPartner_Location_ID;
        }

        if (order.Bill_Location_ID == 0 && locs.Count > 0)
        {
            order.Bill_Location_ID = locs[0].C_BPartner_Location_ID;
        }

        if (order.C_BPartner_Location_ID == 0)
        {
            throw new AdempiereException("@BPartnerNoShipToAddress@");
        }

        if (order.Bill_Location_ID == 0)
        {
            throw new AdempiereException("@BPartnerNoBillToAddress@");
        }

        //	Set Contact
        var contacts = GetPartnerContacts(bp);
        if (contacts.Count == 1)
        {
            order.AD_User_ID = contacts[0].AD_User_ID;
        }
    }

    /// <summary>
    /// Returns the locations of a business partner (Java's <c>MBPartner.getLocations(boolean)</c>).
    /// </summary>
    /// <param name="bp">Business partner.</param>
    /// <returns>The locations.</returns>
    private List<X_C_BPartner_Location> GetPartnerLocations(X_C_BPartner bp)
        => new Query(GetCtx(), X_C_BPartner_Location.Table_Name,
                X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID + "=?", Get_TrxName())
            .SetParameters(bp.C_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_C_BPartner_Location.COLUMNNAME_C_BPartner_Location_ID)
            .List<X_C_BPartner_Location>();

    /// <summary>
    /// Returns the contacts of a business partner (Java's <c>MBPartner.getContacts(boolean)</c>).
    /// </summary>
    /// <param name="bp">Business partner.</param>
    /// <returns>The contacts.</returns>
    private List<X_AD_User> GetPartnerContacts(X_C_BPartner bp)
        => new Query(GetCtx(), X_AD_User.Table_Name,
                X_AD_User.COLUMNNAME_C_BPartner_ID + "=?", Get_TrxName())
            .SetParameters(bp.C_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_User.COLUMNNAME_AD_User_ID)
            .List<X_AD_User>();

    /// <summary>
    /// Returns whether the run creates one consolidated order (Java's <c>m_run.isCreateSingleOrder()</c>).
    /// </summary>
    /// <returns><see langword="true"/> when a single order is created.</returns>
    private bool IsCreateSingleOrder() => m_run.IsCreateSingleOrder == "Y";

    /// <summary>
    /// Returns the SQL date literal of the promised date (Java's <c>DB.TO_DATE(p_DatePromised)</c>, which yields
    /// <c>NULL</c> for a null timestamp).
    /// </summary>
    /// <returns>The SQL literal.</returns>
    private string DatePromisedSql() => p_DatePromised is { } date ? DB.To_Date(date) : "NULL";

    /// <summary>
    /// Reproduces the Java cast of a C_Order query row to <c>X_DD_Order</c>.
    /// </summary>
    /// <param name="order">The row read from C_Order, or <see langword="null"/>.</param>
    /// <returns>The row as a distribution order; Java throws a ClassCastException when the row exists.</returns>
    /// <remarks>
    /// In Java the C_Order row is an <c>MOrder</c>, so this cast always fails with a ClassCastException. The downcast
    /// through <see cref="PO"/> keeps the same failure point (an <see cref="InvalidCastException"/> here).
    /// </remarks>
    private static X_DD_Order? CastToDistributionOrder(X_C_Order? order) => (X_DD_Order)(PO)order!;

    /// <summary>
    /// Sets the parent references of a new order line (Java's <c>MOrderLine(MOrder)</c> constructor).
    /// </summary>
    /// <param name="line">New order line.</param>
    /// <param name="order">Parent order.</param>
    private static void SetOrderLineParent(X_C_OrderLine line, X_C_Order order)
    {
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_Order_ID, order.GetID());
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_AD_Org_ID, order.AD_Org_ID);
        line.DateOrdered = order.DateOrdered;
        line.DatePromised = order.DatePromised;
    }

    /// <summary>
    /// Get Instance of Distribution Order Line from Distribution Order.
    /// </summary>
    /// <param name="distributionOrder">Parent distribution order.</param>
    /// <returns>The new line.</returns>
    private static X_DD_OrderLine GetDistributionOrderLineInstanceFromParent(X_DD_Order distributionOrder)
    {
        var distributionOrderLine = new X_DD_OrderLine(distributionOrder.GetCtx(), 0, distributionOrder.Get_TrxName());
        distributionOrderLine.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_DD_Order_ID, distributionOrder.GetID());
        distributionOrderLine.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_AD_Org_ID, distributionOrder.AD_Org_ID);
        distributionOrderLine.DateOrdered = distributionOrder.DateOrdered;
        distributionOrderLine.DatePromised = distributionOrder.DatePromised;
        return distributionOrderLine;
    }

    private static int GetOrgBpId(X_C_BPartner bp) => bp.Get_ValueAsInt(bp.GetColumnIndex("AD_OrgBP_ID"));
}   //	DistributionRun

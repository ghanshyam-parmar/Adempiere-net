using System.Text;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Sales Orders from Expense Reports.
/// Line-for-line port of <c>org.compiere.process.ExpenseSOrder</c> (281 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>getCtx()</c>/<c>get_TrxName()</c>/<c>getAD_Client_ID()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.Get_TrxName"/> / <see cref="SvrProcess.GetAD_Client_ID"/>;
/// <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?)"/> over
/// <see cref="System.Data.Common.DbDataReader"/>; Java's sequential <c>pstmt.setInt/setTimestamp</c> calls become one
/// parameter list in the same order (the ported statement binds positional parameters up front); Java's
/// <c>finally { DB.close(rs, pstmt) }</c> is the <c>using</c> declaration; <c>log.info</c>/<c>log.fine</c>/
/// <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Log(LogLevel,string)"/>;
/// <c>addLog</c> → <see cref="SvrProcess.AddLog(int,DateTime?,decimal?,string?)"/>.</para>
/// <para><b>Exception mapping</b>: <c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the port's
/// house rule for that Java type).</para>
/// <para><b>Generated-base substitutions</b>: the Java generated getters/setters of the expense, order and order-line
/// rows are the generated <c>PascalCase</c> properties of <see cref="X_S_TimeExpenseLine"/>,
/// <see cref="X_S_TimeExpense"/>, <see cref="X_C_Order"/> and <see cref="X_C_OrderLine"/>; the Java model methods the
/// port already provides keep their Java names (<c>setBPartner</c>, <c>setC_DocTypeTarget_ID</c>,
/// <c>setM_PriceList_ID</c>, <c>setQty</c>, <c>setPrice</c>, <c>setTax</c>, <c>getM_PriceList_ID</c>,
/// <c>getDoc_User_ID</c>, <c>GetDescription</c>, …).</para>
/// <para><b>Absent produced constant — <c>MOrder.DocSubTypeSO_OnCredit</c>:</b> the generated
/// <c>MDocType.DOCSUBTYPESO_*</c>/Java <c>MOrder.DocSubTypeSO_*</c> constants are not emitted by the C# generator (the
/// ported <c>MOrder</c> redeclares them privately), so the identical value is declared here as
/// <see cref="DocSubTypeSO_OnCredit"/> (<c>"WI"</c>, Java's value) — the same substitution the ported
/// <c>MRfQResponse</c>/<c>MOrder</c> use for their reference-list constants.</para>
/// <para><b>Absent generated setter — <c>MTimeExpenseLine.setC_OrderLine_ID(int)</c>:</b> the generated
/// <see cref="X_S_TimeExpenseLine.C_OrderLine_ID"/> column is getter-only in the port, so Java's generated setter is
/// written through the public <see cref="PO.Set_ValueOfColumn"/> (never the protected <c>Set_ValueNoCheck</c> on
/// another instance).</para>
/// <para><b>Preserved Java oddity</b>: on the update path Java writes
/// <c>if (!m_order.save()) new IllegalStateException("Cannot save Order");</c> — it builds and discards the exception
/// instead of throwing it. A bare object-creation expression is not a valid C# statement, so the port assigns it to the
/// discard (<c>_ = …</c>): the same "no throw" behaviour, with the comment kept.</para>
/// <para><b>Prepare inversion</b>: Java's <c>if (parameter == null) ; else if (…)</c> chain is written with a
/// <c>continue</c> on the null parameter (a bare <c>if (x) ;</c> is a C# error, CS0642).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class ExpenseSOrder : SvrProcess
{
    /// <summary>Document sub type - WI (Java <c>MOrder.DocSubTypeSO_OnCredit</c>).</summary>
    private const string DocSubTypeSO_OnCredit = "WI";

    /// <summary>BPartner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>Date From.</summary>
    private DateTime? p_DateFrom;

    /// <summary>Date To.</summary>
    private DateTime? m_DateTo;

    /// <summary>No SO generated.</summary>
    private int m_noOrders;

    /// <summary>Current Order.</summary>
    private MOrder? m_order;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: `if (getParameter() == null) ; else if (...)`. The empty branch is a `continue` here (a bare
            //	`if (x) ;` is a C# error, CS0642) and keeps the same "skip the remaining tests" behaviour.
            if (para[i].GetParameter() is null)
            {
                continue;
            }

            if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DateExpense")
            {
                p_DateFrom = para[i].GetParameterAsTimestamp();
                m_DateTo = para[i].GetParameterToAsTimestamp();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message to be translated.</returns>
    protected override string? DoIt()
    {
        var sql = new StringBuilder("SELECT * FROM S_TimeExpenseLine el "
                                    + "WHERE el.AD_Client_ID=?" //	#1
                                    + " AND el.C_BPartner_ID>0 AND el.IsInvoiced='Y'" //	Business Partner && to be invoiced
                                    + " AND el.C_OrderLine_ID IS NULL" //	not invoiced yet
                                    + " AND EXISTS (SELECT * FROM S_TimeExpense e " //	processed only
                                    + "WHERE el.S_TimeExpense_ID=e.S_TimeExpense_ID AND e.Processed='Y')");
        if (p_C_BPartner_ID != 0)
        {
            sql.Append(" AND el.C_BPartner_ID=?"); //	#2
        }

        if (p_DateFrom is not null || m_DateTo is not null)
        {
            sql.Append(" AND EXISTS (SELECT * FROM S_TimeExpense e "
                       + "WHERE el.S_TimeExpense_ID=e.S_TimeExpense_ID");
            if (p_DateFrom is not null)
            {
                sql.Append(" AND e.DateReport >= ?"); //	#3
            }

            if (m_DateTo is not null)
            {
                sql.Append(" AND e.DateReport <= ?"); //	#4
            }

            sql.Append(")");
        }

        sql.Append(" ORDER BY el.C_BPartner_ID, el.C_Project_ID, el.S_TimeExpense_ID, el.Line");

        //
        MBPartner? oldBPartner = null;
        var old_Project_ID = -1;
        MTimeExpense? te = null;
        //
        try
        {
            var parameters = new List<object?> { GetAD_Client_ID() };
            if (p_C_BPartner_ID != 0)
            {
                parameters.Add(p_C_BPartner_ID);
            }

            if (p_DateFrom is not null)
            {
                parameters.Add(p_DateFrom);
            }

            if (m_DateTo is not null)
            {
                parameters.Add(m_DateTo);
            }

            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read()) //	********* Expense Line Loop
            {
                var tel = new MTimeExpenseLine(GetCtx(), rs, Get_TrxName());
                if (tel.IsInvoiced != "Y")
                {
                    continue;
                }

                //	New BPartner - New Order
                if (oldBPartner is null
                    || oldBPartner.C_BPartner_ID != tel.C_BPartner_ID)
                {
                    CompleteOrder();
                    oldBPartner = new MBPartner(GetCtx(), tel.C_BPartner_ID, Get_TrxName());
                }

                //	New Project - New Order
                if (old_Project_ID != tel.C_Project_ID)
                {
                    CompleteOrder();
                    old_Project_ID = tel.C_Project_ID;
                }

                if (te is null || te.S_TimeExpense_ID != tel.S_TimeExpense_ID)
                {
                    te = new MTimeExpense(GetCtx(), tel.S_TimeExpense_ID, Get_TrxName());
                }

                //
                ProcessLine(te, tel, oldBPartner);
            } //	********* Expense Line Loop
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        CompleteOrder();

        return "@Created@=" + m_noOrders;
    } //	doIt

    /// <summary>
    /// Process Expense Line.
    /// </summary>
    /// <param name="te">header.</param>
    /// <param name="tel">line.</param>
    /// <param name="bp">bp.</param>
    private void ProcessLine(MTimeExpense te, MTimeExpenseLine tel, MBPartner bp)
    {
        if (m_order is null)
        {
            log.Info("New Order for " + bp + ", Project=" + tel.C_Project_ID);
            m_order = new MOrder(GetCtx(), 0, Get_TrxName());
            m_order.AD_Org_ID = tel.AD_Org_ID;
            m_order.setC_DocTypeTarget_ID(DocSubTypeSO_OnCredit);
            //
            m_order.setBPartner(bp);
            if (m_order.C_BPartner_Location_ID == 0)
            {
                log.Log(LogLevel.Severe, "No BP Location: " + bp);
                AddLog(0, te.DateReport,
                    null, "No Location: " + te.DocumentNo + " " + bp.Name);
                m_order = null;
                return;
            }

            m_order.M_Warehouse_ID = te.M_Warehouse_ID;
            if (tel.C_Activity_ID != 0)
            {
                m_order.C_Activity_ID = tel.C_Activity_ID;
            }

            if (tel.C_Campaign_ID != 0)
            {
                m_order.C_Campaign_ID = tel.C_Campaign_ID;
            }

            if (tel.C_Project_ID != 0)
            {
                m_order.C_Project_ID = tel.C_Project_ID;
                //	Optionally Overwrite BP Price list from Project
                var project = new MProject(GetCtx(), tel.C_Project_ID, Get_TrxName());
                if (project.GetM_PriceList_ID() != 0)
                {
                    m_order.setM_PriceList_ID(project.GetM_PriceList_ID());
                }
            }

            m_order.SalesRep_ID = te.GetDoc_User_ID();
            //
            if (!m_order.Save())
            {
                throw new InvalidOperationException("Cannot save Order");
            }
        }
        else
        {
            //	Update Header info
            if (tel.C_Activity_ID != 0 && tel.C_Activity_ID != m_order.C_Activity_ID)
            {
                m_order.C_Activity_ID = tel.C_Activity_ID;
            }

            if (tel.C_Campaign_ID != 0 && tel.C_Campaign_ID != m_order.C_Campaign_ID)
            {
                m_order.C_Campaign_ID = tel.C_Campaign_ID;
            }

            if (!m_order.Save())
            {
                //	Java builds and discards the exception here (no throw); a bare object-creation expression is not a
                //	valid C# statement, so it is assigned to the discard to preserve the "no throw" behaviour.
                _ = new InvalidOperationException("Cannot save Order");
            }
        }

        //	OrderLine
        var ol = new MOrderLine(m_order);
        //
        if (tel.M_Product_ID != 0)
        {
            ol.setM_Product_ID(tel.M_Product_ID,
                tel.C_UOM_ID);
        }

        if (tel.S_ResourceAssignment_ID != 0)
        {
            ol.S_ResourceAssignment_ID = tel.S_ResourceAssignment_ID;
        }

        ol.setQty(tel.QtyInvoiced); //
        ol.Description = tel.Description;
        //
        ol.C_Project_ID = tel.C_Project_ID;
        ol.C_ProjectPhase_ID = tel.C_ProjectPhase_ID;
        ol.C_ProjectTask_ID = tel.C_ProjectTask_ID;
        ol.C_Activity_ID = tel.C_Activity_ID;
        ol.C_Campaign_ID = tel.C_Campaign_ID;
        //
        var price = tel.PriceInvoiced; //
        if (price is not null && price != 0m)
        {
            if (tel.C_Currency_ID != m_order.C_Currency_ID)
            {
                price = MConversionRate.Convert(GetCtx(), price,
                    tel.C_Currency_ID, m_order.C_Currency_ID,
                    m_order.AD_Client_ID, m_order.AD_Org_ID);
            }

            ol.setPrice(price);
        }
        else
        {
            ol.setPrice();
        }

        if (tel.C_UOM_ID != 0 && ol.C_UOM_ID == 0)
        {
            ol.setC_UOM_ID(tel.C_UOM_ID);
        }

        ol.setTax();
        if (!ol.Save())
        {
            throw new InvalidOperationException("Cannot save Order Line");
        }

        //	Update TimeExpense Line
        //	Java's generated setC_OrderLine_ID is the public Set_ValueOfColumn here (the generated column is getter-only).
        tel.Set_ValueOfColumn("C_OrderLine_ID", ol.C_OrderLine_ID);
        if (tel.Save())
        {
            log.Fine("Updated " + tel + " with C_OrderLine_ID");
        }
        else
        {
            log.Log(LogLevel.Severe, "Not Updated " + tel + " with C_OrderLine_ID");
        }
    } //	processLine

    /// <summary>
    /// Complete Order.
    /// </summary>
    private void CompleteOrder()
    {
        if (m_order is null)
        {
            return;
        }

        m_order.setDocAction(DocAction.ACTION_Prepare);
        m_order.ProcessIt(DocAction.ACTION_Prepare);
        if (!m_order.Save())
        {
            throw new InvalidOperationException("Cannot save Order");
        }

        m_noOrders++;
        AddLog(m_order.GetID(), m_order.DateOrdered, m_order.GrandTotal, m_order.GetDocumentNo());
        m_order = null;
    } //	completeOrder
} //	ExpenseSOrder

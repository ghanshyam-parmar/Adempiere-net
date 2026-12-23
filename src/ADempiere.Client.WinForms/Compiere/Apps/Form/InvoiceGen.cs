using System.Globalization;
using System.Text;
using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Process;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Model of the "Generate Invoice (manual)" form: builds the candidate query (orders or customer RMAs), fills the mini
/// table, keeps the user selection and creates the process instance that generates the invoices. Port of
/// <c>org.compiere.apps.form.InvoiceGen</c>.
/// </summary>
/// <remarks>
/// <para>Java is the <b>controller</b> half of the form; the view is <c>VInvoiceGen</c> (not ported yet), which is why no
/// Swing type appears here. The port keeps the same split and the same public surface so the view can be ported on top of
/// it.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/> (the ported
/// <see cref="GenForm.GetSelection"/> type); <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based
/// <c>ResultSet</c> ordinals become 0-based reader ordinals and <c>rs.close()</c>/<c>pstmt.close()</c> become the
/// <c>using</c> scopes. Java catches <c>SQLException</c>; the ported statement validates its SQL with an
/// <see cref="ArgumentException"/>, so the same block catches <see cref="Exception"/> (as the port's other query
/// builders do).</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?.</item>
/// <item><c>IDColumn</c>: the Java class lives in <c>org.compiere.minigrid</c>, the ported one in
/// <see cref="Compiere.Util.IDColumn"/> (ported with the utility package); it is the type the selection column uses
/// (<c>setColumnClass(0, IDColumn.class, …)</c>).</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/> (Java declares it);
/// the private <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation, and
/// reports the interface gap instead of editing the interface (the same substitution as
/// <c>CreateFromStatement</c>).</item>
/// <item><c>Trx.createTrxName("IVG")</c>/<c>Trx.get(name, true)</c> → <see cref="Trx.CreateTrxName(string?)"/>/
/// <see cref="Trx.Get(string,bool)"/>; the ported <see cref="Trx.Get(string,bool)"/> is nullable, so the manual
/// transaction is created with an explicit guard instead of Java's implicit non-null result.</item>
/// <item><c>MPrivateAccess.getLockedRecordWhere(tableId, userId)</c> → <see cref="MPrivateAccess.GetLockedRecordWhere"/>.
/// The ported helper always returns the clause (it is declared non-nullable in the port), so Java's
/// <c>if (lockedIDs != null)</c> guard has no counterpart and the clause is always appended.</item>
/// <item><c>Env.getAD_Client_ID</c>/<c>getAD_User_ID</c>/<c>getContextAsInt</c> → the ported
/// <see cref="Env"/> accessors; <c>ReportEngine.INVOICE</c> is the ported constant of
/// <see cref="ReportEngine"/>.</item>
/// <item><c>MPInstance</c>/<c>MPInstancePara</c>/<c>ProcessInfo</c> are the ported classes; Java's
/// <c>instance.getAD_PInstance_ID()</c> is the generated <c>AD_PInstance_ID</c> property, and the parameter values are
/// passed through the typed <c>SetParameter</c> overloads.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; its public fields <c>m_AD_Org_ID</c>/<c>m_C_BPartner_ID</c>
/// become nullable object fields, exactly like Java's <c>Object</c> fields (the view assigns an
/// <see cref="int"/>).</para>
/// </remarks>
public class InvoiceGen : GenForm
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InvoiceGen));

    /// <summary>Selected organisation, as set by the view (Java <c>public Object m_AD_Org_ID</c>).</summary>
    public object? m_AD_Org_ID;

    /// <summary>Selected business partner, as set by the view (Java <c>public Object m_C_BPartner_ID</c>).</summary>
    public object? m_C_BPartner_ID;

    /// <summary>
    /// Initialises the form: title, report engine type and the "print invoices?" message (Java <c>dynInit</c>, which
    /// Java declares as <c>throws Exception</c>).
    /// </summary>
    public override void DynInit()
    {
        SetTitle("InvGenerateInfo");
        SetReportEngineType(ReportEngine.INVOICE);
        SetAskPrintMsg("PrintInvoices");
    }

    /// <summary>
    /// Configures the columns of the selection table (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    public override void ConfigureMiniTable(IMiniTable miniTable)
    {
        //  create Columns
        miniTable.AddColumn("C_Order_ID");
        miniTable.AddColumn("AD_Org_ID");
        miniTable.AddColumn("C_DocType_ID");
        miniTable.AddColumn("DocumentNo");
        miniTable.AddColumn("C_BPartner_ID");
        miniTable.AddColumn("DateOrdered");
        miniTable.AddColumn("TotalLines");
        //
        miniTable.SetMultiSelection(true);
        //  set details
        miniTable.SetColumnClass(0, typeof(IDColumn), false, " ");
        miniTable.SetColumnClass(1, typeof(string), true, Msg.Translate(Env.GetCtx(), "AD_Org_ID"));
        miniTable.SetColumnClass(2, typeof(string), true, Msg.Translate(Env.GetCtx(), "C_DocType_ID"));
        miniTable.SetColumnClass(3, typeof(string), true, Msg.Translate(Env.GetCtx(), "DocumentNo"));
        miniTable.SetColumnClass(4, typeof(string), true, Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        miniTable.SetColumnClass(5, typeof(DateTime), true, Msg.Translate(Env.GetCtx(), "DateOrdered"));
        miniTable.SetColumnClass(6, typeof(decimal), true, Msg.Translate(Env.GetCtx(), "TotalLines"));
        //
        miniTable.AutoSize();
    }

    /// <summary>
    /// SQL for the orders that still need an invoice (Java <c>getOrderSQL</c>).
    /// </summary>
    /// <returns>the query.</returns>
    private string GetOrderSQL()
    {
        var sql = new StringBuilder(
                "SELECT C_Order_ID, o.Name, dt.Name, DocumentNo, bp.Name, DateOrdered, TotalLines "
                + "FROM C_Invoice_Candidate_v ic, AD_Org o, C_BPartner bp, C_DocType dt "
                + "WHERE ic.AD_Org_ID=o.AD_Org_ID"
                + " AND ic.C_BPartner_ID=bp.C_BPartner_ID"
                + " AND ic.C_DocType_ID=dt.C_DocType_ID"
                + " AND ic.AD_Client_ID=?");

        if (m_AD_Org_ID is not null)
        {
            sql.Append(" AND ic.AD_Org_ID=").Append(m_AD_Org_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            sql.Append(" AND ic.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        // bug - [ 1713337 ] "Generate Invoices (manual)" show locked records.
        /* begin - Exclude locked records; @Trifon */
        var adUserId = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MOrder.Table_ID, adUserId);
        //	Java: if (lockedIDs != null) — the ported helper always returns the clause (see the class remarks).
        {
            if (sql.Length > 0)
            {
                sql.Append(" AND ");
            }

            sql.Append("C_Order_ID").Append(lockedIDs);
        }
        /* eng - Exclude locked records; @Trifon */

        //
        sql.Append(" ORDER BY o.Name,bp.Name,DateOrdered");

        return sql.ToString();
    }

    /// <summary>
    /// SQL for the customer RMAs that still need an invoice (Java <c>getRMASql</c>).
    /// </summary>
    /// <returns>the query.</returns>
    private string GetRMASql()
    {
        var sql = new StringBuilder();
        sql.Append("SELECT rma.M_RMA_ID, org.Name, dt.Name, rma.DocumentNo, bp.Name, rma.Created, rma.Amt ");
        sql.Append("FROM M_RMA rma INNER JOIN AD_Org org ON rma.AD_Org_ID=org.AD_Org_ID ");
        sql.Append("INNER JOIN C_DocType dt ON rma.C_DocType_ID=dt.C_DocType_ID ");
        sql.Append("INNER JOIN C_BPartner bp ON rma.C_BPartner_ID=bp.C_BPartner_ID ");
        sql.Append("INNER JOIN M_InOut io ON rma.InOut_ID=io.M_InOut_ID ");
        sql.Append("WHERE rma.DocStatus='CO' ");
        sql.Append("AND dt.DocBaseType = 'SOO' ");
        // sql.append("AND NOT EXISTS (SELECT * FROM C_Invoice i ");
        // sql.append("WHERE i.M_RMA_ID=rma.M_RMA_ID AND i.DocStatus IN ('IP', 'CO', 'CL')) ");
        // sql.append("AND EXISTS (SELECT * FROM C_InvoiceLine il INNER JOIN M_InOutLine iol ");
        // sql.append("ON il.M_InOutLine_ID=iol.M_InOutLine_ID INNER JOIN C_Invoice i ");
        // sql.append("ON i.C_Invoice_ID=il.C_Invoice_ID WHERE i.DocStatus IN ('CO', 'CL') ");
        // sql.append("AND iol.M_InOutLine_ID IN ");
        // sql.append("(SELECT M_InOutLine_ID FROM M_RMALine rl WHERE rl.M_RMA_ID=rma.M_RMA_ID ");
        // sql.append("AND rl.M_InOutLine_ID IS NOT NULL)) ");
        sql.Append("AND rma.AD_Client_ID=?");

        if (m_AD_Org_ID is not null)
        {
            sql.Append(" AND rma.AD_Org_ID=").Append(m_AD_Org_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            sql.Append(" AND bp.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        var adUserId = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MRMA.Table_ID, adUserId);
        //	Java: if (lockedIDs != null) — the ported helper always returns the clause (see the class remarks).
        {
            sql.Append(" AND rma.M_RMA_ID").Append(lockedIDs);
        }

        sql.Append(" ORDER BY org.Name, bp.Name, rma.Created ");

        return sql.ToString();
    }

    /// <summary>
    /// Runs the candidate query and fills the selection table (Java <c>executeQuery</c>).
    /// </summary>
    /// <param name="docTypeKNPair">the document type whose candidate view is queried (order or RMA).</param>
    /// <param name="miniTable">the selection table.</param>
    public void ExecuteQuery(KeyNamePair docTypeKNPair, IMiniTable miniTable)
    {
        log.Info("");
        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        //  Create SQL

        string sql;

        if (docTypeKNPair.Key == MOrder.Table_ID)
        {
            sql = GetOrderSQL();
        }
        else
        {
            sql = GetRMASql();
        }

        //  reset table
        var row = 0;
        miniTable.SetRowCount(row);
        //  Execute
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { adClientId });
            using var rs = pstmt.ExecuteReader();
            //
            while (rs.Read())
            {
                //  extend table
                miniTable.SetRowCount(row + 1);
                //  set values
                miniTable.SetValueAt(new IDColumn(rs.IsDBNull(0) ? 0 : rs.GetInt32(0)), row, 0);   //  C_Order_ID
                miniTable.SetValueAt(rs.IsDBNull(1) ? null : rs.GetString(1), row, 1);              //  Org
                miniTable.SetValueAt(rs.IsDBNull(2) ? null : rs.GetString(2), row, 2);              //  DocType
                miniTable.SetValueAt(rs.IsDBNull(3) ? null : rs.GetString(3), row, 3);              //  Doc No
                miniTable.SetValueAt(rs.IsDBNull(4) ? null : rs.GetString(4), row, 4);              //  BPartner
                miniTable.SetValueAt(rs.IsDBNull(5) ? null : rs.GetDateTime(5), row, 5);            //  DateOrdered
                miniTable.SetValueAt(rs.IsDBNull(6) ? null : rs.GetDecimal(6), row, 6);             //  TotalLines
                //  prepare next
                row++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
        //
        miniTable.AutoSize();
        //	statusBar.setStatusDB(String.valueOf(miniTable.getRowCount()));
    }   //  executeQuery

    /// <summary>
    /// Saves the checked rows' record ids as the user selection (Java <c>saveSelection</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    public override void SaveSelection(IMiniTable miniTable)
    {
        log.Info("");
        //  Array of Integers
        var results = new List<int>();
        SetSelection(null);

        //	Get selected entries
        var rows = miniTable.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            if (GetValueAt(miniTable, i, 0) is IDColumn id && id.IsSelected())
            {
                results.Add(id.GetRecord_ID() ?? 0);
            }
        }

        if (results.Count == 0)
        {
            return;
        }

        log.Config("Selected #" + results.Count);
        SetSelection(results);
    }   //	saveSelection

    /// <summary>
    /// Creates the process instance (selection + document action parameters) that the caller runs to generate the
    /// invoices (Java <c>generate(IStatusBar, KeyNamePair, String)</c>; it overloads, and does not override, the base
    /// <see cref="GenForm.Generate()"/>).
    /// </summary>
    /// <param name="statusBar">the status bar to report progress to.</param>
    /// <param name="docTypeKNPair">the document type whose candidates were selected (order or RMA).</param>
    /// <param name="docActionSelected">the document action to apply to the generated invoices.</param>
    /// <returns>an error message, or the empty string when the process is ready to run.</returns>
    public string Generate(IStatusBar statusBar, KeyNamePair docTypeKNPair, string docActionSelected)
    {
        var info = "";
        var trxName = Trx.CreateTrxName("IVG");
        var trx = Trx.Get(trxName, true)
                  ?? throw new InvalidOperationException("Could not create the invoice-generation transaction.");

        SetSelectionActive(false);  //  prevents from being called twice
        statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InvGenerateGen"));
        statusBar.SetStatusDB(GetSelection()!.Count.ToString(CultureInfo.InvariantCulture));

        //	Prepare Process
        int adProcessId;

        if (docTypeKNPair.Key == MRMA.Table_ID)
        {
            adProcessId = 52002; // C_Invoice_GenerateRMA - org.adempiere.process.InvoiceGenerateRMA
        }
        else
        {
            adProcessId = 134;  // HARDCODED    C_Invoice_Generate (manual)
        }

        var instance = new MPInstance(Env.GetCtx(), adProcessId, 0);
        if (!instance.Save())
        {
            info = Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance");
            return info;
        }

        var pi = new ProcessInfo("", adProcessId);
        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);
        pi.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
        pi.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        pi.SetSelectionKeys(GetSelection());
        pi.SetTransactionName(trx.TrxName);
        //	Add Parameters
        var para = new MPInstancePara(instance, 10);
        para.SetParameter("Selection", "Y");
        if (!para.Save())
        {
            var msg = "No Selection Parameter added";  //  not translated
            info = msg;
            log.Log(LogLevel.Severe, msg);
            return info;
        }

        para = new MPInstancePara(instance, 20);
        para.SetParameter("DocAction", docActionSelected);

        if (!para.Save())
        {
            var msg = "No DocAction Parameter added";  //  not translated
            info = msg;
            log.Log(LogLevel.Severe, msg);
            return info;
        }

        SetTrx(trx);
        SetProcessInfo(pi);

        return info;
    }   //	generateInvoices

    /// <summary>
    /// Reads a cell of the selection table (substitute for the <c>getValueAt</c> that the ported
    /// <see cref="IMiniTable"/> does not declare).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="row">the row.</param>
    /// <param name="column">the column.</param>
    /// <returns>the cell value.</returns>
    /// <exception cref="NotSupportedException">when the table is not a <see cref="MiniTable"/>.</exception>
    private static object? GetValueAt(IMiniTable miniTable, int row, int column)
    {
        if (miniTable is MiniTable table)
        {
            return table.GetValueAt(row, column);
        }

        throw new NotSupportedException(
            "IMiniTable.getValueAt is not declared by the ported IMiniTable; pass a MiniGrid.MiniTable.");
    }
}

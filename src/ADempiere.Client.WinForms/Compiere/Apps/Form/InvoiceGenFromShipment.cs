using System.Globalization;
using System.Text;
using Adempiere.Process;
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
/// Model of the "Generate Invoices from Shipments (manual)" form: builds the shipment-candidate query, fills the mini
/// table, keeps the user selection and creates the process instance that generates the invoices. Port of
/// <c>org.adempiere.apps.form.InvoiceGenFromShipment</c>.
/// </summary>
/// <remarks>
/// <para>The Java package is <c>org.adempiere.apps.form</c>; the port places the class with the other <c>*Gen</c> forms in
/// <see cref="Compiere.Apps.Forms"/> because its only collaborators are <see cref="GenForm"/> and the
/// <see cref="InvoiceGen"/> family (the whole <c>apps.form</c> package is mapped to this namespace — see
/// CLIENT_PORT_PLAN.md).</para>
/// <para>The class is the controller half of the form (the view <c>VInvoiceGenFromShipment</c> is not ported yet), so it
/// keeps Java's public surface: the two public selection fields, <c>dynInit</c>, <c>configureMiniTable</c>,
/// <c>executeQuery</c>, <c>saveSelection</c> and <c>generate</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with a positional parameter list and a <see cref="System.Data.Common.DbDataReader"/>; Java's 1-based ordinals become
/// 0-based reader ordinals and <c>DB.close(rs, pstmt)</c> becomes the <c>using</c> scopes. Java catches
/// <c>SQLException</c>; the ported statement validates its SQL with an <see cref="ArgumentException"/>, so the same block
/// catches <see cref="Exception"/> (the port's other query builders do the same).</item>
/// <item><c>IDColumn</c>: Java's class is in <c>org.compiere.minigrid</c>, the ported one in
/// <see cref="Compiere.Util.IDColumn"/>.</item>
/// <item><c>IMiniTable.getValueAt(int,int)</c> is not declared by the ported <see cref="IMiniTable"/>; the private
/// <see cref="GetValueAt"/> resolves it through <see cref="MiniTable"/>, the single implementation (the same substitution
/// as <c>CreateFromStatement</c>/<see cref="InvoiceGen"/>).</item>
/// <item><c>Trx.createTrxName("IVG")</c>/<c>Trx.get(name, true)</c> → <see cref="Trx.CreateTrxName(string?)"/>/
/// <see cref="Trx.Get(string,bool)"/> with an explicit guard for the ported nullable result.</item>
/// <item><c>MPrivateAccess.getLockedRecordWhere(...)</c> → <see cref="MPrivateAccess.GetLockedRecordWhere"/>; the ported
/// helper is non-nullable and always returns the clause, so Java's <c>if (lockedIDs != null)</c> guard is gone (the
/// clause is always appended).</item>
/// <item><c>DB.executeUpdate(sql, trxName)</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?},string?,int)"/>
/// with the named <c>trxName</c>; <c>trx.rollback()</c> → <see cref="Trx.Rollback()"/>; <c>trx.getTrxName()</c> → the
/// <see cref="Trx.TrxName"/> property.</item>
/// <item><c>InvoiceGenerateFromShipmentAbstract.getProcessId()</c> is the ported static of the generated process class
/// <see cref="InvoiceGenerateFromShipmentAbstract"/> (<c>Adempiere.Process</c>).</item>
/// <item><c>Env.getContextAsInt</c>/<c>getAD_Client_ID</c> → the ported <see cref="Env"/> accessors;
/// <c>MInOut.Table_ID</c> is the inherited generated constant of <see cref="MInOut"/>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; the two public <c>Object</c> fields become nullable
/// <see cref="object"/> fields, exactly as in Java (the view stores an <see cref="int"/>).</para>
/// </remarks>
public class InvoiceGenFromShipment : GenForm
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InvoiceGenFromShipment));

    /// <summary>Selected organisation, as set by the view (Java <c>public Object m_AD_Org_ID</c>).</summary>
    public object? m_AD_Org_ID;

    /// <summary>Selected business partner, as set by the view (Java <c>public Object m_C_BPartner_ID</c>).</summary>
    public object? m_C_BPartner_ID;

    /// <summary>
    /// Initialises the form: title, report engine type and the "print invoices?" message (Java <c>dynInit</c>, declared
    /// <c>throws Exception</c> in Java).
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
        miniTable.AddColumn("M_InOut_ID");
        miniTable.AddColumn("DocumentNo");
        miniTable.AddColumn("C_BPartner_ID");
        miniTable.AddColumn("DateDelivered"); // @Trifon old:DateOrdered
        miniTable.AddColumn("Description");   // @Trifon
        //
        miniTable.SetMultiSelection(true);
        //  set details
        var i = 0;
        miniTable.SetColumnClass(i++, typeof(IDColumn), false, " ");
        miniTable.SetColumnClass(i++, typeof(string), true, Msg.Translate(Env.GetCtx(), "DocumentNo"));
        miniTable.SetColumnClass(i++, typeof(string), true, Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        miniTable.SetColumnClass(i++, typeof(DateTime), true, Msg.Translate(Env.GetCtx(), "DateDelivered")); // @trifon
        miniTable.SetColumnClass(i++, typeof(string), true, Msg.Translate(Env.GetCtx(), "Description"));     // @Trifon
        //
        miniTable.AutoSize();
    }

    /// <summary>
    /// SQL for the shipments that still need an invoice (Java <c>getInOutSQL</c>).
    /// </summary>
    /// <returns>the query.</returns>
    private string GetInOutSQL()
    {
        var sql = new StringBuilder(
                //                  1,      2,       3,            4,        5,               6,               7,              8
                "SELECT ic.M_InOut_ID, o.Name, dt.Name, ic.DocumentNo, bp.Name, ic.MovementDate, ic.QtyToInvoice, ic.Description "
                + "FROM C_Invoice_Candidate_Ship_v ic, AD_Org o, C_BPartner bp, C_DocType dt "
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
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MInOut.Table_ID, adUserId);
        //	Java: if (lockedIDs != null) — the ported helper always returns the clause (see the class remarks).
        {
            if (sql.Length > 0)
            {
                sql.Append(" AND ");
            }

            sql.Append("M_InOut_ID").Append(lockedIDs); //@Trifon - old: C_Order_ID
        }
        /* end - Exclude locked records; @Trifon */

        sql.Append(" ORDER BY o.Name, bp.Name, MovementDate");
        return sql.ToString();
    }

    /// <summary>
    /// Runs the candidate query and fills the selection table (Java <c>executeQuery</c>).
    /// </summary>
    /// <param name="docTypeKNPair">the document type whose candidate view is queried.</param>
    /// <param name="miniTable">the selection table.</param>
    public void ExecuteQuery(KeyNamePair docTypeKNPair, IMiniTable miniTable)
    {
        log.Info("");
        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
        var sql = "";

        if (docTypeKNPair.Key == MInOut.Table_ID)
        {
            //	@Trifon old: MOrder.Table_ID
            sql = GetInOutSQL();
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
                var i = 0;
                //  set values
                miniTable.SetValueAt(new IDColumn(rs.IsDBNull(0) ? 0 : rs.GetInt32(0)), row, i++);     //  M_InOut_ID @Trifon
                miniTable.SetValueAt(rs.IsDBNull(3) ? null : rs.GetString(3), row, i++);              //  Doc No
                miniTable.SetValueAt(rs.IsDBNull(4) ? null : rs.GetString(4), row, i++);              //  BPartner
                miniTable.SetValueAt(rs.IsDBNull(5) ? null : rs.GetDateTime(5), row, i++);            //  MovementDate @Trifon
                miniTable.SetValueAt(rs.IsDBNull(7) ? null : rs.GetString(7), row, i++);              //  Description
                //  prepare next
                row++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        miniTable.AutoSize();
    }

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
            //  ID in column 0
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
    }

    /// <summary>
    /// Creates the process instance (T_SELECTION rows + organisation/business-partner/document-action parameters) that
    /// the caller runs to generate the invoices (Java <c>generate(IStatusBar, KeyNamePair, String)</c>, which overloads —
    /// and does not override — the base <see cref="GenForm.Generate()"/>).
    /// </summary>
    /// <param name="statusBar">the status bar to report progress to.</param>
    /// <param name="docTypeKNPair">the document type whose candidates were selected.</param>
    /// <param name="docActionSelected">the document action to apply to the generated invoices.</param>
    /// <returns>an error message, or the empty string when the process is ready to run.</returns>
    public string Generate(IStatusBar statusBar, KeyNamePair docTypeKNPair, string docActionSelected)
    {
        log.Info("docTypeKNPair " + docTypeKNPair.ToStringX() + " , docActionSelected=" + docActionSelected);
        var info = "";
        var trxName = Trx.CreateTrxName("IVG");
        var trx = Trx.Get(trxName, true)
                  ?? throw new InvalidOperationException("Could not create the invoice-generation transaction.");

        SetSelectionActive(false);  //  prevents from being called twice
        statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InvGenerateGen"));
        statusBar.SetStatusDB(GetSelection()!.Count.ToString(CultureInfo.InvariantCulture));

        //	Prepare Process
        var adProcessId = 0;

        if (docTypeKNPair.Key == MInOut.Table_ID)
        {
            adProcessId = InvoiceGenerateFromShipmentAbstract.GetProcessId();
        }

        var instance = new MPInstance(Env.GetCtx(), adProcessId, 0);
        if (!instance.Save())
        {
            info = Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance");
            return info;
        }

        //insert selection
        var insert = new StringBuilder();
        insert.Append("INSERT INTO T_SELECTION(AD_PINSTANCE_ID, T_SELECTION_ID) ");
        var counter = 0;
        foreach (var selectedId in GetSelection()!)
        {
            counter++;
            if (counter > 1)
            {
                insert.Append(" UNION ");
            }

            insert.Append("SELECT ");
            insert.Append(instance.AD_PInstance_ID);
            insert.Append(", ");
            insert.Append(selectedId);
            insert.Append(" FROM DUAL ");

            if (counter == 1000)
            {
                if (DB.ExecuteUpdate(insert.ToString(), null, trxName) < 0)
                {
                    const string msg = "No Invoices";     //  not translated!
                    info = msg;
                    log.Config(msg);
                    trx.Rollback();
                    return info;
                }

                insert = new StringBuilder();
                insert.Append("INSERT INTO T_SELECTION(AD_PINSTANCE_ID, T_SELECTION_ID) ");
                counter = 0;
            }
        }

        if (counter > 0)
        {
            if (DB.ExecuteUpdate(insert.ToString(), null, trxName) < 0)
            {
                const string msg = "No Invoices";     //  not translated!
                info = msg;
                log.Config(msg);
                trx.Rollback();
                return info;
            }
        }

        var pi = new ProcessInfo("", adProcessId);
        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);

        //	Add Parameters
        var para = new MPInstancePara(instance, 10);
        pi.SetIsSelection(true);

        para = new MPInstancePara(instance, 20);
        para.SetParameter("DocAction", docActionSelected);
        if (!para.Save())
        {
            var msg = Msg.GetMsg(Env.GetCtx(), "ParameterMissing") + " DocAction";
            info = msg;
            log.Log(LogLevel.Severe, msg);
            return info;
        }

        if (m_AD_Org_ID is null)
        {
            var msg = Msg.GetMsg(Env.GetCtx(), "ParameterMissing") + " AD_Org_ID";
            info = msg;
            log.Log(LogLevel.Severe, msg);
            return info;
        }
        else
        {
            para = new MPInstancePara(instance, 30);
            para.SetParameter("AD_Org_ID", (int)m_AD_Org_ID!);
            if (!para.Save())
            {
                var msg = Msg.GetMsg(Env.GetCtx(), "ParameterMissing") + " AD_Org_ID";
                info = msg;
                log.Log(LogLevel.Severe, msg);
                return info;
            }
        }

        if (m_C_BPartner_ID is not null)
        {
            para = new MPInstancePara(instance, 40);
            para.SetParameter("C_BPartner_ID", (int)m_C_BPartner_ID!);
            if (!para.Save())
            {
                var msg = Msg.GetMsg(Env.GetCtx(), "ParameterMissing") + " C_BPartner_ID";
                info = msg;
                log.Log(LogLevel.Severe, msg);
                return info;
            }
        }

        SetTrx(trx);
        SetProcessInfo(pi);

        return info;
    }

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

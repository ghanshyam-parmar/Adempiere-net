using System.Globalization;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Process;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Generate-shipment (manual) controller: candidate orders and vendor RMAs, their selection and the process instance that
/// generates the shipments. Port of <c>org.compiere.apps.form.InOutGen</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form (<c>VInOutGen</c> extends it and owns the Swing components), so the port
/// keeps the same split, the same public fields (<c>m_M_Warehouse_ID</c>, <c>m_C_BPartner_ID</c>) and the same
/// <see cref="GenForm"/> hooks.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>,
/// <see cref="System.Data.Common.DbDataReader"/> and <see cref="Exception"/>, with the <see cref="JdbcRead"/> accessors.</item>
/// <item><c>IMiniTable.getValueAt</c> is not declared by the ported <see cref="IMiniTable"/>: <see cref="SaveSelection"/>
/// reads cells through the concrete <see cref="MiniTable"/> (same gap <c>InvoiceGen</c> documents).</item>
/// <item><c>Timestamp</c>/<c>BigDecimal</c> column classes → <see cref="DateTime"/>/<see cref="decimal"/>.</item>
/// <item><c>MPrivateAccess.getLockedRecordWhere</c> → <see cref="MPrivateAccess.GetLockedRecordWhere"/> (returns the where
/// fragment or an empty string); the Java <c>null</c> test becomes an empty-string test.</item>
/// <item><c>Trx.createTrxName</c>/<c>Trx.get</c>/<c>trx.getTrxName()</c> → <see cref="Trx.CreateTrxName"/>,
/// <see cref="Trx.Get"/> and <see cref="Trx.TrxName"/>.</item>
/// <item><c>MPInstance.save()</c>/<c>MPInstancePara.save()</c> → the ported <see cref="PO.Save()"/>; the generated
/// <c>AD_PInstance_ID</c> property replaces the Java getter.</item>
/// <item><c>Integer.parseInt(m_M_Warehouse_ID.toString())</c> → <see cref="Convert.ToInt32(object?,IFormatProvider)"/> with the
/// invariant culture, keeping the Java failure mode (an exception when the value is not an integer).</item>
/// <item>Java marks the class as <c>public</c> with no constant and no nested type; the port keeps the logger and the same
/// <c>setTitle</c>/<c>setReportEngineType</c>/<c>setAskPrintMsg</c> calls.</item>
/// </list>
/// </remarks>
public class InOutGen : GenForm
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InOutGen));

    /// <summary>The warehouse filter (Java <c>m_M_Warehouse_ID</c>).</summary>
    public object? m_M_Warehouse_ID;

    /// <summary>The business partner filter (Java <c>m_C_BPartner_ID</c>).</summary>
    public object? m_C_BPartner_ID;

    /// <summary>
    /// Initialises the form (Java <c>dynInit</c>).
    /// </summary>
    public override void DynInit()
    {
        SetTitle("InOutGenerateInfo");
        SetReportEngineType(ReportEngine.SHIPMENT);
        SetAskPrintMsg("PrintShipments");
    }

    /// <summary>
    /// Configures the selection table (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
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
    /// The SQL for orders that need to be shipped (Java <c>getOrderSQL</c>).
    /// </summary>
    /// <returns>the SQL.</returns>
    private string GetOrderSQL()
    {
        //  Create SQL
        var sql = new System.Text.StringBuilder(
            "SELECT C_Order_ID, o.Name, dt.Name, DocumentNo, bp.Name, DateOrdered, TotalLines "
            + "FROM M_InOut_Candidate_v ic, AD_Org o, C_BPartner bp, C_DocType dt "
            + "WHERE ic.AD_Org_ID=o.AD_Org_ID"
            + " AND ic.C_BPartner_ID=bp.C_BPartner_ID"
            + " AND ic.C_DocType_ID=dt.C_DocType_ID"
            + " AND ic.AD_Client_ID=?");

        if (m_M_Warehouse_ID is not null)
        {
            sql.Append(" AND ic.M_Warehouse_ID=").Append(m_M_Warehouse_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            sql.Append(" AND ic.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        // bug - [ 1713317 ] Generate Shipments (manual) show locked records
        /* begin - Exclude locked records; @Trifon */
        var adUserId = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MOrder.Table_ID, adUserId);
        if (!string.IsNullOrEmpty(lockedIDs))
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
    /// The SQL for vendor RMAs that need to be shipped (Java <c>getRMASql</c>).
    /// </summary>
    /// <returns>the SQL.</returns>
    private string GetRMASql()
    {
        var sql = new System.Text.StringBuilder();

        sql.Append("SELECT rma.M_RMA_ID, org.Name, dt.Name, rma.DocumentNo, bp.Name, rma.Created, rma.Amt ");
        sql.Append("FROM M_RMA rma INNER JOIN AD_Org org ON rma.AD_Org_ID=org.AD_Org_ID ");
        sql.Append("INNER JOIN C_DocType dt ON rma.C_DocType_ID=dt.C_DocType_ID ");
        sql.Append("INNER JOIN C_BPartner bp ON rma.C_BPartner_ID=bp.C_BPartner_ID ");
        sql.Append("INNER JOIN M_InOut io ON rma.InOut_ID=io.M_InOut_ID ");
        sql.Append("WHERE rma.DocStatus='CO' ");
        sql.Append("AND dt.DocBaseType = 'POO' ");
        sql.Append("AND EXISTS (SELECT * FROM M_RMA r INNER JOIN M_RMALine rl ");
        sql.Append("ON r.M_RMA_ID=rl.M_RMA_ID WHERE r.M_RMA_ID=rma.M_RMA_ID ");
        sql.Append("AND rl.IsActive='Y' AND rl.M_InOutLine_ID > 0 AND rl.QtyDelivered < rl.Qty) ");
        sql.Append("AND NOT EXISTS (SELECT * FROM M_InOut oio WHERE oio.M_RMA_ID=rma.M_RMA_ID ");
        sql.Append("AND oio.DocStatus IN ('IP', 'CO', 'CL')) ");
        sql.Append("AND rma.AD_Client_ID=?");

        if (m_M_Warehouse_ID is not null)
        {
            sql.Append(" AND io.M_Warehouse_ID=").Append(m_M_Warehouse_ID);
        }

        if (m_C_BPartner_ID is not null)
        {
            sql.Append(" AND bp.C_BPartner_ID=").Append(m_C_BPartner_ID);
        }

        var adUserId = Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID");
        var lockedIDs = MPrivateAccess.GetLockedRecordWhere(MRMA.Table_ID, adUserId);
        if (!string.IsNullOrEmpty(lockedIDs))
        {
            sql.Append(" AND rma.M_RMA_ID").Append(lockedIDs);
        }

        sql.Append(" ORDER BY org.Name, bp.Name, rma.Created ");

        return sql.ToString();
    }

    /// <summary>
    /// Queries the candidates into the table (Java <c>executeQuery</c>).
    /// </summary>
    /// <param name="docTypeKNPair">the source document type (order or RMA).</param>
    /// <param name="miniTable">the table to fill.</param>
    public void ExecuteQuery(KeyNamePair docTypeKNPair, IMiniTable miniTable)
    {
        log.Info("");
        var adClientId = Env.GetAD_Client_ID(Env.GetCtx());

        var sql = docTypeKNPair.Key == MRMA.Table_ID ? GetRMASql() : GetOrderSQL();

        log.Fine(sql);
        //  reset table
        var row = 0;
        miniTable.SetRowCount(row);
        //  Execute
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [adClientId], null);
            using var rs = pstmt.ExecuteReader();
            //
            while (rs.Read())
            {
                //  extend table
                miniTable.SetRowCount(row + 1);
                //  set values
                miniTable.SetValueAt(new IDColumn(JdbcRead.GetInt(rs, 1)), row, 0);	//  C_Order_ID
                miniTable.SetValueAt(JdbcRead.GetString(rs, 2), row, 1);				//  Org
                miniTable.SetValueAt(JdbcRead.GetString(rs, 3), row, 2);				//  DocType
                miniTable.SetValueAt(JdbcRead.GetString(rs, 4), row, 3);				//  Doc No
                miniTable.SetValueAt(JdbcRead.GetString(rs, 5), row, 4);				//  BPartner
                miniTable.SetValueAt(JdbcRead.GetTimestamp(rs, 6), row, 5);				//  DateOrdered
                miniTable.SetValueAt(JdbcRead.GetDecimal(rs, 7), row, 6);				//  TotalLines
                //  prepare next
                row++;
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }
        //
        miniTable.AutoSize();
        //	statusBar.setStatusDB(String.valueOf(miniTable.getRowCount()));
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
    /// Creates the process instance (selection, document action and warehouse parameters) the caller runs to generate the
    /// shipments (Java <c>generate(IStatusBar, KeyNamePair, String)</c>; it overloads, and does not override, the base
    /// <see cref="GenForm.Generate()"/>).
    /// </summary>
    /// <param name="statusBar">the status bar to report progress to.</param>
    /// <param name="docTypeKNPair">the source document type (order or RMA).</param>
    /// <param name="docActionSelected">the document action to apply to the generated shipments.</param>
    /// <returns>an error message, or the empty string when the process is ready to run.</returns>
    public string Generate(IStatusBar statusBar, KeyNamePair docTypeKNPair, string? docActionSelected)
    {
        var info = "";
        log.Info("M_Warehouse_ID=" + m_M_Warehouse_ID);
        var trxName = Trx.CreateTrxName("IOG");
        var trx = Trx.Get(trxName, true)
                  ?? throw new InvalidOperationException("Could not create the shipment-generation transaction.");

        SetSelectionActive(false);  //  prevents from being called twice
        statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InOutGenerateGen"));
        statusBar.SetStatusDB(GetSelection()!.Count.ToString(CultureInfo.InvariantCulture));

        //	Prepare Process
        var adProcessId = docTypeKNPair.Key == MRMA.Table_ID
            ? 52001 // M_InOut_GenerateRMA - org.adempiere.process.InOutGenerateRMA
            : 199;  // M_InOut_Generate - org.compiere.process.InOutGenerate

        var instance = new MPInstance(Env.GetCtx(), adProcessId, 0);

        if (!instance.Save())
        {
            info = Msg.GetMsg(Env.GetCtx(), "ProcessNoInstance");
            return info;
        }

        //	call process
        var pi = new ProcessInfo("VInOutGen", adProcessId);
        pi.SetAD_PInstance_ID(instance.AD_PInstance_ID);
        pi.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
        pi.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        pi.SetSelectionKeys(GetSelection());
        pi.SetTransactionName(trx.TrxName);

        //	Add Parameter - Selection=Y
        var ip = new MPInstancePara(instance, 10);
        ip.SetParameter("Selection", "Y");
        if (!ip.Save())
        {
            const string msg = "No Parameter added";  //  not translated
            info = msg;
            log.Severe(msg);
            return info;
        }

        //	Add Document action parameter
        ip = new MPInstancePara(instance, 20);
        ip.SetParameter("DocAction", docActionSelected);
        if (!ip.Save())
        {
            const string msg = "No DocACtion Parameter added";
            info = msg;
            log.Severe(msg);
            return info;
        }

        //	Add Parameter - M_Warehouse_ID=x
        ip = new MPInstancePara(instance, 30);
        ip.SetParameter("M_Warehouse_ID", Convert.ToInt32(m_M_Warehouse_ID, CultureInfo.InvariantCulture));
        if (!ip.Save())
        {
            const string msg = "No Parameter added";  //  not translated
            info = msg;
            log.Severe(msg);
            return info;
        }

        SetTrx(trx);
        SetProcessInfo(pi);

        return info;
    }

    /// <summary>
    /// Sets the warehouse filter (Java <c>setM_Warehouse_ID</c>).
    /// </summary>
    /// <param name="value">the warehouse id.</param>
    public void SetM_Warehouse_ID(object? value) => m_M_Warehouse_ID = value;

    /// <summary>
    /// The warehouse filter (Java <c>getM_Warehouse_ID</c>).
    /// </summary>
    /// <returns>the warehouse id, or -1 when none is selected.</returns>
    public int GetM_Warehouse_ID() => m_M_Warehouse_ID is null
        ? -1
        : Convert.ToInt32(m_M_Warehouse_ID, CultureInfo.InvariantCulture);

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

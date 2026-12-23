using System.Globalization;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Application report launcher, called from <c>APanel</c>: queries the available reports of a table; when none exists a new
/// one is created and launched, when one exists it is launched, and when several exist the selection popup is shown.
/// Port of <c>org.compiere.print.AReport</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> invoker → <see cref="Control"/>; <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/> and
/// <c>popup.add(CMenuItem)</c> → <see cref="ToolStrip.Items"/>. <c>invoker.isShowing()</c> →
/// <see cref="Control.Visible"/>. <c>popup.show(invoker, 0, invoker.getHeight())</c> →
/// <see cref="ContextMenuStrip.Show(Control?, Point)"/> below the invoker. <c>new JPopupMenu("ReportMenu")</c> labels the
/// popup; a WinForms popup has no label, so the Java label becomes <see cref="Control.Name"/> (the substitution the ported
/// <c>AProcessAction</c> uses).</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed(string?)"/>: the popup items are
/// <see cref="CMenuItem"/>s (tool-strip items, not controls), so the action command is passed directly instead of through a
/// <c>Control</c> source. Java's listener compared the event's action command with the item name; the port passes that
/// same name.</item>
/// <item><c>MRole.getDefault().isCanReport(...)</c> → <see cref="MRole.CanReportTable"/> (the ported role method with the
/// same semantics).</item>
/// <item><c>MPrintFormat.getAccessiblePrintFormats(AD_Table_ID, -1, null)</c> is a documented gap of the ported
/// <see cref="MPrintFormat"/> (it returns a JDBC <c>RowSet</c>). <see cref="GetPrintFormats"/> therefore runs the same SQL
/// itself (the exact statement of the Java method, wrapped with the role's access SQL) and reads it with
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>; the row/column semantics and the
/// <c>AD_Client_ID</c> filter are unchanged.</item>
/// <item><c>Env.parseContext(ctx, WindowNo, whereExtended, false)</c> is not part of the ported <see cref="Env"/> slice:
/// the private <see cref="ParseContext"/> helper is the same behaviour-verbatim substitute used by
/// <c>Compiere.Apps.Search.Find</c> and the ported <see cref="ReportEngine"/>, built on the ported
/// <c>Env.GetContext</c> overloads. Delete it once <c>Env.ParseContext</c> is ported.</item>
/// <item><c>ADialog.error(int, Component, String, String)</c> (the four-argument overload) is not declared by the ported
/// <see cref="ADialog"/>: the private <see cref="Error"/> helper composes the message and calls the three-argument
/// <see cref="ADialog.Error(int, IWin32Window?, string?)"/>, the substitution the ported <c>AExport</c> uses.</item>
/// <item><b>Gap — <c>ProcessCtl</c>.</b> The Jasper branch of <see cref="LaunchReport(MPrintFormat?)"/> called
/// <c>ProcessCtl.process(parent, WindowNo, pi, null)</c> (the Swing client process controller), which is not ported. It is
/// started through the ported <see cref="ServerProcessCtl.Process"/> with the same arguments — the substitution the port
/// documents for the missing Swing controller everywhere else (<c>ProcessBuilder</c>, <c>AProcessAction</c>); the process
/// runs synchronously instead of through the client's progress dialog.</item>
/// <item><c>MQuery.getCode(0) instanceof Integer</c> → <c>GetCode(0) is int</c> (the port boxes query codes as
/// <see cref="object"/>); <c>m_popup.setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c> →
/// <see cref="ToolStrip.Cursor"/>.</item>
/// </list>
/// <para>The constructors, all fields and every method of the Java class are ported; the class has no nested type.</para>
/// </remarks>
public class AReport
{
    /// <summary>The query (Java <c>m_query</c>).</summary>
    private readonly MQuery m_query;

    /// <summary>The popup with the available reports (Java <c>m_popup</c>).</summary>
    /// <remarks><c>new JPopupMenu("ReportMenu")</c>: the WinForms popup has no label, so the Java label is the
    /// <see cref="Control.Name"/> — the same substitution the ported <c>AProcessAction</c> uses.</remarks>
    private readonly ContextMenuStrip m_popup = new() { Name = "ReportMenu" };

    /// <summary>The available reports (Java <c>m_list</c>).</summary>
    private readonly List<KeyNamePair> m_list = [];

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AReport));

    /// <summary>The parent window used to lock/unlock during process execution (Java <c>parent</c>).</summary>
    private readonly ASyncProcess? m_parent;

    /// <summary>The extended where clause to apply to this report (Java <c>m_whereExtended</c>).</summary>
    private readonly string? m_whereExtended;

    /// <summary>The parent window number (Java <c>WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>
    /// Creates the report launcher (Java <c>AReport(int, JComponent, MQuery)</c>).
    /// </summary>
    /// <param name="AD_Table_ID">the table.</param>
    /// <param name="invoker">the component that displays the popup, or <see langword="null"/>.</param>
    /// <param name="query">the query.</param>
    public AReport(int AD_Table_ID, Control? invoker, MQuery query)
        : this(AD_Table_ID, invoker, query, null, 0)
    {
    }

    /// <summary>
    /// Creates the report launcher (Java <c>AReport(int, JComponent, MQuery, ASyncProcess, int)</c>).
    /// </summary>
    /// <param name="AD_Table_ID">the table.</param>
    /// <param name="invoker">the component that displays the popup, or <see langword="null"/>.</param>
    /// <param name="query">the query.</param>
    /// <param name="parent">the invoking parent window, or <see langword="null"/>.</param>
    /// <param name="WindowNo">the invoking parent window number.</param>
    public AReport(int AD_Table_ID, Control? invoker, MQuery query, ASyncProcess? parent, int WindowNo)
        : this(AD_Table_ID, invoker, query, parent, WindowNo, null)
    {
    }

    /// <summary>
    /// Creates the report launcher with an extended where clause (Java
    /// <c>AReport(int, JComponent, MQuery, ASyncProcess, int, String)</c>).
    /// </summary>
    /// <param name="AD_Table_ID">the table.</param>
    /// <param name="invoker">the component that displays the popup, or <see langword="null"/>.</param>
    /// <param name="query">the query.</param>
    /// <param name="parent">the invoking parent window, or <see langword="null"/>.</param>
    /// <param name="WindowNo">the invoking parent window number.</param>
    /// <param name="whereExtended">the filtering where clause, or <see langword="null"/>.</param>
    public AReport(int AD_Table_ID, Control? invoker, MQuery query, ASyncProcess? parent, int WindowNo,
        string? whereExtended)
    {
        Log.Config("AD_Table_ID=" + AD_Table_ID + " " + query);
        if (!MRole.GetDefault().CanReportTable(AD_Table_ID))
        {
            Error(0, invoker, "AccessCannotReport", query.GetTableName());
            m_query = query;
            m_parent = parent;
            m_WindowNo = WindowNo;
            m_whereExtended = whereExtended;
            return;
        }

        m_query = query;
        m_parent = parent;
        m_WindowNo = WindowNo;
        m_whereExtended = whereExtended;

        //	See What is there
        GetPrintFormats(AD_Table_ID, invoker);
    }   //	AReport

    /// <summary>
    /// Fills the list and the popup menu with the print formats of the table and launches the report (Java
    /// <c>getPrintFormats</c>).
    /// </summary>
    /// <param name="AD_Table_ID">the table.</param>
    /// <param name="invoker">the component that displays the popup, or <see langword="null"/>.</param>
    private void GetPrintFormats(int AD_Table_ID, Control? invoker)
    {
        var AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        KeyNamePair? pp = null;
        //	Java: RowSet rowSet = MPrintFormat.getAccessiblePrintFormats(AD_Table_ID, -1, null) — see the class remarks;
        //	the SQL of that method is executed here because its RowSet return type is a documented gap of the port.
        var sql = "SELECT AD_PrintFormat_ID, Name, AD_Client_ID "
                  + "FROM AD_PrintFormat "
                  + "WHERE AD_Table_ID=? AND IsTableBased='Y' "
                  + "ORDER BY AD_Client_ID DESC, IsDefault DESC, Name";	//	Own First
        //
        sql = MRole.GetDefault().AddAccessSQL(sql, "AD_PrintFormat", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { AD_Table_ID });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                pp = new KeyNamePair(GetInt(reader, 0), GetString(reader, 1));
                if (GetInt(reader, 2) == AD_Client_ID)
                {
                    m_list.Add(pp);
                    var item = new CMenuItem(pp.ToString());
                    var actionCommand = pp.ToString();
                    item.Click += (_, _) => ActionPerformed(actionCommand);
                    _ = m_popup.Items.Add(item);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.GetBaseException().Message, e);
        }

        //	No Format exists - create it
        if (m_list.Count == 0)
        {
            if (pp is null)
            {
                CreateNewFormat(AD_Table_ID);   //	calls launch
            }
            else
            {
                CopyFormat(pp.Key, AD_Client_ID);   // copies that last format. What if there were several?
            }
        }
        //	One Format exists or no invoker - show it
        else if (m_list.Count == 1 || invoker is null)
        {
            LaunchReport(m_list[0]);
        }
        //	Multiple Formats exist - show selection
        else if (invoker.Visible)
        {
            m_popup.Show(invoker, new Point(0, invoker.Height));	//	below button
        }
    }   //	getPrintFormats

    /// <summary>
    /// Creates and launches a new format for the table (Java <c>createNewFormat</c>).
    /// </summary>
    /// <param name="AD_Table_ID">the table.</param>
    private void CreateNewFormat(int AD_Table_ID)
    {
        var pf = MPrintFormat.CreateFromTable(Env.GetCtx(), AD_Table_ID);
        LaunchReport(pf);
    }   //	createNewFormat

    /// <summary>
    /// Copies an existing format to the client and launches it (Java <c>copyFormat</c>).
    /// </summary>
    /// <param name="AD_PrintFormat_ID">the print format.</param>
    /// <param name="To_Client_ID">the target client.</param>
    private void CopyFormat(int AD_PrintFormat_ID, int To_Client_ID)
    {
        var pf = MPrintFormat.CopyToClient(Env.GetCtx(), AD_PrintFormat_ID, To_Client_ID);
        LaunchReport(pf);
    }   //	copyFormatFromClient

    /// <summary>
    /// Launches a report by print-format key (Java <c>launchReport(KeyNamePair)</c>).
    /// </summary>
    /// <param name="pp">the pair whose key is the <c>AD_PrintFormat_ID</c>.</param>
    private void LaunchReport(KeyNamePair pp)
    {
        var pf = MPrintFormat.Get(Env.GetCtx(), pp.Key, false);
        LaunchReport(pf);
    }   //	launchReport

    /// <summary>
    /// Launches a report (Java <c>launchReport(MPrintFormat)</c>): Jasper formats run as a process, the others open in the
    /// standard print viewer.
    /// </summary>
    /// <param name="pf">the print format, or <see langword="null"/>.</param>
    /// <remarks>A <see langword="null"/> print format returns without action; Java dereferenced it in the
    /// <see cref="PrintInfo"/> constructor and would fail (documented null guard).</remarks>
    private void LaunchReport(MPrintFormat? pf)
    {
        if (pf is null)
        {
            Log.Warning("launchReport - no print format");
            return;
        }

        var Record_ID = 0;
        //  The query is passed into AReport.java with only the key or link column included.
        if (m_query.GetRestrictionCount() == 1 && m_query.GetCode(0) is int code)
        {
            Record_ID = code;
        }

        //  Add the extended query after the record ID has been identified.
        if (!string.IsNullOrEmpty(m_whereExtended) && m_query is not null)
        {
            m_query.AddRestriction(ParseContext(Env.GetCtx(), m_WindowNo, m_whereExtended, false));
        }

        var info = new PrintInfo(pf.Name, pf.AD_Table_ID, Record_ID);
        info.SetDescription(m_query?.GetInfo());

        if (pf.JasperProcess_ID > 0)
        {
            // It's a report using the JasperReports engine
            var pi = new ProcessInfo("", pf.JasperProcess_ID, pf.AD_Table_ID, Record_ID);

            //	Execute Process — Java: ProcessCtl.process(parent, WindowNo, pi, null); see the class remarks.
            _ = ServerProcessCtl.Process(m_parent, pi, null);
        }
        else
        {
            // It's a default report using the standard printing engine
            var re = new ReportEngine(Env.GetCtx(), pf, m_query, info);
            re.SetWhereExtended(m_whereExtended);
            re.SetWindowNo(m_WindowNo);
            ReportCtl.Preview(re);
        }
    }   //	launchReport

    /// <summary>
    /// Action listener of the report popup: launches the report whose display name is the action command (Java
    /// <c>actionPerformed(ActionEvent)</c>).
    /// </summary>
    /// <param name="actionCommand">the report display name (Java's event action command).</param>
    public void ActionPerformed(string? actionCommand)
    {
        m_popup.Cursor = Cursors.WaitCursor;
        foreach (var pp in m_list)
        {
            if (string.Equals(actionCommand, pp.Name, StringComparison.Ordinal))
            {
                LaunchReport(pp);
                return;
            }
        }
    }   //	actionPerformed

    /**************************************************************************
     * 	Get AD_Table_ID for a table name
     * 	@param tableName table name
     * 	@return AD_Table_ID or 0
     */

    /// <summary>
    /// Returns the <c>AD_Table_ID</c> of a table name (Java <c>getAD_Table_ID(String)</c>).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    /// <returns>the table id, or 0.</returns>
    public static int GetAD_Table_ID(string? tableName) => MTable.GetTableID(tableName);

    /// <summary>
    /// Shows an error with an additional detail (substitute for the unported four-argument <c>ADialog.error</c>, see the
    /// class remarks).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the owner control, or <see langword="null"/>.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional message, or <see langword="null"/>.</param>
    private static void Error(int windowNo, Control? parent, string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, parent, text);
    }

    /// <summary>
    /// Reads a nullable string column (Java <c>ResultSet.getString</c>).
    /// </summary>
    /// <param name="reader">the reader.</param>
    /// <param name="index">the zero-based column index.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    private static string? GetString(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? null : Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads an integer column (Java <c>ResultSet.getInt</c>).
    /// </summary>
    /// <param name="reader">the reader.</param>
    /// <param name="index">the zero-based column index.</param>
    /// <returns>the value, or 0 when NULL.</returns>
    private static int GetInt(System.Data.Common.DbDataReader reader, int index)
        => reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>: a behaviour-verbatim
    /// copy of the helper used by <c>Find</c> and <c>ReportEngine</c> (Java's overload with <c>ignoreUnparsable = false</c>,
    /// the only variant this class uses), built on the ported <c>Env.GetContext</c> overloads. Delete it once
    /// <c>Env.ParseContext</c> is ported.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number (0 for the global context).</param>
    /// <param name="value">the string to be parsed.</param>
    /// <param name="onlyWindow">when <see langword="true"/>, no defaults are used.</param>
    /// <returns>the parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            // odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new System.Text.StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }
}   //	AReport

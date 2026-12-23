using Adempiere.Core.Domains.Models;
using Adempiere.Plaf;
using Compiere.Apps.Forms;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Archive button consequences: a popup menu with the archived documents/reports of the current record and the entry that opens
/// the archive viewer for them. Port of <c>org.compiere.apps.AArchive</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComponent</c> (the invoking button) → <see cref="Control"/>: the port needs the anchor control for the popup</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>CMenuItem</c> → the ported <see cref="CMenuItem"/>;
/// <c>JPopupMenu.add(...).addActionListener(...)</c> → <c>Items.Add</c> + a <c>Click</c> handler.</item>
/// <item><c>invoker.getGraphicsConfiguration()</c> → <see cref="Control.FindForm"/>'s monitor, only used by Java to centre the
/// form (the ported <see cref="AEnv.ShowCenterScreen"/> does that), so the field is kept but not consumed.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>DB.close</c> → <see cref="DB.PrepareStatement(string?,string?)"/> with the
/// positional list and a <c>using</c> reader (0-based ordinals).</item>
/// <item><c>MBPartner.Table_ID</c> → <see cref="X_C_BPartner.Table_ID"/> (the ported <c>MBPartner</c> does not re-expose it).</item>
/// <item><c>FormFrame.openForm(118)</c> + <c>(ArchiveViewer)ff.getFormPanel()</c> → <see cref="FormFrame.OpenForm(int)"/> then
/// <see cref="FormFrame.GetFormPanel"/>, which the ported <see cref="ArchiveViewer"/> implements; the Java
/// <c>AEnv.addToWindowManager(ff)</c> has no <c>FormFrame</c> overload in the port, so the form's window is shown through
/// <see cref="AEnv.ShowCenterScreen"/> (the <c>VPaySelect</c> precedent).</item>
/// <item><c>ff.pack()</c> → <see cref="FormFrame.Pack"/>.</item>
/// </list>
/// </remarks>
public sealed class AArchive
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AArchive));

    /// <summary>The table (Java <c>m_AD_Table_ID</c>).</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>The record (Java <c>m_Record_ID</c>).</summary>
    private readonly int m_Record_ID;

    /// <summary>The popup (Java <c>m_popup</c>).</summary>
    private readonly ContextMenuStrip m_popup = new() { Name = "ArchiveMenu" };

    /// <summary>The "reports" entry (Java <c>m_reports</c>).</summary>
    private CMenuItem? m_reports;

    /// <summary>The "all reports" entry (Java <c>m_reportsAll</c>).</summary>
    private CMenuItem? m_reportsAll;

    /// <summary>The "documents" entry (Java <c>m_documents</c>).</summary>
    private CMenuItem? m_documents;

    /// <summary>The where clause of the archive records (Java <c>m_where</c>).</summary>
    private System.Text.StringBuilder? m_where;

    /// <summary>The invoker's graphics configuration (Java <c>m_graphicsconfig</c>; the port derives the screen from the control).</summary>
    private readonly object? m_graphicsconfig;

    /// <summary>Creates the popup for a record (Java <c>AArchive(JComponent, int, int)</c>).</summary>
    /// <param name="invoker">the invoking control.</param>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record id.</param>
    public AArchive(Control invoker, int AD_Table_ID, int Record_ID)
    {
        Log.Config("AD_Table_ID=" + AD_Table_ID + ", Record_ID=" + Record_ID);
        m_AD_Table_ID = AD_Table_ID;
        m_Record_ID = Record_ID;
        m_graphicsconfig = invoker?.FindForm();
        GetArchives(invoker!);
    }

    /// <summary>Builds and shows the archive options (Java <c>getArchives</c>).</summary>
    /// <param name="invoker">the invoking control.</param>
    private void GetArchives(Control invoker)
    {
        var reportCount = 0;
        var documentCount = 0;

        m_where = new System.Text.StringBuilder();
        _ = m_where.Append("(AD_Table_ID=").Append(m_AD_Table_ID)
            .Append(" AND Record_ID=").Append(m_Record_ID)
            .Append(')');
        //	Get all for BP.
        if (m_AD_Table_ID == X_C_BPartner.Table_ID)
        {
            _ = m_where.Append(" OR C_BPartner_ID=").Append(m_Record_ID);
        }

        //
        var sql = new System.Text.StringBuilder("SELECT IsReport, COUNT(*) FROM AD_Archive ")
            .Append("WHERE (AD_Table_ID=? AND Record_ID=?) ");
        if (m_AD_Table_ID == X_C_BPartner.Table_ID)
        {
            _ = sql.Append(" OR C_BPartner_ID=?");
        }

        _ = sql.Append(" GROUP BY IsReport");
        try
        {
            var parameters = new List<object?> { m_AD_Table_ID, m_Record_ID };
            if (m_AD_Table_ID == X_C_BPartner.Table_ID)
            {
                parameters.Add(m_Record_ID);
            }

            using var statement = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var isReport = string.Equals(JdbcRead.GetString(reader, 0), "Y", StringComparison.Ordinal);
                var count = JdbcRead.GetInt(reader, 1);
                if (isReport)
                {
                    reportCount += count;
                }
                else
                {
                    documentCount += count;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        //
        if (documentCount > 0)
        {
            m_documents = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "ArchivedDocuments")
                + " (" + documentCount + ")");
            m_documents.Click += (_, _) => ActionPerformed(m_documents);
            _ = m_popup.Items.Add(m_documents);
        }

        if (reportCount > 0)
        {
            m_reports = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "ArchivedReports")
                + " (" + reportCount + ")");
            m_reports.Click += (_, _) => ActionPerformed(m_reports);
            _ = m_popup.Items.Add(m_reports);
        }

        //	All Reports.
        const string sqlAllReports = "SELECT COUNT(*) FROM AD_Archive WHERE AD_Table_ID=? AND IsReport='Y'";
        var allReports = DB.GetSQLValue(null, sqlAllReports, m_AD_Table_ID);
        if (allReports > 0)
        {
            //	Java reuses the report count in this label (its own quirk).
            m_reportsAll = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "ArchivedReportsAll")
                + " (" + reportCount + ")");
            m_reportsAll.Click += (_, _) => ActionPerformed(m_reportsAll);
            _ = m_popup.Items.Add(m_reportsAll);
        }

        if (documentCount == 0 && reportCount == 0 && allReports == 0)
        {
            _ = m_popup.Items.Add(Msg.GetMsg(Env.GetCtx(), "ArchivedNone"));
        }

        //
        if (invoker is not null && invoker.Visible)
        {
            m_popup.Show(invoker, new Point(0, invoker.Height));	//	below button
        }
    }

    /// <summary>Opens the archive viewer for the clicked entry (Java <c>actionPerformed</c>).</summary>
    /// <param name="source">the clicked menu item, or <see langword="null"/>.</param>
    private void ActionPerformed(CMenuItem? source)
    {
        const int AD_Form_ID = 118;	//	ArchiveViewer
        var formFrame = new FormFrame(0);
        formFrame.OpenForm(AD_Form_ID);
        if (formFrame.GetFormPanel() is not ArchiveViewer viewer)
        {
            //	The form could not be created (or the panel is not the archive viewer): say so instead of opening an empty frame.
            Log.Warning("ArchiveViewer form is not available (AD_Form_ID=" + AD_Form_ID + ")");
            ADialog.Warn(0, null, "NotPortedFeature");
            return;
        }

        //
        if (ReferenceEquals(source, m_documents))
        {
            viewer.Query(false, m_AD_Table_ID, m_Record_ID);
        }
        else if (ReferenceEquals(source, m_reports))
        {
            viewer.Query(true, m_AD_Table_ID, m_Record_ID);
        }
        else	//	all Reports
        {
            viewer.Query(true, m_AD_Table_ID, 0);
        }

        //
        //	Yamel Senih 2015-11-23 — add support to the dynamic Create From: Java registers the form in the window manager when
        //	it is not a dialog; the ported AEnv takes an AWindow, so the form's window is shown centred instead.
        if (!formFrame.IsDialog())
        {
            AEnv.ShowCenterScreen(formFrame.GetWindow() ?? (Form)formFrame.GetContainer()!);
        }

        formFrame.Pack();
    }
}

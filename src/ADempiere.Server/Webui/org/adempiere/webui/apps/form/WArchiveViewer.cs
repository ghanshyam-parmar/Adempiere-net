using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.@event;
using org.compiere.apps.form;

/******************************************************************************
 * Product: Adempiere ERP & CRM Smart Business Solution                       *
 * Copyright (C) 1999-2006 ComPiere, Inc. All Rights Reserved.                *
 * This program is free software; you can redistribute it and/or modify it    *
 * under the terms version 2 of the GNU General Public License as published   *
 * by the Free Software Foundation.                                           *
 ******************************************************************************/

/**
 * 2007, Modified by Posterita Ltd.
 */

namespace org.compiere.apps.form
{
    /// <summary>
    /// Port of <c>org.compiere.apps.form.Archive</c> (219 J): the non-visual half of the archive viewer. It holds the
    /// window/record context and the archive search result, loads the process/table/user combo data and builds/runs the
    /// archive query.
    /// </summary>
    /// <remarks>
    /// <para><b>Why the base class is in this file:</b> Java's <c>WArchiveViewer extends Archive</c>, but the server project
    /// does not reference <c>ADempiere.Client.WinForms</c> (where the existing <c>Compiere.Apps.Forms.Archive</c> port
    /// lives). As <c>WTrialBalance</c> did for <c>TrialBalanceDrill</c>, the base is ported here in its Java namespace so
    /// that <c>WArchiveViewer</c> keeps the Java inheritance.</para>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
    /// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>Integer</c> →
    /// <see cref="int"/>?.</item>
    /// <item><c>DB.getKeyNamePairs(sql, true)</c>: in Java the second argument means "prepend (-1, &quot;&quot;)"; the ported
    /// <see cref="DB.GetKeyNamePairs"/> uses that argument as "first row only". As <c>ZkReportViewer</c> does, the rows are
    /// read with <c>false</c> and <see cref="KeyNamePair"/>(-1, &quot;&quot;) is prepended by <see cref="getKeyNamePairsOptional"/>
    /// so the same list as Java is produced.</item>
    /// <item><c>role.isCanReport()</c> → <see cref="MRole.IsCanReport"/> compared to <c>"Y"</c>; <c>role.getAD_Role_ID()</c>
    /// → <see cref="MRole.AD_Role_ID"/>; <c>MBPartner.Table_ID</c> → the generated <see cref="X_C_BPartner.Table_ID"/> (291)
    /// inherited by <see cref="MBPartner"/>.</item>
    /// <item><c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>; <c>DB.TO_DATE</c> →
    /// <see cref="DB.To_Date(DateTime, bool)"/>; <c>TimeUtil.addDays</c> → <see cref="TimeUtil.AddDays(DateTime?, int)"/>.</item>
    /// </list>
    /// </remarks>
    public class Archive
    {
        /// <summary>Window No (Java <c>public int m_WindowNo</c>).</summary>
        public int m_WindowNo = 0;

        /// <summary>The Archives (Java <c>public MArchive[] m_archives</c>).</summary>
        public MArchive[] m_archives = [];

        /// <summary>Archive Index (Java <c>public int m_index</c>).</summary>
        public int m_index = 0;

        /// <summary>Table direct (Java <c>public int m_AD_Table_ID</c>).</summary>
        public int m_AD_Table_ID = 0;

        /// <summary>Record direct (Java <c>public int m_Record_ID</c>).</summary>
        public int m_Record_ID = 0;

        /// <summary>Logger (Java <c>public static CLogger log</c>).</summary>
        public static readonly CLogger log = CLogger.GetCLogger(typeof(Archive));

        /// <summary>
        /// Loads the report processes the user may search archives of (Java <c>getProcessData()</c>).
        /// </summary>
        /// <returns>the process id/name pairs, ordered by name, preceded by the optional (-1, &quot;&quot;) entry.</returns>
        public KeyNamePair[] getProcessData()
        {
            // Processes
            var role = MRole.GetDefault(); // metas
            // int AD_Role_ID = Env.getAD_Role_ID(Env.getCtx());

            var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Process");
            var lang = Env.GetAD_Language(Env.GetCtx());
            // TODO: ASP - implement process and window access ASP control
            var sql = "SELECT DISTINCT p.AD_Process_ID,"
                    + (trl ? "trl.Name" : "p.Name ")
                + " FROM AD_Process p INNER JOIN AD_Process_Access pa ON (p.AD_Process_ID=pa.AD_Process_ID) "
                + (trl ? "LEFT JOIN AD_Process_Trl trl on (trl.AD_Process_ID=p.AD_Process_ID and trl.AD_Language=" + DB.To_String(lang) + ")" : "")
                + " WHERE " + role.GetIncludedRolesWhereClause("pa.AD_Role_ID", null) // metas: use included roles
                + " AND p.IsReport='Y' AND p.IsActive='Y' AND pa.IsActive='Y' "
                + "ORDER BY 2";
            return getKeyNamePairsOptional(sql);
        }

        /// <summary>
        /// Loads the tables the user may search archives of (Java <c>getTableData()</c>).
        /// </summary>
        /// <returns>the table id/name pairs, ordered by name, preceded by the optional (-1, &quot;&quot;) entry.</returns>
        public KeyNamePair[] getTableData()
        {
            // Tables
            var role = MRole.GetDefault(); // metas
            // int AD_Role_ID = Env.getAD_Role_ID(Env.getCtx());
            var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Table");
            var lang = Env.GetAD_Language(Env.GetCtx());
            var sql = "SELECT DISTINCT t.AD_Table_ID,"
                    + (trl ? "trl.Name" : "t.Name")
                + " FROM AD_Table t INNER JOIN AD_Tab tab ON (tab.AD_Table_ID=t.AD_Table_ID)"
                + " INNER JOIN AD_Window_Access wa ON (tab.AD_Window_ID=wa.AD_Window_ID) "
                + (trl ? "LEFT JOIN AD_Table_Trl trl on (trl.AD_Table_ID=t.AD_Table_ID and trl.AD_Language=" + DB.To_String(lang) + ")" : "")
                + " WHERE " + role.GetIncludedRolesWhereClause("wa.AD_Role_ID", null) // metas
                + " AND t.IsActive='Y' AND tab.IsActive='Y' "
                + "ORDER BY 2";
            return getKeyNamePairsOptional(sql);
        }

        /// <summary>
        /// Loads the internal users (Java <c>getUserData()</c>).
        /// </summary>
        /// <returns>the user id/name pairs, ordered by name, preceded by the optional (-1, &quot;&quot;) entry.</returns>
        public KeyNamePair[] getUserData()
        {
            // Internal Users
            var sql = "SELECT AD_User_ID, Name "
                + "FROM AD_User u WHERE EXISTS "
                    + "(SELECT * FROM AD_User_Roles ur WHERE u.AD_User_ID=ur.AD_User_ID) "
                + "ORDER BY 2";
            return getKeyNamePairsOptional(sql);
        } // dynInit

        /// <summary>
        /// Is it the same (Java <c>isSame(String, String)</c>).
        /// </summary>
        /// <param name="s1">first string, may be <see langword="null"/>.</param>
        /// <param name="s2">second string, may be <see langword="null"/>.</param>
        /// <returns>whether both are equal (<c>null</c> equals <c>null</c>).</returns>
        public bool isSame(string? s1, string? s2)
        {
            if (s1 is null)
                return s2 is null;
            else if (s2 is null)
                return false;
            else
                return s1.Equals(s2, StringComparison.Ordinal);
        } // isSame

        /**************************************************************************
         * Create Query
         */

        /// <summary>
        /// Builds and runs the archive query (Java <c>cmd_query(boolean, KeyNamePair, KeyNamePair, Integer, String,
        /// String, String, KeyNamePair, Timestamp, Timestamp)</c>). The found archives are stored in
        /// <see cref="m_archives"/>.
        /// </summary>
        public void cmd_query(bool reports, KeyNamePair? process, KeyNamePair? table, int? C_BPartner_ID,
            string? name, string? description, string? help, KeyNamePair? createdBy,
            DateTime? createdFrom, DateTime? createdTo)
        {
            var sql = new StringBuilder();
            var role = MRole.GetDefault();
            if (role.IsCanReport != "Y")
            {
                log.Warning("User/Role cannot Report AD_User_ID=" + Env.GetAD_User_ID(Env.GetCtx()));
                return;
            }

            sql.Append(" AND IsReport=").Append(reports ? "'Y'" : "'N'");

            // Process
            if (reports)
            {
                if (process is not null && process.Key > 0)
                    sql.Append(" AND AD_Process_ID=").Append(process.Key);
            }

            // Table
            if (m_AD_Table_ID > 0)
            {
                sql.Append(" AND ((AD_Table_ID=").Append(m_AD_Table_ID);
                if (m_Record_ID > 0)
                    sql.Append(" AND Record_ID=").Append(m_Record_ID);
                sql.Append(")");
                if (m_AD_Table_ID == MBPartner.Table_ID && m_Record_ID > 0)
                    sql.Append(" OR C_BPartner_ID=").Append(m_Record_ID);
                sql.Append(")");
                // Reset for query
                m_AD_Table_ID = 0;
                m_Record_ID = 0;
            }
            else
            {
                if (table is not null && table.Key > 0)
                    sql.Append(" AND AD_Table_ID=").Append(table.Key);
            }

            // Business Partner
            if (!reports)
            {
                if (C_BPartner_ID is not null)
                    sql.Append(" AND C_BPartner_ID=").Append(C_BPartner_ID.Value);
                else
                    sql.Append(" AND C_BPartner_ID IS NOT NULL");
            }

            // Name
            if (name is not null && name.Length > 0)
            {
                if (name.IndexOf('%') != -1 || name.IndexOf('_') != -1)
                    sql.Append(" AND Name LIKE ").Append(DB.To_String(name));
                else
                    sql.Append(" AND Name=").Append(DB.To_String(name));
            }

            // Description
            if (description is not null && description.Length > 0)
            {
                if (description.IndexOf('%') != -1 || description.IndexOf('_') != -1)
                    sql.Append(" AND Description LIKE ").Append(DB.To_String(description));
                else
                    sql.Append(" AND Description=").Append(DB.To_String(description));
            }

            // Help
            if (help is not null && help.Length > 0)
            {
                if (help.IndexOf('%') != -1 || help.IndexOf('_') != -1)
                    sql.Append(" AND Help LIKE ").Append(DB.To_String(help));
                else
                    sql.Append(" AND Help=").Append(DB.To_String(help));
            }

            // CreatedBy
            if (createdBy is not null && createdBy.Key > 0)
                sql.Append(" AND CreatedBy=").Append(createdBy.Key);

            // Created
            if (createdFrom is not null)
                sql.Append(" AND Created>=").Append(DB.To_Date(createdFrom.Value, true));
            if (createdTo is not null)
                sql.Append(" AND Created<").Append(DB.To_Date(TimeUtil.AddDays(createdTo, 1) ?? createdTo.Value, true));

            log.Fine(sql.ToString());

            // metas: Bugfix zu included_Role
            // Process Access
            sql.Append(" AND (AD_Process_ID IS NULL OR AD_Process_ID IN "
                + "(SELECT AD_Process_ID FROM AD_Process_Access WHERE AD_Role_ID=")
                .Append(role.AD_Role_ID)
                .Append(" OR ").Append(role.GetIncludedRolesWhereClause("AD_Role_ID", null))
                .Append("))");
            // Table Access
            sql.Append(" AND (AD_Table_ID IS NULL "
                + "OR (AD_Table_ID IS NOT NULL AND AD_Process_ID IS NOT NULL) " // Menu Reports
                + "OR AD_Table_ID IN "
                + "(SELECT t.AD_Table_ID FROM AD_Tab t"
                + " INNER JOIN AD_Window_Access wa ON (t.AD_Window_ID=wa.AD_Window_ID) "
                + "WHERE wa.AD_Role_ID=").Append(role.AD_Role_ID)
                .Append(" OR ").Append(role.GetIncludedRolesWhereClause("wa.AD_Role_ID", null))
                .Append("))");
            log.Finest(sql.ToString());
            // metas: Bugfix zu included_Role ende
            //
            m_archives = MArchive.Get(Env.GetCtx(), sql.ToString());
            log.Info("Length=" + m_archives.Length);
        } // cmd_query

        /// <summary>
        /// Executes a two-column (id, name) query and prepends Java's optional (-1, &quot;&quot;) entry. The ported
        /// <see cref="DB.GetKeyNamePairs"/> treats its boolean as "first row only", so it is called with
        /// <see langword="false"/> here and the optional entry is added explicitly.
        /// </summary>
        /// <param name="sql">the query.</param>
        /// <returns>the pairs.</returns>
        private static KeyNamePair[] getKeyNamePairsOptional(string sql)
        {
            var list = new List<KeyNamePair> { new(-1, "") };
            list.AddRange(DB.GetKeyNamePairs(sql, false));
            return [.. list];
        }
    }
}

namespace org.adempiere.webui.apps.form
{
    /// <summary>
    /// Port of <c>org.adempiere.webui.apps.form.WArchiveViewer</c> (682 J): the Archive Viewer custom form. It extends the
    /// ported <see cref="org.compiere.apps.form.Archive"/> model and builds the query panel (report flag, process, partner,
    /// table, name/description/help, creator and created date-range filters), the result viewer panel (previous/next,
    /// creator, created, name/description/help, refresh/update and the PDF iframe) and the OK/Cancel confirm panel.
    /// </summary>
    /// <remarks>
    /// <para><b>Faithfully ported:</b> every field, the constructor's <c>dynInit</c> + <c>jbInit</c> try/catch, all layout
    /// building (same component tree, spans, sizes, tab structure and listeners), <c>onEvent</c> dispatch,
    /// <c>updateQDisplay</c>, <c>updateVDisplay</c>, <c>cmd_updateArchive</c>, <c>query(boolean, int, int)</c>,
    /// <c>cmd_query</c> and <c>getForm</c>, with all Java method names and field names kept.</para>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><b>ZK stand-ins:</b> <c>org.zkoss.zul.Iframe</c>, <c>org.zkoss.util.media.AMedia</c> and <c>org.zkoss.zul.Div</c>
    /// have no ported component. They are the nested state stand-ins <see cref="ArchiveIframe"/>,
    /// <see cref="ArchiveMedia"/> and <see cref="Div"/> (same pattern as <c>ZkReportViewer</c>'s ReportIframe/ReportMedia/
    /// ReportDiv). They keep id, size, autohide, the current media/bytes, children and invalidation state, but no browser DOM.
    /// <c>Hbox</c> is the ported <see cref="Hbox"/> (<c>org.adempiere.webui.component.Hbox</c>).</item>
    /// <item><b>Events:</b> ZK <c>Event</c>/<c>EventListener</c> are not ported. <see cref="onEvent"/> accepts a
    /// <see cref="ZkEvent"/> (name + target), a raw target component, or the confirm button id string. Event names are the
    /// Java ZK strings (<c>"onClick"</c>, <c>"onChange"</c>, <c>"onCheck"</c>, <c>"onSelect"</c>). The confirm buttons are
    /// matched by id (<c>ConfirmPanel.A_OK</c>/<c>A_CANCEL</c>) as in Java; <c>updateArchive</c>/<c>reportField</c>/
    /// <c>bBack</c>/<c>bNext</c>/<c>bRefresh</c> by identity; a <see cref="Tab"/> target by type.</item>
    /// <item><b>Confirm panel:</b> <c>confirmPanel.addActionListener(this)</c> uses the ported one-argument overload.
    /// <c>SessionManager.getAppDesktop().closeActiveWindow()</c> goes through the ported <c>IDesktop</c> interface.</item>
    /// <item><b>Checkbox:</b> <c>reportField.addEventListener(Events.ON_CHECK, this)</c> is
    /// <c>reportField.addActionListener(this)</c>, the ported Checkbox's alias for the ON_CHECK listener.</item>
    /// <item><b>Small additive component state:</b> the ported stand-ins did not model a few purely visual ZK members this
    /// form calls. Added as small additive members to the shared components (no existing behaviour changed):
    /// <see cref="Row.setAlign"/> / <see cref="Row.Align"/>, <see cref="Label.setWidth"/> / <see cref="Label.Width"/>,
    /// <see cref="Tabbox.setWidth"/> / <see cref="Tabbox.setHeight"/> with <see cref="Tabbox.Width"/>/<see cref="Tabbox.Height"/>,
    /// <see cref="Datebox.setReadonly"/> / <see cref="Datebox.isReadonly"/> and <see cref="Checkbox.setLabel"/> /
    /// <see cref="Checkbox.getLabel"/>.</item>
    /// <item><b>Created datetime box:</b> the ported <see cref="DatetimeBox"/> keeps only the combined value/text (its
    /// Java constructor's child Datebox/Timebox and value propagation are not ported). <c>jbInit</c> creates the child
    /// date/time boxes when missing; the readonly calls are <see cref="Datebox.setReadonly"/> (and the
    /// <see cref="Timebox.setReadonly"/> cast for the time box), and <see cref="setCreatedValue"/> propagates the value to
    /// the children, which is what Java's <c>DatetimeBox.setValue</c> does.</item>
    /// <item><b>Iframe height:</b> <c>SessionManager.getAppDesktop().getClientInfo().desktopHeight * 0.8</c> is truncated to
    /// int like Java's <c>Double.intValue()</c>; when no desktop/client info is registered the desktop height defaults to 0
    /// instead of raising the Java NullPointerException suppressed by the constructor's catch.</item>
    /// <item><b>Archive model:</b> <c>ar.getName()/setName()</c> etc. are the generated <c>MArchive</c>/<c>X_AD_Archive</c>
    /// properties (<c>Name</c>, <c>Description</c>, <c>Help</c>, <c>Created</c>); <c>ar.saveEx()</c> is
    /// <see cref="PO.SaveEx()"/>; <c>ar.getBinaryData()</c>/<c>getInputStream()</c>/<c>getCreatedByName()</c> are
    /// <see cref="MArchive.GetBinaryData"/>/<see cref="MArchive.GetInputStream"/>/<see cref="MArchive.GetCreatedByName"/>.
    /// <c>MArchiveReference</c> is not used by this class in Java and is not needed here.</item>
    /// <item><b>Logging:</b> <c>log.log(Level.SEVERE, "init", e)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>
    /// with <see cref="LogLevel.Severe"/>.</item>
    /// <item><b>IFormController:</b> the port interface uses <c>GetForm()</c> (returns <c>ADForm?</c>); Java's
    /// <c>getForm()</c> is also kept (returning the concrete <see cref="CustomForm"/>).</item>
    /// </list>
    /// </remarks>
    public class WArchiveViewer : Archive, IFormController
    {
        private CustomForm form = new CustomForm();

        // private Vbox queryPanel = new Vbox();
        private Checkbox reportField = new Checkbox();
        private Label processLabel = new Label(Msg.Translate(Env.GetCtx(), "AD_Process_ID"));
        private Listbox processField = new Listbox();
        private Label tableLabel = new Label(Msg.Translate(Env.GetCtx(), "AD_Table_ID"));
        private Listbox tableField = new Listbox();
        private Label bPartnerLabel = new Label(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));
        private WSearchEditor? bPartnerField = null;
        private Label nameQLabel = new Label(Msg.Translate(Env.GetCtx(), "Name"));
        private Textbox nameQField = new Textbox();
        private Label descriptionQLabel = new Label(Msg.Translate(Env.GetCtx(), "Description"));
        private Textbox descriptionQField = new Textbox();
        private Label helpQLabel = new Label(Msg.Translate(Env.GetCtx(), "Help"));
        private Textbox helpQField = new Textbox();
        private Label createdByQLabel = new Label(Msg.Translate(Env.GetCtx(), "CreatedBy"));
        private Listbox createdByQField = new Listbox();
        private Label createdQLabel = new Label(Msg.Translate(Env.GetCtx(), "Created"));
        private Datebox createdQFrom = new Datebox();
        private Datebox createdQTo = new Datebox();

        // private Vbox viewEnterPanel = new Vbox();
        private Button bBack = new Button();
        private Button bNext = new Button();
        private Label positionInfo = new Label(".");
        private Label createdByLabel = new Label(Msg.Translate(Env.GetCtx(), "CreatedBy"));
        private Textbox createdByField = new Textbox();
        private DatetimeBox createdField = new DatetimeBox();

        private Label nameLabel = new Label(Msg.Translate(Env.GetCtx(), "Name"));
        private Textbox nameField = new Textbox();
        private Label descriptionLabel = new Label(Msg.Translate(Env.GetCtx(), "Description"));
        private Textbox descriptionField = new Textbox();
        private Label helpLabel = new Label(Msg.Translate(Env.GetCtx(), "Help"));
        private Textbox helpField = new Textbox();
        private ConfirmPanel confirmPanel = new ConfirmPanel(true);
        private Button updateArchive = new Button();

        private Tabbox tabbox = new Tabbox();
        private Tabs tabs = new Tabs();
        private Tabpanels tabpanels = new Tabpanels();

        private ArchiveIframe iframe = new ArchiveIframe();
        private Button bRefresh = new Button();

        /// <summary>Java <c>WArchiveViewer()</c>: logs, runs <see cref="dynInit"/> and <see cref="jbInit"/>; init errors are
        /// logged severe as in Java.</summary>
        public WArchiveViewer()
        {
            log.Info("");

            try
            {
                dynInit();
                jbInit();
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "init", e);
            }
        }

        /// <summary>Dynamic Init (Java <c>dynInit()</c>): fills the process/table/created-by listboxes and creates the
        /// business-partner search editor (search lookup on column 2762, mandatory, not readonly, updateable).</summary>
        private void dynInit()
        {
            processField = new Listbox();
            KeyNamePair[] keyNamePair = getProcessData();
            for (int i = 0; i < keyNamePair.Length; i++)
                processField.appendItem(keyNamePair[i].Name, keyNamePair[i]);

            tableField = new Listbox();
            keyNamePair = getTableData();
            for (int i = 0; i < keyNamePair.Length; i++)
                tableField.appendItem(keyNamePair[i].Name, keyNamePair[i]);

            createdByQField = new Listbox();
            keyNamePair = getUserData();
            for (int i = 0; i < keyNamePair.Length; i++)
                createdByQField.appendItem(keyNamePair[i].Name, keyNamePair[i]);

            MLookup lookup = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2762, DisplayType.Search);

            bPartnerField = new WSearchEditor(lookup, Msg.Translate(
                    Env.GetCtx(), "C_BPartner_ID"), "", true, false, true);
        } // dynInit

        /// <summary>Java <c>reportViewer(byte[] data)</c>: wraps the bytes in an "Archive Viewer" PDF medium and puts it
        /// into the iframe, then invalidates the iframe.</summary>
        /// <param name="data">the PDF bytes (may be <see langword="null"/>).</param>
        private void reportViewer(byte[]? data)
        {
            ArchiveMedia media = new ArchiveMedia("Archive Viewer", "pdf", "application/pdf", data);
            iframe.setContent(media);
            iframe.invalidate();
        }

        /// <summary>
        /// Static Init (Java <c>jbInit()</c>): builds the tabbed query/result layout, the confirm panel, the iframe size and
        /// attaches everything to <see cref="form"/>.
        /// </summary>
        /// <exception cref="Exception">unused; kept as the Java signature.</exception>
        private void jbInit()
        {
            tabbox.setWidth("100%");
            tabbox.setHeight("90%");
            tabbox.appendChild(tabs);
            tabbox.appendChild(tabpanels);
            tabbox.addEventListener("onSelect", this);

            processField.setMold("select");
            processField.setRows(1);

            tableField.setMold("select");
            tableField.setRows(1);

            createdByQField.setMold("select");
            createdByQField.setRows(1);

            updateArchive.setImage("/images/Ok16.png");
            updateArchive.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Update"));
            updateArchive.addEventListener("onClick", this);

            bRefresh.setImage("/images/Refresh16.png");
            bRefresh.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Refresh"));
            bRefresh.addEventListener("onClick", this);

            bBack.setImage("/images/Parent24.png");
            bBack.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Previous"));
            bBack.addEventListener("onClick", this);

            bNext.setImage("/images/Detail24.png");
            bNext.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Next"));
            bNext.addEventListener("onClick", this);

            nameField.addEventListener("onChange", this);
            descriptionField.addEventListener("onChange", this);
            helpField.addEventListener("onChange", this);

            reportField.setLabel(Msg.Translate(Env.GetCtx(), "IsReport"));
            // Java: reportField.addEventListener(Events.ON_CHECK, this) — the ported Checkbox exposes addActionListener for ON_CHECK.
            reportField.addActionListener(this);

            Grid gridQuery = new Grid();
            gridQuery.setWidth("500px");
            gridQuery.setStyle("margin:0; padding:0;");
            gridQuery.makeNoStrip();
            gridQuery.setOddRowSclass("even");

            Rows rows = new Rows();
            gridQuery.appendChild(rows);

            Row row = new Row();
            rows.appendChild(row);
            row.setSpans("3");
            row.setAlign("right");
            row.appendChild(reportField);

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            Div div = new Div();
            div.setAlign("right");
            div.appendChild(processLabel);
            row.appendChild(div);
            row.appendChild(processField);
            processField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(bPartnerLabel);
            row.appendChild(div);
            row.appendChild(bPartnerField!.getComponent());

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(tableLabel);
            row.appendChild(div);
            row.appendChild(tableField);
            tableField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(nameQLabel);
            row.appendChild(div);
            row.appendChild(nameQField);
            nameQField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(descriptionQLabel);
            row.appendChild(div);
            row.appendChild(descriptionQField);
            descriptionQField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(helpQLabel);
            row.appendChild(div);
            row.appendChild(helpQField);
            helpQField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2");
            div = new Div();
            div.setAlign("right");
            div.appendChild(createdByQLabel);
            row.appendChild(div);
            row.appendChild(createdByQField);
            createdByQField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            div = new Div();
            div.setAlign("right");
            div.appendChild(createdQLabel);
            row.appendChild(div);
            row.appendChild(createdQFrom);
            row.appendChild(createdQTo);

            div = new Div();
            div.setAlign("center");
            div.appendChild(gridQuery);

            Tabpanel tabQueryPanel = new Tabpanel();
            tabQueryPanel.appendChild(div);

            Tab tabQuery = new Tab(Msg.GetMsg(Env.GetCtx(), "ViewerQuery"));

            tabpanels.appendChild(tabQueryPanel);
            tabs.appendChild(tabQuery);

            Grid gridView = new Grid();
            gridView.setStyle("margin:0; padding:0;");
            gridView.makeNoStrip();
            gridView.setOddRowSclass("even");

            rows = new Rows();
            gridView.appendChild(rows);

            row = new Row();
            rows.appendChild(row);
            row.setSpans("1, 2, 1");
            div = new Div();
            div.setAlign("left");
            div.appendChild(bBack);
            row.appendChild(div);
            div = new Div();
            div.setAlign("center");
            div.appendChild(positionInfo);
            row.appendChild(div);
            div = new Div();
            div.setAlign("right");
            div.appendChild(bNext);
            row.appendChild(div);

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(createdByLabel);
            createdByLabel.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(createdByField);
            createdByField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            div = new Div();
            div.setAlign("right");
            div.appendChild(createdField);
            row.appendChild(div);

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(nameLabel);
            nameLabel.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(nameField);
            nameField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(descriptionLabel);
            descriptionLabel.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(descriptionField);
            descriptionField.setRows(3);
            descriptionField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(helpLabel);
            helpLabel.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            row.appendChild(helpField);
            helpField.setRows(3);
            helpField.setWidth("100%");

            row = new Row();
            rows.appendChild(row);
            row.setSpans("4");
            div = new Div();
            div.setAlign("right");
            div.appendChild(bRefresh);
            div.appendChild(updateArchive);
            row.appendChild(div);

            // Java DatetimeBox's constructor creates its child date/time boxes; the ported DatetimeBox is a partial
            // state stand-in, so create them here when absent and make them readonly as in Java.
            createdField.dateBox ??= new Datebox();
            createdField.timeBox ??= new Timebox();
            createdByField.setReadonly(true);
            createdField.getDatebox()!.setReadonly(true);
            if (createdField.getTimebox() is Timebox createdTimebox)
                createdTimebox.setReadonly(true);

            Tab tabView = new Tab(Msg.GetMsg(Env.GetCtx(), "ViewerResult"));

            Tabpanel tabViewPanel = new Tabpanel();
            Hbox boxViewSeparator = new Hbox();
            boxViewSeparator.setWidth("100%");
            boxViewSeparator.setHeight("100%");
            boxViewSeparator.setWidths("70%, 30%");
            boxViewSeparator.appendChild(iframe);
            boxViewSeparator.appendChild(gridView);
            tabViewPanel.appendChild(boxViewSeparator);

            tabs.appendChild(tabView);
            tabpanels.appendChild(tabViewPanel);

            confirmPanel.addActionListener(this);
            updateQDisplay();

            iframe.setId("reportFrame");
            int height = (int)(sessionDesktopHeight() * 0.8);
            height = height - 50;
            iframe.setHeight(height + "px");
            iframe.setWidth("100%");
            iframe.setAutohide(true);

            form.setWidth("100%");
            form.setHeight("100%");
            form.appendChild(tabbox);
            form.appendChild(confirmPanel);
        }

        /// <summary>Java <c>SessionManager.getAppDesktop().getClientInfo().desktopHeight</c>: the client desktop height,
        /// or 0 when no desktop/client info is registered (documented substitution for the Java NPE).</summary>
        /// <returns>the desktop height in pixels.</returns>
        private static int sessionDesktopHeight()
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                return desktop.getClientInfo()?.desktopHeight ?? 0;
            }

            return 0;
        }

        /// <summary>
        /// Java <c>onEvent(Event e)</c>: update-archive click, confirm panel Cancel (close window) and OK (close on the
        /// result tab, otherwise query), report flag check, previous/next, refresh, tab select; on <c>onChange</c> of the
        /// editable result fields, update-archive is enabled when archives exist.
        /// </summary>
        /// <param name="e">a <see cref="ZkEvent"/>, a raw target component, or the confirm button id string.</param>
        public void onEvent(object? e)
        {
            string? eventName = null;
            object? target = e;
            if (e is ZkEvent zkEvent)
            {
                eventName = zkEvent.getName();
                target = zkEvent.getTarget();
            }

            log.Info(eventName ?? string.Empty);

            if (target is string targetId)
            {
                if (targetId == ConfirmPanel.A_CANCEL || targetId == ConfirmPanel.A_OK)
                    target = confirmPanel.getButton(targetId);
                else if (targetId == "Update")
                    target = updateArchive;
                else if (targetId == "Refresh")
                    target = bRefresh;
                else if (targetId == "Previous")
                    target = bBack;
                else if (targetId == "Next")
                    target = bNext;
            }

            if (ReferenceEquals(target, updateArchive))
                cmd_updateArchive();
            else if (target is Button cancelTarget && cancelTarget.getId() == ConfirmPanel.A_CANCEL)
                closeActiveWindow();
            else if (target is Button okTarget && okTarget.getId() == ConfirmPanel.A_OK)
            {
                if (tabbox.getSelectedIndex() == 1)
                    closeActiveWindow();
                else
                    cmd_query();
            }
            else if (ReferenceEquals(target, reportField))
                updateQDisplay();
            else if (ReferenceEquals(target, bBack))
                updateVDisplay(false);
            else if (ReferenceEquals(target, bNext))
                updateVDisplay(true);
            else if (ReferenceEquals(target, bRefresh))
                iframe.invalidate();
            else if (target is Tab)
            {
                if (tabbox.getSelectedIndex() == 1)
                    iframe.invalidate();
            }

            if (string.Equals(eventName, "onChange", StringComparison.Ordinal))
            {
                if (m_archives.Length > 0)
                    updateArchive.setEnabled(true);
            }
        }

        /// <summary>Java <c>SessionManager.getAppDesktop().closeActiveWindow()</c> through the ported desktop contract.</summary>
        private static void closeActiveWindow()
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }

        /// <summary>
        /// Update Query Display (Java <c>updateQDisplay()</c>): shows the process filter and hides the business-partner
        /// filter when the report flag is checked, and vice versa.
        /// </summary>
        private void updateQDisplay()
        {
            bool reports = reportField.isChecked();
            log.Config("Reports=" + reports);

            // Show
            processLabel.setVisible(reports);
            processField.setVisible(reports);

            // Hide
            bPartnerLabel.setVisible(!reports);
            bPartnerField!.setVisible(!reports);
        } // updateQDisplay

        /// <summary>
        /// Update View Display (Java <c>updateVDisplay(boolean next)</c>): advances/retreats <see cref="Archive.m_index"/>,
        /// clamps it, updates the navigation buttons and fills the result fields and the iframe with the current archive.
        /// </summary>
        /// <param name="next">show next Archive.</param>
        private void updateVDisplay(bool next)
        {
            if (m_archives is null)
                m_archives = [];

            if (next)
                m_index++;
            else
                m_index--;

            if (m_index >= m_archives.Length - 1)
                m_index = m_archives.Length - 1;

            if (m_index < 0)
                m_index = 0;

            bBack.setEnabled(m_index > 0);
            bNext.setEnabled(m_index < m_archives.Length - 1);
            updateArchive.setEnabled(false);

            log.Info("Index=" + m_index + ", Length=" + m_archives.Length);

            if (m_archives.Length == 0)
            {
                positionInfo.setValue("No Record Found");
                createdByField.setText("");
                setCreatedValue(null);
                nameField.setText("");
                descriptionField.setText("");
                helpField.setText("");
                iframe.getChildren().Clear();
                return;
            }

            positionInfo.setValue(m_index + 1 + " " + Msg.GetMsg(Env.GetCtx(), "of") + " " + m_archives.Length);
            MArchive ar = m_archives[m_index];
            createdByField.setText(ar.GetCreatedByName());
            setCreatedValue(ar.Created);
            nameField.setText(ar.Name);
            descriptionField.setText(ar.Description);
            helpField.setText(ar.Help);

            try
            {
                using var inputStream = ar.GetInputStream();
                // pdfViewer.setScale(reportField.isSelected() ? 50 : 75);
                if (inputStream is not null)
                    reportViewer(ar.GetBinaryData()); // pdfViewer.loadPDF(in);
                else
                    iframe.getChildren().Clear(); // pdfViewer.clearDocument();
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "pdf", e);
                iframe.getChildren().Clear(); // pdfViewer.clearDocument();
            }
        } // updateVDisplay

        /// <summary>Sets <see cref="createdField"/> and propagates the date to its child date/time boxes (Java's
        /// <c>DatetimeBox.setValue</c>; the ported stand-in does not propagate).</summary>
        /// <param name="value">the created timestamp, or <see langword="null"/>.</param>
        private void setCreatedValue(object? value)
        {
            createdField.setValue(value);
            if (createdField.getDatebox() is { } datebox)
                datebox.setValue(value);
            if (createdField.getTimebox() is Timebox timebox)
                timebox.setValue(value);
        }

        /// <summary>
        /// Update Archive Info (Java <c>cmd_updateArchive()</c>): saves the changed name/description/help of the current
        /// archive (a non-empty new name only), then advances the index and refreshes the view.
        /// </summary>
        private void cmd_updateArchive()
        {
            MArchive ar = m_archives[m_index];
            bool update = false;

            if (!isSame(nameField.getText(), ar.Name))
            {
                string? newText = nameField.getText();
                if (newText is not null && newText.Length > 0)
                {
                    ar.Name = newText;
                    update = true;
                }
            }

            if (!isSame(descriptionField.getText(), ar.Description))
            {
                ar.Description = descriptionField.getText();
                update = true;
            }

            if (!isSame(helpField.getText(), ar.Help))
            {
                ar.Help = helpField.getText();
                update = true;
            }

            log.Info("Update=" + update);

            if (update)
                ar.SaveEx();

            m_index++;

            updateVDisplay(false);
        } // cmd_updateArchive

        /// <summary>
        /// Query Directly (Java <c>query(boolean isReport, int AD_Table_ID, int Record_ID)</c>): sets the report flag and
        /// the direct table/record context and runs the query.
        /// </summary>
        /// <param name="isReport">report.</param>
        /// <param name="AD_Table_ID">table.</param>
        /// <param name="Record_ID">record.</param>
        public void query(bool isReport, int AD_Table_ID, int Record_ID)
        {
            log.Config("Report=" + isReport + ", AD_Table_ID=" + AD_Table_ID + ",Record_ID=" + Record_ID);
            reportField.setChecked(isReport);
            m_AD_Table_ID = AD_Table_ID;
            m_Record_ID = Record_ID;
            cmd_query();
        } // query

        /**************************************************************************
         * Create Query
         */

        /// <summary>
        /// Java <c>cmd_query()</c>: reads the query panel filters (process, table, business partner, name, description,
        /// help, creator and created-from/to), runs the base <c>cmd_query(...)</c>, selects the result tab, sets the index
        /// and refreshes the view.
        /// </summary>
        private void cmd_query()
        {
            bool reports = reportField.isChecked();

            ListItem? listitem = processField.getSelectedItem();
            KeyNamePair? process = null;
            if (listitem is not null)
                process = (KeyNamePair?)listitem.Value;

            listitem = tableField.getSelectedItem();
            KeyNamePair? table = null;
            if (listitem is not null)
                table = (KeyNamePair?)listitem.Value;

            int? C_BPartner_ID = (int?)bPartnerField!.getValue();
            string? name = nameQField.getText();
            string? description = descriptionQField.getText();
            string? help = helpQField.getText();

            listitem = createdByQField.getSelectedItem();
            KeyNamePair? createdBy = null;
            if (listitem is not null)
                createdBy = (KeyNamePair?)listitem.Value;

            DateTime? date = null;
            DateTime? createdFrom = null;
            if (createdQFrom.getValue() is not null)
            {
                date = createdQFrom.getValue() is DateTime fromValue ? fromValue : (DateTime?)null;
                createdFrom = date;
            }

            DateTime? createdTo = null;
            if (createdQTo.getValue() is not null)
            {
                date = createdQTo.getValue() is DateTime toValue ? toValue : (DateTime?)null;
                createdTo = date;
            }

            cmd_query(reports, process, table, C_BPartner_ID, name, description, help,
                    createdBy, createdFrom, createdTo);

            // Display
            tabbox.setSelectedIndex(1);

            m_index = 1;
            updateVDisplay(false);
        } // cmd_query

        /// <summary>Java <c>getForm()</c>: the container form.</summary>
        public CustomForm getForm() => form;

        /// <summary><see cref="IFormController"/> (the port interface uses the PascalCase <c>GetForm</c>): the container
        /// form.</summary>
        public ADForm? GetForm() => form;

        /**************************************************************************
         * ZK stand-ins without a ported component (documented on the class)
         **************************************************************************/

        /// <summary>Stand-in for <c>org.zkoss.util.media.AMedia</c>: the archive medium - name, format, content type and
        /// in-memory PDF bytes.</summary>
        public sealed class ArchiveMedia
        {
            /// <summary>Creates the medium.</summary>
            /// <param name="name">the name (Java <c>getName</c>).</param>
            /// <param name="format">the format (Java <c>getFormat</c>).</param>
            /// <param name="contentType">the content type (Java <c>getContentType</c>).</param>
            /// <param name="data">the in-memory bytes (Java <c>getByteData</c>).</param>
            public ArchiveMedia(string? name, string? format, string? contentType, byte[]? data)
            {
                Name = name;
                Format = format;
                ContentType = contentType;
                Data = data;
            }

            /// <summary>The medium name (Java <c>getName</c>).</summary>
            public string? Name { get; }

            /// <summary>The medium format (Java <c>getFormat</c>).</summary>
            public string? Format { get; }

            /// <summary>The content type (Java <c>getContentType</c>).</summary>
            public string? ContentType { get; }

            /// <summary>The in-memory bytes (Java <c>getByteData</c>).</summary>
            public byte[]? Data { get; }

            /// <summary>Java <c>getName()</c>.</summary>
            public string? getName() => Name;

            /// <summary>Java <c>getFormat()</c>.</summary>
            public string? getFormat() => Format;

            /// <summary>Java <c>getContentType()</c>.</summary>
            public string? getContentType() => ContentType;

            /// <summary>Java <c>getByteData()</c>.</summary>
            public byte[]? getByteData() => Data;

            /// <summary>Java <c>isBinary()</c>.</summary>
            public bool isBinary() => true;

            /// <inheritdoc />
            public override string ToString() => Name ?? string.Empty;
        }

        /// <summary>Stand-in for <c>org.zkoss.zul.Iframe</c>: the "reportFrame" state (id, size, autohide, content,
        /// children and invalidation counter); the ZK DOM/iframe itself is not ported.</summary>
        public sealed class ArchiveIframe
        {
            /// <summary>The component id (Java <c>setId</c>/<c>getId</c>).</summary>
            public string? Id { get; private set; }

            /// <summary>The height (Java ZK <c>setHeight</c>).</summary>
            public string? Height { get; private set; }

            /// <summary>The width (Java ZK <c>setWidth</c>).</summary>
            public string? Width { get; private set; }

            /// <summary>Autohide (Java ZK <c>setAutohide</c>).</summary>
            public bool Autohide { get; private set; }

            /// <summary>The iframe content (Java <c>getContent</c>): the current <see cref="ArchiveMedia"/>.</summary>
            public ArchiveMedia? Content { get; private set; }

            /// <summary>The children (Java ZK <c>getChildren</c>; cleared for "no document").</summary>
            public List<object?> Children { get; } = [];

            /// <summary>How often <see cref="invalidate"/> was called (Java ZK invalidate; no visual refresh in the port).</summary>
            public int InvalidateCount { get; private set; }

            /// <summary>Java ZK <c>getChildren()</c>.</summary>
            public List<object?> getChildren() => Children;

            /// <summary>Java ZK <c>setId(String)</c>.</summary>
            public void setId(string? id) => Id = id;

            /// <summary>Java ZK <c>getId()</c>.</summary>
            public string? getId() => Id;

            /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
            public void setHeight(string? height) => Height = height;

            /// <summary>Java ZK <c>getHeight()</c>.</summary>
            public string? getHeight() => Height;

            /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
            public void setWidth(string? width) => Width = width;

            /// <summary>Java ZK <c>getWidth()</c>.</summary>
            public string? getWidth() => Width;

            /// <summary>Java ZK <c>setAutohide(boolean)</c>.</summary>
            public void setAutohide(bool autohide) => Autohide = autohide;

            /// <summary>Java ZK <c>isAutohide()</c>.</summary>
            public bool isAutohide() => Autohide;

            /// <summary>Java ZK <c>setContent(Media)</c>.</summary>
            public void setContent(ArchiveMedia? content) => Content = content;

            /// <summary>Java ZK <c>getContent()</c>.</summary>
            public ArchiveMedia? getContent() => Content;

            /// <summary>Java ZK <c>invalidate()</c>: records the refresh request (no browser iframe exists in the port).</summary>
            public void invalidate() => InvalidateCount++;
        }

        /// <summary>Stand-in for the ZK <c>Div</c> (alignment + children) used by the query/result grids.</summary>
        private sealed class Div : HtmlBasedComponent
        {
            /// <summary>Alignment (Java ZK <c>setAlign</c>/<c>getAlign</c>).</summary>
            public string? Align { get; private set; }

            /// <summary>Java ZK <c>setAlign(String)</c>.</summary>
            public void setAlign(string? align) => Align = align;

            /// <summary>Java ZK <c>getAlign()</c>.</summary>
            public string? getAlign() => Align;
        }
    }
}

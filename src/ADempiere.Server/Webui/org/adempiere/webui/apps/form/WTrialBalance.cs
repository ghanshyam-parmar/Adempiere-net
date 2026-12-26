using System.Globalization;
using System.Text;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Lookup;
using Compiere.Model.Process;
using Compiere.Print.Export;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.adempiere.webui.@event;

namespace org.compiere.apps.form
{
    /// <summary>
    /// Port of <c>org.compiere.apps.form.TrialBalanceDrill</c> (337 J): the non-visual half of the Trial Balance form. It
    /// keeps the parameter state, the account/org/period/budget/user-1/report-cube fields, the balance query over
    /// <c>Fact_Acct_Summary</c> (actual/budget for the period and year-to-date, plus the prior-year-earnings row) and the
    /// drill process instance.
    /// </summary>
    /// <remarks>
    /// <para>The Java class lives in the Swing client module, which the server project does not reference (its WinForms port
    /// is in <c>ADempiere.Client.WinForms/Compiere/Apps/Form/TrialBalanceDrill.cs</c>). It is therefore ported here as the
    /// base class of the web form, in its Java namespace, so that <c>WTrialBalance</c> keeps the Java inheritance. When a
    /// shared server-side <c>TrialBalanceDrill</c> is introduced this block can be removed and the base reference kept.</para>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c>/<c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of
    /// <see cref="List{T}"/> of <see cref="object"/>? and <see cref="List{T}"/> of <see cref="string"/>; <c>StringBuffer</c> →
    /// <see cref="StringBuilder"/>.</item>
    /// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; column classes become
    /// <see cref="IDColumn"/>/<see cref="string"/>/<see cref="decimal"/>.</item>
    /// <item><c>MAcctSchemaGL.get(...).getRetainedEarning_A().getAccount()</c>: the ported
    /// <see cref="MAcctSchemaGL"/> keeps the generated <c>RetainedEarning_Acct</c> combination id instead of a helper that
    /// loads the account, so the combination is read with <see cref="MAccount.Get(IDictionary{string, object?}, int)"/> and
    /// its <c>Account_ID</c> resolved to the <see cref="MElementValue"/>; a missing/zero combination leaves the
    /// retained-earnings element at 0/empty (Java's null account would have failed).</item>
    /// <item><c>MPeriod.getFirstInYear</c>/<c>getStartDate</c>/<c>getEndDate</c>/<c>getC_Period_ID</c> → the ported
    /// <see cref="MPeriod.GetFirstInYear"/> and the generated period properties.</item>
    /// <item><c>DB.getSQLValueString</c> → <see cref="DB.GetSQLValueStringEx"/>; <c>DB.TO_STRING</c> →
    /// <see cref="DB.To_String(string?)"/>; <c>pstmt.setXxx</c> → the positional parameter list of
    /// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}, string?, int)"/> in the same order.</item>
    /// <item><c>para.setP_Date_To(date)</c> → the ported <c>SetParameter(name, value, isTo: true)</c> overload (the same
    /// "to" parameter slot).</item>
    /// <item><c>mpInstance.saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>new ProcessCtl(null, 0, pInfo, null).run()</c> →
    /// <see cref="ServerProcessCtl"/>(null, pInfo, null).<see cref="ServerProcessCtl.Run"/> (the server process controller;
    /// the Swing client's <c>ProcessCtl</c> is not part of the server project).</item>
    /// </list>
    /// </remarks>
    public class TrialBalanceDrill
    {
        /// <summary>Logger (Java <c>log</c>).</summary>
        public static readonly CLogger log = CLogger.GetCLogger(typeof(TrialBalanceDrill));

        /// <summary>The client (Java <c>m_AD_Client_ID</c>).</summary>
        protected int m_AD_Client_ID = 0;

        /// <summary>The organisation (Java <c>m_AD_Org_ID</c>).</summary>
        protected int m_AD_Org_ID = 0;

        /// <summary>The first account (Java <c>m_AccountFrom_ID</c>).</summary>
        protected int m_AccountFrom_ID = 0;

        /// <summary>The last account (Java <c>m_AccountTo_ID</c>).</summary>
        protected int m_AccountTo_ID = 0;

        /// <summary>The first account value (Java <c>m_AccountFrom_Value</c>).</summary>
        protected string? m_AccountFrom_Value = null;

        /// <summary>The last account value (Java <c>m_AccountTo_Value</c>).</summary>
        protected string? m_AccountTo_Value = null;

        /// <summary>The budget (Java <c>gl_Budget_ID</c>).</summary>
        protected int gl_Budget_ID = 0;

        /// <summary>The period (Java <c>c_PeriodTo_ID</c>).</summary>
        protected int c_PeriodTo_ID = 0;

        /// <summary>The accounting schema (Java <c>c_AcctSchema_ID</c>).</summary>
        protected int c_AcctSchema_ID = 0;

        /// <summary>The first accounting date (Java <c>m_DateAcct</c>).</summary>
        protected DateTime? m_DateAcct = null;

        /// <summary>The second accounting date (Java <c>m_DateAcct2</c>).</summary>
        protected DateTime? m_DateAcct2 = null;

        /// <summary>The report cube (Java <c>pa_ReportCube_ID</c>).</summary>
        protected int pa_ReportCube_ID = 0;

        /// <summary>The user-1 dimension (Java <c>user1_ID</c>).</summary>
        protected int user1_ID = 0;

        /// <summary>The selected period (Java <c>period</c>).</summary>
        protected MPeriod? period = null;

        /// <summary>The first period of the year (Java <c>yearFrom</c>).</summary>
        protected MPeriod? yearFrom = null;

        /// <summary>Report-cube column id (Java <c>col_PA_ReportCube_ID</c>).</summary>
        protected static int col_PA_ReportCube_ID = 57582;

        /// <summary>Organisation column id (Java <c>col_AD_Org_ID</c>).</summary>
        protected static int col_AD_Org_ID = 839;

        /// <summary>Business-partner column id (Java <c>col_C_BPartner_ID</c>).</summary>
        protected static int col_C_BPartner_ID = 3499;

        /// <summary>Product column id (Java <c>col_M_Product_ID</c>).</summary>
        protected static int col_M_Product_ID = 2527;

        /// <summary>Budget column id (Java <c>col_GL_Budget_ID</c>).</summary>
        protected static int col_GL_Budget_ID = 2536;

        /// <summary>Period column id (Java <c>col_C_Period_ID</c>).</summary>
        protected static int col_C_Period_ID = 2516;

        /// <summary>Account column id (Java <c>col_Account_ID</c>).</summary>
        protected static int col_Account_ID = 69936;

        /// <summary>User-1 column id (Java <c>col_User1_ID</c>).</summary>
        protected static int col_User1_ID = 69948;

        /// <summary>User-1 reference id (Java <c>ReferenceID_of_User1_ID</c>).</summary>
        protected static int ReferenceID_of_User1_ID = 134;

        /// <summary>The drill process id (Java <c>processID</c>).</summary>
        private const int processID = 310;

        /// <summary>The retained-earnings element id (Java <c>RETAIN_EARNING_ELEMENT_ID</c>).</summary>
        protected int RETAIN_EARNING_ELEMENT_ID = 0;

        /// <summary>The retained-earnings element value (Java <c>RETAIN_EARNING_ELEMENT_VALUE</c>).</summary>
        protected string RETAIN_EARNING_ELEMENT_VALUE = "";

        /// <summary>Java <c>dynInit()</c>: loads the client, the accounting schema and the retained-earnings element.</summary>
        protected virtual void dynInit()
        {
            m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
            c_AcctSchema_ID = DB.GetSQLValue(null,
                "SELECT MIN(C_AcctSchema_ID) FROM C_AcctSchema WHERE AD_CLient_ID=?", m_AD_Client_ID);
            //	Java: MAcctSchemaGL.get(ctx, id).getRetainedEarning_A().getAccount() — the ported model keeps the combination id.
            var acctSchemaGL = MAcctSchemaGL.Get(Env.GetCtx(), c_AcctSchema_ID);
            var retainedEarningAcct = acctSchemaGL is null ? 0 : acctSchemaGL.RetainedEarning_Acct;
            var retainedEarningCombination = retainedEarningAcct > 0 ? MAccount.Get(Env.GetCtx(), retainedEarningAcct) : null;
            var reEl = retainedEarningCombination is not null
                ? new MElementValue(Env.GetCtx(), retainedEarningCombination.Account_ID, null)
                : null;
            RETAIN_EARNING_ELEMENT_ID = reEl?.C_ElementValue_ID ?? 0;
            RETAIN_EARNING_ELEMENT_VALUE = reEl?.Value ?? string.Empty;

            pa_ReportCube_ID = DB.GetSQLValue(null,
                "SELECT MIN(PA_ReportCube_ID) FROM PA_ReportCube WHERE isactive='Y' AND isuser1dim='Y' AND isactivitydim='N' AND  isbpartnerdim='N' AND  "
                + " iscampaigndim='N' AND  isglbudgetdim='N' AND islocfromdim='N' AND  isloctodim='N' AND  isorgtrxdim='N' AND  isproductdim='N' AND isprojectdim='N' AND "
                + " isprojectphasedim='N' AND  isprojecttaskdim='N' AND issalesregiondim='N' AND issubacctdim='N' AND  isuser2dim='N' AND 	isuserelement2dim='N' AND isuserelement1dim='N'"
                + " AND AD_Client_ID=" + m_AD_Client_ID);
        }

        /// <summary>Java <c>getColumnNames()</c>: the ten table column headers.</summary>
        /// <returns>the headers.</returns>
        public List<string> getColumnNames()
        {
            // Header Info
            var columnNames = new List<string>();
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Select"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Account No"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Account Name"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "User1_ID"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Period Actual"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Period Budget"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Period Variance"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "YTD Actual"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "YTD Budget"));
            columnNames.Add(Msg.Translate(Env.GetCtx(), "Variance"));
            return columnNames;
        }

        /// <summary>Java <c>getData(Vector&lt;Vector&lt;Object&gt;&gt; data, boolean isRetainedEarnings)</c>: runs the
        /// Fact_Acct_Summary balance query and fills the rows (IDColumn, account value/name, user-1 value, period actual,
        /// period budget, period variance, YTD actual, YTD budget, YTD variance).</summary>
        /// <param name="data">the row list to fill.</param>
        /// <param name="isRetainedEarnings">unused by the Java body.</param>
        public void getData(List<List<object?>> data, bool isRetainedEarnings)
        {
            _ = isRetainedEarnings;
            period = new MPeriod(Env.GetCtx(), c_PeriodTo_ID, null);
            yearFrom = MPeriod.GetFirstInYear(Env.GetCtx(), period.StartDate, m_AD_Org_ID);

            var sql = new StringBuilder(" SELECT ");
            sql.Append(" fs.Account_ID, ev.value, ev.name, ");
            sql.Append(" COALESCE(SUM(CASE WHEN (DateAcct  BETWEEN (? :: date) AND (? :: date)) AND PostingType = 'A' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total1,");
            sql.Append(" COALESCE(SUM(CASE WHEN (DateAcct  BETWEEN (? :: date) AND (? :: date)) AND PostingType = 'B' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total2,");
            sql.Append(" COALESCE(Sum(CASE WHEN ((DateAcct  >= (? :: date) OR ev.AccountType NOT IN ('E','R')) AND DateAcct  <= (? :: date)) AND PostingType='A' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total3,");
            sql.Append(" COALESCE(Sum(CASE WHEN ((DateAcct  >= (? :: date) OR ev.AccountType NOT IN ('E','R')) AND DateAcct  <= (? :: date)) AND PostingType='B' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total4,");
            sql.Append(" u1.Value AS userlist1 ");
            sql.Append(" FROM  Fact_Acct_Summary fs"
                + " INNER JOIN C_ElementValue ev ON fs.Account_ID = ev.C_ElementValue_ID AND fs.AD_Client_ID = ev.AD_Client_ID ");
            sql.Append(" LEFT OUTER JOIN C_ElementValue u1 ON (fs.user1_id=u1.C_ElementValue_ID) ");
            sql.Append(" WHERE fs.AD_Client_ID=? ");
            if (m_AD_Org_ID > 0)
            {
                sql.Append(" AND fs.AD_Org_ID=?");
            }

            if (c_AcctSchema_ID > 0)
            {
                sql.Append(" AND fs.C_AcctSchema_ID=?");
            }

            sql.Append(" AND (PostingType = 'A' OR fs.GL_Budget_ID=?)");
            if (pa_ReportCube_ID > 0)
            {
                sql.Append(" AND fs.PA_ReportCube_ID=? ");
            }

            if (user1_ID > 0)
            {
                sql.Append(" AND fs.user1_id=? ");
            }

            m_AccountFrom_Value = DB.GetSQLValueStringEx(null,
                "SELECT value from C_ElementValue WHERE C_ElementValue_ID=? ", m_AccountFrom_ID);
            m_AccountTo_Value = DB.GetSQLValueStringEx(null,
                "SELECT value from C_ElementValue WHERE C_ElementValue_ID=? ", m_AccountTo_ID);

            if (m_AccountFrom_Value is not null && m_AccountTo_Value is not null)
            {
                sql.Append(" AND (fs.Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
                    .Append("WHERE fs.Account_ID=ev.C_ElementValue_ID AND ev.Value >= ")
                    .Append(DB.To_String(m_AccountFrom_Value)).Append(" AND ev.Value <= ")
                    .Append(DB.To_String(m_AccountTo_Value)).Append("))");
            }
            else if (m_AccountFrom_Value is not null && m_AccountTo_Value is null)
            {
                sql.Append(" AND (fs.Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
                    .Append("WHERE fs.Account_ID=ev.C_ElementValue_ID AND ev.Value >= ")
                    .Append(DB.To_String(m_AccountFrom_Value)).Append("))");
            }
            else if (m_AccountFrom_Value is null && m_AccountTo_Value is not null)
            {
                sql.Append(" AND (fs.Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
                    .Append("WHERE fs.Account_ID=ev.C_ElementValue_ID AND ev.Value <= ")
                    .Append(DB.To_String(m_AccountTo_Value)).Append("))");
            }

            sql.Append(" GROUP BY fs.Account_ID,ev.value,ev.name, u1.value ");

            if (m_AccountFrom_Value is null && m_AccountTo_Value is null)   // calculate prior year earnings if all accounts selected
            {
                sql.Append(" UNION ALL SELECT ");
                sql.Append(RETAIN_EARNING_ELEMENT_ID).Append(" AS Account_ID, '").Append(RETAIN_EARNING_ELEMENT_VALUE + '_')
                    .Append("' AS Value, '>>> Prior Year Earnings' AS name, ");
                sql.Append(" 0 AS total1,");
                sql.Append(" 0 AS total2,");
                sql.Append(" COALESCE(Sum(CASE WHEN DateAcct  < (? :: date) AND ev.AccountType IN ('E','R') AND PostingType='A' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total3,");
                sql.Append(" COALESCE(Sum(CASE WHEN DateAcct  < (? :: date) AND ev.AccountType IN ('E','R') AND PostingType='B' THEN (AmtacctDr-AmtacctCr) ELSE 0 END), 0) AS total4,");
                sql.Append(" NULL AS userlist1 ");
                sql.Append(" FROM  Fact_Acct_Summary fs"
                        + " INNER JOIN C_ElementValue ev ON fs.Account_ID = ev.C_ElementValue_ID AND fs.AD_Client_ID = ev.AD_Client_ID ");
                sql.Append(" LEFT OUTER JOIN C_ElementValue u1 ON (fs.user1_id=u1.C_ElementValue_ID) ");
                sql.Append(" WHERE fs.AD_Client_ID=? ");
                if (m_AD_Org_ID > 0)
                {
                    sql.Append(" AND fs.AD_Org_ID=?");
                }

                if (c_AcctSchema_ID > 0)
                {
                    sql.Append(" AND fs.C_AcctSchema_ID=?");
                }

                sql.Append(" AND (PostingType = 'A' OR fs.GL_Budget_ID=?)");
                if (pa_ReportCube_ID > 0)
                {
                    sql.Append(" AND fs.PA_ReportCube_ID=? ");
                }

                if (user1_ID > 0)
                {
                    sql.Append(" AND fs.user1_id=? ");
                }

                sql.Append(" AND (fs.Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ");
                sql.Append(" WHERE fs.Account_ID = ev.C_ElementValue_ID AND " +
                        " ev.Value IN (SELECT value FROM C_ElementValue WHERE AccountType IN ('R','E') AND IsSummary = 'N') AND AD_Client_ID = ? )) ");
            }

            sql.Append(" ORDER BY 2");

            log.Fine("SQL=" + sql);

            try
            {
                var parameters = new List<object?>
                {
                    period.StartDate,
                    period.EndDate,
                    period.StartDate,
                    period.EndDate,
                    yearFrom?.StartDate,
                    period.EndDate,
                    yearFrom?.StartDate,
                    period.EndDate,
                    m_AD_Client_ID,
                };
                if (m_AD_Org_ID > 0)
                {
                    parameters.Add(m_AD_Org_ID);
                }

                if (c_AcctSchema_ID > 0)
                {
                    parameters.Add(c_AcctSchema_ID);
                }

                parameters.Add(gl_Budget_ID);

                if (pa_ReportCube_ID > 0)
                {
                    parameters.Add(pa_ReportCube_ID);
                }

                if (user1_ID > 0)
                {
                    parameters.Add(user1_ID);
                }

                if (m_AccountFrom_Value is null && m_AccountTo_Value is null)   // calculate prior year earnings if all accounts selected
                {
                    parameters.Add(yearFrom?.StartDate);
                    parameters.Add(yearFrom?.StartDate);
                    parameters.Add(m_AD_Client_ID);

                    if (m_AD_Org_ID > 0)
                    {
                        parameters.Add(m_AD_Org_ID);
                    }

                    if (c_AcctSchema_ID > 0)
                    {
                        parameters.Add(c_AcctSchema_ID);
                    }

                    parameters.Add(gl_Budget_ID);

                    if (pa_ReportCube_ID > 0)
                    {
                        parameters.Add(pa_ReportCube_ID);
                    }

                    if (user1_ID > 0)
                    {
                        parameters.Add(user1_ID);
                    }

                    parameters.Add(m_AD_Client_ID);
                }

                using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, null);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    var total1 = JdbcRead.GetDecimal(rs, 4) ?? 0m;
                    var total2 = JdbcRead.GetDecimal(rs, 5) ?? 0m;
                    var total3 = JdbcRead.GetDecimal(rs, 6) ?? 0m;
                    var total4 = JdbcRead.GetDecimal(rs, 7) ?? 0m;
                    var line = new List<object?>
                    {
                        new IDColumn(JdbcRead.GetInt(rs, 1)),
                        JdbcRead.GetString(rs, 2),
                        JdbcRead.GetString(rs, 3),
                        JdbcRead.GetString(rs, 8), // User List 1
                        total1,
                        total2,
                        total2 - total1,
                        total3,
                        total4,
                        total4 - total3,
                    };

                    data.Add(line);
                }
            }
            catch (Exception e)
            {
                log.Severe(sql + " - " + e);
            }
        }

        /// <summary>Java <c>setColumnClass(IMiniTable miniTable)</c>: configures the ten columns (IDColumn, three
        /// strings, six decimals) and auto-sizes.</summary>
        /// <param name="miniTable">the table.</param>
        public void setColumnClass(IMiniTable miniTable)
        {
            var i = 0;

            miniTable.SetColumnClass(i++, typeof(IDColumn), true, "SELECT");
            miniTable.SetColumnClass(i++, typeof(string), true);
            miniTable.SetColumnClass(i++, typeof(string), true);
            miniTable.SetColumnClass(i++, typeof(string), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            miniTable.SetColumnClass(i++, typeof(decimal), true);
            // Table UI
            miniTable.AutoSize();
        }

        /// <summary>Java <c>executeTrialBalanceProcess(int column, String selectedIdList)</c>: creates the process
        /// instance with the schema/period-or-date-range/org/posting-type/selected-ids parameters and runs the Trial
        /// Balance Drill Report (AD_Process 310).</summary>
        /// <param name="column">the column that was drilled into.</param>
        /// <param name="selectedIdList">the selected account ids.</param>
        protected void executeTrialBalanceProcess(int column, string selectedIdList)
        {
            var mpInstance = new MPInstance(Env.GetCtx(), processID, 0);
            mpInstance.SaveEx();

            var para = new MPInstancePara(mpInstance, 10);
            para.SetParameter("C_AcctSchema_ID", c_AcctSchema_ID);
            para.Save();

            if (column == 7 || column == 8)
            {
                para = new MPInstancePara(mpInstance, 70);
                para.SetParameter("DateAcct", yearFrom?.StartDate);
                para.SetParameter("DateAcct", period?.EndDate, true);
                para.Save();
            }
            else
            {
                para = new MPInstancePara(mpInstance, 20);
                para.SetParameter("Period_ID", period?.C_Period_ID ?? 0);
                para.Save();
            }

            para = new MPInstancePara(mpInstance, 30);
            para.SetParameter("AD_Org_ID", m_AD_Org_ID);
            para.Save();

            para = new MPInstancePara(mpInstance, 40);
            para.SetParameter("PostingType", column == 4 || column == 7 ? "A" : "B");
            para.Save();

            para = new MPInstancePara(mpInstance, 60);
            para.SetParameter("seletedID", selectedIdList);
            para.Save();

            var pInfo = new ProcessInfo("Trial Balance Drill Report", processID);
            pInfo.SetAD_PInstance_ID(mpInstance.AD_PInstance_ID);
            pInfo.SetReportType("H");
            pInfo.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));
            pInfo.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
            //	Java: ProcessCtl worker = new ProcessCtl(null, 0, pInfo, null); worker.run();
            var worker = new ServerProcessCtl(null, pInfo, null);
            worker.Run();
        }
    }
}

namespace org.adempiere.webui.apps.form
{
    /// <summary>
    /// Port of <c>org.adempiere.webui.apps.form.WTrialBalance</c> (740 J): the Trial Balance form (a drillable report of
    /// actual/budget period and year-to-date balances by account). It extends <see cref="TrialBalanceDrill"/> and keeps all
    /// its public/protected members (parameters, query, column classes, drill execution); it adds the parameter panel
    /// (organisation, budget, period, user-1, account from/to, report cube), the data table with headers/footers, row
    /// shading + context drill popup, the totals footer, the refresh/cancel/Excel-export buttons and the value-change
    /// listeners that colour the mandatory labels.
    /// </summary>
    /// <remarks>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><b>ZK layout:</b> the Java <c>init()</c> builds the ZK tree with the ported stand-ins
    /// (<see cref="Borderlayout"/>, <see cref="North"/>, <see cref="Center"/>, <see cref="South"/>, <see cref="Panel"/>,
    /// <see cref="Grid"/>, <see cref="Rows"/>, <see cref="Row"/>, <see cref="Label"/>, <see cref="WListbox"/>); the child
    /// structure/state is kept, the browser DOM is not rendered.</item>
    /// <item><b>List rendering:</b> the Java form relies on ZK's <c>WListbox.setData</c> creating the list head and renderer
    /// columns. The port attaches a <see cref="ListHead"/> explicitly after <c>setData</c>; <c>miniTable.renderAll()</c>
    /// fills <c>getItems()</c> with <see cref="ListItem"/>/<see cref="ListCell"/> rows from the model. The additive
    /// stand-ins <see cref="Listfoot"/>/<see cref="Listfooter"/>, <see cref="Menuitem"/> and the cell/item/header state
    /// (value, style, context, column index, selection) live in the component package.</item>
    /// <item><b>Events:</b> the ZK <c>Events.ON_OPEN</c>/<c>ON_CLICK</c>/<c>ON_SELECT</c> constants become the strings
    /// <c>"onOpen"</c>/<c>"onClick"</c>/<c>"onSelect"</c>. <see cref="onEvent(object?)"/> accepts a
    /// <see cref="ZkEvent"/> (name + target; its <c>getData()</c> carries the <c>OpenEvent.getReference()</c> component for
    /// <c>onOpen</c>), a raw target (button, refresh/cancel/export id string, <see cref="Menuitem"/> or
    /// <see cref="WEditorPopupMenu"/>) or the popup itself. The popup menu is the ported <see cref="WEditorPopupMenu"/>
    /// (<see cref="WEditorPopupMenu.getChildren"/> returns its zoom <see cref="Menuitem"/>).</item>
    /// <item><b>Excel export:</b> Apache POI's <c>HSSFWorkbook</c>/<c>Filedownload</c>/<c>AMedia</c> do not exist in the
    /// server port. <see cref="exportXLS"/> writes the same header row + data rows (numbers as numeric cells) through the
    /// in-house OOXML <see cref="XlsxWriter"/> to a temp file (<c>Export*.xlsx</c>), stores it in
    /// <see cref="exportFile"/>/<see cref="exportFileName"/> and raises <see cref="ExportReady"/> for the caller's
    /// download layer.</item>
    /// <item><b>BigDecimal</b> → <see cref="decimal"/> (invariant parsing/formatting) and <see cref="StringBuilder"/> for
    /// <c>StringBuffer</c>; <c>Integer</c> casts → <c>is int</c>/<c>(int)</c>.</item>
    /// <item><b>Base class:</b> the Java <c>TrialBalanceDrill</c> is a Swing-client class not referenced by the server
    /// project; it is ported in this same file (<c>namespace org.compiere.apps.form</c>) so the inheritance and the base
    /// members stay intact (see its remarks for the drill/query substitutions).</item>
    /// <item><b>Logger:</b> the derived private <c>log</c> hides the base logger with <c>new</c> as in Java.</item>
    /// </list>
    /// </remarks>
    public class WTrialBalance : org.compiere.apps.form.TrialBalanceDrill, IFormController,
        org.adempiere.webui.@event.ValueChangeListener, Adempiere.Exceptions.ValueChangeListener
    {
        /// <summary>The form (Java <c>private CustomForm form = new CustomForm()</c>).</summary>
        private CustomForm form = new CustomForm();

        /// <summary>Logger (Java <c>private static CLogger log</c>, hiding the base logger).</summary>
        private new static readonly CLogger log = CLogger.GetCLogger(typeof(WTrialBalance));

        /// <summary>Main layout (Java <c>mainLayout</c>).</summary>
        private Borderlayout mainLayout = new Borderlayout();

        /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
        private Panel parameterPanel = new Panel();

        /// <summary>Parameter grid (Java <c>parameterLayout = GridFactory.newGridLayout()</c>).</summary>
        private Grid parameterLayout = GridFactory.newGridLayout();

        /// <summary>Command panel (Java <c>commandPanel</c>).</summary>
        private Panel commandPanel = new Panel();

        /// <summary>Command layout (Java <c>commandLayout</c>).</summary>
        private Borderlayout commandLayout = new Borderlayout();

        /// <summary>The data table (Java <c>miniTable = ListboxFactory.newDataTable()</c>).</summary>
        private WListbox miniTable = ListboxFactory.newDataTable();

        // components

        /// <summary>Budget label (Java <c>lBudget</c>).</summary>
        private Label lBudget = new Label(Msg.Translate(Env.GetCtx(), "GL_Budget_ID"));

        /// <summary>Budget editor (Java <c>fieldBudget</c>).</summary>
        private WTableDirEditor fieldBudget = null!;

        /// <summary>Period-to label (Java <c>lPeriodTo</c>).</summary>
        private Label lPeriodTo = new Label(Msg.Translate(Env.GetCtx(), "Period To") + "*");

        /// <summary>Period editor (Java <c>fieldPeriod</c>).</summary>
        private WTableDirEditor fieldPeriod = null!;

        /// <summary>Organisation label (Java <c>lOrg</c>).</summary>
        private Label lOrg = new Label(Msg.Translate(Env.GetCtx(), "AD_Org_ID") + "*");

        /// <summary>Organisation editor (Java <c>fieldOrg</c>).</summary>
        private WTableDirEditor fieldOrg = null!;

        /// <summary>Account-from label (Java <c>lAcctFrom</c>).</summary>
        private Label lAcctFrom = new Label(Msg.Translate(Env.GetCtx(), "Account Key"));

        /// <summary>Account-from editor (Java <c>fieldAcctFrom</c>).</summary>
        private WTableDirEditor fieldAcctFrom = null!;

        /// <summary>Account-to label (Java <c>lAcctTo</c>).</summary>
        private Label lAcctTo = new Label("-");

        /// <summary>Account-to editor (Java <c>fieldAcctTo</c>).</summary>
        private WTableDirEditor fieldAcctTo = null!;

        /// <summary>User-1 label (Java <c>luser1</c>).</summary>
        private Label luser1 = new Label(Msg.Translate(Env.GetCtx(), "User1_ID"));

        /// <summary>User-1 editor (Java <c>fUser1</c>).</summary>
        private WTableDirEditor fUser1 = null!;

        /// <summary>Report-cube label (Java <c>lCube</c>).</summary>
        private Label lCube = new Label(Msg.Translate(Env.GetCtx(), "PA_ReportCube_ID"));

        /// <summary>Report-cube editor (Java <c>fReportCube</c>).</summary>
        private WTableDirEditor fReportCube = null!;

        /// <summary>Confirmation/command panel (Java <c>cp = new ConfirmPanel()</c>).</summary>
        private ConfirmPanel cp = new ConfirmPanel();

        /// <summary>Refresh button (Java <c>bRefresh = cp.createButton(ConfirmPanel.A_REFRESH)</c>).</summary>
        private Button bRefresh;

        /// <summary>Cancel button (Java <c>bCancel = cp.createButton(ConfirmPanel.A_CANCEL)</c>).</summary>
        private Button bCancel;

        /// <summary>Excel export button (Java <c>bExportExcel = cp.createButton(ConfirmPanel.A_EXPORT)</c>).</summary>
        private Button bExportExcel;

        /// <summary>The drill context popup (Java <c>WEditorPopupMenu popup = null</c>).</summary>
        private WEditorPopupMenu popup = null!;

        /// <summary>The temp file written by the last <see cref="exportXLS"/> call (substitute for the ZK
        /// <c>Filedownload.save</c> target).</summary>
        private string? exportFile;

        /// <summary>The file name of the last export.</summary>
        private string? exportFileName;

        /// <summary>Optional download hook raised by <see cref="exportXLS"/> with (file path, file name).</summary>
        private Action<string, string>? exportReady;

        /// <summary>Java <c>WTrialBalance()</c>: creates the buttons (field initializers in Java reference <c>cp</c>),
        /// runs the base and form dynamic init and builds the layout; exceptions are logged as severe.</summary>
        public WTrialBalance()
        {
            bRefresh = cp.createButton(ConfirmPanel.A_REFRESH);
            bCancel = cp.createButton(ConfirmPanel.A_CANCEL);
            bExportExcel = cp.createButton(ConfirmPanel.A_EXPORT);
            try
            {
                base.dynInit();
                dynInit();
                init();
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "", e);
            }
        }

        /// <summary>The file written by the last <see cref="exportXLS"/> (null before/after a failed export).</summary>
        public string? ExportFile => exportFile;

        /// <summary>The file name of the last export.</summary>
        public string? ExportFileName => exportFileName;

        /// <summary>Raised by <see cref="exportXLS"/> with (file path, file name): substitute for the ZK download.</summary>
        public event Action<string, string>? ExportReady
        {
            add => exportReady += value;
            remove => exportReady -= value;
        }

        /// <summary>Java <c>init()</c>: wires the listeners and builds the parameter, data and command layout.</summary>
        private void init()
        {
            form.appendChild(mainLayout);
            parameterPanel.appendChild(parameterLayout);

            bRefresh.addActionListener(this);
            fieldAcctFrom.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);
            fieldAcctTo.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);
            fieldOrg.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);
            fieldPeriod.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);

            // Parameter Panel
            var north = new North();
            north.setStyle("border: none");
            mainLayout.appendChild(north);
            north.appendChild(parameterPanel);

            Rows rows = null!;
            Row row = null!;
            parameterLayout.setWidth("100%");
            rows = parameterLayout.newRows();
            row = rows.newRow();

            row.appendChild(lOrg.rightAlign());
            row.appendChild(fieldOrg.getComponent());
            row.appendChild(lBudget.rightAlign());
            row.appendChild(fieldBudget.getComponent());

            row = rows.newRow();
            row.appendChild(lPeriodTo.rightAlign());
            row.appendChild(fieldPeriod.getComponent());
            if (Env.GetContext(Env.GetCtx(), "$Element_U1").Equals("Y", StringComparison.OrdinalIgnoreCase))
            {
                row.appendChild(luser1.rightAlign());
                row.appendChild(fUser1.getComponent());
            }

            row = rows.newRow();
            row.appendChild(lAcctFrom.rightAlign());
            row.appendChild(fieldAcctFrom.getComponent());
            row.appendChild(lAcctTo.rightAlign());
            row.appendChild(fieldAcctTo.getComponent());

            row = rows.newRow();
            row.appendChild(lCube.rightAlign());
            row.appendChild(fReportCube.getComponent());
            row.appendChild(bRefresh);

            // Data Panel
            var center = new Center();
            mainLayout.appendChild(center);
            center.appendChild(miniTable);
            miniTable.setWidth("99%");
            miniTable.setHeight("99%");
            center.setFlex(true);
            center.setStyle("border: none");

            // Command Panel
            bExportExcel.setLabel("Export to Excel");
            bExportExcel.addActionListener(this);

            bCancel.addActionListener(this);

            var south = new South();
            south.setStyle("border: none");
            mainLayout.appendChild(south);
            south.appendChild(commandPanel);
            commandPanel.appendChild(commandLayout);

            commandPanel.appendChild(bExportExcel);
            commandPanel.appendChild(bCancel);
        }

        /// <summary>Java <c>dynInit()</c>: creates the budget, organisation, period, account from/to, user-1 and report
        /// cube lookups/editors, defaults the primary active budget, the org (0 when present in the lookup, else the
        /// context org), the current period and then applies the org/period label styles.</summary>
        protected override void dynInit()
        {
            // Budget
            var lookupBud = MLookupFactory.Get(Env.GetCtx(), form.getWindowNo(), col_GL_Budget_ID,
                DisplayType.TableDir, Env.GetLanguage(Env.GetCtx()), "GL_Budget_ID", 0, false, null);
            fieldBudget = new WTableDirEditor("GL_Budget_ID", false, false, true, lookupBud);
            var sql = "SELECT GL_Budget_ID FROM GL_Budget WHERE IsPrimary='Y' AND BudgetStatus='A' AND AD_Client_ID = ?";
            var budget = DB.GetSQLValueEx(null, sql, Env.GetAD_Client_ID(Env.GetCtx()));
            if (budget > 0)
            {
                fieldBudget.setValue(budget);
            }

            // Organization
            var info = MLookupFactory.GetLookupInfo(Env.GetCtx(), form.getWindowNo(), col_AD_Org_ID,
                DisplayType.Table, Env.GetLanguage(Env.GetCtx()), "AD_Org_ID", 322, false, null);
            var lookupOrg = new MLookup(info!, 0);
            fieldOrg = new WTableDirEditor("AD_Org_ID", false, false, true, lookupOrg);
            if (lookupOrg.ContainsKey(0))
            {
                fieldOrg.setValue(0);
            }
            else
            {
                fieldOrg.setValue(Env.GetAD_Org_ID(Env.GetCtx()));
            }

            // Period
            var lookupPeriod = MLookupFactory.Get(Env.GetCtx(), form.getWindowNo(), col_C_Period_ID,
                DisplayType.Table, Env.GetLanguage(Env.GetCtx()), "C_Period_ID", 275, false, null);
            fieldPeriod = new WTableDirEditor("C_Period_ID", true, false, true, lookupPeriod);

            var date = DateTime.Now;
            var per = MPeriod.Get(Env.GetCtx(), date, Env.GetAD_Org_ID(Env.GetCtx()));
            if (per != null)
            {
                fieldPeriod.setValue(per.C_Period_ID);
            }

            //Account From
            var lookupAcct = MLookupFactory.Get(Env.GetCtx(),
                form.getWindowNo(),
                col_Account_ID,
                DisplayType.Table,
                Env.GetLanguage(Env.GetCtx()),
                "C_ElementValue_ID",
                362,
                false,
                "C_ElementValue.IsActive='Y' AND C_ElementValue.AD_Client_ID=" + m_AD_Client_ID);

            fieldAcctFrom = new WTableDirEditor("Account_ID", false, false, true, lookupAcct);

            fieldAcctTo = new WTableDirEditor("Account_ID", false, false, true, lookupAcct);

            var lookupUser1 = MLookupFactory.Get(Env.GetCtx(),
                form.getWindowNo(),
                col_User1_ID,
                DisplayType.Table,
                Env.GetLanguage(Env.GetCtx()),
                "C_ElementValue_ID",
                ReferenceID_of_User1_ID,
                false,
                "C_ElementValue.IsActive='Y' AND C_ElementValue.AD_Client_ID=" + m_AD_Client_ID);

            fUser1 = new WTableDirEditor("User1_ID", false, false, true, lookupUser1);

            // ReportCube
            var lookupCube = MLookupFactory.Get(Env.GetCtx(), form.getWindowNo(), col_PA_ReportCube_ID,
                DisplayType.TableDir, Env.GetLanguage(Env.GetCtx()), "PA_ReportCube_ID", 0, false, null);
            fReportCube = new WTableDirEditor("PA_ReportCube_ID", false, false, true, lookupCube);

            setOrgStyle();
            setPeriodToStyle();
        }

        /// <summary>Java <c>loadTable()</c>: reads the parameter editors into the base fields, validates the mandatory
        /// report cube/period/organisation (when the schema's org element is balanced), updates the report cube, runs
        /// <see cref="TrialBalanceDrill.getData"/>, binds the rows/columns to the table, applies the column classes and
        /// right-aligns/sorts-off the decimal headers.</summary>
        private void loadTable()
        {
            miniTable.clear();
            m_AD_Org_ID = 0;
            m_AccountFrom_ID = 0;
            m_AccountTo_ID = 0;
            gl_Budget_ID = 0;
            c_PeriodTo_ID = 0;
            user1_ID = 0;

            if (fieldOrg.getValue() != null)
            {
                m_AD_Org_ID = (int)fieldOrg.getValue()!;
            }

            if (fieldAcctFrom.getValue() != null)
            {
                m_AccountFrom_ID = (int)fieldAcctFrom.getValue()!;
            }

            if (fieldAcctTo.getValue() != null)
            {
                m_AccountTo_ID = (int)fieldAcctTo.getValue()!;
            }

            if (fieldBudget.getValue() != null)
            {
                gl_Budget_ID = (int)fieldBudget.getValue()!;
            }

            if (fUser1.getValue() != null)
            {
                user1_ID = (int)fUser1.getValue()!;
            }

            if (fieldPeriod.getValue() != null)
            {
                c_PeriodTo_ID = (int)fieldPeriod.getValue()!;
            }

            if (fReportCube.getValue() != null)
            {
                pa_ReportCube_ID = (int)fReportCube.getValue()!;
            }

            //pa_ReportCube_ID = 1000000;

            var acctSchema = MAcctSchema.GetClientAcctSchema(Env.GetCtx(), Env.GetAD_Client_ID(Env.GetCtx()))[0];
            if (acctSchema == null)
            {
                FDialog.error(form.getWindowNo(), "@No Acctschema@");
            }

            var acctElementOrg = acctSchema!.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Organization);
            var orgMandatory = acctElementOrg is not null && "Y".Equals(acctElementOrg.IsBalanced, StringComparison.OrdinalIgnoreCase);

            var errorMessage = new StringBuilder();
            if (pa_ReportCube_ID == 0)
            {
                errorMessage.Append("@PA_ReportCube_ID@");
            }

            if (c_PeriodTo_ID == 0)
            {
                if (errorMessage.Length > 0)
                {
                    errorMessage.Append(Env.NL);
                }

                errorMessage.Append("@C_PeriodTo_ID@");
            }

            if (orgMandatory && m_AD_Org_ID == 0)
            {
                if (errorMessage.Length > 0)
                {
                    errorMessage.Append(Env.NL);
                }

                errorMessage.Append("@AD_Org_ID@");
            }

            if (errorMessage.Length > 0)
            {
                FDialog.error(form.getWindowNo(), "FillMandatory", errorMessage.ToString());
                return;
            }

            var cube = new MReportCube(Env.GetCtx(), pa_ReportCube_ID, null);
            var result = cube.Update(false, false);
            log.Fine(result);

            // Set Model
            var data = new List<List<object?>>();
            getData(data, false);
            var columnNames = getColumnNames();

            var modelI = newListModelTable(data);
            miniTable.setData(modelI, columnNames);
            miniTable.repaint();
            miniTable.setMultiSelection(true);
            setColumnClass(miniTable);
            miniTable.addActionListener(this);

            //	Java: WListbox.setData creates the list head; the port attaches it explicitly (see remarks).
            miniTable.appendChild(new ListHead());
            var listHead = miniTable.getListHead()!;
            var itemRenderer = (WListItemRenderer)((WListbox)listHead.getParent()!).getItemRenderer();
            var m_headers = itemRenderer.getHeaders();

            for (var i = 0; i < miniTable.getColumnCount(); i++)
            {
                var m_tableColumns = itemRenderer.getColumn(i);
                if (m_tableColumns?.getColumnClass() == typeof(decimal))
                {
                    m_headers[i].setAlign("right");
                }

                m_headers[i].setSort("none");
            }
        }

        /// <summary>Java <c>new ListModelTable(data)</c>: the ported collection constructor stores each element in a single
        /// cell, so the rows/cells are copied one by one.</summary>
        private static ListModelTable<object?> newListModelTable(List<List<object?>> rows)
        {
            var columns = 0;
            foreach (var row in rows)
            {
                columns = Math.Max(columns, row.Count);
            }

            var model = new ListModelTable<object?>();
            model.setNoColumns(columns);
            model.setNoRows(rows.Count);
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                var row = rows[rowIndex];
                for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
                {
                    model.setDataAt(row[columnIndex], rowIndex, columnIndex);
                }
            }

            return model;
        }

        /// <summary>Java <c>getForm()</c>.</summary>
        public ADForm getForm() => form;

        /// <summary><see cref="IFormController"/> (the port interface uses the PascalCase <c>GetForm</c>).</summary>
        public ADForm? GetForm() => form;

        /// <summary>Whether an event target is the given button (the button itself or its id/name/label string).</summary>
        private static bool isTarget(object? target, Button button)
            => ReferenceEquals(target, button)
               || (target is string id
                   && (string.Equals(id, button.getId(), StringComparison.Ordinal)
                       || string.Equals(id, button.getName(), StringComparison.Ordinal)
                       || string.Equals(id, button.getLabel(), StringComparison.Ordinal)));

        /// <summary>Java <c>onEvent(Event event)</c>: refresh runs the query + renders the rows/footer; an open event
        /// records the referenced cell on the popup; a click on the drill menu item opens the drill report, Cancel closes
        /// the active desktop window and Export writes the workbook; a select event recomputes the footer.</summary>
        /// <remarks>The ZK event is substituted by a <see cref="ZkEvent"/> (name/target/data; <c>data</c> carries the
        /// open-event reference) or by the raw target (button/id string/<see cref="Menuitem"/>/<see cref="WEditorPopupMenu"/>).</remarks>
        public void onEvent(object? eventArg)
        {
            string? eventName = null;
            var target = eventArg;
            if (eventArg is ZkEvent evt)
            {
                eventName = evt.getName();
                target = evt.getTarget();
            }

            if (isTarget(target, bRefresh))
            {
                loadTable();
                renderListBox();
                updateFooter();
            }
            else if (string.Equals(eventName, "onOpen", StringComparison.Ordinal)
                     || (eventName is null && eventArg is WEditorPopupMenu))
            {
                var openPopup = target as WEditorPopupMenu ?? eventArg as WEditorPopupMenu;
                object? referencedComponent = eventArg is ZkEvent zkEvent ? zkEvent.getData() : null;
                if (referencedComponent is null && openPopup is not null)
                {
                    //	Fallback for an open event without the reference payload: the popup was attached to the first
                    //	cell of the first data row in renderListBox().
                    foreach (var item in miniTable.getItems())
                    {
                        foreach (var child in item.getChildren())
                        {
                            if (child is ListCell listCell && listCell.getChildren().Contains(openPopup))
                            {
                                referencedComponent = listCell;
                                break;
                            }
                        }

                        if (referencedComponent is not null)
                        {
                            break;
                        }
                    }
                }

                openPopup?.setAttribute("ref", referencedComponent);
            }
            else if (string.Equals(eventName, "onClick", StringComparison.Ordinal)
                     || target is Button || target is Menuitem || target is string)
            {
                if (target is Menuitem menuItem)
                {
                    var parent = menuItem.getParent() as WEditorPopupMenu;
                    var referencedComponent = parent?.getAttribute("ref");
                    openReport(referencedComponent);
                }
                else if (isTarget(target, bCancel))
                {
                    if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
                    {
                        _ = desktop.closeActiveWindow();
                    }
                }
                else if (isTarget(target, bExportExcel))
                {
                    exportXLS();
                }
            }
            else if (string.Equals(eventName, "onSelect", StringComparison.Ordinal))
            {
                updateFooter();
            }
        }

        /// <summary>Java <c>updateFooter()</c>: sums period actual/budget/variance and total (YTD)
        /// actual/budget/variance over the selected rows (all rows when none is selected) and writes the six footer
        /// cells (columns 4..9).</summary>
        private void updateFooter()
        {
            var items = miniTable.getItems();
            var it = items.GetEnumerator();

            var periodActual = 0m;
            var periodBudget = 0m;
            var periodVariance = 0m;
            var totalActual = 0m;
            var totalBudget = 0m;
            var totalVariance = 0m;

            var noneSelected = true;
            while (it.MoveNext())
            {
                var item = it.Current;
                if (item.isSelected())
                {
                    noneSelected = false;
                }
            }

            it = items.GetEnumerator();

            while (it.MoveNext())
            {
                var item = it.Current;

                if ((noneSelected || item.isSelected()) && item.getChildren().Count > 1)
                {
                    var cell = (ListCell)item.getChildren()[4]!;
                    periodActual = toDecimal(cell.getValue()) + periodActual;

                    cell = (ListCell)item.getChildren()[5]!;
                    periodBudget = toDecimal(cell.getValue()) + periodBudget;

                    cell = (ListCell)item.getChildren()[6]!;
                    periodVariance = toDecimal(cell.getValue()) + periodVariance;

                    cell = (ListCell)item.getChildren()[7]!;
                    totalActual = toDecimal(cell.getValue()) + totalActual;

                    cell = (ListCell)item.getChildren()[8]!;
                    totalBudget = toDecimal(cell.getValue()) + totalBudget;

                    cell = (ListCell)item.getChildren()[9]!;
                    totalVariance = toDecimal(cell.getValue()) + totalVariance;
                }
            }

            var listfoot = miniTable.getListfoot();
            if (listfoot is null)
            {
                return;
            }

            var listfooter = (Listfooter)listfoot.getChildren()[4]!;
            listfooter.setLabel(periodActual.ToString(CultureInfo.InvariantCulture).Trim());

            listfooter = (Listfooter)listfoot.getChildren()[5]!;
            listfooter.setLabel(periodBudget.ToString(CultureInfo.InvariantCulture).Trim());

            listfooter = (Listfooter)listfoot.getChildren()[6]!;
            listfooter.setLabel(periodVariance.ToString(CultureInfo.InvariantCulture));

            listfooter = (Listfooter)listfoot.getChildren()[7]!;
            listfooter.setLabel(totalActual.ToString(CultureInfo.InvariantCulture));

            listfooter = (Listfooter)listfoot.getChildren()[8]!;
            listfooter.setLabel(totalBudget.ToString(CultureInfo.InvariantCulture));

            listfooter = (Listfooter)listfoot.getChildren()[9]!;
            listfooter.setLabel(totalVariance.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Java <c>BigDecimal(String)</c> for a cell value: the decimal itself when already numeric, else an
        /// invariant-culture parse of its text.</summary>
        private static decimal toDecimal(object? value)
            => value is decimal d ? d : decimal.Parse(value?.ToString() ?? "0", CultureInfo.InvariantCulture);

        /// <summary>Java <c>openReport(Component comp)</c>: the drill column/row from the referenced cell, the selected
        /// account ids (current row first) and the trial-balance process with the comma-separated id list.</summary>
        private void openReport(object? comp)
        {
            var column = getColumnPosition(comp);
            var rows = miniTable.getSelectedIndices();
            var currentRow = getRowPosition(comp);
            var selectedIdList = new StringBuilder();
            var currentId = miniTable.getValueAt(currentRow, 0) as IDColumn;
            selectedIdList.Append(currentId?.GetRecord_ID() ?? 0).Append(',');
            foreach (var value in rows)
            {
                var id = (miniTable.getValueAt(value, 0) as IDColumn)?.GetRecord_ID() ?? 0;
                selectedIdList.Append(id).Append(',');
            }

            //		if (rows.length > 0)
            executeTrialBalanceProcess(column, selectedIdList.ToString().Substring(0, selectedIdList.ToString().LastIndexOf(",")));
            //		else
            //			FDialog.info(0, null, Msg.getMsg(Env.getCtx(), "SelectExisting"));
        }

        /// <summary>Java <c>renderListBox()</c>: renders the rows, creates the drill popup and attaches it to the first
        /// data row (context ids on the actual/budget columns 4, 5, 7, 8), shades the rows alternately, and appends the
        /// ten-cell list foot (blank/Select, "Total:", two blanks and six zero amounts).</summary>
        private void renderListBox()
        {
            miniTable.renderAll();
            var items = miniTable.getItems();
            var it = items.GetEnumerator();
            popup = new WEditorPopupMenu(true, false, false);
            popup.addEventListener("onOpen", this);
            var menu = (Menuitem)popup.getChildren()[0]!;
            menu.addEventListener("onClick", this);
            var flag = true;
            var isAttached = false;
            while (it.MoveNext())
            {
                var item = it.Current;
                if (item.getChildren().Count > 1)
                {
                    var cell1 = (ListCell)item.getChildren()[4]!;
                    var cell2 = (ListCell)item.getChildren()[5]!;
                    var cell3 = (ListCell)item.getChildren()[7]!;
                    var cell4 = (ListCell)item.getChildren()[8]!;
                    cell1.setContext(popup.getId());
                    cell2.setContext(popup.getId());
                    cell3.setContext(popup.getId());
                    cell4.setContext(popup.getId());

                    if (flag)
                    {
                        cell1.setStyle("background-color:#F7F7F7;");
                        cell2.setStyle("background-color:#F7F7F7;");
                        cell3.setStyle("background-color:#F7F7F7;");
                        cell4.setStyle("background-color:#F7F7F7;");
                        flag = false;
                    }
                    else
                    {
                        cell1.setStyle("background-color:#E9E8E5;");
                        cell2.setStyle("background-color:#E9E8E5;");
                        cell3.setStyle("background-color:#E9E8E5;");
                        cell4.setStyle("background-color:#E9E8E5;");
                        flag = true;
                    }

                    if (!isAttached)
                    {
                        cell1.appendChild(popup);
                        isAttached = true;
                    }
                }
            }

            var listfoot = new Listfoot();
            listfoot.setHeight("25px");
            var listfooter = new Listfooter(""); // Select
            listfoot.appendChild(listfooter);

            listfooter = new Listfooter("Total:"); // Account No
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter(""); // Account Name
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter(""); // User List 1
            listfoot.appendChild(listfooter);

            listfooter = new Listfooter("0.0"); // Period Actual
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter("0.0"); // Period Budget
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter("0.0"); // Period Variance
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter("0.0"); // Total Actual
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter("0.0"); // Total Budget
            listfoot.appendChild(listfooter);
            listfooter = new Listfooter("0.0"); // Total Variance
            listfoot.appendChild(listfooter);

            miniTable.appendChild(listfoot);
        }

        /// <summary>Java <c>getColumnPosition(Component source)</c>: the column index of the list cell containing/being
        /// the source, -1 when not resolvable.</summary>
        /// <param name="source">the referenced list cell (or the drill menu item/popup).</param>
        protected int getColumnPosition(object? source)
        {
            var cell = findListcell(source);
            return cell?.getColumnIndex() ?? -1;
        }

        /// <summary>Java <c>findListcell(Component source)</c>: the source itself when it is a cell, the popup's
        /// referenced cell when the source is the drill menu item, else null (the ZK component tree is not ported).</summary>
        private ListCell? findListcell(object? source)
        {
            switch (source)
            {
                case ListCell cell:
                    return cell;
                case Menuitem menuItem when menuItem.getParent() is WEditorPopupMenu parent:
                    return parent.getAttribute("ref") as ListCell;
                case WEditorPopupMenu editorPopupMenu:
                    return editorPopupMenu.getAttribute("ref") as ListCell;
                default:
                    return null;
            }
        }

        /// <summary>Java <c>getRowPosition(Component source)</c>: the index of the list item owning the source's cell,
        /// -1 when not resolvable.</summary>
        /// <param name="source">the referenced list cell (or the drill menu item/popup).</param>
        protected int getRowPosition(object? source)
        {
            var cell = findListcell(source);
            var item = cell?.getParent() as ListItem;
            return item?.getIndex() ?? -1;
        }

        /// <summary>Java <c>exportXLS()</c>: writes the column headers and all rendered rows to a workbook (decimal
        /// columns as numeric cells, everything else as text) through the OOXML <see cref="XlsxWriter"/> (POI is not
        /// ported), then exposes the file for download via <see cref="ExportReady"/>.</summary>
        private void exportXLS()
        {
            if (miniTable.getListHead() == null)
            {
                return;
            }

            var listHead = miniTable.getListHead()!;
            var itemRenderer = (WListItemRenderer)((WListbox)listHead.getParent()!).getItemRenderer();

            try
            {
                var headerCells = new List<XlsxCell>();
                foreach (var columnName in getColumnNames())
                {
                    headerCells.Add(XlsxCell.ForText(columnName));
                }

                var sheetRows = new List<XlsxRow> { new XlsxRow(headerCells) };

                for (var i = 0; i < miniTable.getRowCount(); i++)
                {
                    var item = miniTable.getItemAtIndex(i);
                    if (item is null)
                    {
                        continue;
                    }

                    var cells = new List<XlsxCell>();
                    for (var j = 0; j < miniTable.getColumnCount(); j++)
                    {
                        var cell = (ListCell)item.getChildren()[j]!;
                        var m_tableColumns = itemRenderer.getColumn(j);

                        if (m_tableColumns?.getColumnClass() == typeof(decimal))
                        {
                            cells.Add(XlsxCell.ForNumber(toDecimal(cell.getValue())));
                        }
                        else
                        {
                            cells.Add(XlsxCell.ForText(cell.getValue()?.ToString()));
                        }
                    }

                    sheetRows.Add(new XlsxRow(cells));
                }

                var workbook = new XlsxWorkbook([new XlsxSheet("Trial Balance Drillable Report", sheetRows)]);
                var file = Path.Combine(Path.GetTempPath(),
                    "Export" + Path.GetFileNameWithoutExtension(Path.GetRandomFileName()) + ".xlsx");
                XlsxWriter.Write(new FileInfo(file), workbook);

                exportFile = file;
                exportFileName = Path.GetFileName(file);

                //	Java: AMedia media = new AMedia(file.getName(), "xls", "application/vnd.ms-excel", file, true);
                //	Filedownload.save(media, file.getName()); — the server port exposes the file to the download layer instead.
                exportReady?.Invoke(file, exportFileName);
            }
            catch (FileNotFoundException e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "", e);
            }
            catch (IOException e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "", e);
            }
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> (the <c>org.adempiere.exceptions</c> contract): an org
        /// change re-applies the org label style, a period change re-applies the period label style.</summary>
        public void valueChange(Adempiere.Exceptions.ValueChangeEvent evt) => doValueChange(evt.Source);

        /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> (the <c>org.adempiere.webui.event</c> contract of the
        /// ported editors): same behaviour as the exceptions overload.</summary>
        public void valueChange(org.adempiere.webui.@event.ValueChangeEvent evt) => doValueChange(evt.getSource());

        /// <summary><see cref="Adempiere.Exceptions.ValueChangeListener"/> explicit member (Java <c>valueChange</c>).</summary>
        void Adempiere.Exceptions.ValueChangeListener.ValueChange(Adempiere.Exceptions.ValueChangeEvent evt) => valueChange(evt);

        /// <summary><see cref="org.adempiere.webui.@event.ValueChangeListener"/> explicit member (Java <c>valueChange</c>).</summary>
        void org.adempiere.webui.@event.ValueChangeListener.valueChange(org.adempiere.webui.@event.ValueChangeEvent e) => valueChange(e);

        /// <summary>The shared body of the two <c>valueChange</c> overloads.</summary>
        private void doValueChange(object? source)
        {
            if (ReferenceEquals(source, fieldOrg))
            {
                setOrgStyle();
            }
            else if (ReferenceEquals(source, fieldPeriod))
            {
                setPeriodToStyle();
            }
        }

        /// <summary>Java <c>setPeriodToStyle()</c>: the Period To label is red when no period is selected, black
        /// otherwise.</summary>
        private void setPeriodToStyle()
        {
            if (fieldPeriod.getValue() == null)
            {
                lPeriodTo.setStyle("color : red");
            }
            else
            {
                lPeriodTo.setStyle("color : black");
            }
        }

        /// <summary>Java <c>setOrgStyle()</c>: resolves the client accounting schema; when its organisation element is
        /// balanced the org label is red (mandatory), else black; the Period To and report-cube labels are red.</summary>
        private void setOrgStyle()
        {
            var acctSchema = MAcctSchema.GetClientAcctSchema(Env.GetCtx(), Env.GetAD_Client_ID(Env.GetCtx()))[0];
            if (acctSchema == null)
            {
                var errorMessage = new StringBuilder();
                errorMessage.Append("@No Acctschema@");

                FDialog.error(form.getWindowNo(), "FillMandatory", Msg.ParseTranslation(Env.GetCtx(), errorMessage.ToString()));
            }

            var acctElementOrg = acctSchema!.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Organization);
            var orgMandatory = acctElementOrg is not null && "Y".Equals(acctElementOrg.IsBalanced, StringComparison.OrdinalIgnoreCase);

            if (orgMandatory)
            {
                lOrg.setStyle("color : red");
            }
            else
            {
                lOrg.setStyle("color : black");
            }

            lPeriodTo.setStyle("color:red");
            lCube.setStyle("color:red");
        }
    }
}

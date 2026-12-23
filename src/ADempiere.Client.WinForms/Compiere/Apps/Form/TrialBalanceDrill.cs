using System.Globalization;
using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Trial-balance drill controller: the parameter state, the balance query over <c>Fact_Acct_Summary</c> and the drill process
/// instance. Port of <c>org.compiere.apps.form.TrialBalanceDrill</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form (<c>VTrialBalanceDrill</c> owns the Swing components and is not part of this
/// batch); the port keeps the same split, the same protected fields and the same column-id constants.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c>/<c>Vector&lt;String&gt;</c> → <see cref="List{T}"/> of
/// <see cref="List{T}"/> of <see cref="object"/>? and <see cref="List{T}"/> of <see cref="string"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>?; the column classes become
/// <see cref="IDColumn"/>/<see cref="string"/>/<see cref="decimal"/>.</item>
/// <item><c>MAcctSchemaGL.get(...).getRetainedEarning_A().getAccount()</c>: the ported <see cref="MAcctSchemaGL"/> keeps the
/// generated <c>RetainedEarning_Acct</c> combination id instead of a helper that loads the account, so the combination is read
/// with <see cref="MAccount.Get(IDictionary{string,object?},int)"/> and its <c>Account_ID</c> is resolved to the
/// <see cref="MElementValue"/>; a missing/zero combination leaves the retained-earnings element at 0/empty as Java's
/// <c>null</c> account would have failed, which is reported here.</item>
/// <item><c>MPeriod.getFirstInYear</c>/<c>getStartDate</c>/<c>getEndDate</c>/<c>getC_Period_ID</c> → the ported
/// <see cref="MPeriod.GetFirstInYear"/> and the generated period properties.</item>
/// <item><c>DB.getSQLValueString</c> → <see cref="DB.GetSQLValueStringEx"/>; <c>DB.TO_STRING</c> →
/// <see cref="DB.To_String(string?)"/>.</item>
/// <item><c>pstmt.setTimestamp/setInt</c> → the positional parameter list of
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>, built in the same order.</item>
/// <item><c>para.setP_Date_To(date)</c> is not declared by the ported <see cref="MPInstancePara"/>: the value is written with
/// the ported <c>SetParameter(name, value, isTo: true)</c> overload, which is the same "to" parameter slot.</item>
/// <item><c>mpInstance.saveEx()</c> → <see cref="PO.SaveEx"/>; <c>ProcessCtl(null, 0, pInfo, null).run()</c> →
/// <see cref="ProcessCtl.Run"/>.</item>
/// </list>
/// <para>The class has no nested type; it has the Java constants listed as <c>col_*</c>/<c>processID</c> fields.</para>
/// </remarks>
public class TrialBalanceDrill
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(TrialBalanceDrill));

    /// <summary>The client (Java <c>m_AD_Client_ID</c>).</summary>
    protected int m_AD_Client_ID;

    /// <summary>The organisation (Java <c>m_AD_Org_ID</c>).</summary>
    protected int m_AD_Org_ID;

    /// <summary>The first account (Java <c>m_AccountFrom_ID</c>).</summary>
    protected int m_AccountFrom_ID;

    /// <summary>The last account (Java <c>m_AccountTo_ID</c>).</summary>
    protected int m_AccountTo_ID;

    /// <summary>The first account value (Java <c>m_AccountFrom_Value</c>).</summary>
    protected string? m_AccountFrom_Value;

    /// <summary>The last account value (Java <c>m_AccountTo_Value</c>).</summary>
    protected string? m_AccountTo_Value;

    /// <summary>The budget (Java <c>gl_Budget_ID</c>).</summary>
    protected int gl_Budget_ID;

    /// <summary>The period (Java <c>c_PeriodTo_ID</c>).</summary>
    protected int c_PeriodTo_ID;

    /// <summary>The accounting schema (Java <c>c_AcctSchema_ID</c>).</summary>
    protected int c_AcctSchema_ID;

    /// <summary>The first accounting date (Java <c>m_DateAcct</c>).</summary>
    protected DateTime? m_DateAcct;

    /// <summary>The second accounting date (Java <c>m_DateAcct2</c>).</summary>
    protected DateTime? m_DateAcct2;

    /// <summary>The report cube (Java <c>pa_ReportCube_ID</c>).</summary>
    protected int pa_ReportCube_ID;

    /// <summary>The user-1 dimension (Java <c>user1_ID</c>).</summary>
    protected int user1_ID;

    /// <summary>The selected period (Java <c>period</c>).</summary>
    protected MPeriod? period;

    /// <summary>The first period of the year (Java <c>yearFrom</c>).</summary>
    protected MPeriod? yearFrom;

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
    protected int RETAIN_EARNING_ELEMENT_ID;

    /// <summary>The retained-earnings element value (Java <c>RETAIN_EARNING_ELEMENT_VALUE</c>).</summary>
    protected string RETAIN_EARNING_ELEMENT_VALUE = string.Empty;

    /// <summary>
    /// Loads the client, the accounting schema and the retained-earnings element (Java <c>dynInit</c>).
    /// </summary>
    protected void DynInit()
    {
        m_AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
        c_AcctSchema_ID = DB.GetSQLValue(null,
            "SELECT MIN(C_AcctSchema_ID) FROM C_AcctSchema WHERE AD_CLient_ID=?", m_AD_Client_ID);
        //	Java: MAcctSchemaGL.get(ctx, id).getRetainedEarning_A().getAccount() — the ported model keeps the combination id.
        var acctSchemaGL = MAcctSchemaGL.Get(Env.GetCtx(), c_AcctSchema_ID);
        var retainedEarningAcct = acctSchemaGL?.RetainedEarning_Acct ?? 0;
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

    /// <summary>
    /// The table column headers (Java <c>getColumnNames</c>).
    /// </summary>
    /// <returns>the headers.</returns>
    public List<string> GetColumnNames()
    {
        // Header Info
        return
        [
            Msg.Translate(Env.GetCtx(), "Select"),
            Msg.Translate(Env.GetCtx(), "Account No"),
            Msg.Translate(Env.GetCtx(), "Account Name"),
            Msg.Translate(Env.GetCtx(), "User1_ID"),
            Msg.Translate(Env.GetCtx(), "Period Actual"),
            Msg.Translate(Env.GetCtx(), "Period Budget"),
            Msg.Translate(Env.GetCtx(), "Period Variance"),
            Msg.Translate(Env.GetCtx(), "YTD Actual"),
            Msg.Translate(Env.GetCtx(), "YTD Budget"),
            Msg.Translate(Env.GetCtx(), "Variance"),
        ];
    }

    /// <summary>
    /// Loads the trial-balance rows (Java <c>getData</c>).
    /// </summary>
    /// <param name="data">the row list to fill.</param>
    /// <param name="isRetainedEarnings">whether retained earnings are included (unused by the Java body).</param>
    public void GetData(List<List<object?>> data, bool isRetainedEarnings)
    {
        _ = isRetainedEarnings;
        period = new MPeriod(Env.GetCtx(), c_PeriodTo_ID, null);
        yearFrom = MPeriod.GetFirstInYear(Env.GetCtx(), period.StartDate, m_AD_Org_ID);

        var sql = new System.Text.StringBuilder(" SELECT ");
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

    /// <summary>
    /// Configures the mini table columns (Java <c>setColumnClass</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    public void SetColumnClass(IMiniTable miniTable)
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
        miniTable.SetColumnClass(i, typeof(decimal), true);
        // Table UI
        miniTable.AutoSize();
    }

    /// <summary>
    /// Runs the trial-balance drill process (Java <c>executeTrialBalanceProcess</c>).
    /// </summary>
    /// <param name="column">the column that was drilled into.</param>
    /// <param name="selectedIdList">the selected account ids.</param>
    protected void ExecuteTrialBalanceProcess(int column, string selectedIdList)
    {
        var mpInstance = new MPInstance(Env.GetCtx(), processID, 0);
        if (!mpInstance.Save())
        {
            log.Severe("Trial balance process instance not saved");
            return;
        }

        var para = new MPInstancePara(mpInstance, 10);
        para.SetParameter("C_AcctSchema_ID", c_AcctSchema_ID.ToString(CultureInfo.InvariantCulture));
        para.Save();

        if (column == 7 || column == 8)
        {
            para = new MPInstancePara(mpInstance, 70);
            para.SetParameter("DateAcct", yearFrom?.StartDate?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            //	Java: para.setP_Date_To(period.getEndDate()) — the ported model has the "to" value through SetParameter.
            para.SetParameter("DateAcct", period?.EndDate?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), true);
            para.Save();
        }
        else
        {
            para = new MPInstancePara(mpInstance, 20);
            para.SetParameter("Period_ID", (period?.C_Period_ID ?? 0).ToString(CultureInfo.InvariantCulture));
            para.Save();
        }

        para = new MPInstancePara(mpInstance, 30);
        para.SetParameter("AD_Org_ID", m_AD_Org_ID.ToString(CultureInfo.InvariantCulture));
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
        var worker = new ProcessCtl(null, 0, pInfo, null);
        worker.Run();
    }
}

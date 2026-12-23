using System.Text;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Report;

/// <summary>
/// Trial Balance.
/// Port of <c>org.compiere.report.TrialBalance</c> (576 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// <b>Language mappings (as everywhere in this port).</b> <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>BigDecimal.intValue()</c> on a parameter →
/// <see cref="ProcessInfoParameter.GetParameterAsInt"/>; <c>(Timestamp)getParameter()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsTimestamp"/> (and <c>getParameter_To()</c> →
/// <c>GetParameterToAsTimestamp()</c>); <c>(String)getParameter()</c> → <c>GetParameterAsString()</c>.
/// </para>
/// <para>
/// <b>Substitutions.</b>
/// <list type="bullet">
/// <item><c>java.util.GregorianCalendar</c> seeded from <c>Language.getLoginLanguage().getLocale()</c> →
/// <see cref="DateTime"/> arithmetic: the fields Java sets (hour/minute/second/millisecond to 0 and the day of month to 1)
/// do not depend on the calendar's locale, so the first and last day of the current month at midnight are produced directly.</item>
/// <item><c>DB.TO_DATE(Timestamp, boolean)</c> accepts a null timestamp in Java and renders the <c>NULL</c> literal; the
/// port's <see cref="DB.To_Date(DateTime, bool)"/> takes a non-nullable value, so the private <see cref="To_Date"/> helper
/// keeps Java's null handling.</item>
/// <item><c>Msg.getMsg(getCtx(), "opening.balance")</c> → <see cref="Msg.GetMsg(IDictionary{string,object}, string)"/>.</item>
/// <item>Java reads <c>rs.getString("AccountType")</c> and calls <c>equals(...)</c> on it; the port compares the nullable
/// string with <c>==</c>, which is the same test for the non-null column and does not throw when a row has no type.</item>
/// <item><c>p_AD_OrgTrx_ID</c>, <c>p_C_LocFrom_ID</c>, <c>p_C_LocTo_ID</c> and <c>p_User1_ID</c>..<c>p_User4_ID</c> are never
/// assigned by Java's <c>prepare()</c> (no parameters are read for them), so they stay 0; the explicit initializers below
/// state that on purpose, and they are still written into the balance SQL exactly as in Java.</item>
/// <item>The commented-out Java code (parameter clauses, print-format wiring) is carried as comments in the same
/// places.</item>
/// </list>
/// </para>
/// </remarks>
public class TrialBalance : SvrProcess
{
    /// <summary>AcctSchame Parameter.</summary>
    private int p_C_AcctSchema_ID;

    /// <summary>Period Parameter.</summary>
    private int p_C_Period_ID;

    /// <summary>Date Account From Parameter.</summary>
    private DateTime? p_DateAcct_From;

    /// <summary>Date Account To Parameter.</summary>
    private DateTime? p_DateAcct_To;

    /// <summary>Org Parameter.</summary>
    private int p_AD_Org_ID;

    /// <summary>Account Parameter.</summary>
    private int p_Account_ID;

    /// <summary>Account Value From Parameter.</summary>
    private string? p_AccountValue_From;

    /// <summary>Account Value To Parameter.</summary>
    private string? p_AccountValue_To;

    /// <summary>BPartner Parameter.</summary>
    private int p_C_BPartner_ID;

    /// <summary>Product Parameter.</summary>
    private int p_M_Product_ID;

    /// <summary>Project Parameter.</summary>
    private int p_C_Project_ID;

    /// <summary>Activity Parameter.</summary>
    private int p_C_Activity_ID;

    /// <summary>SalesRegion Parameter.</summary>
    private int p_C_SalesRegion_ID;

    /// <summary>Campaign Parameter.</summary>
    private int p_C_Campaign_ID;

    /// <summary>Posting Type.</summary>
    private string? p_PostingType = "A";

    /// <summary>Hierarchy.</summary>
    private int p_PA_Hierarchy_ID;

    /// <summary>Org Transaction Parameter (never assigned by the Java prepare either).</summary>
    private int p_AD_OrgTrx_ID = 0;

    /// <summary>Location From Parameter (never assigned by the Java prepare either).</summary>
    private int p_C_LocFrom_ID = 0;

    /// <summary>Location To Parameter (never assigned by the Java prepare either).</summary>
    private int p_C_LocTo_ID = 0;

    /// <summary>User List 1 Parameter (never assigned by the Java prepare either).</summary>
    private int p_User1_ID = 0;

    /// <summary>User List 2 Parameter (never assigned by the Java prepare either).</summary>
    private int p_User2_ID = 0;

    /// <summary>User List 3 Parameter (never assigned by the Java prepare either).</summary>
    private int p_User3_ID = 0;

    /// <summary>User List 4 Parameter (never assigned by the Java prepare either).</summary>
    private int p_User4_ID = 0;

    /// <summary>Selected ElementValue ids (Java's <c>seletedID</c> parameter).</summary>
    private string? p_seletedIDs;

    /// <summary>Profit-and-loss account ids (comma separated).</summary>
    private string? plID;

    /// <summary>Balance-sheet account ids (comma separated).</summary>
    private string? bsID;

    /// <summary>Parameter Where Clause.</summary>
    private readonly StringBuilder m_parameterWhere = new();

    /// <summary>Start Time.</summary>
    private readonly long m_start = DateTimeOffset.Now.ToUnixTimeMilliseconds();

    /// <summary>Insert Statement.</summary>
    private const string s_insert = "INSERT INTO T_TrialBalance "
                                    + "(AD_PInstance_ID, Fact_Acct_ID,"
                                    + " AD_Client_ID, AD_Org_ID, Created,CreatedBy, Updated,UpdatedBy,"
                                    + " C_AcctSchema_ID, Account_ID, AccountValue, DateTrx, DateAcct, C_Period_ID,"
                                    + " AD_Table_ID, Record_ID, Line_ID,"
                                    + " GL_Category_ID, GL_Budget_ID, C_Tax_ID, M_Locator_ID, PostingType,"
                                    + " C_Currency_ID, AmtSourceDr, AmtSourceCr, AmtSourceBalance,"
                                    + " AmtAcctDr, AmtAcctCr, AmtAcctBalance, C_UOM_ID, Qty,"
                                    + " M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID, C_LocFrom_ID,C_LocTo_ID,"
                                    + " C_SalesRegion_ID, C_Project_ID, C_Campaign_ID, C_Activity_ID,"
                                    + " User1_ID, User2_ID,User3_ID, User4_ID, A_Asset_ID, Description)";

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var sb = new StringBuilder("AD_PInstance_ID=")
            .Append(GetAD_PInstance_ID());
        //	Parameter
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
            }
            else if (name == "C_AcctSchema_ID")
            {
                p_C_AcctSchema_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_Period_ID")
            {
                p_C_Period_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DateAcct")
            {
                p_DateAcct_From = para[i].GetParameterAsTimestamp();
                p_DateAcct_To = para[i].GetParameterToAsTimestamp();
            }
            else if (name == "PA_Hierarchy_ID")
            {
                p_PA_Hierarchy_ID = para[i].GetParameterAsInt();
            }
            else if (name == "AD_Org_ID")
            {
                p_AD_Org_ID = para[i].GetParameterAsInt();
            }
            else if (name == "Account_ID")
            {
                p_Account_ID = para[i].GetParameterAsInt();
            }
            else if (name == "AccountValue")
            {
                p_AccountValue_From = para[i].GetParameterAsString();
                p_AccountValue_To = para[i].GetParameterToAsString();
            }
            else if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else if (name == "M_Product_ID")
            {
                p_M_Product_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_Project_ID")
            {
                p_C_Project_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_Activity_ID")
            {
                p_C_Activity_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_SalesRegion_ID")
            {
                p_C_SalesRegion_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_Campaign_ID")
            {
                p_C_Campaign_ID = para[i].GetParameterAsInt();
            }
            else if (name == "PostingType")
            {
                p_PostingType = para[i].GetParameterAsString();
            }
            else if (name == "Period_ID")
            {
                p_C_Period_ID = para[i].GetParameterAsInt();
            }
            else if (name == "seletedID")
            {
                p_seletedIDs = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        //	Mandatory C_AcctSchema_ID
        m_parameterWhere.Append("C_AcctSchema_ID=").Append(p_C_AcctSchema_ID);
        //	Optional Account_ID
        //		if (p_Account_ID != 0)
        //			m_parameterWhere.append(" AND ").append(MReportTree.getWhereClause(getCtx(),
        //				p_PA_Hierarchy_ID,MAcctSchemaElement.ELEMENTTYPE_Account, p_Account_ID));
        if (p_AccountValue_From is not null && p_AccountValue_From.Length == 0)
        {
            p_AccountValue_From = null;
        }

        if (p_AccountValue_To is not null && p_AccountValue_To.Length == 0)
        {
            p_AccountValue_To = null;
        }

        //		if (p_AccountValue_From != null && p_AccountValue_To != null)
        //			m_parameterWhere.append(" AND (Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
        //				.append("WHERE Account_ID=ev.C_ElementValue_ID AND ev.Value >= ")
        //				.append(DB.TO_STRING(p_AccountValue_From)).append(" AND ev.Value <= ")
        //				.append(DB.TO_STRING(p_AccountValue_To)).append("))");
        //		else if (p_AccountValue_From != null && p_AccountValue_To == null)
        //			m_parameterWhere.append(" AND (Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
        //			.append("WHERE Account_ID=ev.C_ElementValue_ID AND ev.Value >= ")
        //			.append(DB.TO_STRING(p_AccountValue_From)).append("))");
        //		else if (p_AccountValue_From == null && p_AccountValue_To != null)
        //			m_parameterWhere.append(" AND (Account_ID IS NULL OR EXISTS (SELECT * FROM C_ElementValue ev ")
        //			.append("WHERE Account_ID=ev.C_ElementValue_ID AND ev.Value <= ")
        //			.append(DB.TO_STRING(p_AccountValue_To)).append("))");
        //	Optional Org
        if (p_AD_Org_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_Organization, p_AD_Org_ID));
        }

        //	Optional BPartner
        if (p_C_BPartner_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_BPartner, p_C_BPartner_ID));
        }

        //	Optional Product
        if (p_M_Product_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_Product, p_M_Product_ID));
        }

        //	Optional Project
        if (p_C_Project_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_Project, p_C_Project_ID));
        }

        //	Optional Activity
        if (p_C_Activity_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_Activity, p_C_Activity_ID));
        }

        //	Optional Campaign
        if (p_C_Campaign_ID != 0)
        {
            m_parameterWhere.Append(" AND C_Campaign_ID=").Append(p_C_Campaign_ID);
        }

        //	m_parameterWhere.append(" AND ").append(MReportTree.getWhereClause(getCtx(),
        //		MAcctSchemaElement.ELEMENTTYPE_Campaign, p_C_Campaign_ID));
        //	Optional Sales Region
        if (p_C_SalesRegion_ID != 0)
        {
            m_parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                p_PA_Hierarchy_ID, MAcctSchemaElement.ELEMENTTYPE_SalesRegion, p_C_SalesRegion_ID));
        }

        //	Mandatory Posting Type
        m_parameterWhere.Append(" AND PostingType='").Append(p_PostingType).Append("'");
        //
        SetDateAcct();
        SetDiffAccountByPlBs();
        sb.Append(" - DateAcct ").Append(p_DateAcct_From).Append("-").Append(p_DateAcct_To);
        sb.Append(" - Where=").Append(m_parameterWhere);
        log.Fine(sb.ToString());
    }   //	prepare

    /// <summary>
    /// Set Start/End Date of Report - if not defined current Month.
    /// </summary>
    private void SetDateAcct()
    {
        //	Date defined
        if (p_DateAcct_From is not null)
        {
            if (p_DateAcct_To is null)
            {
                p_DateAcct_To = DateTime.Now;
            }

            return;
        }

        //	Get Date from Period
        if (p_C_Period_ID == 0)
        {
            // Java: new GregorianCalendar(Language.getLoginLanguage().getLocale()) with the hour/minute/second/millisecond
            // cleared and the day of month set to 1. Those fields are locale independent.
            var now = DateTime.Now;
            var firstOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind);
            p_DateAcct_From = firstOfMonth;			//	set to first of month
            p_DateAcct_To = firstOfMonth.AddMonths(1).AddDays(-1);	//	last of month
            return;
        }

        const string sql = "SELECT StartDate, EndDate FROM C_Period WHERE C_Period_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { p_C_Period_ID }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                p_DateAcct_From = reader.IsDBNull(0) ? null : reader.GetDateTime(0);
                p_DateAcct_To = reader.IsDBNull(1) ? null : reader.GetDateTime(1);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }   //	setDateAcct

    /// <summary>
    /// Differentiate account element by PL or BS.
    /// </summary>
    private void SetDiffAccountByPlBs()
    {
        var bs = new StringBuilder();
        var pl = new StringBuilder();
        var sql = new StringBuilder("SELECT C_ElementValue_ID, value, AccountType FROM C_ElementValue WHERE AD_Client_ID = ? ");
        if (!string.IsNullOrEmpty(p_seletedIDs))
        {
            sql.Append(" AND C_ElementValue_ID IN (").Append(p_seletedIDs).Append(")");
        }
        else if (p_Account_ID > 0)
        {
            sql.Append(" AND C_ElementValue_ID = ").Append(p_Account_ID);
        }
        else if (p_AccountValue_From is not null && p_AccountValue_To is not null)
        {
            sql.Append(" AND value >= ").Append(DB.To_String(p_AccountValue_From)).Append(" AND Value <= ").Append(DB.To_String(p_AccountValue_To));
        }
        else if (p_AccountValue_From is not null && p_AccountValue_To is null)
        {
            sql.Append(" AND Value >= ").Append(DB.To_String(p_AccountValue_From));
        }
        else if (p_AccountValue_From is null && p_AccountValue_To is not null)
        {
            // Upstream bug preserved: this branch misses the leading " AND ".
            sql.Append("Value <= ").Append(DB.To_String(p_AccountValue_To));
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), new object?[] { GetAD_Client_ID() }, null);
            using var reader = statement.ExecuteReader();
            var elementValueIdOrdinal = reader.GetOrdinal("C_ElementValue_ID");
            var accountTypeOrdinal = reader.GetOrdinal("AccountType");
            while (reader.Read())
            {
                string? accountType = reader.IsDBNull(accountTypeOrdinal) ? null : reader.GetString(accountTypeOrdinal);
                if (accountType == "A" || accountType == "L" || accountType == "O") // 1 Asset, 2 Liability, 3 Owner's Equity
                {
                    bs.Append(reader.GetInt32(elementValueIdOrdinal)).Append(",");
                }
                else
                {
                    pl.Append(reader.GetInt32(elementValueIdOrdinal)).Append(",");
                }
            }

            if (!string.IsNullOrEmpty(bs.ToString()))
            {
                bsID = bs.ToString()[..bs.ToString().LastIndexOf(',')];
            }

            if (!string.IsNullOrEmpty(pl.ToString()))
            {
                plID = pl.ToString()[..pl.ToString().LastIndexOf(',')];
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }
    } // setAccountDiff

    /**************************************************************************
     *  Perform process.
     *  @return Message to be translated
     **************************************************************************/
    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (variables are parsed by the framework).</returns>
    protected override string? DoIt()
    {
        if (!string.IsNullOrEmpty(bsID))
        {
            CreateBalanceLine(false);
        }

        if (!string.IsNullOrEmpty(plID))
        {
            CreateBalanceLine(true);
        }

        CreateDetailLines();

        //	int AD_PrintFormat_ID = 134;
        //	getProcessInfo().setTransientObject (MPrintFormat.get (getCtx(), AD_PrintFormat_ID, false));

        log.Fine((DateTimeOffset.Now.ToUnixTimeMilliseconds() - m_start) + " ms");
        return "";
    }   //	doIt

    /// <summary>
    /// Create Beginning Balance Line.
    /// </summary>
    /// <param name="isPL_IDs">Whether the profit-and-loss accounts are used.</param>
    private void CreateBalanceLine(bool isPL_IDs)
    {
        var sql = new StringBuilder(s_insert);
        //	(AD_PInstance_ID, Fact_Acct_ID,
        sql.Append("SELECT ").Append(GetAD_PInstance_ID()).Append(",-1*Account_ID,");
        //	AD_Client_ID, AD_Org_ID, Created,CreatedBy, Updated,UpdatedBy,
        sql.Append(GetAD_Client_ID()).Append(",");
        if (p_AD_Org_ID == 0)
        {
            sql.Append("0");
        }
        else
        {
            sql.Append(p_AD_Org_ID);
        }

        sql.Append(", SysDate,").Append(GetAD_User_ID())
            .Append(",SysDate,").Append(GetAD_User_ID()).Append(",");
        //	C_AcctSchema_ID, Account_ID, AccountValue, DateTrx, DateAcct, C_Period_ID,
        sql.Append(p_C_AcctSchema_ID).Append(",");
        if (p_Account_ID == 0)
        {
            sql.Append("Account_ID");
        }
        else
        {
            sql.Append(p_Account_ID);
        }

        if (p_AccountValue_From is not null)
        {
            sql.Append(",").Append(DB.To_String(p_AccountValue_From));
        }
        else if (p_AccountValue_To is not null)
        {
            sql.Append(",' '");
        }
        else
        {
            sql.Append(",null");
        }

        var balanceDay = p_DateAcct_From; // TimeUtil.addDays(p_DateAcct_From, -1);
        sql.Append(",null,").Append(To_Date(balanceDay, true)).Append(",");
        if (p_C_Period_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_Period_ID);
        }

        sql.Append(",");
        //	AD_Table_ID, Record_ID, Line_ID,
        sql.Append("null,null,null,");
        //	GL_Category_ID, GL_Budget_ID, C_Tax_ID, M_Locator_ID, PostingType,
        sql.Append("null,null,null,null,'").Append(p_PostingType).Append("',");
        //	C_Currency_ID, AmtSourceDr, AmtSourceCr, AmtSourceBalance,
        sql.Append("null,null,null,null,");
        //	AmtAcctDr, AmtAcctCr, AmtAcctBalance, C_UOM_ID, Qty,
        sql.Append(" COALESCE(SUM(AmtAcctDr),0),COALESCE(SUM(AmtAcctCr),0),"
                   + "COALESCE(SUM(AmtAcctDr),0)-COALESCE(SUM(AmtAcctCr),0),"
                   + " null,COALESCE(SUM(Qty),0),");
        //	M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID, C_LocFrom_ID,C_LocTo_ID,
        if (p_M_Product_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_M_Product_ID);
        }

        sql.Append(",");
        if (p_C_BPartner_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_BPartner_ID);
        }

        sql.Append(",");
        if (p_AD_OrgTrx_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_AD_OrgTrx_ID);
        }

        sql.Append(",");
        if (p_C_LocFrom_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_LocFrom_ID);
        }

        sql.Append(",");
        if (p_C_LocTo_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_LocTo_ID);
        }

        sql.Append(",");
        //	C_SalesRegion_ID, C_Project_ID, C_Campaign_ID, C_Activity_ID,
        if (p_C_SalesRegion_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_SalesRegion_ID);
        }

        sql.Append(",");
        if (p_C_Project_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_Project_ID);
        }

        sql.Append(",");
        if (p_C_Campaign_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_Campaign_ID);
        }

        sql.Append(",");
        if (p_C_Activity_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_C_Activity_ID);
        }

        sql.Append(",");
        //	User1_ID, User2_ID, A_Asset_ID, Description)
        if (p_User1_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_User1_ID);
        }

        sql.Append(",");
        if (p_User2_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_User2_ID);
        }

        sql.Append(",");
        //	User3_ID, User4_ID, A_Asset_ID, Description)
        if (p_User3_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_User3_ID);
        }

        sql.Append(",");
        if (p_User4_ID == 0)
        {
            sql.Append("null");
        }
        else
        {
            sql.Append(p_User4_ID);
        }

        sql.Append(", null,'");
        sql.Append(Msg.GetMsg(GetCtx(), "opening.balance") + "'");
        //
        sql.Append(" FROM Fact_Acct WHERE AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND ").Append(m_parameterWhere)
            .Append(" AND DateAcct < ").Append(To_Date(p_DateAcct_From, true));
        //	Start Beginning of Year
        if (isPL_IDs)
        {
            var first = MPeriod.GetFirstInYear(GetCtx(), p_DateAcct_From, p_AD_Org_ID);
            if (first is not null)
            {
                sql.Append(" AND DateAcct >= ").Append(To_Date(first.StartDate, true));
            }
            else
            {
                log.Log(LogLevel.Severe, "first period not found");
            }
        }

        sql.Append(" AND Account_ID IN (");
        if (isPL_IDs)
        {
            sql.Append(plID).Append(")");
        }
        else
        {
            sql.Append(bsID).Append(")");
        }

        sql.Append(" GROUP BY Account_ID");
        //
        var no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no == 0)
        {
            log.Fine(sql.ToString());
        }

        log.Fine("#" + no + " (Account_ID=" + p_Account_ID + ")");
    }   //	createBalanceLine

    /// <summary>
    /// Create Beginning Balance Line.
    /// </summary>
    private void CreateDetailLines()
    {
        var sql = new StringBuilder(s_insert);
        //	(AD_PInstance_ID, Fact_Acct_ID,
        sql.Append("SELECT ").Append(GetAD_PInstance_ID()).Append(",Fact_Acct_ID,");
        //	AD_Client_ID, AD_Org_ID, Created,CreatedBy, Updated,UpdatedBy,
        sql.Append(GetAD_Client_ID()).Append(",AD_Org_ID,Created,CreatedBy, Updated,UpdatedBy,");
        //	C_AcctSchema_ID, Account_ID, DateTrx, AccountValue, DateAcct, C_Period_ID,
        sql.Append("C_AcctSchema_ID, Account_ID, null, DateTrx, DateAcct, C_Period_ID,");
        //	AD_Table_ID, Record_ID, Line_ID,
        sql.Append("AD_Table_ID, Record_ID, Line_ID,");
        //	GL_Category_ID, GL_Budget_ID, C_Tax_ID, M_Locator_ID, PostingType,
        sql.Append("GL_Category_ID, GL_Budget_ID, C_Tax_ID, M_Locator_ID, PostingType,");
        //	C_Currency_ID, AmtSourceDr, AmtSourceCr, AmtSourceBalance,
        sql.Append("C_Currency_ID, AmtSourceDr,AmtSourceCr, AmtSourceDr-AmtSourceCr,");
        //	AmtAcctDr, AmtAcctCr, AmtAcctBalance, C_UOM_ID, Qty,
        sql.Append(" AmtAcctDr,AmtAcctCr, AmtAcctDr-AmtAcctCr, C_UOM_ID,Qty,");
        //	M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID, C_LocFrom_ID,C_LocTo_ID,
        sql.Append("M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID, C_LocFrom_ID,C_LocTo_ID,");
        //	C_SalesRegion_ID, C_Project_ID, C_Campaign_ID, C_Activity_ID,
        sql.Append("C_SalesRegion_ID, C_Project_ID, C_Campaign_ID, C_Activity_ID,");
        //	User1_ID, User2_ID, User3_ID, User4_ID , A_Asset_ID, Description)
        sql.Append("User1_ID, User2_ID, User3_ID, User4_ID, A_Asset_ID, Description");
        //
        sql.Append(" FROM Fact_Acct WHERE AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND ").Append(m_parameterWhere)
            .Append(" AND DateAcct >= ?")
            .Append(" AND DateAcct <= ?");
        //
        sql.Append(" AND Account_ID IN (");
        if (!string.IsNullOrEmpty(plID))
        {
            sql.Append(plID);
        }

        if (!string.IsNullOrEmpty(bsID))
        {
            if (!string.IsNullOrEmpty(plID))
            {
                sql.Append(",");
            }

            sql.Append(bsID);
        }

        sql.Append(")");
        //
        var parameters = new List<object?>();
        //	Normalised to the day: the previous DB.TO_DATE(p_DateAcct_From, true)
        //	rendered a day-only literal, so binding the raw parameter would keep its
        //	time component and exclude valid facts dated earlier on the start day.
        parameters.Add(TimeUtil.GetDay(p_DateAcct_From));
        parameters.Add(TimeUtil.GetDay(p_DateAcct_To));

        var no = DB.ExecuteUpdateEx(sql.ToString(), parameters.ToArray(), Get_TrxName());
        if (no == 0)
        {
            log.Fine(sql.ToString());
        }

        log.Fine("#" + no + " (Account_ID=" + p_Account_ID + ")");

        //	Update AccountValue
        var sql2 = "UPDATE T_TrialBalance tb SET AccountValue = "
                   + "(SELECT Value FROM C_ElementValue ev WHERE ev.C_ElementValue_ID=tb.Account_ID) "
                   + "WHERE tb.Account_ID IS NOT NULL AND tb.AD_PInstance_ID = " + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql2, trxName: Get_TrxName());
        if (no > 0)
        {
            log.Fine("Set AccountValue #" + no);
        }
    }   //	createDetailLines

    /// <summary>
    /// Java's <c>DB.TO_DATE(Timestamp, boolean)</c>: a null timestamp renders as the <c>NULL</c> literal.
    /// </summary>
    /// <param name="value">The timestamp.</param>
    /// <param name="dayOnly">Whether only the day part is rendered.</param>
    /// <returns>The SQL literal.</returns>
    private static string To_Date(DateTime? value, bool dayOnly)
        => value is DateTime date ? DB.To_Date(date, dayOnly) : "NULL";
}   //	TrialBalance

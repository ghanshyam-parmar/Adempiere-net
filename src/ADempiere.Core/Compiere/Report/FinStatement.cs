using System.Text;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Report;

/// <summary>
/// Statement of Account.
/// Line-for-line port of <c>org.compiere.report.FinStatement</c> (280 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// <b>Base class.</b> Derives from the already ported <see cref="FinStatementAbstract"/> (Java
/// <c>extends FinStatementAbstract</c>) and supplies the concrete <c>doIt()</c> implementation. Java declares no
/// constructor, so neither does this class.
/// </para>
/// <para>
/// <b>Type substitutions (house rules).</b> <c>java.util.Properties</c> (only through the inherited
/// <c>getCtx()</c>) → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c>/<c>StringBuilder</c> →
/// <see cref="StringBuilder"/>; <c>java.util.List&lt;Object&gt;</c> → <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> (the same substitution used by
/// <see cref="TrialBalance"/>); <c>DB.executeUpdateEx(sql, Object[], trxName)</c> →
/// <see cref="DB.ExecuteUpdateEx(string, IReadOnlyList{object?}?, string?, int)"/> with
/// <c>parameters.ToArray()</c>; <c>Msg.getMsg(getCtx(), "BeginningBalance")</c> →
/// <see cref="Msg.GetMsg(IDictionary{string,object}, string?)"/>; <c>log.fine</c>/<c>log.finest</c> →
/// <see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Finest(string)"/> on the inherited
/// <see cref="SvrProcess.log"/>.
/// </para>
/// <para>
/// <b>Java members with no direct C# counterpart.</b>
/// </para>
/// <list type="bullet">
/// <item><description><b><c>GregorianCalendar</c> seeded from <c>Language.getLoginLanguage().getLocale()</c>
/// (<c>setDateAcct</c>, Java lines 145-155).</b> The fields Java sets (hour/minute/second/millisecond to 0, day of month
/// to 1, then one month forward and one day back) are locale independent, so the port computes the first/last day of the
/// current month with <see cref="DateTime"/> arithmetic — the same substitution the ported
/// <see cref="TrialBalance"/> uses for its identical block. <c>Language.getLoginLanguage()</c> is therefore not called
/// here and no <c>java.util.Calendar</c> using exists.</description></item>
/// <item><description><b><c>java.sql.Timestamp</c> read back from the getters.</b> <see cref="FinStatementAbstract"/>
/// stores the parameter values as <see cref="DateTime"/>?; they are passed to the SQL parameter list unchanged (the
/// JDBC driver binds the same instant).</description></item>
/// <item><description><b>Null string appends.</b> Java's <c>StringBuilder.append(String)</c> renders a Java
/// <c>null</c> as the text <c>"null"</c>; .NET's <see cref="StringBuilder.Append(string?)"/> appends nothing. This can
/// only differ for <c>getPostingType()</c>, which the process treats as mandatory, and for the two date appends, which
/// .NET renders as an empty string instead of <c>"null"</c>; the SQL text is identical whenever the mandatory parameter
/// is supplied. No behaviour is guessed to "fix" it.</description></item>
/// <item><description><b>The SQL is carried verbatim</b>, including PostgreSQL-only syntax
/// (<c>AcctBalance(...)</c>, <c>UPDATE ... SET (Name,Description)=(...)</c>), the trailing spaces and Java's
/// <c>r.</c> alias that the <c>UPDATE</c> statement creates; see <see cref="CreateDetailLines"/>. The upstream
/// qualifier <c>r.Fact_Acct_ID=fa.Fact_Acct_ID</c> is kept exactly as written in Java (the Java statement itself does
/// not define an <c>r</c> alias in its subquery).</description></item>
/// </list>
/// <para><b>No Java member is omitted.</b> The commented-out Java line (the campaign report-tree alternative) is carried
/// as a comment in the same position.</para>
/// </remarks>
public class FinStatement : FinStatementAbstract
{
    /// <summary>Parameter Where Clause.</summary>
    private readonly StringBuilder parameterWhere = new();

    /// <summary>Start Time.</summary>
    private readonly long timeStartProcess = DateTimeOffset.Now.ToUnixTimeMilliseconds();

    /// <summary>
    /// Perform process (Java <c>doIt</c>, Java lines 72-79).
    /// </summary>
    /// <returns>Message to be translated (<c>""</c>).</returns>
    /// <remarks>
    /// Java declares no <c>prepare()</c> override; the parameters are read by <see cref="FinStatementAbstract"/>.
    /// </remarks>
    protected override string? DoIt()
    {
        SetWhereClause();
        CreateBalanceLine();
        CreateDetailLines();
        log.Fine((DateTimeOffset.Now.ToUnixTimeMilliseconds() - timeStartProcess) + " ms");
        return "";
    }   //	doIt

    /// <summary>
    /// Builds the mandatory/optional parameter where clause (Java <c>setWhereClause</c>, Java lines 81-134).
    /// </summary>
    private void SetWhereClause()
    {
        //	Mandatory C_AcctSchema_ID, PostingType
        parameterWhere.Append("C_AcctSchema_ID=").Append(GetAcctSchemaId())
            .Append(" AND PostingType='").Append(GetPostingType()).Append("'");
        //	Optional Account_ID
        if (GetAccountId() > 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Account, GetAccountId()));
        }

        //	Optional Org
        if (GetOrgId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Organization, GetOrgId()));
        }

        //	Optional BPartner
        if (GetBPartnerId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_BPartner, GetBPartnerId()));
        }

        //	Optional Product
        if (GetProductId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Product, GetProductId()));
        }

        //	Optional Project
        if (GetProjectId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Project, GetProjectId()));
        }

        //	Optional Activity
        if (GetActivityId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Activity, GetActivityId()));
        }

        //	Optional Campaign
        if (GetCampaignId() != 0)
        {
            parameterWhere.Append(" AND C_Campaign_ID=").Append(GetCampaignId());
        }

        //	m_parameterWhere.append(" AND ").append(MReportTree.getWhereClause(getCtx(),
        //		MAcctSchemaElement.ELEMENTTYPE_Campaign, p_C_Campaign_ID));
        //	Optional Sales Region
        if (GetSalesRegionId() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_SalesRegion, GetSalesRegionId()));
        }

        //	Optional User1_ID
        if (GetUser1Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList1, GetUser1Id()));
        }

        //  Optional User2_ID
        if (GetUser2Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(MReportTree.GetWhereClause(GetCtx(),
                GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList2, GetUser2Id()));
        }

        SetDateAcct();
        var logMessage = new StringBuilder();
        logMessage.Append(" - DateAcct ").Append(GetDateAcct()).Append("-").Append(GetDateAcctTo());
        logMessage.Append(" - Where=").Append(parameterWhere);
        log.Fine(logMessage.ToString());
    }

    /// <summary>
    /// Sets the account date range from the parameters, the period, or the current month (Java <c>setDateAcct</c>,
    /// Java lines 136-161).
    /// </summary>
    private void SetDateAcct()
    {
        //	Date defined
        if (GetDateAcct() is not null)
        {
            if (GetDateAcctTo() is null)
            {
                SetDateAcctTo(DateTime.Now);
            }

            return;
        }

        //	Get Date from Period
        if (GetPeriodId() == 0)
        {
            // Java: new GregorianCalendar(Language.getLoginLanguage().getLocale()) with hour/minute/second/millisecond
            // cleared and the day of month set to 1, then +1 month -1 day. Those fields are locale independent.
            var now = DateTime.Now;
            var firstOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, now.Kind);
            SetDateAcct(firstOfMonth);                      //	set to first of month
            SetDateAcctTo(firstOfMonth.AddMonths(1).AddDays(-1));   //	last of month
            return;
        }

        var period = new MPeriod(GetCtx(), GetPeriodId(), Get_TrxName());
        SetDateAcct(period.StartDate);
        SetDateAcctTo(period.EndDate);
    }

    /// <summary>
    /// Creates the Beginning Balance line (Java <c>createBalanceLine</c>, Java lines 166-219).
    /// </summary>
    private void CreateBalanceLine()
    {
        var where = new StringBuilder();
        var parameters = new List<object?>();
        where.Append(" WHERE ").Append(parameterWhere).Append(" AND DateAcct < ").Append("?");
        var insertBalanceLine = new StringBuilder("INSERT INTO T_ReportStatement "
                                                  + "(AD_PInstance_ID, Fact_Acct_ID, LevelNo,"
                                                  + "DateAcct, Name, Description,"
                                                  + "AmtAcctDr, AmtAcctCr, Balance, Qty, ACCOUNT_ID, AccountValue, AccountName, AccountType) ");
        insertBalanceLine.Append("SELECT ").Append("?").Append(",0,0,")
            .Append("?").Append(",")
            .Append("?").Append(",NULL,")
            .Append("COALESCE(fa.AmtAcctDr, 0) AmtAcctDr, ")
            .Append("COALESCE(fa.AmtAcctCr, 0) AmtAcctCr, ")
            .Append("COALESCE(fa.Balance,0) Balance, ")
            .Append("COALESCE(fa.Qty, 0) Qty, ")
            .Append("ev.C_ElementValue_ID , ev.Value, ev.Name, ev.AccountType ")
            .Append("FROM C_ElementValue ev ")
            .Append("INNER JOIN C_Element e ON (ev.C_Element_ID=e.C_Element_ID) ")
            .Append("LEFT JOIN (SELECT ")
            .Append("Account_ID,")
            .Append("SUM(AmtAcctDr) AmtAcctDr,")
            .Append("SUM(AmtAcctCr) AmtAcctCr,")
            .Append("SUM(AcctBalance(fa.Account_ID, fa.AmtAcctDr, fa.AmtAcctCr)) Balance, ")
            .Append("SUM(AcctBalance(Account_ID, Qty, 0)) Qty ")
            .Append("FROM Fact_Acct fa ")
            .Append(where)
            .Append(" GROUP BY fa.Account_ID) fa ON (fa.Account_ID = ev.C_ElementValue_ID) ")
            .Append("WHERE e.ElementType = ? ");
        //Set parameters
        parameters.Add(GetAD_PInstance_ID());
        parameters.Add(GetDateAcct());
        parameters.Add(Msg.GetMsg(Env.GetCtx(), "BeginningBalance"));
        parameters.Add(GetDateAcct());
        parameters.Add("A");

        if (GetAccountId() > 0)
        {
            insertBalanceLine.Append(" AND  ev.C_ElementValue_ID = ? ");
            parameters.Add(GetAccountId());
        }

        if (GetAccountType() is not null && GetAccountType()!.Length != 0)
        {
            insertBalanceLine.Append(" AND ev.AccountType = ? ");
            parameters.Add(GetAccountType());
        }

        //Client Filter
        insertBalanceLine.Append(" AND ev.AD_Client_ID = ? ");
        parameters.Add(GetAD_Client_ID());

        var no = DB.ExecuteUpdateEx(insertBalanceLine.ToString(), parameters.ToArray(), Get_TrxName());
        log.Fine("#" + no + " (Account_ID=" + GetAccountId() + ")");
        log.Finest(insertBalanceLine.ToString());
    }   //	createBalanceLine

    /// <summary>
    /// Creates the detail lines and fills their name/description (Java <c>createDetailLines</c>, Java lines 224-278).
    /// </summary>
    /// <remarks>
    /// The second statement is Java's <c>UPDATE ... SET (Name,Description)=(SELECT ...)</c> with the <c>r.</c> qualifier
    /// exactly as written in Java; it is PostgreSQL-specific and is not rewritten. The <c>AD_Element_Trl</c> join is only
    /// added for a non-base language, exactly as in Java; the base-language branch then updates the name from
    /// <c>AD_Element</c>.
    /// </remarks>
    private void CreateDetailLines()
    {
        var parameters = new List<object?>();
        var insertDetailLine = new StringBuilder("INSERT INTO T_ReportStatement "
                                                 + "(AD_PInstance_ID, Fact_Acct_ID, LevelNo,"
                                                 + "DateAcct, Name, Description,"
                                                 + "AmtAcctDr, AmtAcctCr, Balance, Qty, ACCOUNT_ID , AccountValue, AccountName, AccountType ) ");
        insertDetailLine.Append("SELECT ? ").Append(",fact_Acct.Fact_Acct_ID,1,")
            .Append("fact_Acct.DateAcct,NULL,NULL,"
                    + "AmtAcctDr, AmtAcctCr,AcctBalance(Account_ID, AmtAcctDr, AmtAcctCr), Qty, fact_Acct.ACCOUNT_ID, ev.Value, ev.Name, ev.AccountType "
                    + "FROM Fact_Acct "
                    + " INNER JOIN (SELECT ev.c_ElementValue_ID,ev.Value, ev.Name, ev.AccountType, ev.AD_Client_ID FROM C_ElementValue ev ) ev on (fact_Acct.account_ID = ev.c_ElementValue_ID) "
                    + "WHERE ").Append(parameterWhere)
            .Append(" AND DateAcct BETWEEN ? ")
            .Append(" AND ").Append("?");

        //Client Filter
        insertDetailLine.Append(" AND ev.AD_Client_ID = ? ");
        parameters.Add(GetAD_PInstance_ID());
        parameters.Add(GetDateAcct());
        parameters.Add(GetDateAcctTo());
        parameters.Add(GetAD_Client_ID());
        //
        var no = DB.ExecuteUpdateEx(insertDetailLine.ToString(), parameters.ToArray(), Get_TrxName());
        log.Fine("#" + no);
        log.Finest(insertDetailLine.ToString());

        var trlParameters = new List<object?>();
        //	Set Name,Description
        var currentLanguage = Env.GetLanguage(GetCtx());
        var isBaseLanguage = currentLanguage.IsBaseLanguage();
        var selectFieldsForUpdateDetailLine = " e.Name, fa.Description ";
        if (!isBaseLanguage)
        {
            selectFieldsForUpdateDetailLine = "etrl.Name, fa.Description ";
        }

        var selectForUpdateDetailLine = new StringBuilder("SELECT ");
        selectForUpdateDetailLine.Append(selectFieldsForUpdateDetailLine)
            .Append("FROM Fact_Acct fa")
            .Append(" INNER JOIN AD_Table t ON (fa.AD_Table_ID=t.AD_Table_ID)")
            .Append(" INNER JOIN AD_Element e ON (t.TableName||'_ID'=e.ColumnName) ");
        if (!isBaseLanguage)
        {
            selectForUpdateDetailLine.Append(" INNER JOIN AD_Element_Trl etrl ON (e.AD_Element_ID=etrl.AD_Element_ID AND AD_Language = ? ) ");
            trlParameters.Add(currentLanguage.GetAD_Language());
        }

        selectForUpdateDetailLine.Append(" WHERE r.Fact_Acct_ID=fa.Fact_Acct_ID");
        var updateTrlDetailLine = new StringBuilder("UPDATE T_ReportStatement r SET (Name,Description)=(")
            .Append(selectForUpdateDetailLine).Append(") "
                                                  + "WHERE Fact_Acct_ID <> 0 AND AD_PInstance_ID=? ");

        trlParameters.Add(GetAD_PInstance_ID());
        //
        no = DB.ExecuteUpdateEx(updateTrlDetailLine.ToString(), trlParameters.ToArray(), Get_TrxName());
        log.Fine("Name #" + no);
        log.Finest("Name - " + insertDetailLine);
    }   //	createDetailLines
}   //	FinStatement

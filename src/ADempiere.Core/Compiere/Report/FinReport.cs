using System.Globalization;
using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Report;

/// <summary>
/// Financial Report Engine.
/// Port of <c>org.compiere.report.FinReport</c> (1,958 Java lines), with the members of its generated base class
/// <c>FinReportAbstract</c> inlined (see the remarks).
/// </summary>
/// <remarks>
/// <para>
/// <b>Base class.</b> Java's <c>FinReport extends FinReportAbstract</c>, a generated class that extends
/// <c>SvrProcess</c>. <c>FinReportAbstract</c> is not on disk, so the members this class uses are inlined here: the
/// parameter-name constants, the parameter fields, the <c>prepare()</c> body (which only assigns the parameters) and the
/// getters Java's <c>FinReport</c> calls. The generated members that <c>FinReport</c> never calls are not carried (unused
/// members): every setter except <c>setPeriodId(int)</c> and the <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c>
/// metadata. If <c>FinReportAbstract</c> is ported later, this class should derive from it again.
/// </para>
/// <para>
/// <b>Rendering.</b> The Java class does not build the report layout itself: it creates/synchronises the
/// <c>MPrintFormat</c> and hands it to <c>ProcessInfo</c> — as transient object on the client, as serializable object on
/// the server — and <c>ReportEngine</c>/<c>LayoutEngine</c> render it outside this class. That wiring is preserved
/// verbatim (<see cref="DoIt"/>), which is why no <c>ReportEngine</c>/<c>LayoutEngine</c> call appears here.
/// </para>
/// <para>
/// <b>Language mappings (as everywhere in this port).</b> <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.
/// </para>
/// <para>
/// <b>Substitutions.</b>
/// <list type="bullet">
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the two "missing report column/line" failures are
/// thrown as <see cref="AdempiereException"/> with the same message text (<c>@No@ @PA_ReportColumn_ID@</c>).</item>
/// <item><c>UnsupportedOperationException</c> → <see cref="NotSupportedException"/>.</item>
/// <item>The vavr types are unwrapped: <c>io.vavr.collection.List</c> → <see cref="List{T}"/>,
/// <c>AtomicInteger</c>/<c>AtomicReference</c> → plain locals assigned from the <see cref="Trx.Run(Action{string})"/>
/// closures, and <c>Try.of(...).onFailure(...)</c> → <c>try</c>/<c>catch</c> that logs and rethrows exactly where
/// <c>Try.get()</c> rethrows.</item>
/// <item><c>DB.runResultSetFunction.apply(...)</c> has no counterpart; the same SQL runs through
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> plus <see cref="System.Data.Common.DbDataReader"/>
/// in a <c>using</c> block.</item>
/// <item><c>DB.executeUpdateEx(sql, trxName)</c> → the port's parameterless overload
/// <see cref="DB.ExecuteUpdateEx(string, string, int)"/>; <c>List.of(...).toJavaArray()</c> → <c>new object?[] { ... }</c>.</item>
/// <item><c>MPrintFormat.createFromTable(ctx, 544, 0, trxName)</c> is not ported (it builds a new format from the
/// <c>T_Report</c> dictionary columns). When <c>PA_Report.AD_PrintFormat_ID</c> is empty, <see cref="SynchronizePrintFormat"/>
/// reports that gap instead of inventing a format.</item>
/// <item><c>MPrintFormat.get(ctx, id, ...)</c> is not ported (the generated model has no static <c>Get</c>); the constructor
/// performs the same load, so it is used with the same id and transaction.</item>
/// <item><c>MAttachment</c> is not ported and the dictionary of this port stores <c>AD_OrgInfo.Logo_ID</c> /
/// <c>AD_ClientInfo.LogoReport_ID</c> as binary image columns (<c>byte[]</c>) instead of <c>AD_Image_ID</c> integers, so the
/// <c>@Logo@</c> attachment branch of <see cref="SynchronizePrintFormatHeader"/> is omitted (the token is still stripped
/// from the print name, as in Java).</item>
/// <item><c>MBPartner</c> is not ported; the <c>@Business Partner@</c> branch reads the generated
/// <c>X_C_BPartner</c> row instead (generic <c>X_*</c> row substitution).</item>
/// <item><c>MPeriod.getC_Year()</c> (a generated navigation getter) has no counterpart: the port builds
/// <c>new MYear(ctx, period.C_Year_ID, trxName)</c>, which is the same record load.</item>
/// <item><c>String.replaceFirst(regex, replacement)</c> is reproduced by the private literal <see cref="ReplaceFirst"/>
/// helper: the patterns used here are fixed tokens without regex metacharacters, and a literal replacement also avoids
/// Java's <c>$</c>/<c>\</c> group expansion in the replacement text.</item>
/// <item>The generated <c>IsPrinted</c>/<c>IsOrderBy</c> columns are "Y"/"N" strings in this port where Java has boolean
/// getters/setters, so the branches compare against <c>"Y"</c> and write <c>"Y"</c>/<c>"N"</c>.</item>
/// <item><c>MReportColumn.getRelativePeriod()</c> (Java's override returning <see langword="null"/> outside the
/// relative-period/segment-value column types) is the port's <c>GetRelativePeriodLogical()</c>.</item>
/// <item>Float SQL literals are formatted with <see cref="CultureInfo.InvariantCulture"/>, which is what Java's
/// <c>Float.toString</c> produces (a dot, never a locale decimal separator).</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>.</item>
/// </list>
/// </para>
/// <para>
/// This is the first half of the class (Java lines 1-922); <c>FinReport.PartB.cs</c> carries the second half (Java lines
/// 925-1958). The split is mechanical — it keeps each file under the staging limit — and both files declare the same
/// <c>partial</c> class.
/// </para>
/// </remarks>
public partial class FinReport : SvrProcess
{
    /// <summary>Parameter name for Period.</summary>
    private const string C_PERIOD_ID = "C_Period_ID";

    /// <summary>Parameter name for Organization.</summary>
    private const string ORG_ID = "Org_ID";

    /// <summary>Parameter name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter name for Product.</summary>
    private const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter name for Project.</summary>
    private const string C_PROJECT_ID = "C_Project_ID";

    /// <summary>Parameter name for Activity.</summary>
    private const string C_ACTIVITY_ID = "C_Activity_ID";

    /// <summary>Parameter name for Sales Region.</summary>
    private const string C_SALESREGION_ID = "C_SalesRegion_ID";

    /// <summary>Parameter name for Campaign.</summary>
    private const string C_CAMPAIGN_ID = "C_Campaign_ID";

    /// <summary>Parameter name for User List 1.</summary>
    private const string USER1_ID = "User1_ID";

    /// <summary>Parameter name for User List 2.</summary>
    private const string USER2_ID = "User2_ID";

    /// <summary>Parameter name for User List 3.</summary>
    private const string USER3_ID = "User3_ID";

    /// <summary>Parameter name for User List 4.</summary>
    private const string USER4_ID = "User4_ID";

    /// <summary>Parameter name for User Element 1.</summary>
    private const string USERELEMENT1_ID = "UserElement1_ID";

    /// <summary>Parameter name for User Element 2.</summary>
    private const string USERELEMENT2_ID = "UserElement2_ID";

    /// <summary>Parameter name for Posting Type.</summary>
    private const string POSTINGTYPE = "PostingType";

    /// <summary>Parameter name for Budget.</summary>
    private const string GL_BUDGET_ID = "GL_Budget_ID";

    /// <summary>Parameter name for List Sources.</summary>
    private const string LISTSOURCES = "ListSources";

    /// <summary>Parameter name for List Transactions.</summary>
    private const string LISTTRX = "ListTrx";

    /// <summary>Parameter name for Details/Source First.</summary>
    private const string DETAILSSOURCEFIRST = "DetailsSourceFirst";

    /// <summary>Parameter name for Reporting Hierarchy.</summary>
    private const string PA_HIERARCHY_ID = "PA_Hierarchy_ID";

    /// <summary>Parameter name for Report Cube.</summary>
    private const string PA_REPORTCUBE_ID = "PA_ReportCube_ID";

    // The X_PA_Report reference-list constants (Java's generated X_PA_Report) are declared here with the Java values,
    // because the generator of this port does not emit reference-list constants.
    /// <summary>ListSources "No" (Java's <c>X_PA_Report.LISTSOURCES_No</c>).</summary>
    private const string LISTSOURCES_No = "N";

    /// <summary>ListTrx "Yes" (Java's <c>X_PA_Report.LISTTRX_Yes</c>).</summary>
    private const string LISTTRX_Yes = "Y";

    /// <summary>Start Time.</summary>
    private readonly long start = DateTimeOffset.Now.ToUnixTimeMilliseconds();

    /// <summary>Report Definition.</summary>
    /// <remarks>Assigned by <see cref="Prepare"/>; the non-nullable declaration mirrors Java's "set before use" contract.</remarks>
    private MReport finReport = null!;

    /// <summary>Periods in Calendar (Java's <c>io.vavr.collection.List&lt;FinReportPeriod&gt;</c>).</summary>
    private List<FinReportPeriod> finReportPeriods = null!;

    /// <summary>Index of <c>C_Period_ID</c> in <see cref="finReportPeriods"/>.</summary>
    private int reportPeriod = -1;

    /// <summary>Parameter Where Clause.</summary>
    private readonly StringBuilder parameterWhere = new();

    /// <summary>The Report Columns.</summary>
    private MReportColumn[] reportColumns = null!;

    /// <summary>The Report Lines.</summary>
    private MReportLine[] reportLines = null!;

    // ---------------------------------------------------------------------------------------------------------------
    // Inlined FinReportAbstract parameter values (generated getters/setters).
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Parameter Value for Period.</summary>
    private int periodId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Product.</summary>
    private int productId;

    /// <summary>Parameter Value for Project.</summary>
    private int projectId;

    /// <summary>Parameter Value for Activity.</summary>
    private int activityId;

    /// <summary>Parameter Value for Sales Region.</summary>
    private int salesRegionId;

    /// <summary>Parameter Value for Campaign.</summary>
    private int campaignId;

    /// <summary>Parameter Value for User List 1.</summary>
    private int user1Id;

    /// <summary>Parameter Value for User List 2.</summary>
    private int user2Id;

    /// <summary>Parameter Value for User List 3.</summary>
    private int user3Id;

    /// <summary>Parameter Value for User List 4.</summary>
    private int user4Id;

    /// <summary>Parameter Value for User Element 1.</summary>
    private int userElement1Id;

    /// <summary>Parameter Value for User Element 2.</summary>
    private int userElement2Id;

    /// <summary>Parameter Value for Posting Type.</summary>
    private string? postingType;

    /// <summary>Parameter Value for Budget.</summary>
    private int budgetId;

    /// <summary>Parameter Value for List Sources.</summary>
    private string? listSources;

    /// <summary>Parameter Value for List Transactions.</summary>
    private string? listTrx;

    /// <summary>Parameter Value for Details/Source First.</summary>
    private bool isDetailsSourceFirst;

    /// <summary>Parameter Value for Reporting Hierarchy.</summary>
    private int hierarchyId;

    /// <summary>Parameter Value for Report Cube.</summary>
    private int reportCubeId;

    /**************************************************************************
     *  Prepare - e.g., get Parameters.
     **************************************************************************/
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>
    /// Java's first statement is <c>super.prepare()</c>, which is <c>SvrProcess.prepare()</c> — an empty method. The port's
    /// <see cref="SvrProcess.Prepare"/> is abstract, so there is nothing to call.
    /// </remarks>
    protected override void Prepare()
    {
        //	Java calls super.prepare(); SvrProcess.prepare() is empty.

        //	Inlined FinReportAbstract.prepare(): the parameter values only.
        periodId = GetParameterAsInt(C_PERIOD_ID);
        orgId = GetParameterAsInt(ORG_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        productId = GetParameterAsInt(M_PRODUCT_ID);
        projectId = GetParameterAsInt(C_PROJECT_ID);
        activityId = GetParameterAsInt(C_ACTIVITY_ID);
        salesRegionId = GetParameterAsInt(C_SALESREGION_ID);
        campaignId = GetParameterAsInt(C_CAMPAIGN_ID);
        user1Id = GetParameterAsInt(USER1_ID);
        user2Id = GetParameterAsInt(USER2_ID);
        user3Id = GetParameterAsInt(USER3_ID);
        user4Id = GetParameterAsInt(USER4_ID);
        userElement1Id = GetParameterAsInt(USERELEMENT1_ID);
        userElement2Id = GetParameterAsInt(USERELEMENT2_ID);
        postingType = GetParameterAsString(POSTINGTYPE);
        budgetId = GetParameterAsInt(GL_BUDGET_ID);
        listSources = GetParameterAsString(LISTSOURCES);
        listTrx = GetParameterAsString(LISTTRX);
        isDetailsSourceFirst = GetParameterAsBoolean(DETAILSSOURCEFIRST);
        hierarchyId = GetParameterAsInt(PA_HIERARCHY_ID);
        reportCubeId = GetParameterAsInt(PA_REPORTCUBE_ID);

        var financialReportInfo = new StringBuilder("Record_ID=").Append(GetRecord_ID());
        //	Build Parameters Where
        BuildParametersWhere();
        //	Load Report Definition
        finReport = GetFinancialReport(GetCtx(), Get_TrxName()); //new MReport (getCtx(), getRecord_ID(), get_TrxName());
        financialReportInfo.Append(" - ").Append(finReport);
        //	Define Periods
        SetPeriods();
        financialReportInfo.Append(" - C_Period_ID=").Append(GetPeriodId()).Append(" - ").Append(parameterWhere);
        var pi = GetParameter();
        pi[0].SetParameter(GetPeriodId());
        GetProcessInfo().SetParameter(pi);
        log.Info(financialReportInfo.ToString());
    }   //	prepare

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
        log.Info("AD_PInstance_ID=" + GetAD_PInstance_ID());
        // Load and Update Cube if was selected
        LoadAndUpdateCube();
        //	** Create Temporary and empty Report Lines from PA_ReportLine
        var no = CreateTemporaryAndEmptyReportLines();
        log.Fine("Report Lines = " + no);
        //	** Get Data	** Segment Values
        reportColumns = finReport.GetColumnSet()!.GetColumns();
        if (reportColumns.Length == 0)
        {
            throw new AdempiereException("@No@ @PA_ReportColumn_ID@");
        }

        reportLines = finReport.GetLineSet()!.GetLines();
        if (reportLines.Length == 0)
        {
            throw new AdempiereException("@No@ @PA_ReportLine_ID@");
        }

        //	for all lines
        foreach (var reportLine in reportLines)
        {
            Trx.Run(trxName =>
            {
                reportLine.Set_TrxName(trxName);
                //	Line Segment Value (i.e. not calculation)
                if (reportLine.IsLineTypeSegmentValue())
                {
                    InsertLine(reportLine);
                }
            });
        }   //	for all lines
        InsertLineDetail();
        DoCalculations();
        DeleteUnprintedLines();
        ScaleResults();

        //	Create Report
        if (Ini.IsClient())
        {
            GetProcessInfo().SetTransientObject(GetPrintFormat());
        }
        else
        {
            var serializableObject = GetProcessInfo().GetSerializableObject();
            if (serializableObject is not null)
            {
                MPrintFormat? format = null;
                if (serializableObject is MPrintFormat printFormat)
                {
                    format = printFormat;
                }

                //
                if (format is not null)
                {
                    finReport.AD_PrintFormat_ID = format.AD_PrintFormat_ID;
                }
            }
            else
            {
                GetProcessInfo().SetSerializableObject(GetPrintFormat());
            }
        }

        log.Fine((DateTimeOffset.Now.ToUnixTimeMilliseconds() - start) + " ms");
        return "";
    }   //	doIt

    /// <summary>
    /// Create Temporary and empty Report Lines from PA_ReportLine.
    /// </summary>
    /// <returns>The number of report lines inserted.</returns>
    /// <remarks>
    /// Java wraps the transaction in <c>Try.of(...)</c>, logs the failure in <c>onFailure</c> and then rethrows it through
    /// <c>get()</c>; the <c>try</c>/<c>catch</c> below does the same (log, then rethrow).
    /// </remarks>
    private int CreateTemporaryAndEmptyReportLines()
    {
        //	** Create Temporary and empty Report Lines from PA_ReportLine
        //	- AD_PInstance_ID, PA_ReportLine_ID, 0, 0
        var reportLines = 0;
        try
        {
            Trx.Run(trxName =>
            {
                var reportLineSetId = finReport.GetLineSet()!.PA_ReportLineSet_ID;
                var createTemporaryAndEmptyReportLinesSql = "INSERT INTO T_Report "
                    + "(AD_PInstance_ID, PA_ReportLine_ID, Record_ID,Fact_Acct_ID, SeqNo,LevelNo, Name,Description,TabLevel, ReportLineStyle, FixedPercentage) "
                    + "SELECT " + GetAD_PInstance_ID() + ", PA_ReportLine_ID, 0,0, SeqNo,0, Name,Description,TabLevel,ReportLineStyle,FixedPercentage "
                    + "FROM PA_ReportLine "
                    + "WHERE IsActive = ? AND PA_ReportLineSet_ID = ? ";
                reportLines = DB.ExecuteUpdateEx(createTemporaryAndEmptyReportLinesSql,
                    new object?[] { "Y", reportLineSetId }, trxName);
            });
        }
        catch (Exception throwable)
        {
            AddLog(throwable.Message);
            log.Severe(throwable.Message);
            throw;
        }

        if (reportLines <= 0)
        {
            AddLog("@PA_ReportLine_ID@ @NotFound@");
        }

        return reportLines;
    }

    /// <summary>
    /// Load And Update Cube.
    /// </summary>
    private void LoadAndUpdateCube()
    {
        if (GetReportCubeId() > 0)
        {
            Trx.Run(trxName =>
            {
                var cube = new MReportCube(GetCtx(), GetReportCubeId(), trxName);
                var result = cube.Update(false, false);
                log.Log(LogLevel.Fine, result);
            });
        }
    }

    /// <summary>
    /// Load the report definition.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The report definition.</returns>
    private MReport GetFinancialReport(IDictionary<string, object?> ctx, string? trxName)
        //	Load Report Definition
        => new MReport(ctx, GetRecord_ID(), trxName);

    /// <summary>
    /// Build the parameter where clause.
    /// </summary>
    private void BuildParametersWhere()
    {
        //	Optional Org
        if (GetOrgId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Organization, GetOrgId()));
        }

        //	Optional BPartner
        if (GetBPartnerId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_BPartner, GetBPartnerId()));
        }

        //	Optional Product
        if (GetProductId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Product, GetProductId()));
        }

        //	Optional Project
        if (GetProjectId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Project, GetProjectId()));
        }

        //	Optional Activity
        if (GetActivityId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_Activity, GetActivityId()));
        }

        //	Optional Campaign
        if (GetCampaignId() != 0)
        {
            parameterWhere.Append(" AND C_Campaign_ID=").Append(GetCampaignId());
        }

        //	Optional Sales Region
        if (GetSalesRegionId() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_SalesRegion, GetSalesRegionId()));
        }

        //	Optional User1_ID
        if (GetUser1Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList1, GetUser1Id()));
        }

        //  Optional User2_ID
        if (GetUser2Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList2, GetUser2Id()));
        }

        //	Optional User1_ID
        if (GetUser3Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList3, GetUser3Id()));
        }

        //  Optional User2_ID
        if (GetUser4Id() != 0)
        {
            parameterWhere.Append(" AND ").Append(
                MReportTree.GetWhereClause(GetCtx(), GetHierarchyId(), MAcctSchemaElement.ELEMENTTYPE_UserList4, GetUser4Id()));
        }

        //	Optional UserElement1_ID
        if (GetUserElement1Id() != 0)
        {
            parameterWhere.Append(" AND UserElement1_ID=").Append(GetUserElement1Id());
        }

        //  Optional UserElement2_ID
        if (GetUserElement2Id() != 0)
        {
            parameterWhere.Append(" AND UserElement2_ID=").Append(GetUserElement2Id());
        }
    }

    /// <summary>
    /// Get Where Clause from Parameters.
    /// </summary>
    /// <returns>The where clause.</returns>
    private string GetWhereClause()
    {
        var whereClause = parameterWhere.ToString();
        //	For Cube
        if (GetReportCubeId() > 0)
        {
            whereClause += " AND PA_ReportCube_ID=" + GetReportCubeId();
        }

        //	Return
        return whereClause;
    }

    /// <summary>
    /// Get Where Clause for transaction.
    /// </summary>
    /// <returns>The where clause.</returns>
    private string GetWhereClauseForTrx()
        //	Return
        => parameterWhere.ToString();

    /// <summary>
    /// Get Where clause for posting type.
    /// </summary>
    /// <param name="withAND">Whether to prefix the clause with <c>AND</c>.</param>
    /// <returns>The where clause.</returns>
    private string GetWherePostingType(bool withAND)
    {
        //	PostingType
        var reportPostingType = GetPostingType();
        var reportBudgetId = GetBudgetId();
        var whereClause = new StringBuilder();
        //	Not is over write with parameter
        //
        if (!global::Compiere.Util.Util.IsEmpty(reportPostingType))
        {
            if (withAND)
            {
                whereClause.Append(" AND ");
            }

            whereClause.Append("PostingType='").Append(reportPostingType).Append("' ");
            if (string.Equals(reportPostingType, "B", StringComparison.Ordinal))
            {
                if (reportBudgetId > 0)
                {
                    whereClause.Append(" AND GL_Budget_ID=").Append(reportBudgetId);
                }
            }
        }

        //	Default return
        return whereClause.ToString();
    }

    /// <summary>
    /// Set Periods.
    /// </summary>
    /// <remarks>
    /// Java's <c>DB.runResultSetFunction</c> callback is unwrapped into a reader loop; the <c>onFailure</c> handler only
    /// logs (it does not rethrow), which the <c>catch</c> below preserves.
    /// </remarks>
    private void SetPeriods()
    {
        log.Info("C_Calendar_ID=" + finReport.C_Calendar_ID);
        var reportPeriods = new List<FinReportPeriod>();
        var today = TimeUtil.GetDay(DateTimeOffset.Now.ToUnixTimeMilliseconds());
        const string GetPeriodSql = "SELECT p.C_Period_ID, p.Name, p.StartDate, p.EndDate, MIN(p1.StartDate) AS YearStartDate , p.PeriodType "
            + "FROM C_Period p "
            + " INNER JOIN C_Year y ON (p.C_Year_ID=y.C_Year_ID),"
            + " C_Period p1 "
            + "WHERE y.C_Calendar_ID=? "
            + " AND p1.C_Year_ID=y.C_Year_ID AND p1.PeriodType IN ( ? , ? ) " // 'S'
            + "GROUP BY p.C_Period_ID, p.Name, p.StartDate, p.EndDate , p.PeriodType "
            + "ORDER BY p.StartDate";

        try
        {
            using var statement = DB.PrepareStatement(GetPeriodSql,
                new object?[] { finReport.C_Calendar_ID, "S", "A" });
            using var reader = statement.ExecuteReader();
            var periodIdOrdinal = reader.GetOrdinal("C_Period_ID");
            var nameOrdinal = reader.GetOrdinal("Name");
            var startDateOrdinal = reader.GetOrdinal("StartDate");
            var endDateOrdinal = reader.GetOrdinal("EndDate");
            var yearStartDateOrdinal = reader.GetOrdinal("YearStartDate");
            var periodTypeOrdinal = reader.GetOrdinal("PeriodType");
            while (reader.Read())
            {
                var period = new FinReportPeriod(
                    reader.GetInt32(periodIdOrdinal),
                    reader.IsDBNull(nameOrdinal) ? null : reader.GetString(nameOrdinal),
                    reader.GetDateTime(startDateOrdinal),
                    reader.GetDateTime(endDateOrdinal),
                    reader.GetDateTime(yearStartDateOrdinal),
                    reader.IsDBNull(periodTypeOrdinal) ? null : reader.GetString(periodTypeOrdinal));
                reportPeriods.Add(period);
                if (GetPeriodId() == 0 && period.InPeriod(today))
                {
                    SetPeriodId(period.GetC_Period_ID());
                }
            }
        }
        catch (Exception throwable)
        {
            log.Severe(throwable.Message);
        }

        finReportPeriods = reportPeriods;
        //	today after latest period
        if (GetPeriodId() == 0 && finReportPeriods.Count > 0)
        {
            SetPeriodId(finReportPeriods[0].GetC_Period_ID());
        }
    }   //	setPeriods

    /**************************************************************************
     * 	For all columns (in a line) with relative period access
     *  @param reportLine line
     **************************************************************************/
    /// <summary>
    /// Insert the line values for all columns with relative period access.
    /// </summary>
    /// <param name="reportLine">Report line.</param>
    private void InsertLine(MReportLine reportLine)
    {
        log.Info("" + reportLine);
        //	No source lines - Headings
        if (reportLine is null
            || reportLine.GetSources().Length == 0)
        {
            log.Warning("No Source lines: " + reportLine);
            return;
        }

        var whereClause = new StringBuilder();
        //	Line Where
        var whereReportLine = reportLine.GetWhereClause(GetHierarchyId(), GetWherePostingType(false));	//	(sources, posting type)
        if (!string.IsNullOrEmpty(whereReportLine))
        {
            whereClause.Append(whereReportLine);
        }

        //	Report Where
        var whereReport = finReport.GetWhereClause();
        if (!string.IsNullOrEmpty(whereReport))
        {
            whereClause.Append(" AND ").Append(whereReport);
            whereClause.Append(GetWhereClause());
        }

        Trx.Run(trxName =>
        {
            // sql statement for columns details
            var sqlStatementColumn = new StringBuilder(GetColumnStatement(UPDATE, reportLine, whereClause.ToString(), false));
            var sqlStatementReport = new StringBuilder("UPDATE T_Report SET ");
            const int LevelNo = 2;
            //	Update Line Values
            if (sqlStatementColumn.Length > 0)
            {
                sqlStatementColumn.Append(" WHERE AD_PInstance_ID = ? ")	//.append(getAD_PInstance_ID())
                    .Append(" AND PA_ReportLine_ID =  ? ")					//.append(reportLine.getPA_ReportLine_ID())
                    .Append(" AND ABS(LevelNo) < ?");						//	 AND ABS(LevelNo)<2 0=Line 1=Acct
                sqlStatementReport.Append(sqlStatementColumn);
                var no = DB.ExecuteUpdateEx(
                    sqlStatementReport.ToString(),
                    new object?[] { GetAD_PInstance_ID(), reportLine.PA_ReportLine_ID, LevelNo },
                    trxName);
                if (no != 1)
                {
                    log.Log(LogLevel.Severe, "#=" + no + " for " + sqlStatementReport);
                }

                log.Finest(sqlStatementReport.ToString());
            }
        });
    }   //	insertLine

    /**************************************************************************
     *	Line + Column calculation
     **************************************************************************/
    /// <summary>
    /// Line + Column calculation.
    /// </summary>
    private void DoCalculations()
    {
        //	for all lines	***************************************************
        foreach (var reportLine in reportLines)
        {
            if (!reportLine.IsLineTypeCalculation())
            {
                continue;
            }

            var operation_1 = reportLine.Oper_1_ID;
            var operation_2 = reportLine.Oper_2_ID;

            log.Fine("Line " + reportLine.SeqNo + " = #" + operation_1 + " "
                     + reportLine.CalculationType + " #" + operation_2);

            //	Adding
            if (reportLine.IsCalculationTypeAdd()
                || reportLine.IsCalculationTypeRange())
            {
                //	Reverse range
                if (operation_1 > operation_2)
                {
                    var temp = operation_1;
                    operation_1 = operation_2;
                    operation_2 = temp;
                }

                AddCalculations(reportLine, operation_1, operation_2);
            }
            else
            {   //	No Add (subtract, percent)
                //	Step 1 - get First Value or 0 in there
                var no = GetFirstValueOrZeroInThere(reportLine, operation_1);
                if (no != 1)
                {
                    continue;
                }

                //	Step 2 - do Calculation with Second Value
                GetSecondValue(reportLine, operation_2);
            }
        }   //	for all lines


        //	for all columns		***********************************************
        for (var col = 0; col < reportColumns.Length; col++)
        {
            //	Only Calculations
            if (!reportColumns[col].IsColumnTypeCalculation())
            {
                continue;
            }

            GetOnlyCalculations(col);
        }   //	{for all columns
        //		toggle opposite sign		***********************************************
        GetToggleOppositeSign();
    }   //	doCalculations

    /// <summary>
    /// Add the two operation lines into this calculation line.
    /// </summary>
    /// <param name="reportLine">Report Line.</param>
    /// <param name="operation_1">Operation One.</param>
    /// <param name="operation_2">Operation Two.</param>
    private void AddCalculations(MReportLine reportLine, int operation_1, int operation_2)
    {
        Trx.Run(trxName =>
        {
            reportLine.Set_TrxName(trxName);
            var updateReportLine = new StringBuilder("UPDATE T_Report SET (");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("Col_").Append(col);
            }

            updateReportLine.Append(") = (SELECT ");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("COALESCE(SUM(r2.Col_").Append(col).Append("),0)");
            }

            updateReportLine.Append(" FROM T_Report r2 WHERE r2.AD_PInstance_ID = ").Append(GetAD_PInstance_ID())
                .Append(" AND r2.PA_ReportLine_ID IN (");
            if (reportLine.IsCalculationTypeAdd())
            {
                updateReportLine.Append(operation_1).Append(",").Append(operation_2);
            }
            else
            {
                updateReportLine.Append(GetLineIds(operation_1, operation_2));		// < 1 list of columns to add up
            }

            // Java concatenates inside the append(...) argument (StringBuffer + String); the two Append calls
            // produce the same text.
            updateReportLine.Append(") AND ABS(r2.LevelNo) < 1 ) ")	//	 AND ABS(r2.LevelNo) < 1  0=Line 1=Acct
                .Append("WHERE AD_PInstance_ID = ? ")		//.append(getAD_PInstance_ID())
                .Append(" AND PA_ReportLine_ID = ? ")			//.append(reportLine.getPA_ReportLine_ID())
                .Append(" AND ABS(LevelNo) < ? ");				//	 < 1 not trx
            const int LevelNo = 1;
            var no = DB.ExecuteUpdateEx(
                updateReportLine.ToString(),
                new object?[]
                {
                    GetAD_PInstance_ID(),
                    reportLine.PA_ReportLine_ID,
                    LevelNo
                },
                trxName);
            if (no != 1)
            {
                log.Log(LogLevel.Severe, "(+) #=" + no + " for " + reportLine + " - " + updateReportLine.ToString());
            }
            else
            {
                log.Fine("(+) Line=" + reportLine.SeqNo + " - " + reportLine);
                log.Finest("(+) " + updateReportLine.ToString());
            }
        });
    }

    /// <summary>
    /// Get First Value Or Zero In There.
    /// </summary>
    /// <param name="reportLine">Report Line.</param>
    /// <param name="operation_1">Operation one.</param>
    /// <returns>Number of rows updated.</returns>
    private int GetFirstValueOrZeroInThere(MReportLine reportLine, int operation_1)
    {
        //	Step 1 - get First Value or 0 in there
        var rows = 0;
        Trx.Run(trxName =>
        {
            var updateReportLine = new StringBuilder("UPDATE T_Report SET (");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("Col_").Append(col);
            }

            updateReportLine.Append(") = (SELECT ");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("COALESCE(r2.Col_").Append(col).Append(",0)");
            }

            // Java concatenates inside the append(...) argument (StringBuffer + String); the two Append calls
            // produce the same text.
            updateReportLine.Append(" FROM T_Report r2 WHERE r2.AD_PInstance_ID = ?")
                .Append(" AND r2.PA_ReportLine_ID = ? ")
                .Append(" AND r2.Record_ID = ? AND r2.Fact_Acct_ID = ?) ")
                //
                .Append("WHERE AD_PInstance_ID = ? ")
                .Append(" AND PA_ReportLine_ID = ? ")
                .Append(" AND ABS(LevelNo) < ? ");
            const int LevelNo = 1;
            var no = DB.ExecuteUpdateEx(updateReportLine.ToString(),
                new object?[]
                {
                    GetAD_PInstance_ID(),
                    operation_1,
                    0,
                    0,
                    GetAD_PInstance_ID(),
                    reportLine.PA_ReportLine_ID,
                    LevelNo
                },
                trxName);
            if (no != 1)
            {
                log.Info("(x) #=" + no + " for " + reportLine + " - " + updateReportLine.ToString());
            }

            rows = no;
        });
        return rows;
    }

    /// <summary>
    /// Get Second Value.
    /// </summary>
    /// <param name="reportLine">Report Line.</param>
    /// <param name="operation_2">Operation Two.</param>
    /// <returns>Number of rows updated.</returns>
    private int GetSecondValue(MReportLine reportLine, int operation_2)
    {
        var rows = 0;
        Trx.Run(trxName =>
        {
            var no = 0;
            var updateReportLine = new StringBuilder("UPDATE T_Report r1 SET (");
            var updateFixPercentage = new StringBuilder(" UPDATE T_Report SET ");
            var fixPercentage = false;
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("Col_").Append(col);
            }

            updateReportLine.Append(") = (SELECT ");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (col > 0)
                {
                    updateReportLine.Append(",");
                }

                updateReportLine.Append("COALESCE(r1.Col_").Append(col).Append(",0)");
                // fix bug [ 1563664 ] Errors in values shown in Financial Reports
                // Carlos Ruiz - globalqss
                if (reportLine.IsCalculationTypeSubtract())
                {
                    updateReportLine.Append("-");
                    // Solution, for subtraction replace the null with 0, instead of 0.000000001
                    updateReportLine.Append("COALESCE(r2.Col_").Append(col).Append(",0)");
                }
                else
                {
                    // Solution, for division don't replace the null, convert 0 to null (avoid ORA-01476)
                    updateReportLine.Append("/");
                    updateReportLine.Append("DECODE (r2.Col_").Append(col).Append(", 0, NULL, r2.Col_").Append(col).Append(")");
                }

                // end fix bug [ 1563664 ]
                if (reportLine.IsCalculationTypePercent())
                {
                    updateReportLine.Append(" *100");
                    var fixedPercentage = GetFixedPercentage(trxName, GetAD_PInstance_ID(),
                        reportLine.PA_ReportLine_ID, "Col_" + col);
                    if (fixedPercentage > 0)
                    {
                        fixPercentage = true;
                    }

                    if (col > 0)
                    {
                        updateFixPercentage.Append(",");
                    }

                    updateFixPercentage.Append("Col_").Append(col).Append(" = ")
                        .Append(fixedPercentage.ToString(CultureInfo.InvariantCulture));
                }
            }

            if (fixPercentage)
            {
                try
                {
                    updateFixPercentage.Append(" WHERE AD_PInstance_ID = ? ")
                        .Append(" AND PA_ReportLine_ID = ? ")
                        .Append(" AND ABS(LevelNo) < ? ");
                    const int LevelNo = 1;
                    no = DB.ExecuteUpdateEx(updateFixPercentage.ToString(),
                        new object?[]
                        {
                            GetAD_PInstance_ID(),
                            reportLine.PA_ReportLine_ID,
                            LevelNo
                        },
                        trxName);
                    rows = no;
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, updateFixPercentage.ToString(), e);
                }

                if (no != 1)
                {
                    log.Severe("(x) #=" + no + " for " + reportLine + " - " + updateReportLine.ToString());
                }
                else
                {
                    log.Fine("(x) Line=" + reportLine.SeqNo + " - " + reportLine);
                    log.Finest(updateReportLine.ToString());
                }
            }
            else
            {
                // Java concatenates inside the append(...) argument (StringBuffer + String); the two Append calls
                // produce the same text.
                updateReportLine.Append(" FROM T_Report r2 WHERE r2.AD_PInstance_ID = ? ")
                    .Append(" AND r2.PA_ReportLine_ID = ? ")
                    .Append(" AND r2.Record_ID = ? AND r2.Fact_Acct_ID = ? ) ")
                    //
                    .Append("WHERE AD_PInstance_ID = ? ")
                    .Append(" AND PA_ReportLine_ID = ? ")
                    .Append(" AND ABS(LevelNo) < ? ");
                const int LevelNo = 1;
                no = DB.ExecuteUpdateEx(
                    updateReportLine.ToString(),
                    new object?[]
                    {
                        GetAD_PInstance_ID(),
                        operation_2,
                        0,
                        0,
                        GetAD_PInstance_ID(),
                        reportLine.PA_ReportLine_ID,
                        LevelNo
                    },
                    trxName);
                rows = no;
                if (no != 1)
                {
                    log.Severe("(x) #=" + no + " for " + reportLine + " - "
                               + updateReportLine.ToString());
                }
                else
                {
                    log.Fine("(x) Line=" + reportLine.SeqNo + " - " + reportLine);
                    log.Finest(updateReportLine.ToString());
                }
            }
        });
        return rows;
    }

    /// <summary>
    /// Get Only Calculations.
    /// </summary>
    /// <param name="col">Column index.</param>
    /// <returns>Number of rows updated.</returns>
    private int GetOnlyCalculations(int col)
    {
        var firstOperator_1 = GetColumnIndex(reportColumns[col].Oper_1_ID);
        if (firstOperator_1 < 0)
        {
            log.Log(LogLevel.Severe, "Column Index for Operator 1 not found - " + reportColumns[col]);
            return 0; //continue;
        }

        var secondOperator_2 = GetColumnIndex(reportColumns[col].Oper_2_ID);
        if (secondOperator_2 < 0)
        {
            log.Log(LogLevel.Severe, "Column Index for Operator 2 not found - " + reportColumns[col]);
            return 0; //continue;
        }

        log.Fine("Column " + col + " = #" + firstOperator_1 + " " + reportColumns[col].CalculationType + " #" + secondOperator_2);

        var rows = 0;
        Trx.Run(trxName =>
        {
            var updateCalculationColumn = new StringBuilder("UPDATE T_Report SET ");
            //	Column to set
            updateCalculationColumn.Append("Col_").Append(col).Append("=");
            if (reportColumns[col].IsCalculationTypeAdd())
            {
                updateCalculationColumn.Append("COALESCE(Col_").Append(firstOperator_1).Append(",0)")
                    .Append("+")
                    .Append("COALESCE(Col_").Append(secondOperator_2).Append(",0)");
            }
            //	-
            else if (reportColumns[col].IsCalculationTypeSubtract())
            {
                updateCalculationColumn.Append("COALESCE(Col_").Append(firstOperator_1).Append(",0)")
                    .Append("-")
                    .Append("COALESCE(Col_").Append(secondOperator_2).Append(",0)");
            }

            //	/
            if (reportColumns[col].IsCalculationTypePercent())
            {
                updateCalculationColumn.Append("CASE WHEN COALESCE(Col_").Append(secondOperator_2)
                    .Append(",0)=0 THEN NULL ELSE ")
                    .Append("COALESCE(Col_").Append(firstOperator_1).Append(",0)")
                    .Append("/")
                    .Append("Col_").Append(secondOperator_2)
                    .Append("*100 END");	//	Zero Divide
            }
            else if (reportColumns[col].IsCalculationTypeRange())	//	Range
            {
                updateCalculationColumn.Append("COALESCE(Col_").Append(firstOperator_1).Append(",0)");
                for (var ii = firstOperator_1 + 1; ii <= secondOperator_2; ii++)
                {
                    updateCalculationColumn.Append("+COALESCE(Col_").Append(ii).Append(",0)");
                }
            }

            //
            updateCalculationColumn.Append(" WHERE AD_PInstance_ID = ? ")
                .Append(" AND ABS(LevelNo) < ? ");
            const int LevelNo = 2;
            var no = DB.ExecuteUpdateEx(updateCalculationColumn.ToString(),
                new object?[] { GetAD_PInstance_ID(), LevelNo },
                trxName);
            rows = no;
            if (no < 1)
            {
                log.Severe("#=" + no + " for " + reportColumns[col]
                           + " - " + updateCalculationColumn.ToString());
            }
            else
            {
                log.Fine("Col=" + col + " - " + reportColumns[col]);
                log.Finest(updateCalculationColumn.ToString());
            }
        });
        return rows;
    }

    /// <summary>
    /// Get Toggle Opposite Sign.
    /// </summary>
    /// <returns>Number of rows updated.</returns>
    private int GetToggleOppositeSign()
    {
        var rows = 0;
        Trx.Run(trxName =>
        {
            var hasOpposites = false;
            var updateReportLineForOppositesSing = new StringBuilder("UPDATE T_Report SET ");
            for (var col = 0; col < reportColumns.Length; col++)
            {
                if (reportColumns[col].IsAllowOppositeSign == "Y")
                {
                    if (hasOpposites)
                    {
                        updateReportLineForOppositesSing.Append(", ");
                    }
                    else
                    {
                        hasOpposites = true;
                    }

                    //	Column to set
                    updateReportLineForOppositesSing.Append("Col_").Append(col).Append("=");
                    updateReportLineForOppositesSing.Append("(CASE WHEN (SELECT IsShowOppositeSign FROM PA_ReportLine l "
                                                            + "WHERE l.PA_ReportLine_ID=T_Report.PA_ReportLine_ID) = 'Y' THEN -1 ELSE 1 END)"
                                                            + " * Col_").Append(col);
                }
            }

            if (hasOpposites)
            {
                //
                updateReportLineForOppositesSing.Append(" WHERE AD_PInstance_ID = ? ")
                    .Append(" AND ABS(LevelNo) < ? ");
                const int LevelNo = 2;
                var no = DB.ExecuteUpdateEx(updateReportLineForOppositesSing.ToString(),
                    new object?[] { GetAD_PInstance_ID(), LevelNo },
                    trxName);
                rows = no;
                if (no < 1)
                {
                    log.Severe("#=" + no + " for setting opposite sign"
                               + " - " + updateReportLineForOppositesSing.ToString());
                }
                else
                {
                    log.Fine("Set opposite sign: " + no);
                    log.Finest(updateReportLineForOppositesSing.ToString());
                }
            }   //	for all columns
        });
        return rows;
    }

    /// <summary>
    /// Get Fixed Percentage.
    /// </summary>
    /// <param name="trxName">Transaction Name.</param>
    /// <param name="processInstanceId">Process Instance Id.</param>
    /// <param name="reportLineId">Report Line Id.</param>
    /// <param name="columnName">Column Name.</param>
    /// <returns>The fixed percentage.</returns>
    /// <remarks>
    /// Java maps every row to a <c>Tuple3</c> and keeps the last one; the loop below assigns the same way. Java's dead
    /// local for <c>tuple._1</c> (<c>percent</c>) is not carried — it is never read. <c>RoundingMode.HALF_UP</c> →
    /// <see cref="MidpointRounding.AwayFromZero"/>, which rounds the same way for the non-negative values here.
    /// </remarks>
    private float GetFixedPercentage(string? trxName, int processInstanceId, int reportLineId, string columnName)
    {
        var fixedPercentage = 0f;
        var sql = "SELECT FixedPercentage, " + columnName + " FROM T_Report WHERE AD_PInstance_ID = ? " //+processInstanceId+" ");
                  + "AND PA_ReportLine_ID = ? "; // +reportLineId+" ");

        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { processInstanceId, reportLineId }, trxName);
            using var reader = statement.ExecuteReader();
            var fixedPercentageOrdinal = reader.GetOrdinal("FixedPercentage");
            var columnOrdinal = reader.GetOrdinal(columnName);
            while (reader.Read())
            {
                var col = reader.GetFloat(columnOrdinal);
                var percentage = reader.GetFloat(fixedPercentageOrdinal) / 100;
                if (col > 0)
                {
                    var result = decimal.Parse((col * percentage).ToString(CultureInfo.InvariantCulture),
                        CultureInfo.InvariantCulture);
                    fixedPercentage = (float)Math.Round(result, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    fixedPercentage = 0f;
                }
            }
        }
        catch (Exception)
        {
            // Java discards the Try returned by DB.runResultSetFunction, so a failure here is ignored.
        }

        return fixedPercentage;
    }

    /// <summary>
    /// Get List of PA_ReportLine_ID from .. to.
    /// </summary>
    /// <param name="fromId">from ID.</param>
    /// <param name="toId">to ID.</param>
    /// <returns>Comma separated list.</returns>
    private string GetLineIds(int fromId, int toId)
    {
        log.Finest("From=" + fromId + " To=" + toId);
        var firstReportLineId = 0;
        var lastReportLineId = 0;

        // find the first and last ID
        foreach (var reportLine in reportLines)
        {
            var reportLineId = reportLine.PA_ReportLine_ID;
            if (reportLineId == fromId || reportLineId == toId)
            {
                if (firstReportLineId == 0)
                {
                    firstReportLineId = reportLineId;
                }
                else
                {
                    lastReportLineId = reportLineId;
                    break;
                }
            }
        }

        // add to the list
        var reportLineIdsList = new StringBuilder();
        reportLineIdsList.Append(firstReportLineId);
        var addToList = false;
        for (var line = 0; line < reportLines.Length; line++)
        {
            var reportLineId = reportLines[line].PA_ReportLine_ID;
            log.Finest("Add=" + addToList
                       + " ID=" + reportLineId + " - " + reportLines[line]);
            if (addToList)
            {
                reportLineIdsList.Append(",").Append(reportLineId);
                if (reportLineId == lastReportLineId)		//	done
                {
                    break;
                }
            }
            else if (reportLineId == firstReportLineId)	//	from already added
            {
                addToList = true;
            }
        }

        return reportLineIdsList.ToString();
    }   //	getLineIds

    /// <summary>
    /// Get Column Index.
    /// </summary>
    /// <param name="reportColumnId">PA_ReportColumn_ID.</param>
    /// <returns>Zero based index or -1 if not found.</returns>
    private int GetColumnIndex(int reportColumnId)
    {
        for (var i = 0; i < reportColumns.Length; i++)
        {
            if (reportColumns[i].PA_ReportColumn_ID == reportColumnId)
            {
                return i;
            }
        }

        return -1;
    }   //	getColumnIndex


    /**************************************************************************
     * 	Get Financial Reporting Period based on reporting Period and offset.
     *  @param relativeOffset offset
     *  @return reporting period
     **************************************************************************/
    /// <summary>
    /// Get Financial Reporting Period based on reporting Period and offset.
    /// </summary>
    /// <param name="relativeOffset">offset.</param>
    /// <returns>reporting period.</returns>
    private FinReportPeriod GetPeriod(decimal? relativeOffset)
        => relativeOffset is decimal offset ? GetPeriod((int)offset) : GetPeriod(0);	//	getPeriod

    /// <summary>
    /// Get Financial Reporting Period based on reporting Period and offset.
    /// </summary>
    /// <param name="relativeOffset">offset.</param>
    /// <returns>reporting period.</returns>
    private FinReportPeriod GetPeriod(int relativeOffset)
    {
        //	find current reporting period C_Period_ID
        if (reportPeriod < 0)
        {
            var row = 0;
            foreach (var finReportPeriod in finReportPeriods)
            {
                if (GetPeriodId() == finReportPeriod.GetC_Period_ID())
                {
                    reportPeriod = row;
                    break;
                }

                row++;
            }
        }

        if (reportPeriod < 0 || reportPeriod >= finReportPeriods.Count)
        {
            throw new NotSupportedException("Period index not found - ReportPeriod="
                                            + reportPeriod + ", C_Period_ID=" + GetPeriodId());
        }

        //	Bounds check
        var index = reportPeriod + relativeOffset;
        if (index < 0)
        {
            log.Log(LogLevel.Severe, "Relative Offset(" + relativeOffset
                                     + ") not valid for selected Period(" + reportPeriod + ")");
            index = 0;
        }
        else if (index >= finReportPeriods.Count)
        {
            log.Log(LogLevel.Severe, "Relative Offset(" + relativeOffset
                                     + ") not valid for selected Period(" + reportPeriod + ")");
            index = finReportPeriods.Count - 1;
        }

        //	Get Period
        return finReportPeriods[index]; //finReportPeriods[index];
    }   //	getPeriod

    // ---------------------------------------------------------------------------------------------------------------
    // Inlined FinReportAbstract getters (the parameter values read by this class).
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Getter Parameter Value for Period.</summary>
    private int GetPeriodId() => periodId;

    /// <summary>Setter Parameter Value for Period.</summary>
    private void SetPeriodId(int value) => periodId = value;

    /// <summary>Getter Parameter Value for Organization.</summary>
    private int GetOrgId() => orgId;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Getter Parameter Value for Product.</summary>
    private int GetProductId() => productId;

    /// <summary>Getter Parameter Value for Project.</summary>
    private int GetProjectId() => projectId;

    /// <summary>Getter Parameter Value for Activity.</summary>
    private int GetActivityId() => activityId;

    /// <summary>Getter Parameter Value for Sales Region.</summary>
    private int GetSalesRegionId() => salesRegionId;

    /// <summary>Getter Parameter Value for Campaign.</summary>
    private int GetCampaignId() => campaignId;

    /// <summary>Getter Parameter Value for User List 1.</summary>
    private int GetUser1Id() => user1Id;

    /// <summary>Getter Parameter Value for User List 2.</summary>
    private int GetUser2Id() => user2Id;

    /// <summary>Getter Parameter Value for User List 3.</summary>
    private int GetUser3Id() => user3Id;

    /// <summary>Getter Parameter Value for User List 4.</summary>
    private int GetUser4Id() => user4Id;

    /// <summary>Getter Parameter Value for User Element 1.</summary>
    private int GetUserElement1Id() => userElement1Id;

    /// <summary>Getter Parameter Value for User Element 2.</summary>
    private int GetUserElement2Id() => userElement2Id;

    /// <summary>Getter Parameter Value for Posting Type.</summary>
    private string? GetPostingType() => postingType;

    /// <summary>Getter Parameter Value for Budget.</summary>
    private int GetBudgetId() => budgetId;

    /// <summary>Getter Parameter Value for List Sources.</summary>
    private string? GetListSources() => listSources;

    /// <summary>Getter Parameter Value for List Transactions.</summary>
    private string? GetListTrx() => listTrx;

    /// <summary>Getter Parameter Value for Details/Source First.</summary>
    private bool IsDetailsSourceFirst() => isDetailsSourceFirst;

    /// <summary>Getter Parameter Value for Reporting Hierarchy.</summary>
    private int GetHierarchyId() => hierarchyId;

    /// <summary>Getter Parameter Value for Report Cube.</summary>
    private int GetReportCubeId() => reportCubeId;
}

/// <summary>
/// Financial Report Engine — second half.
/// Port of <c>org.compiere.report.FinReport</c> Java lines 925-1958 (detail lines, calculations SQL, line scaling and the
/// print-format synchronisation).
/// </summary>
/// <remarks>
/// This file continues the <c>partial</c> class declared in <c>FinReport.cs</c>; read that file's remarks first — they list
/// the language mappings and every substitution. This half adds:
/// <list type="bullet">
/// <item><c>MPrintFormat.createFromTable</c> is not ported, so <see cref="SynchronizePrintFormat"/> reports that gap when a
/// report has no <c>AD_PrintFormat_ID</c> instead of inventing a format; when the id is set, the port's
/// <see cref="MPrintFormat"/> constructor performs the same load as Java's <c>MPrintFormat.get(ctx, id, ...)</c>.</item>
/// <item><c>MAttachment</c> is not ported and this port's dictionary stores <c>AD_OrgInfo.Logo_ID</c> /
/// <c>AD_ClientInfo.LogoReport_ID</c> as binary image columns instead of <c>AD_Image_ID</c> integers, so the <c>@Logo@</c>
/// attachment branch of <see cref="SynchronizePrintFormatHeader"/> is omitted (the token is still stripped from the print
/// name, exactly as Java does).</item>
/// <item><c>MBPartner.get</c> → the generated <see cref="X_C_BPartner"/> row (generic <c>X_*</c> substitution);
/// <c>finReport.getC_AcctSchema().getC_Currency().getDescription()</c> → <see cref="MAcctSchema"/> plus
/// <see cref="MCurrency"/>, which are the same record loads.</item>
/// <item><c>MPeriod.getC_Year()</c> → <c>new MYear(ctx, period.C_Year_ID, trxName)</c> (the generated navigation getter is
/// the same load).</item>
/// <item>Java's <c>String.replaceFirst</c> is reproduced by the literal <see cref="ReplaceFirst"/> helper.</item>
/// <item><c>printFormatItem.isPrinted()</c>/<c>setIsPrinted(boolean)</c>/<c>isOrderBy()</c>/<c>setIsOrderBy(boolean)</c> →
/// the generated "Y"/"N" string columns.</item>
/// </list>
/// </remarks>
public partial class FinReport
{
    /// <summary>SQL action: insert.</summary>
    private const string INSERT = "INSERT";

    /// <summary>SQL action: update.</summary>
    private const string UPDATE = "UPDATE";

    /**************************************************************************
     *	Insert Detail Lines if enabled
     **************************************************************************/
    /// <summary>
    /// Insert Detail Lines if enabled.
    /// </summary>
    private void InsertLineDetail()
    {
        log.Info("");
        //	Clean any rows that not are report lines
        var no = CleanAnyRowsThatNotAreReportLines();
        log.Fine("Deleted empty #=" + no);

        //	for all source lines
        foreach (var reportLine in reportLines)
        {
            Trx.Run(trxName =>
            {
                reportLine.Set_TrxName(trxName);
                //	Line Segment Value (i.e. not calculation)
                if (reportLine.IsLineTypeSegmentValue())
                {
                    InsertLineSource(reportLine);
                    var seqNoSql = "SELECT SeqNo  FROM  T_Report WHERE  AD_PInstance_ID="
                                   + GetAD_PInstance_ID() + " AND PA_ReportLine_ID=" + reportLine.PA_ReportLine_ID
                                   + " AND Record_ID=0 AND Fact_Acct_ID=0";
                    var seqNo = DB.GetSQLValue(trxName, seqNoSql);
                    if (seqNo >= 0)
                    {
                        var updateReportLineSeqNo = "UPDATE T_Report " + " SET SeqNo=" + seqNo + " WHERE "
                                                    + " SeqNo IS NULL  AND AD_PInstance_ID = ? " +	//.append(getAD_PInstance_ID());
                                                    " AND PA_ReportLine_ID = ? ";					//.append(reportLine.getPA_ReportLine_ID());
                        var updateSegmentValue = DB.ExecuteUpdateEx(updateReportLineSeqNo,
                            new object?[] { GetAD_PInstance_ID(), reportLine.PA_ReportLine_ID }
                            , trxName);
                        log.Fine("SeqNo #=" + updateSegmentValue);
                    }
                }
            });
        }

        SetNameAndDescription();
    }   //	insertLineDetail

    /// <summary>
    /// Set Name And Description.
    /// </summary>
    private void SetNameAndDescription()
    {
        Trx.Run(trxName =>
        {
            //	Set Name,Description
            const string SelectForNameAndDesc = "SELECT e.Name, fa.Description "
                + "FROM Fact_Acct fa"
                + " INNER JOIN AD_Table t ON (fa.AD_Table_ID=t.AD_Table_ID)"
                + " INNER JOIN AD_Element e ON (t.TableName||'_ID'=e.ColumnName) "
                + "WHERE r.Fact_Acct_ID=fa.Fact_Acct_ID";
            //	Translated Version ...
            var updateReportLineSeqNo = "UPDATE T_Report r SET (Name,Description)=(" + SelectForNameAndDesc
                + ") WHERE Fact_Acct_ID <> ? AND AD_PInstance_ID = ? ";
            var setNameAndDescription = DB.ExecuteUpdateEx(updateReportLineSeqNo,
                new object?[] { 0, GetAD_PInstance_ID() }, trxName);
            if (CLogMgt.IsLevelFinest())
            {
                log.Fine("Trx Name #=" + setNameAndDescription + " - " + updateReportLineSeqNo);
            }
        });
    }

    /// <summary>
    /// Clean Any Rows That Not Are Report Lines.
    /// </summary>
    /// <returns>Number of rows deleted.</returns>
    /// <remarks>Java logs the failure in <c>Try.onFailure</c> and then rethrows through <c>get()</c>.</remarks>
    private int CleanAnyRowsThatNotAreReportLines()
    {
        var lines = 0;
        try
        {
            Trx.Run(trxName =>
            {
                const string CleanAnyRowsThatNotAreReportLinesSql = "DELETE FROM T_Report WHERE ABS(LevelNo) <> ? "
                    + " AND Col_0 IS NULL AND Col_1 IS NULL AND Col_2 IS NULL AND Col_3 IS NULL AND Col_4 IS NULL AND Col_5 IS NULL AND Col_6 IS NULL AND Col_7 IS NULL AND Col_8 IS NULL AND Col_9 IS NULL"
                    + " AND Col_10 IS NULL AND Col_11 IS NULL AND Col_12 IS NULL AND Col_13 IS NULL AND Col_14 IS NULL AND Col_15 IS NULL AND Col_16 IS NULL AND Col_17 IS NULL AND Col_18 IS NULL AND Col_19 IS NULL AND Col_20 IS NULL";
                var no = DB.ExecuteUpdateEx(CleanAnyRowsThatNotAreReportLinesSql, new object?[] { 0 }, trxName);
                lines = no;
            });
        }
        catch (Exception throwable)
        {
            log.Severe(throwable.Message);
            throw;
        }

        return lines;
    }

    /// <summary>
    /// Insert Detail Line per Source.
    /// For all columns (in a line) with relative period access
    /// - AD_PInstance_ID, PA_ReportLine_ID, variable, 0 - Level 1.
    /// </summary>
    /// <param name="reportLine">line.</param>
    private void InsertLineSource(MReportLine reportLine)
    {
        //	No source lines
        if (reportLine is null || reportLine.GetSources().Length == 0)
        {
            return;
        }

        //	Log
        log.Info("Line=" + reportLine.SeqNo + " - " + reportLine);
        //
        var variable = reportLine.GetSourceColumnName();
        if (variable is null)
        {
            return;
        }

        log.Fine("Variable=" + variable);
        foreach (var source in reportLine.GetSources())
        {
            if (!global::Compiere.Util.Util.IsEmpty(GetListSources())
                && GetListSources() == LISTSOURCES_No)
            {
                continue;
            }
            else if (global::Compiere.Util.Util.IsEmpty(GetListSources()))
            {
                if (!global::Compiere.Util.Util.IsEmpty(finReport.ListSources)
                    && finReport.ListSources == LISTSOURCES_No)
                {
                    continue;
                }
                else if (global::Compiere.Util.Util.IsEmpty(finReport.ListSources)
                         && source.ListSources != "Y")
                {
                    continue;
                }
            }

            //	For Combination
            var isCombination = MReportSource.ELEMENTTYPE_Combination.Equals(source.ElementType);
            var combinationId = 0;
            if (isCombination)
            {
                combinationId = MAccount.Get(GetCtx(),
                    GetAD_Client_ID(),
                    source.Org_ID,
                    Env.GetContextAsInt(GetCtx(), "$C_AcctSchema_ID"),
                    source.C_ElementValue_ID, 0,
                    source.M_Product_ID,
                    source.C_BPartner_ID,
                    source.AD_OrgTrx_ID,
                    source.C_Location_ID, 0,
                    source.C_SalesRegion_ID,
                    source.C_Project_ID,
                    source.C_Campaign_ID,
                    source.C_Activity_ID,
                    source.User1_ID,
                    source.User2_ID,
                    source.User3_ID,
                    source.User4_ID,
                    source.UserElement1_ID,
                    source.UserElement2_ID, reportLine.Get_TrxName())!.C_ValidCombination_ID;
            }

            //	WHERE (sources, posting type)
            var whereReport = finReport.GetWhereClause();
            var whereReportLine = new StringBuilder(GetWhereReportLine(reportLine, source, whereReport, isCombination, variable));
            //	Insert
            InsertLineSource(reportLine, source, isCombination, combinationId, variable, whereReportLine);
            //	Set Name,Description
            SetNameAndDescription(reportLine, isCombination, combinationId);
            //
            if (!global::Compiere.Util.Util.IsEmpty(GetListTrx())
                && GetListTrx() == LISTTRX_Yes)
            {
                InsertLineTrx(reportLine, variable, combinationId, whereReportLine.ToString() + GetWhereClauseForTrx());
            }
            else if (global::Compiere.Util.Util.IsEmpty(GetListTrx())
                     && (!global::Compiere.Util.Util.IsEmpty(finReport.ListTrx)
                         && finReport.ListTrx == LISTTRX_Yes))
            {
                InsertLineTrx(reportLine, variable, combinationId, whereReportLine.ToString() + GetWhereClauseForTrx());
            }
            else if (global::Compiere.Util.Util.IsEmpty(GetListTrx())
                     && global::Compiere.Util.Util.IsEmpty(finReport.ListTrx)
                     && source.ListTrx == "Y")
            {
                InsertLineTrx(reportLine, variable, combinationId, whereReportLine.ToString() + GetWhereClauseForTrx());
            }

            //
            if (!isCombination)
            {
                break;
            }
        }
    }   //	insertLineSource

    /// <summary>
    /// Get Where Report Line.
    /// </summary>
    /// <param name="reportLine">Report Line.</param>
    /// <param name="source">Source.</param>
    /// <param name="whereReport">Where Report.</param>
    /// <param name="isCombination">Is Combination.</param>
    /// <param name="variable">Variable.</param>
    /// <returns>where Report Line.</returns>
    private string GetWhereReportLine(MReportLine reportLine, MReportSource source, string? whereReport,
        bool isCombination, string variable)
    {
        var whereReportLine = new StringBuilder("");
        if (isCombination)
        {
            whereReportLine.Append(source.GetWhereClause(GetHierarchyId()));
            whereReportLine.Append(GetWherePostingType(true));
        }
        else
        {
            whereReportLine.Append(reportLine.GetWhereClause(GetHierarchyId(), GetWherePostingType(false)));
        }

        if (!global::Compiere.Util.Util.IsEmpty(whereReport))
        {
            if (whereReportLine.Length > 0)
            {
                whereReportLine.Append(" AND ");
            }

            whereReportLine.Append(whereReport);
        }

        if (whereReportLine.Length > 0 && !isCombination)
        {
            whereReportLine.Append(" AND ");
        }

        if (!isCombination)
        {
            whereReportLine.Append(variable).Append(" IS NOT NULL");
        }

        return whereReportLine.ToString();
    }

    /// <summary>
    /// Insert Line Source.
    /// </summary>
    /// <param name="reportLine">Report Line.</param>
    /// <param name="source">Source.</param>
    /// <param name="isCombination">Is Combination.</param>
    /// <param name="combinationId">Combination Id.</param>
    /// <param name="variable">Variable.</param>
    /// <param name="whereReportLine">Where Report Line.</param>
    /// <returns>rows insert.</returns>
    private int InsertLineSource(
        MReportLine reportLine,
        MReportSource source,
        bool isCombination,
        int combinationId,
        string variable,
        StringBuilder whereReportLine)
    {
        var rows = 0;
        Trx.Run(trxName =>
        {
            var insertLineSource = new StringBuilder("INSERT INTO T_Report "
                                                     + "(AD_PInstance_ID, PA_ReportLine_ID, Record_ID,Fact_Acct_ID,LevelNo ");
            if (isCombination)
            {
                insertLineSource.Append(", C_ValidCombination_ID ");
            }

            for (var col = 0; col < reportColumns.Length; col++)
            {
                insertLineSource.Append(",Col_").Append(col);
            }

            //	Select
            insertLineSource.Append(") SELECT ")
                .Append(GetAD_PInstance_ID()).Append(",")
                .Append(reportLine.PA_ReportLine_ID).Append(",");
            if (isCombination)
            {
                insertLineSource.Append("Account_ID");
            }
            else
            {
                insertLineSource.Append(variable);
            }

            insertLineSource.Append(",0,");
            if (IsDetailsSourceFirst())
            {
                insertLineSource.Append("-1 ");
            }
            else
            {
                insertLineSource.Append("1 ");
            }

            if (isCombination)
            {
                insertLineSource.Append(",").Append(combinationId).Append(" ");
            }

            var whereReport = finReport.GetWhereClause();
            if (!string.IsNullOrEmpty(whereReport))
            {
                if (whereReportLine.Length > 0)
                {
                    whereReportLine.Append(" AND ");
                }

                whereReportLine.Append(whereReport);
            }

            //	Link
            var whereLink = new StringBuilder();
            if (isCombination)
            {
                whereLink.Append(reportLine.GetSelectClauseCombination());
            }
            else
            {
                whereLink.Append(" AND fb.").Append(variable).Append("=x.").Append(variable);
            }

            insertLineSource.Append(GetColumnStatement(INSERT, reportLine,
                whereReportLine.ToString() + GetWhereClause() + whereLink.ToString(), false));

            if (GetReportCubeId() > 0)
            {
                insertLineSource.Append(" FROM Fact_Acct_Summary x WHERE ").Append(whereReportLine.ToString()).Append(GetWhereClause());
            }
            else
            {   //	FROM .. WHERE
                insertLineSource.Append(" FROM Fact_Acct x WHERE ").Append(whereReportLine.ToString()).Append(GetWhereClause());
            }

            //
            insertLineSource.Append(" GROUP BY ");
            if (isCombination)
            {
                var colNames = reportLine.GetCombinationGroupByColumns();
                var groupBy = new StringBuilder("");
                for (var j = 0; j < colNames.Count; j++)
                {
                    groupBy.Append(", ").Append(colNames[j]);
                }

                // Java's replaceFirst(", ", "") on the group-by text: drop the first separator only.
                var groupByText = groupBy.ToString();
                var firstSeparator = groupByText.IndexOf(", ", StringComparison.Ordinal);
                if (firstSeparator >= 0)
                {
                    groupByText = groupByText.Remove(firstSeparator, 2);
                }

                insertLineSource.Append(groupByText);
            }
            else
            {
                insertLineSource.Append(variable);
            }

            //
            var no = DB.ExecuteUpdateEx(insertLineSource.ToString(), trxName);
            rows = no;
            if (CLogMgt.IsLevelFinest())
            {
                log.Fine("Source #=" + no + " - " + insertLineSource);
            }
        });
        return rows;
    }

    /// <summary>
    /// Set Name And Description.
    /// </summary>
    /// <param name="reportLine">Report line.</param>
    /// <param name="isCombination">Is combination.</param>
    /// <param name="combinationId">Combination id.</param>
    /// <returns>rows.</returns>
    private int SetNameAndDescription(MReportLine reportLine, bool isCombination, int combinationId)
    {
        var rows = 0;
        Trx.Run(trxName =>
        {
            //	Set Name,Description
            var updateNameAndDesc = new StringBuilder("UPDATE T_Report SET (Name,Description)=(");
            var sourceValueQuery = reportLine.GetSourceValueQuery();
            if (sourceValueQuery!.Length == 0 && isCombination)
            {
                updateNameAndDesc.Append("SELECT Combination , Description FROM C_ValidCombination WHERE C_ValidCombination_ID=").Append(combinationId);
            }
            else
            {
                updateNameAndDesc.Append(sourceValueQuery);
                updateNameAndDesc.Append("T_Report.Record_ID");
            }

            //
            updateNameAndDesc.Append(") WHERE Record_ID <> ? AND AD_PInstance_ID = ? ")	//.append(getAD_PInstance_ID())
                .Append(" AND PA_ReportLine_ID = ? ")//.append(reportLine.getPA_ReportLine_ID())
                .Append(" AND Fact_Acct_ID = ?");
            if (isCombination)
            {
                updateNameAndDesc.Append(" AND C_ValidCombination_ID=").Append(combinationId);
            }

            var no = DB.ExecuteUpdateEx(
                updateNameAndDesc.ToString(),
                new object?[] { 0, GetAD_PInstance_ID(), reportLine.PA_ReportLine_ID, 0 },
                trxName);
            rows = no;
            if (CLogMgt.IsLevelFinest())
            {
                log.Fine("Name #=" + no + " - " + updateNameAndDesc.ToString());
            }
            //
        });
        return rows;
    }

    /// <summary>
    /// Create Trx Line per Source Detail.
    /// - AD_PInstance_ID, PA_ReportLine_ID, variable, Fact_Acct_ID - Level 2.
    /// </summary>
    /// <param name="reportLine">line.</param>
    /// <param name="variable">variable, e.g. Account_ID.</param>
    /// <param name="combinationId">Combination id.</param>
    /// <param name="whereReportLine">Where report line.</param>
    private void InsertLineTrx(MReportLine reportLine, string variable, int combinationId, string whereReportLine)
    {
        log.Info("Line=" + reportLine.SeqNo + " - Variable=" + variable);
        //	Insert
        Trx.Run(trxName =>
        {
            var insertLineTrx = new StringBuilder("INSERT INTO T_Report "
                                                 + "(AD_PInstance_ID, PA_ReportLine_ID, Record_ID,Fact_Acct_ID,LevelNo ");
            var isCombination = combinationId > 0 && whereReportLine is not null;
            if (isCombination)
            {
                insertLineTrx.Append(",C_ValidCombination_ID ");
            }

            for (var col = 0; col < reportColumns.Length; col++)
            {
                insertLineTrx.Append(",Col_").Append(col);
            }

            //	Select
            insertLineTrx.Append(") SELECT ")
                .Append(GetAD_PInstance_ID()).Append(",")
                .Append(reportLine.PA_ReportLine_ID).Append(",");
            if (isCombination)
            {
                insertLineTrx.Append(combinationId);
            }
            else
            {
                insertLineTrx.Append(variable);
            }

            insertLineTrx.Append(",Fact_Acct_ID, ");
            if (IsDetailsSourceFirst())
            {
                insertLineTrx.Append("-2 ");
            }
            else
            {
                insertLineTrx.Append("2 ");
            }

            if (isCombination)
            {
                insertLineTrx.Append(",").Append(combinationId).Append(" ");
            }

            var whereLink = new StringBuilder();
            if (isCombination)
            {
                whereLink.Append(reportLine.GetSelectClauseCombination());
            }
            else
            {
                whereLink.Append(" AND fb.").Append(variable).Append("=x.").Append(variable);
            }

            insertLineTrx.Append(
                GetColumnStatement(
                    INSERT,
                    reportLine,
                    whereReportLine + whereLink.ToString() + " AND fb.Fact_Acct_ID=x.Fact_Acct_ID ",
                    true)
            );
            insertLineTrx.Append(" FROM Fact_Acct x WHERE ");
            insertLineTrx.Append(whereReportLine);

            var no = DB.ExecuteUpdateEx(insertLineTrx.ToString(), trxName);
            log.Finest("Trx #=" + no + " - " + insertLineTrx);
        });
    }   //	insertLineTrx

    /// <summary>
    /// Build SQL Statement calculate column values.
    /// </summary>
    /// <param name="action">The action (<see cref="INSERT"/> or <see cref="UPDATE"/>).</param>
    /// <param name="reportLine">Report line.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="isTrx">is for transaction.</param>
    /// <returns>The SQL statement portion.</returns>
    private string GetColumnStatement(string action, MReportLine reportLine, string? whereClause, bool isTrx)
    {
        var sqlStatement = new StringBuilder();
        //	for all columns
        for (var col = 0; col < reportColumns.Length; col++)
        {
            var whereColumn = new StringBuilder("");
            var info = new StringBuilder();

            //	Ignore calculation columns or if not exist Amount Type
            if (reportColumns[col].IsColumnTypeCalculation()
                || (reportLine.PAAmountType is null && reportColumns[col].PAAmountType is null))
            {
                if (INSERT.Equals(action))
                {
                    sqlStatement.Append(",NULL");
                }

                log.Warning("No Amount Type in line: " + reportLine + " or column: " + reportColumns[col]);
                continue;
            }

            info.Append("Line=").Append(reportLine.SeqNo).Append(",Col=").Append(col);

            //	SELECT SUM()
            var select = new StringBuilder("SELECT ");
            if (reportLine.PAAmountType is not null)	//	line amount type overwrites column
            {
                select.Append(reportLine.GetSelectClause(true));
                info.Append(": LineAmtType=").Append(reportLine.PAAmountType);
            }
            else if (reportColumns[col].PAAmountType is not null)
            {
                select.Append(reportColumns[col].GetSelectClause(true));
                info.Append(": ColumnAmtType=").Append(reportColumns[col].PAAmountType);
            }

            if (GetReportCubeId() > 0
                && !isTrx)
            {
                select.Append(" FROM Fact_Acct_Summary fb ");
            }
            else
            {
                //	Get Period/Date info
                select.Append(" FROM Fact_Acct fb ");
            }

            whereColumn.Append(" WHERE DateAcct ");
            // Define period relative range
            decimal? relativeOffset = null;	//	current
            decimal? relativeOffsetTo = null;
            if (reportColumns[col].IsColumnTypeRelativePeriod())
            {
                relativeOffset = reportColumns[col].GetRelativePeriodLogical();
                //Is necessary call using get_Value to get the null value
                relativeOffsetTo = reportColumns[col].Get_ValueAsDecimal(
                    reportColumns[col].GetColumnIndex("RelativePeriodTo"));
            }

            var finReportPeriod = GetPeriod(relativeOffset);
            if (reportLine.PAPeriodType is not null)
            { //	line amount type overwrites column
                info.Append(" - LineDateAcct=");
                if (reportLine.IsPeriod())
                {
                    info.Append("Period");
                    whereColumn.Append(finReportPeriod.GetPeriodWhere());
                    whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                }
                else if (reportLine.IsYear())
                {
                    info.Append("Year");
                    whereColumn.Append(finReportPeriod.GetYearWhere());
                    whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                }
                else if (reportLine.IsTotal())
                {
                    info.Append("Total");
                    whereColumn.Append(finReportPeriod.GetTotalWhere());
                    whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                }
                else if (reportLine.IsNatural())
                {
                    info.Append("Natural");
                    whereColumn.Append(finReportPeriod.GetNaturalWhere("fb"));
                    whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                }
                else
                {
                    log.Log(LogLevel.Severe, "No valid Line PAPeriodType");
                    whereColumn.Append("=0");	// valid sql
                }
            }
            else if (reportColumns[col].PAPeriodType is not null)
            {
                info.Append(" - ColumnDateAcct=");
                FinReportPeriod? finReportPeriodTo = null;
                if (relativeOffsetTo is not null)
                {
                    finReportPeriodTo = GetPeriod(relativeOffsetTo);
                }

                if (reportColumns[col].IsPeriod())
                {
                    if (finReportPeriodTo is not null)
                    {
                        whereColumn.Append("BETWEEN ").Append(DB.To_Date(finReportPeriod.GetStartDate())).Append(" AND ").Append(DB.To_Date(finReportPeriodTo.GetEndDate()));
                        whereColumn.Append(" AND ").Append(finReportPeriodTo.GetPeriodTypeWhere("fb", true));
                    }
                    else
                    {
                        whereColumn.Append(finReportPeriod.GetPeriodWhere());
                        whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                    }

                    info.Append("Period");
                }
                else if (reportColumns[col].IsYear())
                {
                    if (finReportPeriodTo is not null)
                    {
                        whereColumn.Append("BETWEEN ").Append(DB.To_Date(finReportPeriod.GetYearStartDate())).Append(" AND ").Append(DB.To_Date(finReportPeriodTo.GetEndDate()));
                        whereColumn.Append(" AND ").Append(finReportPeriodTo.GetPeriodTypeWhere("fb", true));
                    }
                    else
                    {
                        whereColumn.Append(finReportPeriod.GetYearWhere());
                        whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                    }

                    info.Append("Year");
                }
                else if (reportColumns[col].IsTotal())
                {
                    if (finReportPeriodTo is not null)
                    {
                        whereColumn.Append("<= ").Append(DB.To_Date(finReportPeriodTo.GetEndDate()));
                        whereColumn.Append(" AND ").Append(finReportPeriodTo.GetPeriodTypeWhere("fb", true));
                    }
                    else
                    {
                        whereColumn.Append(finReportPeriod.GetTotalWhere());
                        whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                    }

                    info.Append("Total");
                }
                else if (reportColumns[col].IsNatural())
                {
                    if (finReportPeriodTo is not null)
                    {
                        var yearWhere = "BETWEEN " + DB.To_Date(finReportPeriod.GetYearStartDate()) + " AND " + DB.To_Date(finReportPeriodTo.GetEndDate());
                        var totalWhere = "<= " + DB.To_Date(finReportPeriodTo.GetEndDate());
                        var bs = " EXISTS (SELECT C_ElementValue_ID FROM C_ElementValue WHERE C_ElementValue_ID = fb.Account_ID AND AccountType NOT IN ('R', 'E'))";
                        var full = totalWhere + " AND ( " + bs + " OR fb.DateAcct " + yearWhere + " ) ";
                        whereColumn.Append(full);
                        whereColumn.Append(" AND ").Append(finReportPeriodTo.GetPeriodTypeWhere("fb", true));
                    }
                    else
                    {
                        whereColumn.Append(finReportPeriod.GetNaturalWhere("fb"));
                        whereColumn.Append(" AND ").Append(finReportPeriod.GetPeriodTypeWhere("fb", true));
                    }
                }
                else
                {
                    log.Log(LogLevel.Severe, "No valid Column PAPeriodType");
                    whereColumn.Append("=0");	// valid sql
                }
            }

            //	PostingType
            var postingTypeWhereClause = GetWherePostingType(true);
            if (global::Compiere.Util.Util.IsEmpty(postingTypeWhereClause))
            {
                var reportLinePostingType = reportLine.PostingType;
                var reportLineBudgetId = reportLine.GL_Budget_ID;
                //	For column
                if (global::Compiere.Util.Util.IsEmpty(reportLinePostingType))
                {
                    reportLinePostingType = reportColumns[col].PostingType;
                    reportLineBudgetId = reportColumns[col].GL_Budget_ID;
                }

                //
                if (!global::Compiere.Util.Util.IsEmpty(reportLinePostingType))
                {
                    postingTypeWhereClause = " AND PostingType='" + reportLinePostingType + "' ";
                    if (string.Equals(reportLinePostingType, "B", StringComparison.Ordinal))
                    {
                        if (reportLineBudgetId > 0)
                        {
                            postingTypeWhereClause += (" AND GL_Budget_ID = " + reportLineBudgetId);
                        }
                    }
                }

                if (!global::Compiere.Util.Util.IsEmpty(postingTypeWhereClause))
                {
                    whereColumn.Append(postingTypeWhereClause);
                }
            }
            else
            {
                whereColumn.Append(postingTypeWhereClause);
            }

            // Column Where
            if (reportColumns[col].IsColumnTypeSegmentValue() || reportColumns[col].IsWithSources())
            {
                whereColumn.Append(reportColumns[col].GetWhereClause(GetHierarchyId()));
            }

            if (!string.IsNullOrEmpty(whereClause))
            {
                whereColumn.Append(" AND ").Append(whereClause);
            }

            //	Update SET portion
            if (sqlStatement.Length > 0)
            {
                sqlStatement.Append(", ");
            }
            else if (sqlStatement.Length == 0 && INSERT.Equals(action))
            {
                sqlStatement.Append(", ");
            }

            if (UPDATE.Equals(action))
            {
                sqlStatement.Append("Col_").Append(col).Append(" =  ");
            }

            sqlStatement.Append("(").Append(select.ToString()).Append(whereColumn.ToString()).Append(")");
            log.Finest(info.ToString());
        }

        return sqlStatement.ToString();
    }

    /**************************************************************************
     *	Delete Unprinted Lines
     **************************************************************************/
    /// <summary>
    /// Delete Unprinted Lines.
    /// </summary>
    /// <remarks>
    /// Java passes <c>false</c> for <c>rl.IsPrinted = ?</c>; <c>DB.executeUpdateEx</c> converts a Boolean parameter to
    /// <c>"Y"</c>/<c>"N"</c> before binding, so the port binds the flag text directly (the column stores Y/N in this port).
    /// </remarks>
    private void DeleteUnprintedLines()
    {
        Trx.Run(trxName =>
        {
            var deleteNotPrintLines = "DELETE FROM T_Report "
                                      + "WHERE AD_PInstance_ID = " + GetAD_PInstance_ID() + " "
                                      + "AND EXISTS(SELECT 1 "
                                      + "\t\t\t\t\tFROM PA_ReportLine rl"
                                      + "\t\t\t\t\tWHERE rl.PA_ReportLine_ID = T_Report.PA_ReportLine_ID"
                                      + "\t\t\t\t\tAND rl.PA_ReportLineSet_ID = ?"
                                      + "\t\t\t\t\tAND rl.IsPrinted = ? )";
            var no = DB.ExecuteUpdateEx(deleteNotPrintLines,
                new object?[] { finReport.PA_ReportLineSet_ID, "N" }, trxName);
            if (no > 0)
            {
                log.Fine("Lines deleted - #" + no);
            }
        });
    }   //	deleteUnprintedLines

    /// <summary>
    /// Scale Results.
    /// </summary>
    private void ScaleResults()
    {
        for (var column = 0; column < reportColumns.Length; column++)
        {
            var factor = reportColumns[column].Factor;
            if (factor is not null)
            {
                var divisor = 1;
                if (factor == "k")
                {
                    divisor = 1000;
                }
                else if (factor == "M")
                {
                    divisor = 1000000;
                }
                else
                {
                    break;
                }

                var columnFinal = column;
                var divisorFinal = divisor;
                Trx.Run(trxName =>
                {
                    var updateScaleResult = "UPDATE T_Report SET Col_" + columnFinal
                                            + "=Col_" + columnFinal + "/" + divisorFinal
                                            + " WHERE AD_PInstance_ID = ? "; // + getAD_PInstance_ID();
                    var no = DB.ExecuteUpdateEx(updateScaleResult, new object?[] { GetAD_PInstance_ID() }, trxName);
                    if (no > 0)
                    {
                        log.Fine(reportColumns[columnFinal].Name + " - #" + no);
                    }
                });
            }
        }
    }

    /**************************************************************************
     *	Get/Create PrintFormat
     *  @return print format
     **************************************************************************/
    /// <summary>
    /// Get/Create PrintFormat.
    /// </summary>
    /// <returns>print format.</returns>
    private MPrintFormat GetPrintFormat()
    {
        var printFormat = SynchronizePrintFormat();
        if (finReport.AD_PrintFormatHeader_ID <= 0)
        {
            return printFormat;
        }

        return SynchronizePrintFormatHeader();
    }

    /// <summary>
    /// Synchronize Print Format.
    /// </summary>
    /// <returns>Print Format.</returns>
    /// <remarks>
    /// Gap: <c>MPrintFormat.createFromTable(ctx, 544, 0, trxName)</c> (AD_Table_ID 544 = <c>T_Report</c>) is not ported, so
    /// a report definition without <c>AD_PrintFormat_ID</c> cannot be given a freshly built format here. The failure is
    /// raised where Java would create the format, instead of inventing a format the original does not have.
    /// </remarks>
    private MPrintFormat SynchronizePrintFormat()
    {
        MPrintFormat printFormat = null!;
        Trx.Run(trxName =>
        {
            if (finReport.AD_PrintFormat_ID <= 0)
            {
                throw new AdempiereException("MPrintFormat.createFromTable is not ported (AD_Table_ID 544 = T_Report)");
            }

            printFormat = new MPrintFormat(GetCtx(), finReport.AD_PrintFormat_ID, trxName);
            if (!string.Equals(finReport.Name, printFormat.Name, StringComparison.Ordinal))
            {
                printFormat.Name = finReport.Name;
            }

            var description = finReport.Description;
            if (description is null)
            {
                if (printFormat.Description is not null)
                {
                    printFormat.Description = null;
                }
            }
            else if (!description.Equals(printFormat.Description))
            {
                printFormat.Description = description;
            }

            printFormat.SaveEx();
            log.Fine(printFormat + " - #" + printFormat.GetItemCount());
            foreach (var printFormatItem in printFormat.GetItems())
            {
                var maybeColumnName = printFormatItem.GetColumnName();
                if (maybeColumnName is not null)
                {
                    var columnName = maybeColumnName;
                    if (columnName.StartsWith("Col", StringComparison.Ordinal))
                    {
                        var index = int.Parse(columnName[4..], CultureInfo.InvariantCulture);
                        if (index < reportColumns.Length)
                        {
                            printFormatItem.IsPrinted = reportColumns[index].IsPrinted == "Y" ? "Y" : "N";
                            var columnTitle = reportColumns[index].Name;
                            //
                            if (reportColumns[index].IsColumnTypeRelativePeriod())
                            {
                                var relativeOffset = reportColumns[index].GetRelativePeriodLogical();
                                ///Is necessary call using get_Value to get the null value
                                var relativeOffsetTo = reportColumns[index].Get_ValueAsDecimal(
                                    reportColumns[index].GetColumnIndex("RelativePeriodTo"));
                                var finReportPeriod = GetPeriod(relativeOffset);

                                if (columnTitle is not null
                                    && columnTitle.Contains("@Period@", StringComparison.Ordinal))
                                {
                                    if (relativeOffsetTo is not null)
                                    {
                                        var finReportPeriodTo = GetPeriod(relativeOffsetTo);
                                        columnTitle = ReplaceFirst(columnTitle, "@Period@",
                                            finReportPeriod.GetName() + " - " + finReportPeriodTo.GetName());
                                    }
                                    else
                                    {
                                        columnTitle = ReplaceFirst(columnTitle, "@Period@",
                                            finReportPeriod.GetName() ?? "");
                                    }
                                }
                            }

                            //
                            if (!string.Equals(printFormatItem.Name, columnTitle, StringComparison.Ordinal))
                            {
                                printFormatItem.Name = columnTitle;
                                printFormatItem.PrintName = columnTitle;
                            }

                            var seq = 30 + index;
                            if (printFormatItem.SeqNo != seq)
                            {
                                printFormatItem.SeqNo = seq;
                            }

                            columnTitle = reportColumns[index].FormatPattern;
                            printFormatItem.FormatPattern = columnTitle;
                            printFormatItem.FieldAlignmentType = "T";
                        }
                        else
                        { //	not printed
                            if (printFormatItem.IsPrinted == "Y")
                            {
                                printFormatItem.IsPrinted = "N";
                            }
                        }

                        //	Not Sorted
                        if (printFormatItem.IsOrderBy == "Y")
                        {
                            printFormatItem.IsOrderBy = "N";
                        }

                        if (printFormatItem.SortNo != 0)
                        {
                            printFormatItem.SortNo = 0;
                        }
                    }
                    else if (columnName == "SeqNo")
                    {
                        if (printFormatItem.IsPrinted == "Y")
                        {
                            printFormatItem.IsPrinted = "N";
                        }

                        if (printFormatItem.IsOrderBy != "Y")
                        {
                            printFormatItem.IsOrderBy = "Y";
                        }

                        if (printFormatItem.SortNo != 10)
                        {
                            printFormatItem.SortNo = 10;
                        }
                    }
                    else if (columnName == "LevelNo")
                    {
                        if (printFormatItem.IsPrinted == "Y")
                        {
                            printFormatItem.IsPrinted = "N";
                        }

                        if (printFormatItem.IsOrderBy != "Y")
                        {
                            printFormatItem.IsOrderBy = "Y";
                        }

                        if (printFormatItem.SortNo != 20)
                        {
                            printFormatItem.SortNo = 20;
                        }
                    }
                    else if (columnName == "Name")
                    {
                        if (printFormatItem.SeqNo != 10)
                        {
                            printFormatItem.SeqNo = 10;
                        }

                        if (printFormatItem.IsPrinted != "Y")
                        {
                            printFormatItem.IsPrinted = "Y";
                        }

                        if (printFormatItem.IsOrderBy != "Y")
                        {
                            printFormatItem.IsOrderBy = "Y";
                        }

                        if (printFormatItem.SortNo != 30)
                        {
                            printFormatItem.SortNo = 30;
                        }
                    }
                    else if (columnName == "Description")
                    {
                        if (printFormatItem.SeqNo != 20)
                        {
                            printFormatItem.SeqNo = 20;
                        }

                        if (printFormatItem.IsPrinted != "Y")
                        {
                            printFormatItem.IsPrinted = "Y";
                        }

                        if (printFormatItem.IsOrderBy == "Y")
                        {
                            printFormatItem.IsOrderBy = "N";
                        }

                        if (printFormatItem.SortNo != 0)
                        {
                            printFormatItem.SortNo = 0;
                        }
                    }
                    else
                    {
                        if (printFormatItem.IsPrinted == "Y")
                        {
                            printFormatItem.IsPrinted = "N";
                        }

                        if (printFormatItem.IsOrderBy == "Y")
                        {
                            printFormatItem.IsOrderBy = "N";
                        }

                        if (printFormatItem.SortNo != 0)
                        {
                            printFormatItem.SortNo = 0;
                        }
                    }
                }
                else
                {
                    log.Log(LogLevel.Severe, "No ColumnName for - " + printFormatItem);
                    if (printFormatItem.IsPrinted == "Y")
                    {
                        printFormatItem.IsPrinted = "N";
                    }

                    if (printFormatItem.IsOrderBy == "Y")
                    {
                        printFormatItem.IsOrderBy = "N";
                    }

                    if (printFormatItem.SortNo != 0)
                    {
                        printFormatItem.SortNo = 0;
                    }
                }

                printFormatItem.SaveEx();
                log.Fine(printFormatItem.ToString());
            }

            //	set translated to original
            printFormat.SetTranslation();
        });

        // Set print format for Financial Report
        var savedPrintFormat = new MPrintFormat(GetCtx(), printFormat.AD_PrintFormat_ID, Get_TrxName());
        finReport.AD_PrintFormat_ID = savedPrintFormat.AD_PrintFormat_ID;
        //Save using the process transaction
        finReport.SaveEx();
        return savedPrintFormat;
    }

    /// <summary>
    /// Synchronize Print Format Header.
    /// </summary>
    /// <returns>Print Format.</returns>
    /// <remarks>
    /// <c>MPrintFormat.get(ctx, id, true)</c> → the port's constructor (the same load; the generated model has no static
    /// <c>Get</c>). The <c>@Logo@</c> attachment branch is omitted: <c>MAttachment</c> is not ported and this port's
    /// dictionary stores the logo columns as binary images, not <c>AD_Image_ID</c> values. See the type remarks.
    /// </remarks>
    private MPrintFormat SynchronizePrintFormatHeader()
    {
        MPrintFormat printFormatHeader = null!;
        Trx.Run(trxName =>
        {
            printFormatHeader = new MPrintFormat(GetCtx(), finReport.AD_PrintFormatHeader_ID, trxName);
            var organizationId = GetOrgId() != 0 ? GetOrgId() : Env.GetAD_Org_ID(Env.GetCtx());
            var maybeOrgInfo = MOrgInfo.Get(Env.GetCtx(), organizationId, trxName);
            MLocation? maybeLocation = maybeOrgInfo is null
                ? null
                : new MLocation(GetCtx(), maybeOrgInfo.C_Location_ID, trxName);

            string? yearName = "";
            string? yearFiscal = "";
            string? currentPeriodName = "";
            string? startPeriodName = "";
            string? periodStartDay = "";
            string? periodStartDate = "";

            string? periodEndDay = "";
            string? periodEndDate = "";
            string? yearStartDay = "";
            string? yearStartDate = "";

            foreach (var finReportPeriod in finReportPeriods)
            {
                if (finReportPeriod.GetC_Period_ID() != GetPeriodId())
                {
                    continue;
                }

                var period = MPeriod.Get(GetCtx(), finReportPeriod.GetC_Period_ID())!;
                var year = new MYear(GetCtx(), period.C_Year_ID, trxName);
                yearName = year.GetYY();
                yearFiscal = year.FiscalYear;
                currentPeriodName = finReportPeriod.GetName();
                startPeriodName = year.GetPeriod(1)!.Name;
                var dayFormat = new SimpleDateFormat("dd");
                var dateFormat = Env.GetLanguage(GetCtx()).GetDateFormat();
                periodStartDay = dayFormat.Format(finReportPeriod.GetStartDate());
                periodStartDate = dateFormat.Format(finReportPeriod.GetStartDate());
                periodEndDay = dayFormat.Format(finReportPeriod.GetEndDate());
                periodEndDate = dateFormat.Format(finReportPeriod.GetEndDate());
                yearStartDay = dayFormat.Format(finReportPeriod.GetYearStartDate());
                yearStartDate = dateFormat.Format(finReportPeriod.GetYearStartDate());
            }

            foreach (var printFormatItem in printFormatHeader.GetItems())
            {
                var printFormatItemName = printFormatItem.Name;
                if (printFormatItemName is null)
                {
                    continue;
                }

                string? printFormatItemToPrint = printFormatItemName;
                if (string.Equals(printFormatItemName, "Report", StringComparison.OrdinalIgnoreCase))
                {
                    AdjustPrintFormatItem(printFormatItem);
                    printFormatItem.AD_PrintFormatChild_ID = finReport.AD_PrintFormat_ID;
                    printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "Report", "");
                }

                /*if (printFormatItemName.equalsIgnoreCase("page count")) {
                    adjustPrintFormatItem(printFormatItem);
                    printFormatItemToPrint.updateAndGet(toPrint -> toPrint.replaceFirst("page count",""));
                }*/
                if (printFormatItemName.Contains("@Name@", StringComparison.Ordinal))
                {
                    AdjustPrintFormatItem(printFormatItem);
                    printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Name@",
                        finReport.Name ?? "");
                }

                if (printFormatItemName.Contains("@Client@", StringComparison.Ordinal))
                {
                    var client = new MClient(GetCtx(), Env.GetAD_Client_ID(GetCtx()), trxName);
                    AdjustPrintFormatItem(printFormatItem);
                    printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Client@",
                        client.Name ?? "");
                }

                if (printFormatItemName.Contains("@Organization@", StringComparison.Ordinal))
                {
                    if (organizationId > 0)
                    {
                        var org = new MOrg(GetCtx(), organizationId, trxName);
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Organization@",
                            org.Name ?? "");
                    }
                }

                if (printFormatItemName.Contains("@Currency@", StringComparison.Ordinal))
                {
                    AdjustPrintFormatItem(printFormatItem);
                    // Java: finReport.getC_AcctSchema().getC_Currency().getDescription()
                    var acctSchema = new MAcctSchema(GetCtx(), finReport.C_AcctSchema_ID, trxName);
                    var currency = new MCurrency(GetCtx(), acctSchema.C_Currency_ID, trxName);
                    printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Currency@",
                        currency.Description ?? "");
                }

                if (printFormatItemName.Contains("@Year@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Year@", yearName ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@YearFiscal@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@YearFiscal@",
                            yearFiscal ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@StartPeriodName@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@StartPeriodName@",
                            startPeriodName ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@Period@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Period@",
                            currentPeriodName ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@PeriodStartDay@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@PeriodStartDay@",
                            periodStartDay ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@PeriodStartDate@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@PeriodStartDate@",
                            periodStartDate ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@PeriodEndDay@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@PeriodEndDay@",
                            periodEndDay ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@PeriodEndDate@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@PeriodEndDate@",
                            periodEndDate ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@YearStartDay@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@YearStartDay@",
                            yearStartDay ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@YearStartDate@", StringComparison.Ordinal))
                {
                    if (GetPeriodId() != 0)
                    {
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@YearStartDate@",
                            yearStartDate ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                    }
                }

                if (printFormatItemName.Contains("@Business Partner@", StringComparison.Ordinal))
                {
                    if (organizationId > 0 && GetBPartnerId() > 0)
                    {
                        // Java: MBPartner.get(getCtx(), getBPartnerId()).getName() - MBPartner is not ported.
                        var bpartner = new X_C_BPartner(GetCtx(), GetBPartnerId(), trxName);
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Business Partner@",
                            bpartner.Name ?? "");
                    }
                    else
                    {
                        printFormatItem.IsPrinted = "N";
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Business Partner@", "");
                    }
                }

                if (maybeOrgInfo is not null)
                {
                    if (printFormatItemName.Contains("@TaxID@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@TaxID@",
                            maybeOrgInfo.TaxID ?? "");
                    }

                    if (printFormatItemName.Contains("@DUNS@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@DUNS@",
                            maybeOrgInfo.DUNS ?? "");
                    }
                }

                if (string.Equals(printFormatItemName, "@Logo@", StringComparison.OrdinalIgnoreCase))
                {
                    // Gap: the MImage -> MAttachment logo branch is not ported (see the type remarks); the token is still
                    // stripped from the print name, exactly as Java does.
                    printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Logo@", "");
                }

                if (maybeLocation is not null)
                {
                    if (printFormatItemName.Contains("@City@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@City@",
                            maybeLocation.City ?? "");
                    }

                    if (printFormatItemName.Contains("@Address1@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Address1@",
                            maybeLocation.Address1 ?? "");
                    }

                    if (printFormatItemName.Contains("@Address2@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Address2@",
                            maybeLocation.Address2 ?? "");
                    }

                    if (printFormatItemName.Contains("@Address3@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Address3@",
                            maybeLocation.Address3 ?? "");
                    }

                    if (printFormatItemName.Contains("@Address4@", StringComparison.Ordinal))
                    {
                        AdjustPrintFormatItem(printFormatItem);
                        // Java replaces "@Address1@" here (upstream bug); kept verbatim.
                        printFormatItemToPrint = ReplaceFirst(printFormatItemToPrint, "@Address1@",
                            maybeLocation.Address4 ?? "");
                    }
                }

                if (printFormatItemToPrint is not null)
                {
                    printFormatItem.PrintName = printFormatItemToPrint;
                    printFormatItem.IsPrinted = "Y";
                    printFormatItem.SaveEx();
                }
                else
                {
                    printFormatItem.PrintName = null;
                    printFormatItem.IsPrinted = "N";
                    printFormatItem.SaveEx();
                }
            }
        });

        return printFormatHeader;
    }

    /// <summary>
    /// Adjust Print Format Item.
    /// </summary>
    /// <param name="printFormatItem">print format item.</param>
    private void AdjustPrintFormatItem(MPrintFormatItem printFormatItem)
    {
        if (printFormatItem.IsPrinted != "Y")
        {
            printFormatItem.IsPrinted = "Y";
        }

        if (printFormatItem.IsOrderBy == "Y")
        {
            printFormatItem.IsOrderBy = "N";
        }

        if (printFormatItem.SortNo != 0)
        {
            printFormatItem.SortNo = 0;
        }
    }

    /// <summary>
    /// Java's <c>String.replaceFirst(pattern, replacement)</c> for a literal, non-regex pattern.
    /// </summary>
    /// <param name="text">Text to search.</param>
    /// <param name="pattern">Literal pattern.</param>
    /// <param name="replacement">Literal replacement.</param>
    /// <returns>The text with the first occurrence replaced.</returns>
    /// <remarks>
    /// Java compiles the pattern as a regular expression and interprets <c>$</c>/<c>\</c> in the replacement. Every pattern
    /// used by this class is a fixed token without metacharacters and the replacement is inserted literally, which yields the
    /// same text without Java's group-expansion quirks.
    /// </remarks>
    private static string ReplaceFirst(string? text, string pattern, string replacement)
    {
        if (text is null)
        {
            return "";
        }

        var index = text.IndexOf(pattern, StringComparison.Ordinal);
        if (index < 0)
        {
            return text;
        }

        return string.Concat(text[..index], replacement, text[(index + pattern.Length)..]);
    }
}

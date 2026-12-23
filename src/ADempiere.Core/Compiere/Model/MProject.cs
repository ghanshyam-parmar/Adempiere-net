using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Model.
/// Port of <c>org.compiere.model.MProject</c> (625 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Rebase note: the ported document/generated models that previously had to substitute this class with the
/// generated <see cref="X_C_Project"/> row can now be rebased onto this model (Java has a real <c>MProject</c>;
/// this fills that gap).</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>Integer.parseInt</c> -&gt; <see cref="int.Parse(string, IFormatProvider)"/>;
/// <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>.</description></item>
/// <item><description>The Java generated <c>X_C_Project</c> reference-list constants are not emitted by the C#
/// generator, so <c>PROJINVOICERULE_None</c> (<c>"-"</c>) and <c>PROJECTLINELEVEL_Project</c> (<c>"P"</c>) are
/// declared here with the Java values (same approach as <c>MCash</c>/<c>MDocType</c>).</description></item>
/// <item><description><c>PO.copyValues(from, to, from.getAD_Client_ID(), from.getAD_Org_ID())</c> -&gt;
/// <see cref="PO.CopyValues(PO, PO)"/> followed by <see cref="PO.SetClientOrg(int, int)"/>; the ported
/// <c>CopyValues</c> has no client/organization overload.</description></item>
/// <item><description>Java's generated setters for read-only columns cannot be overridden in C#: <c>InvoicedAmt</c>,
/// <c>InvoicedQty</c> and <c>ProjectBalanceAmt</c> are written through the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (same "no updateable check" semantics).
/// <c>setM_PriceList_Version_ID(int)</c> and <c>setC_ProjectType_ID(int)</c> cannot override the generated property,
/// so they are exposed as <see cref="SetM_PriceList_Version_ID"/> / <see cref="SetC_ProjectType_ID"/> and every
/// internal call site uses them.</description></item>
/// <item><description>Java's unqualified <c>isProcessed()</c> is not on the ported <see cref="PO"/>, so the
/// generated <c>Processed</c> flag is compared with <c>"Y"</c> exactly where Java calls it.</description></item>
/// <item><description><c>MProjectLine</c>, <c>MProjectPhase</c> and <c>MProjectIssue</c> are not ported; their rows are
/// loaded and copied through <see cref="Query"/> as the generated <see cref="X_C_ProjectLine"/>,
/// <see cref="X_C_ProjectPhase"/> and <see cref="X_C_ProjectIssue"/> rows (same table, where clause and order as the
/// Java model queries). <c>copyLinesFrom</c>/<c>copyPhasesFrom</c> therefore create the generated rows instead of the
/// absent model objects.</description></item>
/// </list>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><description><c>setProjectType(MProjectType)</c>, <c>copyPhasesFrom(MProjectType)</c> and
/// <c>createRequest(MProjectType)</c> are omitted: <c>MProjectType</c>, <c>MProjectPhase(MProjectTypePhase)</c> and
/// <c>MStandardRequestType</c> are not on disk, so their parameter/return types do not exist in the port.</description></item>
/// <item><description>The task/line sub-copies of <c>copyPhasesFrom(MProject)</c>
/// (<c>toPhase.copyTasksFrom(fromPhase)</c> and <c>toPhase.copyLinesFrom(fromPhase)</c>) are omitted because
/// <c>MProjectPhase</c> is not ported; the phase rows themselves are copied, exactly as Java does, and the method
/// keeps Java's <c>count + taskCount + lineCount</c> return shape (the two extra counters stay zero).</description></item>
/// <item><description>The <c>MProjectMember</c> blocks of <c>afterSave</c> (member-exists checks and member adds for
/// sales representative, project manager and user) are omitted: <c>MProjectMember</c> is not on disk.</description></item>
/// <item><description>Java's <c>to.set_ValueNoCheck("C_Project_ID", I_ZERO)</c> in <c>copyFrom</c> is omitted: the key of
/// a fresh record is already <c>0</c>, so the call is a semantic no-op, and the port convention forbids the protected
/// <c>Set_ValueNoCheck</c> on another instance.</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in the port).</description></item>
/// </list>
/// </remarks>
public class MProject : X_C_Project
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProject));

    /// <summary>Project cache by id.</summary>
    private static readonly CCache<int, MProject> projectCacheIds = new(Table_Name, 100, 0);

    /// <summary>Project cache by <c>AD_Client_ID#Value</c>.</summary>
    private static readonly CCache<string, MProject> projectCacheValues = new(Table_Name, 100, 0);

    /// <summary>Invoice rule: none (Java <c>PROJINVOICERULE_None</c>).</summary>
    private const string PROJINVOICERULE_None = "-";

    /// <summary>Project line level: project (Java <c>PROJECTLINELEVEL_Project</c>).</summary>
    private const string PROJECTLINELEVEL_Project = "P";

    /// <summary>Cached price list.</summary>
    private int m_M_PriceList_ID;

    /// <summary>Gets the project by id.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="projectId">Project id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Project, or <see langword="null"/>.</returns>
    public static MProject? GetById(IDictionary<string, object?> ctx, int projectId, string? trxName)
    {
        if (projectId <= 0)
        {
            return null;
        }

        if (projectCacheIds.Size() == 0)
        {
            GetAll(ctx, resetCache: true, trxName);
        }

        var project = projectCacheIds.Get(projectId);
        if (project is not null)
        {
            return project;
        }

        project = new Query(ctx, Table_Name, COLUMNNAME_C_Project_ID + "=?", trxName)
            .SetClient_ID()
            .SetParameters(projectId)
            .First<MProject>();

        if (project is not null && project.GetID() > 0)
        {
            var clientId = Env.GetAD_Client_ID(ctx);
            var key = clientId + "#" + project.Value;
            projectCacheIds.Put(project.GetID(), project);
            projectCacheValues.Put(key, project);
        }

        return project;
    }

    /// <summary>Gets the project by search key.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="value">Search key.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Project, or <see langword="null"/>.</returns>
    public static MProject? GetByValue(IDictionary<string, object?> ctx, string? value, string? trxName)
    {
        if (value is null)
        {
            return null;
        }

        if (projectCacheValues.Size() == 0)
        {
            GetAll(ctx, resetCache: true, trxName);
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + value;
        var project = projectCacheValues.Get(key);
        if (project is not null && project.GetID() > 0)
        {
            return project;
        }

        project = new Query(ctx, Table_Name, COLUMNNAME_Value + "=?", trxName)
            .SetClient_ID()
            .SetParameters(value)
            .First<MProject>();
        if (project is not null && project.GetID() > 0)
        {
            projectCacheValues.Put(key, project);
            projectCacheIds.Put(project.GetID(), project);
        }

        return project;
    }

    /// <summary>Gets all projects and fills the cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="resetCache">Whether to re-query.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The projects.</returns>
    public static List<MProject> GetAll(IDictionary<string, object?> ctx, bool resetCache, string? trxName)
    {
        List<MProject> projectList;
        if (resetCache || projectCacheIds.Size() > 0)
        {
            projectList = new Query(Env.GetCtx(), Table_Name, null, trxName)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Name)
                .List<MProject>();
            foreach (var project in projectList)
            {
                var clientId = Env.GetAD_Client_ID(ctx);
                var key = clientId + "#" + project.Value;
                projectCacheIds.Put(project.C_Project_ID, project);
                projectCacheValues.Put(key, project);
            }

            return projectList;
        }

        projectList = [.. projectCacheIds.Values()];
        return projectList;
    }

    /// <summary>Creates a new project by copying an existing one.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cProjectId">Project to copy.</param>
    /// <param name="dateDoc">Document date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The new project.</returns>
    public static new MProject CopyFrom(IDictionary<string, object?> ctx, int cProjectId, DateTime dateDoc, string? trxName)
    {
        var from = new MProject(ctx, cProjectId, trxName);
        if (from.C_Project_ID == 0)
        {
            throw new ArgumentException("From Project not found C_Project_ID=" + cProjectId);
        }

        //
        var to = new MProject(ctx, 0, trxName);
        PO.CopyValues(from, to);
        to.SetClientOrg(from.GetAD_Client_ID(), from.GetAD_Org_ID());
        //	Set Value with Time (Java's null string concatenation is preserved as "null"; the timestamp uses
        //	Java Timestamp.toString()'s "yyyy-MM-dd HH:mm:ss.f" shape).
        var value = (to.Value ?? "null") + " ";
        var time = dateDoc.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture);
        var length = value.Length + time.Length;
        if (length <= 40)
        {
            value += time;
        }
        else
        {
            value += time.Substring(length - 40);
        }

        to.Value = value;
        to.Set_ValueOfColumn(COLUMNNAME_InvoicedAmt, 0m);
        to.Set_ValueOfColumn(COLUMNNAME_ProjectBalanceAmt, 0m);
        to.Processed = "N";
        //
        if (!to.Save())
        {
            throw new InvalidOperationException("Could not create Project");
        }

        if (to.CopyDetailsFrom(from) == 0)
        {
            throw new InvalidOperationException("Could not create Project Details");
        }

        return to;
    } //	copyFrom

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cProjectId">Project id.</param>
    /// <param name="trxName">Transaction.</param>
    public MProject(IDictionary<string, object?> ctx, int cProjectId, string? trxName = null)
        : base(ctx, cProjectId, trxName)
    {
        if (cProjectId == 0)
        {
            //	setC_Project_ID(0);
            //	setValue (null);
            //	setC_Currency_ID (0);
            CommittedAmt = 0m;
            CommittedQty = 0m;
            Set_ValueOfColumn(COLUMNNAME_InvoicedAmt, 0m);
            Set_ValueOfColumn(COLUMNNAME_InvoicedQty, 0m);
            PlannedAmt = 0m;
            PlannedMarginAmt = 0m;
            PlannedQty = 0m;
            Set_ValueOfColumn(COLUMNNAME_ProjectBalanceAmt, 0m);
            //	setProjectCategory(PROJECTCATEGORY_General);
            ProjInvoiceRule = PROJINVOICERULE_None;
            ProjectLineLevel = PROJECTLINELEVEL_Project;
            IsCommitCeiling = "N";
            IsCommitment = "N";
            IsSummary = "N";
            Processed = "N";
        }
    } //	MProject

    /// <summary>Creates a project from an import record.</summary>
    /// <param name="projectImport">Import record.</param>
    public MProject(X_I_Project projectImport)
        : base(projectImport.GetCtx(), 0, projectImport.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, projectImport.AD_Org_ID);
        SetM_PriceList_Version_ID(projectImport.M_PriceList_Version_ID);
        AD_Color_ID = projectImport.AD_Color_ID;
        AD_OrgTrx_ID = projectImport.AD_OrgTrx_ID;
        AD_User_ID = projectImport.AD_User_ID;
        C_Activity_ID = projectImport.C_Activity_ID;
        C_BPartner_ID = projectImport.C_BPartner_ID;
        C_BPartner_Location_ID = projectImport.C_BPartner_Location_ID;
        C_BPartnerSR_ID = projectImport.C_BPartnerSR_ID;
        C_Campaign_ID = projectImport.C_Campaign_ID;
        C_Currency_ID = projectImport.C_Currency_ID;
        C_PaymentTerm_ID = projectImport.C_PaymentTerm_ID;
        C_ProjectCategory_ID = projectImport.C_ProjectCategory_ID;
        C_ProjectClass_ID = projectImport.C_ProjectClass_ID;
        C_ProjectGroup_ID = projectImport.C_ProjectGroup_ID;
        C_ProjectStatus_ID = projectImport.C_ProjectStatus_ID;
        C_SalesRegion_ID = projectImport.C_SalesRegion_ID;
        CommittedAmt = projectImport.CommittedAmt;
        CommittedQty = projectImport.CommittedQty;
        DateContract = projectImport.DateContract;
        DateDeadline = projectImport.DateDeadline;
        DateFinish = projectImport.DateFinish;
        DateStart = projectImport.DateStart;
        DateFinishSchedule = projectImport.DateFinishSchedule;
        DateStartSchedule = projectImport.DateStartSchedule;
        Description = projectImport.Description;
        DurationUnit = projectImport.DurationUnit;
        Set_ValueOfColumn(COLUMNNAME_InvoicedAmt, projectImport.InvoicedAmt);
        Set_ValueOfColumn(COLUMNNAME_InvoicedQty, projectImport.InvoicedQty);
        IsCommitCeiling = projectImport.IsCommitCeiling == "Y" ? "Y" : "N";
        //	Java bug preserved: setIsCommitment(isCommitment()) reads the flag of *this* (new) record, not the import.
        IsCommitment = IsCommitment == "Y" ? "Y" : "N";
        IsIndefinite = projectImport.IsIndefinite == "Y" ? "Y" : "N";
        IsSummary = projectImport.IsSummary == "Y" ? "Y" : "N";
        M_Warehouse_ID = projectImport.M_Warehouse_ID;
        Name = projectImport.Name;
        Note = projectImport.Note;
        PlannedAmt = projectImport.PlannedAmt;
        PlannedMarginAmt = projectImport.PlannedMarginAmt;
        PlannedQty = projectImport.PlannedQty;
        POReference = projectImport.POReference;
        PriorityRule = projectImport.PriorityRule;
        Set_ValueOfColumn(COLUMNNAME_ProjectBalanceAmt, projectImport.ProjectBalanceAmt);
        ProjectLineLevel = projectImport.ProjectLineLevel;
        ProjectManager_ID = projectImport.ProjectManager_ID;
        ProjInvoiceRule = projectImport.ProjInvoiceRule;
        SalesRep_ID = projectImport.SalesRep_ID;
        User1_ID = projectImport.User1_ID;
        User2_ID = projectImport.User2_ID;
        User3_ID = projectImport.User3_ID;
        User4_ID = projectImport.User4_ID;
        Value = projectImport.Value;
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current reader row.</param>
    /// <param name="trxName">Transaction.</param>
    public MProject(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MProject

    /// <summary>Gets the project type as int (the column is a Button, i.e. text).</summary>
    /// <returns>Project type id, or <c>0</c>.</returns>
    public int GetC_ProjectType_ID_Int()
    {
        var pj = C_ProjectType_ID;
        if (pj is null)
        {
            return 0;
        }

        var cProjectTypeId = 0;
        try
        {
            cProjectTypeId = int.Parse(pj, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, pj, ex);
        }

        return cProjectTypeId;
    } //	getC_ProjectType_ID_Int

    /// <summary>Sets the project type (overwrites the read-only column).</summary>
    /// <param name="cProjectTypeId">Project type id.</param>
    public void SetC_ProjectType_ID(int cProjectTypeId)
    {
        if (cProjectTypeId == 0)
        {
            C_ProjectType_ID = null;
        }
        else
        {
            C_ProjectType_ID = cProjectTypeId.ToString(CultureInfo.InvariantCulture);
        }
    } //	setC_ProjectType_ID

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MProject[")
            .Append(GetID())
            .Append('-').Append(Value).Append(",ProjectCategory=").Append(ProjectCategory)
            .Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>Gets the price list from the price list version.</summary>
    /// <returns>Price list, or <c>0</c>.</returns>
    public int GetM_PriceList_ID()
    {
        if (M_PriceList_Version_ID == 0)
        {
            return 0;
        }

        if (m_M_PriceList_ID > 0)
        {
            return m_M_PriceList_ID;
        }

        //
        const string Sql = "SELECT M_PriceList_ID FROM M_PriceList_Version WHERE M_PriceList_Version_ID=?";
        m_M_PriceList_ID = DB.GetSQLValue(null, Sql, M_PriceList_Version_ID);
        return m_M_PriceList_ID;
    } //	getM_PriceList_ID

    /// <summary>Sets the price list version and resets the cached price list.</summary>
    /// <param name="mPriceListVersionId">Price list version id.</param>
    public void SetM_PriceList_Version_ID(int mPriceListVersionId)
    {
        M_PriceList_Version_ID = mPriceListVersionId;
        m_M_PriceList_ID = 0; //	reset
    } //	setM_PriceList_Version_ID

    /// <summary>Gets the project lines.</summary>
    /// <returns>The lines.</returns>
    /// <remarks>Java returns <c>List&lt;MProjectLine&gt;</c>; <c>MProjectLine</c> is not ported, so the generated
    /// <see cref="X_C_ProjectLine"/> rows of the same table are returned.</remarks>
    public List<X_C_ProjectLine> GetLines()
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string WhereClause = "C_Project_ID=?";
        return new Query(GetCtx(), X_C_ProjectLine.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_Project_ID)
            .SetOrderBy(X_C_ProjectLine.COLUMNNAME_Line)
            .List<X_C_ProjectLine>();
    } //	getLines

    /// <summary>Gets the project issues.</summary>
    /// <returns>The issues.</returns>
    public List<X_C_ProjectIssue> GetIssues()
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string WhereClause = "C_Project_ID=?";
        return new Query(GetCtx(), X_C_ProjectIssue.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_Project_ID)
            .SetOrderBy(X_C_ProjectIssue.COLUMNNAME_Line)
            .List<X_C_ProjectIssue>();
    } //	getIssues

    /// <summary>Gets the project phases.</summary>
    /// <returns>The phases.</returns>
    public List<X_C_ProjectPhase> GetPhases()
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string WhereClause = "C_Project_ID=?";
        return new Query(GetCtx(), X_C_ProjectPhase.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_Project_ID)
            .SetOrderBy(X_C_ProjectPhase.COLUMNNAME_SeqNo)
            .List<X_C_ProjectPhase>();
    } //	getPhases

    /// <summary>Copies lines/phases/tasks from another project.</summary>
    /// <param name="project">Source project.</param>
    /// <returns>Number of total items copied.</returns>
    public int CopyDetailsFrom(MProject? project)
    {
        if (Processed == "Y" || project is null)
        {
            return 0;
        }

        var count = CopyLinesFrom(project)
                    + CopyPhasesFrom(project);
        return count;
    } //	copyDetailsFrom

    /// <summary>Copies the lines from another project.</summary>
    /// <param name="project">Source project.</param>
    /// <returns>Number of lines copied.</returns>
    public int CopyLinesFrom(MProject? project)
    {
        if (Processed == "Y" || project is null)
        {
            return 0;
        }

        var count = 0;
        var fromProjectLines = project.GetLines();
        foreach (var fromProjectLine in fromProjectLines)
        {
            //	Java stream filter: phase id &lt;= 0 OR task id &lt;= 0.
            if (fromProjectLine.C_ProjectPhase_ID > 0 && fromProjectLine.C_ProjectTask_ID > 0)
            {
                continue;
            }

            var toProjectLine = new X_C_ProjectLine(GetCtx(), 0, project.Get_TrxName());
            PO.CopyValues(fromProjectLine, toProjectLine);
            toProjectLine.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            toProjectLine.Set_ValueOfColumn(X_C_ProjectLine.COLUMNNAME_C_Project_ID, C_Project_ID);
            toProjectLine.InvoicedAmt = 0m;
            toProjectLine.InvoicedQty = 0m;
            toProjectLine.Set_ValueOfColumn(X_C_ProjectLine.COLUMNNAME_C_OrderPO_ID, 0);
            toProjectLine.Set_ValueOfColumn(X_C_ProjectLine.COLUMNNAME_C_Order_ID, 0);
            toProjectLine.Processed = "N";
            toProjectLine.SaveEx();
            count++;
        }

        if (fromProjectLines.Count != count)
        {
            s_log.Log(LogLevel.Severe, "Lines difference - Project=" + fromProjectLines.Count + " <> Saved=" + count);
        }

        return count;
    } //	copyLinesFrom

    /// <summary>Copies the phases/tasks from another project.</summary>
    /// <param name="fromProject">Source project.</param>
    /// <returns>Number of items copied.</returns>
    /// <remarks>The task and line sub-copies of Java's <c>MProjectPhase.copyTasksFrom</c>/<c>copyLinesFrom</c> are
    /// omitted because <c>MProjectPhase</c> is not ported; the phase rows are copied exactly as Java does.</remarks>
    public int CopyPhasesFrom(MProject? fromProject)
    {
        if (Processed == "Y" || fromProject is null)
        {
            return 0;
        }

        var count = 0;
        var taskCount = 0;
        var lineCount = 0;
        //	Get Phases
        var toPhases = GetPhases();
        var fromPhases = fromProject.GetPhases();
        foreach (var fromPhase in fromPhases)
        {
            //	Check if Phase already exists
            var exists = toPhases.Any(toPhase => toPhase.C_Phase_ID == fromPhase.C_Phase_ID);
            //	Phase exist
            if (exists)
            {
                s_log.Info("Phase already exists here, ignored - " + fromPhase);
            }
            else
            {
                var toPhase = new X_C_ProjectPhase(GetCtx(), 0, Get_TrxName());
                PO.CopyValues(fromPhase, toPhase);
                toPhase.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
                toPhase.Set_ValueOfColumn(X_C_ProjectPhase.COLUMNNAME_C_Project_ID, C_Project_ID);
                toPhase.Set_ValueOfColumn(X_C_ProjectPhase.COLUMNNAME_C_Order_ID, 0);
                toPhase.IsComplete = "N";
                toPhase.SaveEx();
                count++;
                //	Java: taskCount += toPhase.copyTasksFrom(fromPhase);
                //	      lineCount += toPhase.copyLinesFrom(fromPhase);
                //	MProjectPhase is not ported, so the nested copies are not available.
            }
        }

        if (fromPhases.Count != count)
        {
            s_log.Warning("Count difference - Project=" + fromPhases.Count + " <> Saved=" + count);
        }

        return count + taskCount + lineCount;
    } //	copyPhasesFrom

    /// <summary>Before save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_User_ID == -1) //	Summary Project in Dimensions
        {
            AD_User_ID = 0;
        }

        //	Set Currency
        if (Is_ValueChanged(COLUMNNAME_M_PriceList_Version_ID) && M_PriceList_Version_ID != 0)
        {
            var pl = MPriceList.Get(GetCtx(), GetM_PriceList_ID(), null);
            if (pl is not null && pl.GetID() != 0)
            {
                C_Currency_ID = pl.C_Currency_ID;
            }
        }

        return true;
    } //	beforeSave

    /// <summary>After save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Save success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            Insert_Accounting("C_Project_Acct", "C_AcctSchema_Default", null);
        }

        //	Value/Name change
        if (success && !newRecord
                     && (Is_ValueChanged(COLUMNNAME_Value) || Is_ValueChanged(COLUMNNAME_Name)))
        {
            Acct.Core.MAccount.UpdateValueDescription(GetCtx(), "C_Project_ID=" + C_Project_ID, Get_TrxName());
        }

        //	Java adds project members here (MProjectMember.memberExists/addMember); MProjectMember is not ported.

        return success;
    } //	afterSave

    /// <summary>Before delete.</summary>
    /// <returns>Whether the record can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        return Delete_Accounting("C_Project_Acct");
    } //	beforeDelete

    /// <summary>Returns the invoices generated for this project.</summary>
    /// <returns>The invoices.</returns>
    public MInvoice[] GetMInvoices()
    {
        var sb = new StringBuilder();
        sb.Append(X_C_Invoice.COLUMNNAME_C_Project_ID).Append("=?");
        var qry = new Query(GetCtx(), MInvoice.Table_Name, sb.ToString(), Get_TrxName());
        qry.SetParameters(C_Project_ID);
        return [.. qry.List<MInvoice>()];
    }
} //	MProject

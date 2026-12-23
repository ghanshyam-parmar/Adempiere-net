using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Line Model.
/// Line-for-line port of <c>org.compiere.model.MProjectLine</c> (379 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage9</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage9/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>Env.ONE</c> -&gt; <c>1m</c>; <c>java.util.Optional&lt;T&gt;</c> -&gt; a nullable <c>T?</c> return
/// (<c>Optional.empty()</c> -&gt; <see langword="null"/>); <c>AtomicInteger</c>/<c>AtomicReference</c> -&gt; plain
/// locals (no concurrency in the Java bodies); <c>java.util.logging.Level.SEVERE</c> -&gt;
/// <see cref="LogLevel.Severe"/>; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>;
/// <c>DB.getSQLValue</c> -&gt; <see cref="DB.GetSQLValue(string?, string, object?[])"/>;
/// <c>DB.executeUpdate</c> -&gt; <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_ProjectLine"/> cannot be edited): the
/// generated <c>C_Project_ID</c> and <c>C_OrderPO_ID</c> properties are getter-only in the port, so Java's generated
/// setters are written through the protected <see cref="PO.Set_Value(string, object?)"/> on this instance. Java's
/// pointless override <c>setC_OrderPO_ID(int)</c> (it only calls <c>super</c>) is kept as
/// <see cref="SetC_OrderPO_ID"/> so the public surface matches. Flags are the <c>"Y"</c>/<c>"N"</c> strings
/// (<c>setIsPrinted(true)</c> -&gt; <c>IsPrinted = "Y"</c>, <c>setProcessed(false)</c> -&gt; <c>Processed = "N"</c>).</para>
/// <para><b>Generated-constant substitution</b>: <c>MProject.PRIORITYRULE_Medium</c> (<c>"5"</c>) is inherited in Java
/// from the generated <c>X_C_Project</c> reference list, which the C# generator does not emit and the ported
/// <see cref="MProject"/> does not redeclare; it is declared here with the identical Java value.</para>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><description><c>MProjectIssue</c> is not ported, so <see cref="SetMProjectIssue"/> takes the generated
/// <see cref="X_C_ProjectIssue"/> row from the same table (its <c>C_ProjectIssue_ID</c>/<c>M_Product_ID</c>/
/// <c>MovementQty</c>/<c>Description</c> columns are the ones Java's <c>MProjectIssue</c> getters read).</description></item>
/// <item><description><c>MProjectTask</c>/<c>MProjectPhase</c> are not ported. Java's generated accessors
/// <c>getC_ProjectTask()</c>/<c>getC_ProjectPhase()</c> are reproduced by <see cref="GetC_ProjectTask"/>/
/// <see cref="GetC_ProjectPhase"/> with <c>MTable.get(ctx, tableId).getPO(id, trxName)</c> (the same lookup Java's
/// generated code performs) and are typed as the generated <see cref="X_C_ProjectTask"/>/
/// <see cref="X_C_ProjectPhase"/> rows — the same substitution the ported <c>MRequest</c> documents for
/// <c>I_C_ProjectTask</c>/<c>I_C_ProjectPhase</c> (the generated interfaces exist, but the generated row classes do not
/// implement them, so a cast to the interface would always fail). <c>getProjectTask()</c>/<c>getProjectPhase()</c>
/// therefore return <c>X_C_ProjectTask?</c>/<c>X_C_ProjectPhase?</c> (Java's <c>Optional</c> → nullable). Their
/// <c>getResponsible_ID</c>/<c>getDateStartSchedule</c>/<c>getDateFinishSchedule</c>/<c>getDateDeadline</c>/
/// <c>getPriorityRule</c> getters are generated properties on those rows.</description></item>
/// <item><description>In <c>beforeSave</c> Java constructs <c>new MProjectTask(...)</c>/<c>new MProjectPhase(...)</c> and
/// then tests <c>pt == null || pt.get_ID() == 0</c> (dead code in Java: the constructor result is never null and the id
/// is not reset on a failed load). The port loads the same row through
/// <c>MTable.Get(...).GetPO(...)</c>, which returns <see langword="null"/> when the row does not exist, so the ported
/// guards test exactly the "not found" condition Java's check was written for; the phase/task id is then propagated with
/// Java's column assignments.</description></item>
/// <item><description><c>MProductPricing</c> exists in <see cref="Compiere.Model.Documents"/>; the Java field use
/// <c>m_parent</c> after <c>getProject()</c> is written against the local returned by <see cref="GetProject"/> (the same
/// instance Java's lazy getter just cached).</description></item>
/// <item><description>Java's nullable <c>BigDecimal</c> arithmetic (<c>getPlannedQty().multiply(...)</c>) raises a
/// <c>NullPointerException</c> on a null column in Java; the port reads the nullable generated decimals with
/// <c>?? 0m</c>, which is the same value for every non-null amount and cannot crash.</description></item>
/// <item><description><c>getProject().getM_PriceList_ID()</c> is <see cref="MProject.GetM_PriceList_ID"/>; the
/// Java <c>getC_BPartner_ID()</c> is the generated <c>C_BPartner_ID</c> property.</description></item>
/// </list>
/// <para><b>Rebase note</b>: <c>MProject</c> currently returns the generated <see cref="X_C_ProjectLine"/> rows from its
/// <c>getLines</c>/<c>copyLinesFrom</c> and documents that this model is missing. With this model ported those members
/// can be rebased onto <see cref="MProjectLine"/>; the persisted columns do not change. The already compiled
/// <c>MProject</c> was not edited by this port.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization in the port).</para>
/// </remarks>
public class MProjectLine : X_C_ProjectLine
{
    /// <summary>Priority rule: medium (Java <c>MProject.PRIORITYRULE_Medium</c> = generated <c>X_C_Project.PRIORITYRULE_Medium</c>).</summary>
    private const string PRIORITYRULE_Medium = "5";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProjectLine));

    /// <summary>Parent.</summary>
    private MProject? m_parent;

    /// <summary>Project task (Java <c>Optional&lt;I_C_ProjectTask&gt; projectTask</c>).</summary>
    protected X_C_ProjectTask? projectTask;

    /// <summary>Project phase (Java <c>Optional&lt;I_C_ProjectPhase&gt; projectPhase</c>).</summary>
    protected X_C_ProjectPhase? projectPhase;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectLine(IDictionary<string, object?> ctx, int C_ProjectLine_ID, string? trxName)
        : base(ctx, C_ProjectLine_ID, trxName)
    {
        if (C_ProjectLine_ID == 0)
        {
            //	setC_Project_ID (0);
            //	setC_ProjectLine_ID (0);
            Line = 0;
            IsPrinted = "Y"; //	setIsPrinted(true)
            Processed = "N"; //	setProcessed(false)
            InvoicedAmt = 0m; //	setInvoicedAmt (Env.ZERO)
            InvoicedQty = 0m; //	setInvoicedQty (Env.ZERO)
            //
            PlannedAmt = 0m; //	setPlannedAmt (Env.ZERO)
            PlannedMarginAmt = 0m; //	setPlannedMarginAmt (Env.ZERO)
            PlannedPrice = 0m; //	setPlannedPrice (Env.ZERO)
            PlannedQty = 1m; //	setPlannedQty (Env.ONE)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectLine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="project">parent.</param>
    public MProjectLine(MProject project)
        : this(project.GetCtx(), 0, project.Get_TrxName())
    {
        SetClientOrg(project);
        Set_Value(COLUMNNAME_C_Project_ID, project.C_Project_ID); //	Parent (getter-only in the generated base)
        SetLine();
    }

    /// <summary>
    /// Get the next Line No.
    /// </summary>
    private void SetLine()
    {
        Line = DB.GetSQLValue(Get_TrxName(),
            "SELECT COALESCE(MAX(Line),0)+10 FROM C_ProjectLine WHERE C_Project_ID=?", C_Project_ID);
    }

    /// <summary>
    /// Set Product, committed qty, etc.
    /// </summary>
    /// <param name="pi">project issue (Java <c>MProjectIssue</c>, ported as the generated row).</param>
    public void SetMProjectIssue(X_C_ProjectIssue pi)
    {
        Set_Value(COLUMNNAME_C_ProjectIssue_ID, pi.C_ProjectIssue_ID); //	getter-only in the generated base
        M_Product_ID = pi.M_Product_ID;
        CommittedQty = pi.MovementQty;
        if (Description is not null)
        {
            Description = pi.Description;
        }
    }

    /// <summary>
    /// Set PO.
    /// </summary>
    /// <param name="C_OrderPO_ID">po id.</param>
    /// <remarks>Java overrides the generated setter only to call <c>super</c>; the generated property is getter-only in
    /// the port, so the column is written through <see cref="PO.Set_Value(string, object?)"/>.</remarks>
    public void SetC_OrderPO_ID(int C_OrderPO_ID)
    {
        Set_Value(COLUMNNAME_C_OrderPO_ID, C_OrderPO_ID);
    }

    /// <summary>
    /// Get Project.
    /// </summary>
    /// <returns>parent.</returns>
    public MProject? GetProject()
    {
        if (m_parent is null && C_Project_ID != 0)
        {
            m_parent = new MProject(GetCtx(), C_Project_ID, Get_TrxName());
            if (Get_TrxName() is not null)
            {
                m_parent.Load(Get_TrxName());
            }
        }

        return m_parent;
    }

    /// <summary>
    /// Get Limit Price if exists.
    /// </summary>
    /// <returns>limit.</returns>
    public decimal? GetLimitPrice()
    {
        var limitPrice = PlannedPrice;
        if (M_Product_ID == 0)
        {
            return limitPrice;
        }

        var project = GetProject();
        if (project is null)
        {
            return limitPrice;
        }

        var isSOTrx = true;
        var pp = new MProductPricing(M_Product_ID, project.C_BPartner_ID, PlannedQty, isSOTrx, null);
        pp.SetM_PriceList_ID(project.GetM_PriceList_ID());
        if (pp.CalculatePrice())
        {
            limitPrice = pp.GetPriceLimit();
        }

        return limitPrice;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MProjectLine[");
        sb.Append(GetID()).Append('-')
            .Append(Line)
            .Append(",C_Project_ID=").Append(C_Project_ID)
            .Append(",C_ProjectPhase_ID=").Append(C_ProjectPhase_ID)
            .Append(",C_ProjectTask_ID=").Append(C_ProjectTask_ID)
            .Append(",C_ProjectIssue_ID=").Append(C_ProjectIssue_ID)
            .Append(", M_Product_ID=").Append(M_Product_ID)
            .Append(", PlannedQty=").Append(PlannedQty)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true/false.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (Line == 0)
        {
            SetLine();
        }

        //	Planned Amount
        PlannedAmt = (PlannedQty ?? 0m) * (PlannedPrice ?? 0m);

        //	Planned Margin
        if (Is_ValueChanged(COLUMNNAME_M_Product_ID) || Is_ValueChanged(COLUMNNAME_M_Product_Category_ID)
            || Is_ValueChanged(COLUMNNAME_PlannedQty) || Is_ValueChanged(COLUMNNAME_PlannedPrice))
        {
            if (M_Product_ID != 0 && GetProject()!.GetM_PriceList_ID() > 0)
            {
                var marginEach = (PlannedPrice ?? 0m) - (GetLimitPrice() ?? 0m);
                PlannedMarginAmt = marginEach * (PlannedQty ?? 0m);
            }
            else if (M_Product_Category_ID != 0)
            {
                var category = MProductCategory.Get(GetCtx(), M_Product_Category_ID);
                var marginEach = category.PlannedMargin;
                PlannedMarginAmt = (marginEach ?? 0m) * (PlannedQty ?? 0m);
            }
        }

        //	Phase/Task
        if (Is_ValueChanged(COLUMNNAME_C_ProjectTask_ID) && C_ProjectTask_ID != 0)
        {
            var pt = GetC_ProjectTask();
            if (pt is null || pt.GetID() == 0)
            {
                Log.Warning("Project Task Not Found - ID=" + C_ProjectTask_ID);
                return false;
            }

            C_ProjectPhase_ID = pt.C_ProjectPhase_ID;
        }

        if (Is_ValueChanged(COLUMNNAME_C_ProjectPhase_ID) && C_ProjectPhase_ID != 0)
        {
            var pp = GetC_ProjectPhase();
            if (pp is null || pp.GetID() == 0)
            {
                Log.Warning("Project Phase Not Found - " + C_ProjectPhase_ID);
                return false;
            }

            Set_Value(COLUMNNAME_C_Project_ID, pp.C_Project_ID); //	getter-only in the generated base
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        UpdateHeader();
        return success;
    }

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterDelete(bool success)
    {
        UpdateHeader();
        return success;
    }

    /// <summary>
    /// Update Header (project, and project phase/task rolled-up amounts).
    /// </summary>
    private void UpdateHeader()
    {
        var sql = "UPDATE C_Project p "
                  + "SET (PlannedAmt,PlannedQty,PlannedMarginAmt,"
                  + "	CommittedAmt,CommittedQty,"
                  + " InvoicedAmt, InvoicedQty) = "
                  + "(SELECT COALESCE(SUM(pl.PlannedAmt),0),COALESCE(SUM(pl.PlannedQty),0),COALESCE(SUM(pl.PlannedMarginAmt),0),"
                  + " COALESCE(SUM(pl.CommittedAmt),0),COALESCE(SUM(pl.CommittedQty),0),"
                  + " COALESCE(SUM(pl.InvoicedAmt),0), COALESCE(SUM(pl.InvoicedQty),0) "
                  + "FROM C_ProjectLine pl "
                  + "WHERE pl.C_Project_ID=p.C_Project_ID AND pl.IsActive='Y') "
                  + "WHERE C_Project_ID=" + C_Project_ID;
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        if (no != 1)
        {
            Log.Log(LogLevel.Severe, "updateHeader project - #" + no);
        }

        /*onhate + globalqss BF 3060367*/
        if (C_ProjectPhase_ID != 0)
        {
            sql = "UPDATE C_ProjectPhase x SET "
                  + "	(PlannedAmt, CommittedAmt) = "
                  + "(SELECT "
                  + "	COALESCE(SUM(l.PlannedAmt),0), "
                  + "	COALESCE(SUM(l.CommittedAmt),0) "
                  + "FROM C_ProjectLine l "
                  + "WHERE l.C_Project_ID=x.C_Project_ID "
                  + "  AND l.C_ProjectPhase_ID=x.C_ProjectPhase_ID "
                  + "  AND l.IsActive='Y') "
                  + "WHERE x.C_Project_ID=" + C_Project_ID
                  + "  AND x.C_ProjectPhase_ID=" + C_ProjectPhase_ID;
            no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 1)
            {
                Log.Log(LogLevel.Severe, "updateHeader project phase - #" + no);
            }
        }

        if (C_ProjectTask_ID != 0)
        {
            sql = "UPDATE C_ProjectTask x SET "
                  + "	(PlannedAmt, CommittedAmt) = "
                  + "(SELECT "
                  + "	COALESCE(SUM(l.PlannedAmt),0), "
                  + "	COALESCE(SUM(l.CommittedAmt),0) "
                  + "FROM C_ProjectLine l "
                  + "WHERE l.C_ProjectPhase_ID=x.C_ProjectPhase_ID "
                  + "  AND l.C_ProjectTask_ID=x.C_ProjectTask_ID "
                  + "  AND l.IsActive='Y') "
                  + "WHERE x.C_ProjectPhase_ID=" + C_ProjectPhase_ID
                  + "  AND x.C_ProjectTask_ID=" + C_ProjectTask_ID;
            no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
            if (no != 1)
            {
                Log.Log(LogLevel.Severe, "updateHeader project task - #" + no);
            }
        }
        /*onhate + globalqss BF 3060367*/
    }

    /// <summary>
    /// Get project task (Java <c>getProjectTask()</c> returning <c>Optional&lt;I_C_ProjectTask&gt;</c>).
    /// </summary>
    /// <returns>the task row, or <see langword="null"/>.</returns>
    public X_C_ProjectTask? GetProjectTask()
    {
        projectTask = GetC_ProjectTask();
        return projectTask;
    }

    /// <summary>
    /// Get project phase (Java <c>getProjectPhase()</c> returning <c>Optional&lt;I_C_ProjectPhase&gt;</c>).
    /// </summary>
    /// <returns>the phase row, or <see langword="null"/>.</returns>
    public X_C_ProjectPhase? GetProjectPhase()
    {
        projectPhase = GetC_ProjectPhase();
        return projectPhase;
    }

    /// <summary>
    /// Get the responsible (Java <c>getReposibleId()</c>, typo preserved).
    /// </summary>
    /// <returns>the phase/task responsible, or the record's creator.</returns>
    public int GetReposibleId()
    {
        var reposibleId = CreatedBy;
        if (GetProjectPhase() is { } phase)
        {
            reposibleId = phase.Responsible_ID;
        }

        if (GetProjectTask() is { } task)
        {
            reposibleId = task.Responsible_ID;
        }

        return reposibleId;
    }

    /// <summary>
    /// Get the schedule start date.
    /// </summary>
    /// <returns>the phase/task start schedule, or the record's creation timestamp.</returns>
    public DateTime? GetDateStartSchedule()
    {
        var dateStartSchedule = Created;
        if (GetProjectPhase() is { } phase)
        {
            dateStartSchedule = phase.DateStartSchedule;
        }

        if (GetProjectTask() is { } task)
        {
            dateStartSchedule = task.DateStartSchedule;
        }

        return dateStartSchedule;
    }

    /// <summary>
    /// Get the schedule finish date.
    /// </summary>
    /// <returns>the phase/task finish schedule, or <see langword="null"/>.</returns>
    public DateTime? GetDateFinishSchedule()
    {
        DateTime? dateFinishSchedule = null;
        if (GetProjectPhase() is { } phase)
        {
            dateFinishSchedule = phase.DateFinishSchedule;
        }

        if (GetProjectTask() is { } task)
        {
            dateFinishSchedule = task.DateFinishSchedule;
        }

        return dateFinishSchedule;
    }

    /// <summary>
    /// Get the deadline.
    /// </summary>
    /// <returns>the phase/task deadline, or <see langword="null"/>.</returns>
    public DateTime? GetDateDeadline()
    {
        DateTime? dateDeadline = null;
        if (GetProjectPhase() is { } phase)
        {
            dateDeadline = phase.DateDeadline;
        }

        if (GetProjectTask() is { } task)
        {
            dateDeadline = task.DateDeadline;
        }

        return dateDeadline;
    }

    /// <summary>
    /// Get the ordered date.
    /// </summary>
    /// <returns>the start schedule, else the record's creation timestamp.</returns>
    public DateTime? GetDateOrdered() => GetDateStartSchedule() ?? Created;

    /// <summary>
    /// Get the promised date.
    /// </summary>
    /// <returns>the finish schedule, else the deadline, else the record's creation timestamp.</returns>
    public DateTime? GetDatePromised() => GetDateFinishSchedule() ?? GetDateDeadline() ?? Created;

    /// <summary>
    /// Get the priority rule.
    /// </summary>
    /// <returns>the phase/task priority rule, else <see cref="PRIORITYRULE_Medium"/>.</returns>
    public string GetPriorityRule()
    {
        string? priorityRule = null;
        if (GetProjectPhase() is { } phase)
        {
            priorityRule = phase.PriorityRule;
        }

        if (GetProjectTask() is { } task)
        {
            priorityRule = task.PriorityRule;
        }

        return priorityRule ?? PRIORITYRULE_Medium;
    }

    /// <summary>
    /// Java generated <c>getC_ProjectTask()</c> (the <c>MProjectTask</c> model is not ported).
    /// </summary>
    /// <returns>the generated task row, or <see langword="null"/> when it does not exist.</returns>
    private X_C_ProjectTask? GetC_ProjectTask()
        => MTable.Get(GetCtx(), X_C_ProjectTask.Table_ID)!.GetPO(C_ProjectTask_ID, Get_TrxName()) as X_C_ProjectTask;

    /// <summary>
    /// Java generated <c>getC_ProjectPhase()</c> (the <c>MProjectPhase</c> model is not ported).
    /// </summary>
    /// <returns>the generated phase row, or <see langword="null"/> when it does not exist.</returns>
    private X_C_ProjectPhase? GetC_ProjectPhase()
        => MTable.Get(GetCtx(), X_C_ProjectPhase.Table_ID)!.GetPO(C_ProjectPhase_ID, Get_TrxName()) as X_C_ProjectPhase;
}

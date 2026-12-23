using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Phase Model.
/// Line-for-line port of <c>org.compiere.model.MProjectPhase</c> (349 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>AtomicInteger</c> -&gt; a plain local (no concurrency in the Java bodies); <c>java.util.stream</c> pipelines are
/// written as plain loops with the same order of effects; <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>;
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>.</para>
/// <para><b>Generated-base substitutions</b>: the generated <see cref="X_C_ProjectPhase"/> exposes <c>C_Phase_ID</c>,
/// <c>C_Project_ID</c> and <c>C_ProjectPhase_ID</c> as getter-only properties, so Java's generated setters for those
/// columns are written through the instance <see cref="PO.Set_Value(string, object?)"/> (the same value Java's
/// generated setter stores). Flags are the <c>"Y"</c>/<c>"N"</c> strings; Java's generated boolean setters
/// (<c>setIsMilestone</c>, <c>setIsCommitCeiling</c>, <c>setIsComplete</c>) are translated to that form, and the
/// generated boolean getter <c>isMilestone()</c> is the comparison <c>IsMilestone == "Y"</c>.</para>
/// <para><b>Absent dependencies — documented substitutions:</b></para>
/// <list type="bullet">
/// <item><description><c>MProjectTask</c> is not ported. Java's <c>getTasks()</c> returns
/// <c>List&lt;MProjectTask&gt;</c>; the port returns the generated <see cref="X_C_ProjectTask"/> rows from the same
/// table, where clause and order. <c>copyTasksFrom(MProjectPhase)</c> creates those rows with
/// <see cref="PO.CopyValues(PO, PO)"/>, and <c>copyTasksFrom(MProjectTypePhase)</c> applies the field mapping of
/// Java's <c>MProjectTask(MProjectPhase, MProjectTypeTask)</c> copy constructor inline.</description></item>
/// <item><description><c>MProjectTypePhase</c>/<c>MProjectTypeTask</c> are ported, so the copy constructors keep their
/// Java parameter types. Java's generated navigation getter <c>getC_Phase()</c> returns <c>I_C_Phase</c>; the generated
/// interfaces are not implemented by the generated row classes, so <see cref="GetC_Phase"/> returns the ported
/// <see cref="MProjectTypePhase"/> for the same row. The same applies to <c>getC_Project()</c> -&gt;
/// <see cref="GetC_Project"/>, which returns the ported <c>MProject</c> document model.</description></item>
/// <item><description><c>MProjectTask.copyLinesFrom(fromTask)</c> is not ported (it belongs to the absent
/// <c>MProjectTask</c>), so Java's <c>countLine</c> accumulator is kept but stays zero and the method keeps Java's
/// <c>count + countLine</c> return shape (the same convention the ported <c>MProject.copyPhasesFrom</c> documents for
/// its omitted task/line sub-copies).</description></item>
/// <item><description>Java's <c>PO.copyValues(from, to, from.getAD_Client_ID(), from.getAD_Org_ID())</c> -&gt;
/// <see cref="PO.CopyValues(PO, PO)"/> followed by <see cref="PO.SetClientOrg(int, int)"/>; the ported
/// <c>CopyValues</c> has no client/organization overload. The copy targets are other records, so the read-only
/// columns are written with the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (Java's
/// <c>copyValues</c> writes with <c>set_ValueNoCheck</c>).</description></item>
/// </list>
/// <para><b>Gaps</b>: <c>createRequest()</c> is kept with Java's guard and call site, but cannot create requests:
/// <c>MStandardRequestType</c>/<c>MStandardRequest</c> (and the <c>R_StandardRequest</c> row class) are not ported, so
/// no request is built, linked or saved; the gap is logged where Java would delegate. The separately staged
/// <c>MStandardRequestType</c> port (same namespace, with <c>createStandardRequest(PO)</c>) can be wired in exactly as
/// Java does once it is integrated. <c>getC_Project()</c>'s
/// <c>MProject</c> instance is constructed directly (the ported <c>MTable.GetPO</c> could only resolve it through a
/// generic row); that is the same table/constructor Java's generated getter uses.</para>
/// <para><b>Rebase note</b>: <c>MProject</c> currently returns the generated <see cref="X_C_ProjectPhase"/> rows from
/// <c>GetPhases</c> and documents that the <c>copyTasksFrom</c>/<c>copyLinesFrom</c> sub-copies are omitted because this
/// model is missing. With this model ported those members can be rebased onto <see cref="MProjectPhase"/>; the
/// persisted columns do not change. The already compiled <c>MProject</c> was not edited by this port.</para>
/// <para>Omitted Java member: <c>serialVersionUID</c> (no Java serialization in the port).</para>
/// </remarks>
public class MProjectPhase : X_C_ProjectPhase
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProjectPhase));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectPhase_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectPhase(IDictionary<string, object?> ctx, int C_ProjectPhase_ID, string? trxName)
        : base(ctx, C_ProjectPhase_ID, trxName)
    {
        if (C_ProjectPhase_ID == 0)
        {
            //	setC_ProjectPhase_ID (0);	//	PK
            //	setC_Project_ID (0);		//	Parent
            //	setC_Phase_ID (0);			//	FK
            CommittedAmt = 0m; //	setCommittedAmt (Env.ZERO)
            IsCommitCeiling = "N"; //	setIsCommitCeiling (false)
            IsComplete = "N"; //	setIsComplete (false)
            SeqNo = 0; //	setSeqNo (0)
            //	setName (null);
            Qty = 0m; //	setQty (Env.ZERO)
        }
    }	//	MProjectPhase

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectPhase(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MProjectPhase

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="project">parent.</param>
    public MProjectPhase(MProject project)
        : this(project.GetCtx(), 0, project.Get_TrxName())
    {
        SetClientOrg(project);
        Set_Value(COLUMNNAME_C_Project_ID, project.C_Project_ID); //	getter-only in the generated base
    }	//	MProjectPhase

    /// <summary>
    /// Copy Constructor.
    /// </summary>
    /// <param name="project">parent.</param>
    /// <param name="phase">copy.</param>
    public MProjectPhase(MProject project, MProjectTypePhase phase)
        : this(project)
    {
        //
        Set_Value(COLUMNNAME_C_Phase_ID, phase.C_Phase_ID); //	FK (getter-only in the generated base)
        Name = phase.Name;
        SeqNo = phase.SeqNo;
        Description = phase.Description;
        Help = phase.Help;
        PriorityRule = phase.PriorityRule;
        IsMilestone = phase.IsMilestone == "Y" ? "Y" : "N"; //	setIsMilestone (phase.isMilestone())
        DurationUnit = phase.DurationUnit;
        DurationEstimated = phase.DurationEstimated;
        if (phase.M_Product_ID > 0)
        {
            M_Product_ID = phase.M_Product_ID;
        }

        if (phase.PP_Product_BOM_ID > 0)
        {
            PP_Product_BOM_ID = phase.PP_Product_BOM_ID;
        }

        if (phase.AD_Workflow_ID > 0)
        {
            AD_Workflow_ID = phase.AD_Workflow_ID;
        }

        if (project.C_Campaign_ID > 0)
        {
            C_Campaign_ID = project.C_Campaign_ID;
        }

        if (project.C_Activity_ID > 0)
        {
            C_Activity_ID = project.C_Activity_ID;
        }

        if (project.C_SalesRegion_ID > 0)
        {
            C_SalesRegion_ID = project.C_SalesRegion_ID;
        }

        if (project.AD_OrgTrx_ID > 0)
        {
            AD_OrgTrx_ID = project.AD_OrgTrx_ID;
        }

        if (project.User1_ID > 0)
        {
            User1_ID = project.User1_ID;
        }

        if (project.User2_ID > 0)
        {
            User2_ID = project.User2_ID;
        }

        if (project.User3_ID > 0)
        {
            User3_ID = project.User3_ID;
        }

        if (project.User4_ID > 0)
        {
            User4_ID = project.User4_ID;
        }

        Qty = phase.StandardQty;
    }	//	MProjectPhase

    /// <summary>
    /// Get the project (Java generated <c>getC_Project()</c>).
    /// </summary>
    /// <returns>the project row loaded for <c>C_Project_ID</c>.</returns>
    public MProject GetC_Project() => new(GetCtx(), C_Project_ID, Get_TrxName());

    /// <summary>
    /// Get the project type phase (Java generated <c>getC_Phase()</c>, typed <c>I_C_Phase</c> in Java).
    /// </summary>
    /// <returns>the ported type-phase model for <c>C_Phase_ID</c>.</returns>
    public MProjectTypePhase GetC_Phase() => new(GetCtx(), C_Phase_ID, Get_TrxName());

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        // set date dead line if is empty
        if (DateDeadline is null)
        {
            var projectStartDate = GetC_Project().DateStart;
            if (projectStartDate is { } startDate && DurationUnit is not null)
            {
                var deadLine = TimeUtil.AddDuration(startDate, DurationUnit, DurationEstimated ?? 0m);
                DateDeadline = deadLine;
            }
        }

        // Set Date finish Schedule if is empty using date dead line
        if (DateFinishSchedule is null && DateDeadline is not null)
        {
            DateFinishSchedule = DateDeadline;
        }

        return true;
    }	//	beforeSave

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>true.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //Create Request
        if (newRecord)
        {
            CreateRequest();
        }

        return true;
    }

    /// <summary>
    /// Create Request Project.
    /// </summary>
    /// <remarks><c>MStandardRequestType.createStandardRequest(this)</c> and the created <c>MRequest</c> rows cannot be
    /// built here: <c>MStandardRequestType</c>/<c>MStandardRequest</c> (and the <c>R_StandardRequest</c> row class) are
    /// not ported. The Java guard is evaluated unchanged and the gap is logged.</remarks>
    public void CreateRequest()
    {
        if (C_Phase_ID > 0 && GetC_Phase().R_StandardRequestType_ID > 0)
        {
            s_log.Warning("MStandardRequestType is not ported - no request created for C_ProjectPhase_ID="
                          + C_ProjectPhase_ID);
        }
    }

    /// <summary>
    /// Get Project Phase Tasks.
    /// </summary>
    /// <returns>Array of tasks (the generated <see cref="X_C_ProjectTask"/> rows; <c>MProjectTask</c> is not
    /// ported).</returns>
    public List<X_C_ProjectTask> GetTasks()
    {
        return new Query(GetCtx(), X_C_ProjectTask.Table_Name, COLUMNNAME_C_ProjectPhase_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetParameters(C_ProjectPhase_ID)
            .SetOrderBy(COLUMNNAME_SeqNo)
            .List<X_C_ProjectTask>();
    }	//	getTasks

    /// <summary>
    /// Copy Lines from other Phase.
    /// BF 3067850 - monhate
    /// </summary>
    /// <param name="fromPhase">from phase.</param>
    /// <returns>number of tasks copied.</returns>
    public int CopyLinesFrom(MProjectPhase fromPhase)
    {
        if (fromPhase is null)
        {
            return 0;
        }

        var count = 0;
        var fromProjectLines = fromPhase.GetLines();
        foreach (var fromProjectLine in fromProjectLines)
        {
            if (fromProjectLine.C_ProjectTask_ID > 0)
            {
                continue;
            }

            var toProjectline = new MProjectLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(fromProjectLine, toProjectline);
            toProjectline.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            toProjectline.Set_ValueOfColumn(COLUMNNAME_C_Project_ID, C_Project_ID); //	getter-only in the generated base
            toProjectline.Set_ValueOfColumn(COLUMNNAME_C_ProjectPhase_ID, C_ProjectPhase_ID); //	getter-only
            toProjectline.SaveEx();
            count++;
        }

        if (fromProjectLines.Count != count)
        {
            s_log.Warning("Count difference - ProjectLine=" + fromProjectLines.Count + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>
    /// Copy Tasks from other Phase.
    /// BF 3067850 - monhate
    /// </summary>
    /// <param name="fromProjectPhase">from phase.</param>
    /// <returns>number of tasks copied.</returns>
    /// <remarks>Java sums the task count and the copied-line count; <c>MProjectTask.copyLinesFrom</c> is not ported
    /// (<c>MProjectTask</c> is absent), so the second counter stays zero.</remarks>
    public int CopyTasksFrom(MProjectPhase fromProjectPhase)
    {
        if (fromProjectPhase is null)
        {
            return 0;
        }

        var count = 0;
        var countLine = 0;
        var toProjectTasks = GetTasks();
        var fromProjectTasks = fromProjectPhase.GetTasks();
        foreach (var fromProjectTask in fromProjectTasks)
        {
            var exists = toProjectTasks.Any(taskTo => taskTo.C_Task_ID == fromProjectTask.C_Task_ID);
            if (exists)
            {
                s_log.Info("Task already exists here, ignored - " + fromProjectTask);
            }
            else
            {
                var toProjectTask = new X_C_ProjectTask(GetCtx(), 0, Get_TrxName());
                PO.CopyValues(fromProjectTask, toProjectTask);
                toProjectTask.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
                toProjectTask.Set_ValueOfColumn(COLUMNNAME_C_ProjectPhase_ID, C_ProjectPhase_ID); //	getter-only
                toProjectTask.Set_ValueOfColumn(X_C_ProjectTask.COLUMNNAME_C_Task_ID, fromProjectTask.C_Task_ID);
                toProjectTask.ProjInvoiceRule = ProjInvoiceRule;
                toProjectTask.SaveEx();
                count++;
                //	countLine += toProjectTask.copyLinesFrom(fromProjectTask);	//	MProjectTask not ported
            }
        }

        if (fromProjectTasks.Count != count)
        {
            s_log.Warning("Count difference - ProjectPhase=" + fromProjectTasks.Count + " <> Saved=" + count);
        }

        return count + countLine;
    }	//	copyTasksFrom

    /// <summary>
    /// Copy Tasks from other Phase.
    /// </summary>
    /// <param name="fromProjectPhase">from phase.</param>
    /// <returns>number of tasks copied.</returns>
    /// <remarks>The Java copy constructor <c>MProjectTask(MProjectPhase, MProjectTypeTask)</c> is reproduced inline
    /// because <c>MProjectTask</c> is not ported; the field mapping and order are Java's.</remarks>
    public int CopyTasksFrom(MProjectTypePhase fromProjectPhase)
    {
        if (fromProjectPhase is null)
        {
            return 0;
        }

        var count = 0;
        //	Copy Type Tasks
        var fromProjectTasks = fromProjectPhase.GetTasks();
        foreach (var fromProjectTask in fromProjectTasks)
        {
            var toProjectTask = new X_C_ProjectTask(GetCtx(), 0, Get_TrxName());
            //	Java MProjectTask(MProjectPhase phase) parent constructor
            toProjectTask.SetClientOrg(this);
            toProjectTask.Set_ValueOfColumn(COLUMNNAME_C_ProjectPhase_ID, C_ProjectPhase_ID); //	getter-only
            //
            //	Java MProjectTask(MProjectPhase phase, MProjectTypeTask task) copy constructor
            toProjectTask.Set_ValueOfColumn(X_C_ProjectTask.COLUMNNAME_C_Task_ID, fromProjectTask.C_Task_ID); //	FK
            toProjectTask.SeqNo = fromProjectTask.SeqNo;
            toProjectTask.Name = fromProjectTask.Name;
            toProjectTask.Description = fromProjectTask.Description;
            toProjectTask.Help = fromProjectTask.Help;
            if (fromProjectTask.M_Product_ID > 0)
            {
                toProjectTask.M_Product_ID = fromProjectTask.M_Product_ID;
            }

            if (fromProjectTask.PP_Product_BOM_ID > 0)
            {
                toProjectTask.PP_Product_BOM_ID = fromProjectTask.PP_Product_BOM_ID;
            }

            if (fromProjectTask.AD_Workflow_ID > 0)
            {
                toProjectTask.AD_Workflow_ID = fromProjectTask.AD_Workflow_ID;
            }

            if (C_Campaign_ID > 0)
            {
                toProjectTask.C_Campaign_ID = C_Campaign_ID;
            }

            if (C_Activity_ID > 0)
            {
                toProjectTask.C_Activity_ID = C_Activity_ID;
            }

            if (C_SalesRegion_ID > 0)
            {
                toProjectTask.C_SalesRegion_ID = C_SalesRegion_ID;
            }

            if (AD_OrgTrx_ID > 0)
            {
                toProjectTask.AD_OrgTrx_ID = AD_OrgTrx_ID;
            }

            if (User1_ID > 0)
            {
                toProjectTask.User1_ID = User1_ID;
            }

            if (User2_ID > 0)
            {
                toProjectTask.User2_ID = User2_ID;
            }

            if (User3_ID > 0)
            {
                toProjectTask.User3_ID = User3_ID;
            }

            if (User4_ID > 0)
            {
                toProjectTask.User4_ID = User4_ID;
            }

            toProjectTask.PriorityRule = fromProjectTask.PriorityRule;
            toProjectTask.IsMilestone = fromProjectTask.IsMilestone == "Y" ? "Y" : "N";
            toProjectTask.IsIndefinite = fromProjectTask.IsIndefinite == "Y" ? "Y" : "N";
            toProjectTask.IsRecurrent = fromProjectTask.IsRecurrent == "Y" ? "Y" : "N";
            toProjectTask.FrequencyType = fromProjectTask.FrequencyType;
            toProjectTask.Frequency = fromProjectTask.Frequency;
            toProjectTask.RunsMax = fromProjectTask.RunsMax;
            toProjectTask.DurationUnit = fromProjectTask.DurationUnit;
            toProjectTask.DurationEstimated = fromProjectTask.DurationEstimated;
            toProjectTask.Qty = fromProjectTask.StandardQty;
            //
            toProjectTask.Set_ValueOfColumn(COLUMNNAME_C_ProjectPhase_ID, C_ProjectPhase_ID); //	getter-only
            toProjectTask.ProjInvoiceRule = ProjInvoiceRule;
            toProjectTask.SaveEx();
            count++;
        }

        s_log.Fine("#" + count + " - " + fromProjectPhase);
        if (fromProjectTasks.Count != count)
        {
            s_log.Log(LogLevel.Severe, "Count difference - TypePhase=" + fromProjectTasks.Count + " <> Saved=" + count);
        }

        return count;
    }	//	copyTasksFrom

    /// <summary>
    /// Get Project Lines.
    /// BF 3067850 - monhate
    /// </summary>
    /// <returns>Array of lines.</returns>
    public List<MProjectLine> GetLines()
    {
        const string whereClause = "C_Project_ID=? and C_ProjectPhase_ID=?";
        return new Query(GetCtx(), X_C_ProjectLine.Table_Name, whereClause, Get_TrxName())
            .SetClient_ID()
            .SetParameters(C_Project_ID, C_ProjectPhase_ID)
            .SetOrderBy("Line")
            .List<MProjectLine>();
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MProjectPhase[");
        sb.Append(GetID())
            .Append('-').Append(SeqNo)
            .Append('-').Append(Name)
            .Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Get Order based on Project Phase.
    /// </summary>
    /// <returns>orders that reference this phase.</returns>
    public List<MOrder> GetOrders()
    {
        var whereClause = new StringBuilder();
        whereClause.Append("EXISTS (SELECT 1 FROM C_OrderLine ol WHERE ol.C_Order_ID = C_Order.C_Order_ID AND ol.C_ProjectPhase_ID=?)");
        return new Query(GetCtx(), MOrder.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(C_ProjectPhase_ID)
            .List<MOrder>();
    }

    /// <summary>
    /// Get the business partner of the project (Java returns a boxed <c>Integer</c>).
    /// </summary>
    /// <returns>business partner id.</returns>
    public int? GetBPartnerId() => GetC_Project().C_BPartner_ID;
}	//	MProjectPhase

using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project Phase Task Model.
/// Line-for-line port of <c>org.compiere.model.MProjectTask</c> (273 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Constructor</b>: <c>setSeqNo(0)</c>/<c>setQty(Env.ZERO)</c> are the generated property setters
/// with <see cref="decimal.Zero"/> for <c>Env.ZERO</c> (not a member of the ported <see cref="Env"/>; same value). The
/// FK <c>C_ProjectPhase_ID</c> is read-only on the generated <see cref="X_C_ProjectTask"/>, so it is written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; the same applies to <c>C_Task_ID</c> in the copy
/// constructor. Java's <c>setClientOrg(phase)</c> is the ported <see cref="PO.SetClientOrg(PO)"/>.</description></item>
/// <item><description><b>Absent navigation accessors</b> (<c>getC_ProjectPhase()</c>, <c>getC_Task()</c>): the generated
/// C# rows carry only the ids, so the same records are loaded through the ported <see cref="MProjectPhase"/> and
/// <see cref="MProjectTypeTask"/> constructors (C_Task is the <see cref="MProjectTypeTask"/> table). Java's
/// <c>getC_Task().getR_StandardRequestType()</c> navigation becomes a <see cref="MStandardRequestType"/> load from the
/// same <c>R_StandardRequestType_ID</c>.</description></item>
/// <item><description><b>Flags</b>: <c>isMilestone()</c>/<c>isIndefinite()</c>/<c>isRecurrent()</c> become <c>== "Y"</c>
/// comparisons against the generated "Y"/"N" flag columns (house rule).</description></item>
/// <item><description><b><c>TimeUtil.addDuration</c></b> is the ported <see cref="TimeUtil.AddDuration(DateTime, string?, decimal)"/>;
/// the nullable <c>DurationEstimated</c> is passed as <c>(value ?? 0m)</c> so no <c>.Value</c> is taken (Java passes the
/// BigDecimal through and would NPE only if the column were null, which the <c>getDurationUnit() != null</c> guard
/// already excludes in practice).</description></item>
/// <item><description><b><c>Query.firstId</c>/<c>list</c></b>: <c>Query.list()</c> is the generic
/// <see cref="Query.List{T}"/>; Java's <c>MProjectLine[]</c> return value of <c>getLines()</c> is the ported
/// <see cref="List{T}"/> (the same adaptation the sibling <see cref="MProjectPhase.GetLines"/> uses).</description></item>
/// <item><description><b>Protected <c>PO.copyValues(PO, PO, int, int)</c></b> is not public on the ported
/// <see cref="PO"/>: the same two effects are applied in the same order - <see cref="PO.SetClientOrg(int, int)"/> then
/// <see cref="PO.CopyValues(PO, PO, bool)"/> with <c>force = true</c> (the value the Java helper passes on).</description></item>
/// <item><description><b>Logger</b>: Java uses the <c>PO.log</c> instance logger in <c>copyLinesFrom</c>; the port has no
/// instance logger, so a per-type static <see cref="CLogger"/> is used for the same log record.</description></item>
/// </list>
/// <para>No Java member was omitted (the three constructors, <c>beforeSave</c>/<c>afterSave</c>, <c>createRequest</c>,
/// <c>getLines</c>, <c>copyLinesFrom</c>, the <c>C_Project_ID</c> cache, <c>getOrders</c> and <c>toString</c> are
/// ported); <c>serialVersionUID</c> does not exist in C#.</para>
/// </remarks>
public class MProjectTask : X_C_ProjectTask
{
    /// <summary>Logger (Java <c>PO.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProjectTask));

    /// <summary>Project id cache (Java <c>private int C_Project_ID</c>).</summary>
    private int m_C_Project_ID;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_ProjectTask_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectTask(IDictionary<string, object?> ctx, int C_ProjectTask_ID, string? trxName)
        : base(ctx, C_ProjectTask_ID, trxName)
    {
        if (C_ProjectTask_ID == 0)
        {
            //	setC_ProjectTask_ID (0);	//	PK
            //	setC_ProjectPhase_ID (0);	//	Parent
            //	setC_Task_ID (0);			//	FK
            SeqNo = 0;
            //	setName (null);
            Qty = decimal.Zero;    //	Env.ZERO
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MProjectTask(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent Constructor.
    /// </summary>
    /// <param name="phase">parent phase.</param>
    public MProjectTask(MProjectPhase phase)
        : this(phase.GetCtx(), 0, phase.Get_TrxName())
    {
        SetClientOrg(phase);
        Set_ValueOfColumn(COLUMNNAME_C_ProjectPhase_ID, phase.C_ProjectPhase_ID);
    }

    /// <summary>
    /// Copy Constructor.
    /// </summary>
    /// <param name="phase">parent phase.</param>
    /// <param name="task">type copy.</param>
    public MProjectTask(MProjectPhase phase, MProjectTypeTask task)
        : this(phase)
    {
        //	FK
        Set_ValueOfColumn(COLUMNNAME_C_Task_ID, task.C_Task_ID);
        SeqNo = task.SeqNo;
        Name = task.Name;
        Description = task.Description;
        Help = task.Help;
        if (task.M_Product_ID > 0)
        {
            M_Product_ID = task.M_Product_ID;
        }
        if (task.PP_Product_BOM_ID > 0)
        {
            PP_Product_BOM_ID = task.PP_Product_BOM_ID;
        }
        if (task.AD_Workflow_ID > 0)
        {
            AD_Workflow_ID = task.AD_Workflow_ID;
        }
        if (phase.C_Campaign_ID > 0)
        {
            C_Campaign_ID = phase.C_Campaign_ID;
        }
        if (phase.C_Activity_ID > 0)
        {
            C_Activity_ID = phase.C_Activity_ID;
        }
        if (phase.C_SalesRegion_ID > 0)
        {
            C_SalesRegion_ID = phase.C_SalesRegion_ID;
        }
        if (phase.AD_OrgTrx_ID > 0)
        {
            AD_OrgTrx_ID = phase.AD_OrgTrx_ID;
        }
        if (phase.User1_ID > 0)
        {
            User1_ID = phase.User1_ID;
        }
        if (phase.User2_ID > 0)
        {
            User2_ID = phase.User2_ID;
        }
        if (phase.User3_ID > 0)
        {
            User3_ID = phase.User3_ID;
        }
        if (phase.User4_ID > 0)
        {
            User4_ID = phase.User4_ID;
        }

        PriorityRule = task.PriorityRule;
        IsMilestone = task.IsMilestone == "Y" ? "Y" : "N";              //	setIsMilestone (task.isMilestone())
        IsIndefinite = task.IsIndefinite == "Y" ? "Y" : "N";            //	setIsIndefinite (task.isIndefinite())
        IsRecurrent = task.IsRecurrent == "Y" ? "Y" : "N";              //	setIsRecurrent (task.isRecurrent())
        FrequencyType = task.FrequencyType;
        Frequency = task.Frequency;
        RunsMax = task.RunsMax;
        DurationUnit = task.DurationUnit;
        DurationEstimated = task.DurationEstimated;
        Qty = task.StandardQty;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (DateDeadline == null)
        {
            var phaseStartDate = GetC_ProjectPhase().StartDate;
            if (phaseStartDate is { } startDate && DurationUnit != null)
            {
                var deadLine = TimeUtil.AddDuration(startDate, DurationUnit, DurationEstimated ?? 0m);
                DateDeadline = deadLine;
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        //	Create Request
        if (newRecord)
        {
            CreateRequest();
        }

        return true;
    }

    /// <summary>
    /// Create Request Project.
    /// </summary>
    public void CreateRequest()
    {
        if (C_Task_ID > 0 && GetC_Task().R_StandardRequestType_ID > 0)
        {
            var standardRequestType = new MStandardRequestType(GetCtx(), GetC_Task().R_StandardRequestType_ID,
                Get_TrxName());
            var requests = standardRequestType.createStandardRequest(this);
            foreach (var request in requests)
            {
                request.C_Project_ID = GetC_Project_ID(false);
                request.C_ProjectPhase_ID = C_ProjectPhase_ID;
                request.C_ProjectTask_ID = C_ProjectTask_ID;
                request.DateStartPlan = DateStartSchedule;
                request.DateCompletePlan = DateFinishSchedule;
                request.SaveEx();
            }
        }
    }

    /// <summary>
    /// Get Project Lines (BF 3067850 - monhate).
    /// </summary>
    /// <returns>Array of lines (ported as a list).</returns>
    public List<MProjectLine> GetLines()
    {
        const string whereClause = "C_ProjectPhase_ID=? and C_ProjectTask_ID=? ";
        return new Query(GetCtx(), I_C_ProjectLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(C_ProjectPhase_ID, C_ProjectTask_ID)
            .SetOrderBy("Line")
            .List<MProjectLine>();
    }

    /// <summary>
    /// Copy Lines from other Task (BF 3067850 - monhate).
    /// </summary>
    /// <param name="fromTask">from Task.</param>
    /// <returns>number of lines copied.</returns>
    public int CopyLinesFrom(MProjectTask fromTask)
    {
        if (fromTask == null)
        {
            return 0;
        }

        var count = 0;
        //	Copy Project Lines
        var fromLines = fromTask.GetLines();
        for (var i = 0; i < fromLines.Count; i++)
        {
            var toLine = new MProjectLine(GetCtx(), 0, Get_TrxName());
            //	Java PO.copyValues(PO, PO, int AD_Client_ID, int AD_Org_ID): same two effects, same order.
            toLine.SetClientOrg(AD_Client_ID, AD_Org_ID);
            PO.CopyValues(fromLines[i], toLine, true);
            toLine.Set_ValueOfColumn(X_C_ProjectLine.COLUMNNAME_C_Project_ID, GetC_Project_ID(false));
            toLine.C_ProjectPhase_ID = C_ProjectPhase_ID;
            toLine.C_ProjectTask_ID = C_ProjectTask_ID;
            if (toLine.Save())
            {
                count++;
            }
        }

        if (fromLines.Count != count)
        {
            Log.Warning("Count difference - ProjectLine=" + fromLines.Count + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>
    /// Get Project id (cached).
    /// </summary>
    /// <param name="reQuery">re-query the phase.</param>
    /// <returns>project id.</returns>
    private int GetC_Project_ID(bool reQuery)
    {
        if (m_C_Project_ID == 0 || reQuery)
        {
            m_C_Project_ID = GetC_ProjectPhase().C_Project_ID;
        }

        return m_C_Project_ID;
    }

    /// <summary>
    /// Get Orders based on this project task.
    /// </summary>
    /// <returns>orders.</returns>
    public List<MOrder> GetOrders()
    {
        var whereClause = new StringBuilder();
        whereClause.Append(
            "EXISTS (SELECT 1 FROM C_OrderLine ol WHERE ol.C_Order_ID = C_Order.C_Order_ID AND ol.C_ProjectTask_ID=?)");
        return new Query(GetCtx(), X_C_Order.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(C_ProjectTask_ID)
            .List<MOrder>();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MProjectTask[");
        sb.Append(GetID())
            .Append("-").Append(SeqNo)
            .Append("-").Append(Name)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Substitute for Java's generated <c>getC_ProjectPhase()</c> navigation.</summary>
    /// <returns>parent phase.</returns>
    private MProjectPhase GetC_ProjectPhase() => new(GetCtx(), C_ProjectPhase_ID, Get_TrxName());

    /// <summary>Substitute for Java's generated <c>getC_Task()</c> navigation (C_Task table).</summary>
    /// <returns>task type record.</returns>
    private MProjectTypeTask GetC_Task() => new(GetCtx(), C_Task_ID, Get_TrxName());
}

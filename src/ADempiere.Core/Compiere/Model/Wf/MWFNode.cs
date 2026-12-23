using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Wf;

/// <summary>
/// Workflow Node Model.
/// Port of <c>org.compiere.wf.MWFNode</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> becomes <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>ResultSet</c> becomes <see cref="System.Data.Common.DbDataReader"/>; <c>ArrayList</c> becomes
/// <see cref="List{T}"/>; <c>Timestamp</c> becomes <see cref="DateTime"/>; <c>BigDecimal</c> becomes
/// <see cref="decimal"/>.</item>
/// <item>The reference-list constants (<c>ACTION_*</c>, <c>DYNPRIORITYUNIT_*</c>, <c>JOINELEMENT_*</c>,
/// <c>SPLITELEMENT_*</c>, <c>DOCACTION_*</c>, <c>EMAILRECIPIENT_*</c>, <c>ENTITYTYPE_UserMaintained</c>) come from
/// the Java generated <c>X_AD_WF_Node</c> / <c>I_AD_WF_Node</c>. The C# generator emits only column constants, so they
/// are declared here with their Java values and stay reachable as <c>MWFNode.ACTION_...</c>, exactly as Java code calls
/// them (the workflow activity and process ports use them too).</item>
/// <item><c>setAD_Workflow_ID</c> / <c>setAD_WF_Node_ID</c>-style parent keys are getter-only in the generated C#
/// class, so this class writes <c>AD_Workflow_ID</c> with <c>Set_ValueNoCheck</c> on this instance (the Java setter
/// does the same write).</item>
/// <item><c>setClientOrg(int, int)</c>: Java's override only delegates to <c>super</c>; the inherited
/// <see cref="PO.SetClientOrg(int, int)"/> is used unchanged.</item>
/// <item><c>getAD_Workflow()</c>: Java calls <c>super.getAD_Workflow()</c>, which returns <see langword="null"/> when
/// <c>AD_Workflow_ID</c> is 0 and otherwise loads the workflow through <c>MTable.getPO</c>. The generated C# class has
/// no navigation helper, so this port always returns a non-null <see cref="MWorkflow"/>: it uses the cache when there
/// is no transaction and loads with the transaction otherwise (the <c>ID = 0</c> case yields an empty instance instead
/// of <see langword="null"/>).</item>
/// <item><c>java.awt.Point</c>: AWT is not available, so <c>setPosition(Point)</c> is dropped and
/// <see cref="GetPosition"/> returns an <c>(int X, int Y)</c> tuple; <see cref="SetPosition(int, int)"/> keeps the
/// Java body.</item>
/// <item><c>Env.ZERO</c> is not emitted by the C# <c>Env</c> port; the equivalent <c>0m</c> is used.</item>
/// <item><c>getAttributeName()</c> overrides the generated getter in Java. C# properties are not virtual, so
/// <see cref="AttributeName"/> hides the generated property and <see cref="GetAttributeName"/> is the Java-named direct
/// call. Calls through an <c>X_AD_WF_Node</c> reference still bypass the override.</item>
/// <item><c>getName()</c>, <c>getDescription()</c> and <c>getHelp()</c> are properties in the generated class, so the
/// translated overloads become <see cref="GetName(bool)"/>, <see cref="GetDescription(bool)"/> and
/// <see cref="GetHelp(bool)"/>; <c>get_Translation</c> needs the language, which Java reads from the context.</item>
/// <item><c>serialVersionUID</c> is omitted (no Java serialization in .NET).</item>
/// <item>Dependencies on workflow classes ported in parallel: <see cref="MWorkflow"/>,
/// <see cref="MWFNodeNext"/> and <see cref="MWFNodePara"/> (this assembly, namespace
/// <c>Compiere.Model.Wf</c> or <c>Compiere.Model</c>).</item>
/// </list>
/// </remarks>
public class MWFNode : X_AD_WF_Node
{
    /// <summary>Action: wait / sleep.</summary>
    public const string ACTION_WaitSleep = "Z";

    /// <summary>Action: user choice.</summary>
    public const string ACTION_UserChoice = "C";

    /// <summary>Action: sub workflow.</summary>
    public const string ACTION_SubWorkflow = "F";

    /// <summary>Action: set variable.</summary>
    public const string ACTION_SetVariable = "V";

    /// <summary>Action: user window.</summary>
    public const string ACTION_UserWindow = "W";

    /// <summary>Action: user form.</summary>
    public const string ACTION_UserForm = "X";

    /// <summary>Action: application task.</summary>
    public const string ACTION_AppsTask = "T";

    /// <summary>Action: application report.</summary>
    public const string ACTION_AppsReport = "R";

    /// <summary>Action: application process.</summary>
    public const string ACTION_AppsProcess = "P";

    /// <summary>Action: document action.</summary>
    public const string ACTION_DocumentAction = "D";

    /// <summary>Action: e-mail.</summary>
    public const string ACTION_EMail = "M";

    /// <summary>Action: user workbench.</summary>
    public const string ACTION_UserWorkbench = "B";

    /// <summary>Action: smart view.</summary>
    public const string ACTION_SmartView = "Q";

    /// <summary>Action: smart browse.</summary>
    public const string ACTION_SmartBrowse = "S";

    /// <summary>Dynamic priority unit: minute.</summary>
    public const string DYNPRIORITYUNIT_Minute = "M";

    /// <summary>Dynamic priority unit: hour.</summary>
    public const string DYNPRIORITYUNIT_Hour = "H";

    /// <summary>Dynamic priority unit: day.</summary>
    public const string DYNPRIORITYUNIT_Day = "D";

    /// <summary>Dynamic priority unit: biweekly.</summary>
    public const string DYNPRIORITYUNIT_Biweekly = "B";

    /// <summary>Dynamic priority unit: monthly.</summary>
    public const string DYNPRIORITYUNIT_Monthly = "N";

    /// <summary>Dynamic priority unit: quarterly.</summary>
    public const string DYNPRIORITYUNIT_Quarterly = "Q";

    /// <summary>Dynamic priority unit: weekly.</summary>
    public const string DYNPRIORITYUNIT_Weekly = "W";

    /// <summary>Dynamic priority unit: yearly.</summary>
    public const string DYNPRIORITYUNIT_Yearly = "Y";

    /// <summary>Dynamic priority unit: does not repeat.</summary>
    public const string DYNPRIORITYUNIT_DoesNotRepeat = "X";

    /// <summary>Dynamic priority unit: second.</summary>
    public const string DYNPRIORITYUNIT_Secound = "S";

    /// <summary>Join element: AND.</summary>
    public const string JOINELEMENT_AND = "A";

    /// <summary>Join element: XOR.</summary>
    public const string JOINELEMENT_XOR = "X";

    /// <summary>Split element: AND.</summary>
    public const string SPLITELEMENT_AND = "A";

    /// <summary>Split element: XOR.</summary>
    public const string SPLITELEMENT_XOR = "X";

    /// <summary>Document action: complete.</summary>
    public const string DOCACTION_Complete = "CO";

    /// <summary>Document action: approve.</summary>
    public const string DOCACTION_Approve = "AP";

    /// <summary>Document action: reject.</summary>
    public const string DOCACTION_Reject = "RJ";

    /// <summary>Document action: post.</summary>
    public const string DOCACTION_Post = "PO";

    /// <summary>Document action: void.</summary>
    public const string DOCACTION_Void = "VO";

    /// <summary>Document action: close.</summary>
    public const string DOCACTION_Close = "CL";

    /// <summary>Document action: reverse - correct.</summary>
    public const string DOCACTION_Reverse_Correct = "RC";

    /// <summary>Document action: reverse - accrual.</summary>
    public const string DOCACTION_Reverse_Accrual = "RA";

    /// <summary>Document action: invalidate.</summary>
    public const string DOCACTION_Invalidate = "IN";

    /// <summary>Document action: re-activate.</summary>
    public const string DOCACTION_Re_Activate = "RE";

    /// <summary>Document action: none.</summary>
    public const string DOCACTION_None = "--";

    /// <summary>Document action: prepare.</summary>
    public const string DOCACTION_Prepare = "PR";

    /// <summary>Document action: unlock.</summary>
    public const string DOCACTION_Unlock = "XL";

    /// <summary>Document action: wait complete.</summary>
    public const string DOCACTION_WaitComplete = "WC";

    /// <summary>E-mail recipient: document owner.</summary>
    public const string EMAILRECIPIENT_DocumentOwner = "D";

    /// <summary>E-mail recipient: document business partner.</summary>
    public const string EMAILRECIPIENT_DocumentBusinessPartner = "B";

    /// <summary>E-mail recipient: workflow responsible.</summary>
    public const string EMAILRECIPIENT_WFResponsible = "R";

    /// <summary>E-mail recipient: supervisor of the document owner.</summary>
    public const string EMAILRECIPIENT_SupervisorOfDocumentOwner = "S";

    /// <summary>E-mail recipient: supervisor of the workflow responsible.</summary>
    public const string EMAILRECIPIENT_SupervisorOfWFResponsible = "Z";

    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    /// <summary>Cache of nodes by <c>AD_WF_Node_ID</c>.</summary>
    private static readonly CCache<int, MWFNode> s_cache = new(Table_Name, 50);

    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MWFNode));

    /// <summary>Next nodes (transitions), loaded on construction.</summary>
    private List<MWFNodeNext> m_next = new();

    /// <summary>Linked column.</summary>
    private MColumn? m_column = null;

    /// <summary>Process parameters.</summary>
    private MWFNodePara[]? m_paras = null;

    /// <summary>Duration base in milliseconds.</summary>
    private long m_durationBaseMS = -1;

    /// <summary>Returns the cached node, loading it when needed.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWfNodeId">AD_WF_Node_ID.</param>
    /// <returns>The node (a new, unsaved instance when the ID does not exist).</returns>
    public static MWFNode Get(IDictionary<string, object?> ctx, int adWfNodeId)
    {
        var retValue = s_cache.Get(adWfNodeId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MWFNode(ctx, adWfNodeId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adWfNodeId, retValue);
        }

        return retValue;
    }

    /// <summary>Standard constructor - saves to cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWfNodeId">AD_WF_Node_ID, or 0 for a new node.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNode(IDictionary<string, object?> ctx, int adWfNodeId, string? trxName)
        : base(ctx, adWfNodeId, trxName)
    {
        if (adWfNodeId == 0)
        {
            //	setAD_WF_Node_ID (0);
            //	setAD_Workflow_ID (0);
            //	setValue (null);
            //	setName (null);
            Action = ACTION_WaitSleep;
            Cost = 0m; // Env.ZERO
            Duration = 0;
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsCentrallyMaintained = "Y"; // true
            JoinElement = JOINELEMENT_XOR; // X
            Limit = 0;
            SplitElement = SPLITELEMENT_XOR; // X
            WaitingTime = 0;
            XPosition = 0;
            YPosition = 0;
        }

        //	Save to Cache
        if (GetID() != 0)
        {
            s_cache.Put(AD_WF_Node_ID, this);
        }
    }

    /// <summary>Parent constructor.</summary>
    /// <param name="wf">Workflow (parent).</param>
    /// <param name="value">Value.</param>
    /// <param name="name">Name.</param>
    public MWFNode(MWorkflow wf, string? value, string? name)
        : this(wf.GetCtx(), 0, wf.Get_TrxName())
    {
        SetClientOrg(wf);
        Set_ValueNoCheck(COLUMNNAME_AD_Workflow_ID, wf.AD_Workflow_ID);
        Value = value;
        Name = name;
        m_durationBaseMS = wf.GetDurationBaseSec() * 1000;
    }

    /// <summary>Load constructor - saves to cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row to load.</param>
    /// <param name="trxName">Transaction name.</param>
    public MWFNode(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
        LoadNext();
        //	Save to Cache
        s_cache.Put(GetID(), this);
    }

    //	setClientOrg(int, int) only delegates to super in Java, so the inherited method is used unchanged.

    /// <summary>Loads the next nodes.</summary>
    private void LoadNext()
    {
        m_next = new Query(GetCtx(), MWFNodeNext.Table_Name, "AD_WF_Node_ID=?", Get_TrxName())
            .SetParameters(GetID())
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MWFNodeNext.COLUMNNAME_SeqNo)
            .List<MWFNodeNext>();
        var splitAnd = SPLITELEMENT_AND.Equals(SplitElement);
        foreach (var next in m_next)
        {
            next.SetFromSplitAnd(splitAnd);
        }

        s_log.Fine("#" + m_next.Count);
    }

    /// <summary>Returns the number of next nodes.</summary>
    /// <returns>Number of next nodes.</returns>
    public int GetNextNodeCount() => m_next.Count;

    /// <summary>Returns the transitions for a client.</summary>
    /// <param name="adClientId">Client to filter for.</param>
    /// <returns>Array of next nodes.</returns>
    public MWFNodeNext[] GetTransitions(int adClientId)
    {
        var list = new List<MWFNodeNext>();
        foreach (var next in m_next)
        {
            if (next.AD_Client_ID == 0 || next.AD_Client_ID == adClientId)
            {
                list.Add(next);
            }
        }

        return [.. list];
    }

    /// <summary>Returns the name, optionally translated.</summary>
    /// <param name="translated">Whether to read the translated value.</param>
    /// <returns>Name.</returns>
    public string? GetName(bool translated)
    {
        if (translated)
        {
            return Get_Translation(COLUMNNAME_Name, Env.GetAD_Language(GetCtx()));
        }

        return Name;
    }

    /// <summary>Returns the description, optionally translated.</summary>
    /// <param name="translated">Whether to read the translated value.</param>
    /// <returns>Description.</returns>
    public string? GetDescription(bool translated)
    {
        if (translated)
        {
            return Get_Translation(COLUMNNAME_Description, Env.GetAD_Language(GetCtx()));
        }

        return Description;
    }

    /// <summary>Returns the help text, optionally translated.</summary>
    /// <param name="translated">Whether to read the translated value.</param>
    /// <returns>Help text.</returns>
    public string? GetHelp(bool translated)
    {
        if (translated)
        {
            return Get_Translation(COLUMNNAME_Help, Env.GetAD_Language(GetCtx()));
        }

        return Help;
    }

    /// <summary>Sets the position.</summary>
    /// <param name="x">X position.</param>
    /// <param name="y">Y position.</param>
    public void SetPosition(int x, int y)
    {
        XPosition = x;
        YPosition = y;
    }

    /// <summary>Returns the position as an (X, Y) pair (substitute for <c>java.awt.Point</c>).</summary>
    /// <returns>Position.</returns>
    public (int X, int Y) GetPosition() => (XPosition, YPosition);

    /// <summary>Returns action info.</summary>
    /// <returns>Info.</returns>
    public string GetActionInfo()
    {
        var action = Action;
        if (ACTION_AppsProcess.Equals(action))
        {
            return "Process:AD_Process_ID=" + AD_Process_ID;
        }

        if (ACTION_DocumentAction.Equals(action))
        {
            return "DocumentAction=" + DocAction;
        }

        if (ACTION_AppsReport.Equals(action))
        {
            return "Report:AD_Process_ID=" + AD_Process_ID;
        }

        if (ACTION_AppsTask.Equals(action))
        {
            return "Task:AD_Task_ID=" + AD_Task_ID;
        }

        if (ACTION_SetVariable.Equals(action))
        {
            return "SetVariable:AD_Column_ID=" + AD_Column_ID;
        }

        if (ACTION_SubWorkflow.Equals(action))
        {
            return "Workflow:AD_Workflow_ID=" + AD_Workflow_ID;
        }

        if (ACTION_UserChoice.Equals(action))
        {
            return "UserChoice:AD_Column_ID=" + AD_Column_ID;
        }

        /*
        else if (ACTION_UserWorkbench.equals(action))
            return "Workbench:?";*/
        if (ACTION_UserForm.Equals(action))
        {
            return "Form:AD_Form_ID=" + AD_Form_ID;
        }

        if (ACTION_SmartBrowse.Equals(action))
        {
            return "Smart:AD_Browse_ID=" + AD_Browse_ID;
        }

        if (ACTION_UserWindow.Equals(action))
        {
            return "Window:AD_Window_ID=" + AD_Window_ID;
        }

        if (ACTION_WaitSleep.Equals(action))
        {
            return "Sleep:WaitTime=" + WaitTime;
        }

        return "??";
    }

    /// <summary>Attribute name, derived from the linked column when it is empty.</summary>
    /// <remarks>
    /// Overrides the generated getter as in Java; C# properties are not virtual, so the generated property is hidden.
    /// See the type remarks.
    /// </remarks>
    public new string? AttributeName
    {
        get
        {
            if (AD_Column_ID == 0)
            {
                return base.AttributeName;
            }

            //	We have a column
            var attribute = base.AttributeName;
            if (!string.IsNullOrEmpty(attribute))
            {
                return attribute;
            }

            var column = GetColumn();
            if (column is not null)
            {
                base.AttributeName = column.GetColumnName();
            }

            return base.AttributeName;
        }

        set => base.AttributeName = value;
    }

    /// <summary>Java-named direct call for the overridden attribute name (see the type remarks).</summary>
    /// <returns>Attribute name.</returns>
    public string? GetAttributeName() => AttributeName;

    /// <summary>Returns the column if valid.</summary>
    /// <returns>Column, or <see langword="null"/>.</returns>
    public MColumn? GetColumn()
    {
        if (AD_Column_ID == 0)
        {
            return null;
        }

        m_column ??= MColumn.Get(GetCtx(), AD_Column_ID);
        return m_column;
    }

    /// <summary>Whether this is an approval step.</summary>
    /// <returns><see langword="true"/> for user approval.</returns>
    public bool IsUserApproval()
    {
        if (!ACTION_UserChoice.Equals(Action))
        {
            return false;
        }

        var column = GetColumn();
        return column is not null && "IsApproved".Equals(column.GetColumnName());
    }

    /// <summary>Whether this is a user choice step.</summary>
    /// <returns><see langword="true"/> for user choice.</returns>
    public bool IsUserChoice() => ACTION_UserChoice.Equals(Action);

    /// <summary>Whether this is a manual user step.</summary>
    /// <returns><see langword="true"/> for window / form / workbench.</returns>
    public bool IsUserManual()
        => ACTION_UserForm.Equals(Action) || ACTION_UserWindow.Equals(Action);
    /*|| ACTION_UserWorkbench.equals(getAction())*/

    /// <summary>Returns the duration in milliseconds.</summary>
    /// <returns>Duration in milliseconds.</returns>
    public long GetDurationMS()
    {
        long duration = Duration;
        if (duration == 0)
        {
            return 0;
        }

        if (m_durationBaseMS == -1)
        {
            m_durationBaseMS = GetAD_Workflow().GetDurationBaseSec() * 1000;
        }

        return duration * m_durationBaseMS;
    }

    /// <summary>Returns the duration limit in milliseconds.</summary>
    /// <returns>Duration limit in milliseconds.</returns>
    public long GetLimitMS()
    {
        long limit = Limit;
        if (limit == 0)
        {
            return 0;
        }

        if (m_durationBaseMS == -1)
        {
            m_durationBaseMS = GetAD_Workflow().GetDurationBaseSec() * 1000;
        }

        return limit * m_durationBaseMS;
    }

    /// <summary>Returns the duration calendar field (Java <c>Calendar.MINUTE</c>, etc.).</summary>
    /// <returns>Calendar field.</returns>
    public int GetDurationCalendarField() => GetAD_Workflow().GetDurationCalendarField();

    /// <summary>Calculates the dynamic priority.</summary>
    /// <param name="seconds">Seconds after creation.</param>
    /// <returns>Dynamic priority.</returns>
    public int CalculateDynamicPriority(int seconds)
    {
        if (seconds == 0 || DynPriorityUnit is null || DynPriorityChange is null)
        {
            return 0;
        }

        var dynPriorityChange = DynPriorityChange.GetValueOrDefault();
        if (decimal.Zero.CompareTo(dynPriorityChange) == 0)
        {
            return 0;
        }

        //
        var divide = decimal.Zero;
        if (DYNPRIORITYUNIT_Minute.Equals(DynPriorityUnit))
        {
            divide = new decimal(60);
        }
        else if (DYNPRIORITYUNIT_Hour.Equals(DynPriorityUnit))
        {
            divide = new decimal(3600);
        }
        else if (DYNPRIORITYUNIT_Day.Equals(DynPriorityUnit))
        {
            divide = new decimal(86400);
        }
        else
        {
            return 0;
        }

        //	Java: new BigDecimal(seconds).divide(divide, RoundingMode.DOWN) keeps the dividend scale (0) and truncates.
        var change = decimal.Truncate(seconds / divide) * dynPriorityChange;
        return (int)change;
    }

    /// <summary>Returns the parameters.</summary>
    /// <returns>Array of parameters.</returns>
    public MWFNodePara[] GetParameters()
    {
        m_paras ??= MWFNodePara.GetParameters(GetCtx(), AD_WF_Node_ID);
        return m_paras;
    }

    /// <summary>Returns the workflow.</summary>
    /// <returns>Workflow.</returns>
    /// <remarks>Deprecated in Java; use <see cref="GetAD_Workflow"/>.</remarks>
    public MWorkflow GetWorkflow() => GetAD_Workflow();

    /// <summary>Returns the workflow, using the transaction when one is set.</summary>
    /// <returns>Workflow (never <see langword="null"/> in this port; see the type remarks).</returns>
    public MWorkflow GetAD_Workflow()
    {
        if (Get_TrxName() is null)
        {
            return MWorkflow.Get(GetCtx(), AD_Workflow_ID)
                   ?? new MWorkflow(GetCtx(), AD_Workflow_ID, null);
        }

        return new MWorkflow(GetCtx(), AD_Workflow_ID, Get_TrxName());
    }

    /// <summary>Returns a string representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MWFNode[");
        sb.Append(GetID())
            .Append('-').Append(Name)
            .Append(",Action=").Append(GetActionInfo())
            .Append(']');
        return sb.ToString();
    }

    /// <summary>Returns the user string representation.</summary>
    /// <returns>Info.</returns>
    public string ToStringX()
    {
        var sb = new StringBuilder("MWFNode[");
        sb.Append(Name)
            .Append('-').Append(GetActionInfo())
            .Append(']');
        return sb.ToString();
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <returns><see langword="true"/> if the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (MWorkflow.WORKFLOWTYPE_Manufacturing.Equals(GetAD_Workflow().WorkflowType))
        {
            Action = ACTION_WaitSleep;
            return true;
        }

        var action = Action;
        if (ACTION_WaitSleep.Equals(action))
        {
            //	do nothing
        }
        else if (ACTION_AppsProcess.Equals(action) || ACTION_AppsReport.Equals(action))
        {
            if (AD_Process_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Process_ID"));
                return false;
            }
        }
        else if (ACTION_AppsTask.Equals(action))
        {
            if (AD_Task_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Task_ID"));
                return false;
            }
        }
        else if (ACTION_DocumentAction.Equals(action))
        {
            if (string.IsNullOrEmpty(DocAction))
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "DocAction"));
                return false;
            }
        }
        else if (ACTION_EMail.Equals(action))
        {
            if (R_MailText_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "R_MailText_ID"));
                return false;
            }
        }
        else if (ACTION_SetVariable.Equals(action))
        {
            if (AttributeValue is null)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AttributeValue"));
                return false;
            }
        }
        else if (ACTION_SubWorkflow.Equals(action))
        {
            if (AD_Workflow_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Workflow_ID"));
                return false;
            }
        }
        else if (ACTION_UserChoice.Equals(action))
        {
            if (AD_Column_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Column_ID"));
                return false;
            }
        }
        else if (ACTION_UserForm.Equals(action))
        {
            if (AD_Form_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Form_ID"));
                return false;
            }
        }
        else if (ACTION_SmartBrowse.Equals(action))
        {
            if (AD_Browse_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Browse_ID"));
                return false;
            }
        }
        else if (ACTION_UserWindow.Equals(action))
        {
            if (AD_Window_ID == 0)
            {
                s_log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "AD_Window_ID"));
                return false;
            }
        }
        //		else if (action.equals(ACTION_UserWorkbench))
        //		{
        //		&& getAD_Workbench_ID() == 0)
        //			log.saveError("FillMandatory", Msg.getElement(getCtx(), "AD_Workbench_ID"));
        //			return false;
        //		}

        return true;
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">Whether the record is new.</param>
    /// <param name="success">Whether the save succeeded.</param>
    /// <returns>Saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success) => success;

    /// <summary>After Delete.</summary>
    /// <param name="success">Whether the delete succeeded.</param>
    /// <returns>Deleted.</returns>
    protected override bool AfterDelete(bool success) => success;

    /// <summary>Checks whether the workflow node is valid for the given date.</summary>
    /// <param name="date">Date.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValidFromTo(DateTime date)
    {
        if (ValidFrom is DateTime validFrom && date < validFrom)
        {
            return false;
        }

        if (ValidTo is DateTime validTo && date > validTo)
        {
            return false;
        }

        return true;
    }

    /// <summary>Returns the option ID, or 0 when the action has no option.</summary>
    /// <returns>Option ID.</returns>
    public int GetOptionId()
    {
        var action = Action;
        if (action is null)
        {
            return 0;
        }

        //
        if (ACTION_UserWindow.Equals(action))
        {
            //	Window
            return AD_Window_ID;
        }

        if (ACTION_AppsProcess.Equals(action) || ACTION_AppsReport.Equals(action))
        {
            //	Process and Report
            return AD_Process_ID;
        }

        if (ACTION_UserWorkbench.Equals(action))
        {
            //	Workbench - Unsupported
            return 0;
        }

        if (ACTION_SubWorkflow.Equals(action))
        {
            //	WorkFlow
            return Workflow_ID;
        }

        if (ACTION_AppsTask.Equals(action))
        {
            //	Task
            return AD_Task_ID;
        }

        if (ACTION_UserForm.Equals(action))
        {
            //	Form
            return AD_Form_ID;
        }

        if (ACTION_SmartBrowse.Equals(action))
        {
            //	Smart Browse
            return AD_Browse_ID;
        }

        //	Return
        return 0;
    }
}
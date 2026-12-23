using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Request Model.
/// Port of <c>org.compiere.model.MRequest</c> (1,282 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage3</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage3/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The generated Java <c>X_R_Request</c> constants (<c>DUETYPE_*</c>, <c>CONFIDENTIALTYPE_*</c>,
/// <c>CONFIDENTIALTYPEENTRY_*</c>, <c>PRIORITY_*</c>, <c>PRIORITYUSER_*</c> and the <c>*_AD_Reference_ID</c> numbers)
/// are not emitted by the C# generator, so they are declared here with the Java values (same approach as
/// <c>MDocType</c>/<c>MUser</c>). <c>X_C_BP_Group.PRIORITYBASE_*</c> is declared for the same reason.</description></item>
/// <item><description><c>setConfidentialTypeEntry(String)</c> and <c>setSalesRep_ID(int)</c> are overrides in Java;
/// C# properties cannot be overridden, so the same logic is exposed as <see cref="SetConfidentialTypeEntry"/> and
/// <see cref="SetSalesRep_ID"/>, and every internal call site uses them. Java's <c>updateFromAmt</c>-style direct
/// <c>PO.set_Value</c> calls are kept for the generated read-only columns (e.g. <c>DateLastAction</c>).</description></item>
/// <item><description><c>I_C_ProjectPhase</c>/<c>I_C_ProjectTask</c> are typed as the generated
/// <see cref="X_C_ProjectPhase"/>/<see cref="X_C_ProjectTask"/> rows (same <c>C_Project_ID</c>/
/// <c>C_ProjectPhase_ID</c> getters).</description></item>
/// <item><description><c>MRequest.checkChange</c> calls the package-visible <c>PO.set_ValueNoCheck</c> on the
/// <see cref="MRequestAction"/>; C# cannot write another instance's protected setter, so the change log uses the
/// identical public helper <see cref="MRequestAction.SetChangeValue"/> and <see cref="MRequestAction.AddNullColumn"/>
/// (both added to the ported action model for that reason).</description></item>
/// <item><description><c>MRequestType</c>, <c>MRequestAction</c> and <c>MRequestUpdate</c> are now ported models, so
/// <c>getRequestType</c>/<c>getActions</c>/<c>getUpdates</c> return/use them (the Java cache call
/// <c>MRequestType.get</c> and the <c>MRequestType.getDefault</c> lookup are used as-is).</description></item>
/// </list>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><description><c>sendNotices(ArrayList, String)</c> is omitted: it needs <c>MRNoticeTemplate</c> (spin model),
/// <c>DefaultNotifier</c> and <c>QueueLoader</c>, none of which are on disk, so its three call sites in
/// <c>beforeSave</c>/<c>afterSave</c> and the <c>m_emailTo</c> notice list are omitted; the current-info reset that
/// follows them is ported with Java's condition <c>requestUpdate != null || sendInfo.size() &gt; 0</c>.
/// <c>getMailTrailer</c>/<c>getMailTag</c> are ported because they only use <c>Msg</c>/<c>PO</c>.</description></item>
/// <item><description>The <c>MChangeRequest</c> re-assignment block of <c>afterSave</c> is omitted: <c>MChangeRequest</c>
/// is not on disk and the generated <see cref="X_M_ChangeRequest"/> lacks the columns it writes
/// (<c>PP_Product_BOM_ID</c>/<c>M_ChangeNotice_ID</c>/<c>M_FixChangeNotice_ID</c>); the guard is kept with the original
/// Java body quoted in the comment.</description></item>
/// <item><description><c>MStatus.isWebCanUpdate()</c>/<c>isOpen()</c>/<c>isClosed()</c>/<c>isFinalClose()</c> and
/// <c>MUser.isIncludeOwnChanges()</c> map to the generated <c>"Y"</c>/<c>"N"</c> string flags.</description></item>
/// </list>
/// <para><c>serialVersionUID</c> and <c>p_ctx</c>'s Java <c>Env.getContextAsInt(p_ctx, "#AD_User_ID")</c> (ported as
/// <see cref="Env.GetContextAsInt"/>) are kept.</para>
/// </remarks>
public class MRequest : X_R_Request
{
    /// <summary>Request Tag Start.</summary>
    private const string TAG_START = "[Req#";

    /// <summary>Request Tag End.</summary>
    private const string TAG_END = "#ID]";

    /// <summary>Separator line.</summary>
    public const string SEPARATOR =
        "\n---------.----------.----------.----------.----------.----------\n";

    /// <summary>Due type: overdue.</summary>
    public const string DUETYPE_Overdue = "3";

    /// <summary>Due type: due.</summary>
    public const string DUETYPE_Due = "5";

    /// <summary>Due type: scheduled.</summary>
    public const string DUETYPE_Scheduled = "7";

    /// <summary>Reference id of the due type list.</summary>
    public const int DUETYPE_AD_Reference_ID = 222;

    /// <summary>Reference id of the next action list.</summary>
    public const int NEXTACTION_AD_Reference_ID = 219;

    /// <summary>Reference id of the priority list.</summary>
    public const int PRIORITY_AD_Reference_ID = 154;

    /// <summary>Reference id of the user priority list.</summary>
    public const int PRIORITYUSER_AD_Reference_ID = 154;

    /// <summary>Reference id of the confidential type list.</summary>
    public const int CONFIDENTIALTYPE_AD_Reference_ID = 340;

    /// <summary>Reference id of the confidential entry type list.</summary>
    public const int CONFIDENTIALTYPEENTRY_AD_Reference_ID = 340;

    /// <summary>Confidential type: public information.</summary>
    public const string CONFIDENTIALTYPE_PublicInformation = "A";

    /// <summary>Confidential type: partner confidential.</summary>
    public const string CONFIDENTIALTYPE_PartnerConfidential = "C";

    /// <summary>Confidential type: internal.</summary>
    public const string CONFIDENTIALTYPE_Internal = "I";

    /// <summary>Confidential type: private information.</summary>
    public const string CONFIDENTIALTYPE_PrivateInformation = "P";

    /// <summary>Confidential entry type: public information.</summary>
    public const string CONFIDENTIALTYPEENTRY_PublicInformation = "A";

    /// <summary>Confidential entry type: partner confidential.</summary>
    public const string CONFIDENTIALTYPEENTRY_PartnerConfidential = "C";

    /// <summary>Confidential entry type: internal.</summary>
    public const string CONFIDENTIALTYPEENTRY_Internal = "I";

    /// <summary>Confidential entry type: private information.</summary>
    public const string CONFIDENTIALTYPEENTRY_PrivateInformation = "P";

    /// <summary>Priority: urgent.</summary>
    public const string PRIORITY_Urgent = "1";

    /// <summary>Priority: high.</summary>
    public const string PRIORITY_High = "3";

    /// <summary>Priority: medium.</summary>
    public const string PRIORITY_Medium = "5";

    /// <summary>Priority: low.</summary>
    public const string PRIORITY_Low = "7";

    /// <summary>Priority: minor.</summary>
    public const string PRIORITY_Minor = "9";

    /// <summary>User priority: urgent.</summary>
    public const string PRIORITYUSER_Urgent = "1";

    /// <summary>User priority: high.</summary>
    public const string PRIORITYUSER_High = "3";

    /// <summary>User priority: medium.</summary>
    public const string PRIORITYUSER_Medium = "5";

    /// <summary>User priority: low.</summary>
    public const string PRIORITYUSER_Low = "7";

    /// <summary>User priority: minor.</summary>
    public const string PRIORITYUSER_Minor = "9";

    /// <summary>BP group priority base: same.</summary>
    public const string PRIORITYBASE_Same = "S";

    /// <summary>BP group priority base: lower.</summary>
    public const string PRIORITYBASE_Lower = "L";

    /// <summary>BP group priority base: higher.</summary>
    public const string PRIORITYBASE_Higher = "H";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MRequest));

    /// <summary>Get Request ID from mail text.</summary>
    /// <param name="mailText">Mail text.</param>
    /// <returns>ID if it contains request tag otherwise 0.</returns>
    public static int GetR_Request_ID(string? mailText)
    {
        if (mailText is null)
        {
            return 0;
        }

        var indexStart = mailText.IndexOf(TAG_START, StringComparison.Ordinal);
        if (indexStart == -1)
        {
            return 0;
        }

        var indexEnd = mailText.IndexOf(TAG_END, indexStart, StringComparison.Ordinal);
        if (indexEnd == -1)
        {
            return 0;
        }

        //
        indexStart += 5;
        var idString = mailText[indexStart..indexEnd];
        var rRequestId = 0;
        try
        {
            rRequestId = int.Parse(idString, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            s_log.Severe("Cannot parse " + idString);
        }

        return rRequestId;
    }	//	getR_Request_ID

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rRequestId">Request or 0 for new.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequest(IDictionary<string, object?> ctx, int rRequestId, string? trxName)
        : base(ctx, rRequestId, trxName)
    {
        if (rRequestId == 0)
        {
            DueType = DUETYPE_Due; //	setDueType (DUETYPE_Due);
            //  setSalesRep_ID (0);
            //	setDocumentNo (null);
            ConfidentialType = CONFIDENTIALTYPE_PublicInformation;	// A
            ConfidentialTypeEntry = CONFIDENTIALTYPEENTRY_PublicInformation;	// A
            Processed = "N"; //	setProcessed (false);
            Set_Value("RequestAmt", 0m); //	setRequestAmt (Env.ZERO);
            PriorityUser = PRIORITY_Low;
            //  setR_RequestType_ID (0);
            //  setSummary (null);
            IsEscalated = "N"; //	setIsEscalated (false);
            Set_Value("IsSelfService", "N"); //	setIsSelfService (false);
            IsInvoiced = "N"; //	setIsInvoiced (false);
        }
    }	//	MRequest

    /// <summary>SelfService Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="salesRepId">SalesRep.</param>
    /// <param name="rRequestTypeId">Request type.</param>
    /// <param name="summary">Summary.</param>
    /// <param name="isSelfService">Self service.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequest(IDictionary<string, object?> ctx, int salesRepId,
        int rRequestTypeId, string? summary, bool isSelfService, string? trxName)
        : this(ctx, 0, trxName)
    {
        Set_Value("SalesRep_ID", salesRepId);	//	could be 0
        Set_Value("R_RequestType_ID", rRequestTypeId);
        Summary = summary;
        Set_Value("IsSelfService", isSelfService ? "Y" : "N");
        var requestTypeRow = GetRequestType();
        if (requestTypeRow is not null)
        {
            var ct = requestTypeRow.ConfidentialType;
            if (ct is not null)
            {
                ConfidentialType = ct;
                SetConfidentialTypeEntry(ct);
            }
        }
    }	//	MRequest

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequest(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MRequest

    /// <summary>Request Type.</summary>
    private MRequestType? requestType;

    /// <summary>BPartner.</summary>
    private MBPartner? partner;

    /// <summary>User/Contact.</summary>
    private MUser? user;

    /// <summary>Changed.</summary>
    private bool changed;

    /// <summary>Set Default Request Type.</summary>
    public void SetR_RequestType_ID()
    {
        requestType = MRequestType.GetDefault(GetCtx());
        if (requestType is null)
        {
            s_log.Warning("No default found");
        }
        else
        {
            Set_Value("R_RequestType_ID", requestType.R_RequestType_ID);
        }
    }	//	setR_RequestType_ID

    /// <summary>Set Default Request Status.</summary>
    public void SetR_Status_ID()
    {
        var status = MStatus.GetDefault(GetCtx(), R_RequestType_ID);
        if (status is null)
        {
            s_log.Warning("No default found");
            if (R_Status_ID != 0)
            {
                R_Status_ID = 0;
            }
        }
        else
        {
            R_Status_ID = status.R_Status_ID;
        }
    }	//	setR_Status_ID

    /// <summary>Add To Result.</summary>
    /// <param name="result">Result.</param>
    public void AddToResult(string? result)
    {
        var oldResult = Result;
        if (result is null || result.Length == 0)
        {
            //	Nothing to add.
        }
        else if (oldResult is null || oldResult.Length == 0)
        {
            Result = result;
        }
        else
        {
            Result = oldResult + "\n-\n" + result;
        }
    }	//	addToResult

    /// <summary>Set DueType based on Date Next Action.</summary>
    public void SetDueType()
    {
        var due = DateNextAction;
        if (due is null)
        {
            return;
        }

        //
        //	Java dereferences getRequestType() here, so a missing type is a NullReferenceException.
        var overdue = TimeUtil.AddDays(due, GetRequestType()!.DueDateTolerance);
        var now = DateTime.Now;
        //
        var dueType = DUETYPE_Due;
        if (now < due)
        {
            dueType = DUETYPE_Scheduled;
        }
        else if (overdue is { } overdueDate && now > overdueDate)
        {
            dueType = DUETYPE_Overdue;
        }

        DueType = dueType; //	super.setDueType(DueType);
    }	//	setDueType

    /// <summary>Get Action History.</summary>
    /// <returns>Array of actions.</returns>
    public MRequestAction[] GetActions()
    {
        var whereClause = MRequestAction.COLUMNNAME_R_Request_ID + "=?";
        var list = new Query(GetCtx(), MRequestAction.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy("Created DESC")
            .List<MRequestAction>();
        return [.. list];
    }	//	getActions

    /// <summary>Get Updates.</summary>
    /// <param name="confidentialType">Maximum confidential type - null = all.</param>
    /// <returns>Updates.</returns>
    public MRequestUpdate[] GetUpdates(string? confidentialType)
    {
        var whereClause = MRequestUpdate.COLUMNNAME_R_Request_ID + "=?";
        var listUpdates = new Query(GetCtx(), MRequestUpdate.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy("Created DESC")
            .List<MRequestUpdate>();
        var list = new List<MRequestUpdate>();
        foreach (var ru in listUpdates)
        {
            var entryType = ru.ConfidentialTypeEntry;
            if (confidentialType is not null && entryType is not null)
            {
                //	Private only if private
                if (entryType.Equals(CONFIDENTIALTYPEENTRY_PrivateInformation)
                    && !confidentialType.Equals(CONFIDENTIALTYPEENTRY_PrivateInformation))
                {
                    continue;
                }

                //	Internal not if Customer/Public
                if (entryType.Equals(CONFIDENTIALTYPEENTRY_Internal)
                    && (confidentialType.Equals(CONFIDENTIALTYPEENTRY_PartnerConfidential)
                        || confidentialType.Equals(CONFIDENTIALTYPEENTRY_PublicInformation)))
                {
                    continue;
                }

                //	No Customer if public
                if (entryType.Equals(CONFIDENTIALTYPEENTRY_PartnerConfidential)
                    && confidentialType.Equals(CONFIDENTIALTYPEENTRY_PublicInformation))
                {
                    continue;
                }
            }

            list.Add(ru);
        }

        //
        return [.. list];
    }	//	getUpdates

    /// <summary>Get Public Updates.</summary>
    /// <returns>Public updates.</returns>
    public MRequestUpdate[] GetUpdatesPublic()
    {
        return GetUpdates(CONFIDENTIALTYPE_PublicInformation);
    }	//	getUpdatesPublic

    /// <summary>Get Customer Updates.</summary>
    /// <returns>Customer updates.</returns>
    public MRequestUpdate[] GetUpdatesCustomer()
    {
        return GetUpdates(CONFIDENTIALTYPE_PartnerConfidential);
    }	//	getUpdatesCustomer

    /// <summary>Get Internal Updates.</summary>
    /// <returns>Internal updates.</returns>
    public MRequestUpdate[] GetUpdatesInternal()
    {
        return GetUpdates(CONFIDENTIALTYPE_Internal);
    }	//	getUpdatesInternal

    /// <summary>Get Request Type.</summary>
    /// <returns>Request Type.</returns>
    public MRequestType? GetRequestType()
    {
        if (requestType is null)
        {
            var rRequestTypeId = R_RequestType_ID;
            if (rRequestTypeId == 0)
            {
                SetR_RequestType_ID();
                rRequestTypeId = R_RequestType_ID;
            }

            requestType = MRequestType.Get(GetCtx(), rRequestTypeId);
        }

        return requestType;
    }	//	getRequestType

    /// <summary>Get Request Type Text (for jsp).</summary>
    /// <returns>Request Type Text.</returns>
    public string GetRequestTypeName()
    {
        if (requestType is null)
        {
            GetRequestType();
        }

        if (requestType is null)
        {
            return "??";
        }

        return requestType.Name ?? "";
    }	//	getRequestTypeText

    /// <summary>Get Request Category.</summary>
    /// <returns>Category.</returns>
    public MRequestCategory? GetCategory()
    {
        if (R_Category_ID == 0)
        {
            return null;
        }

        return MRequestCategory.Get(GetCtx(), R_Category_ID);
    }	//	getCategory

    /// <summary>Get Request Category Name.</summary>
    /// <returns>Name.</returns>
    public string GetCategoryName()
    {
        var cat = GetCategory();
        if (cat is null)
        {
            return "";
        }

        return cat.Name ?? "";
    }	//	getCategoryName

    /// <summary>Get Request Group.</summary>
    /// <returns>Group.</returns>
    public MGroup? GetGroup()
    {
        if (R_Group_ID == 0)
        {
            return null;
        }

        return MGroup.Get(GetCtx(), R_Group_ID);
    }	//	getGroup

    /// <summary>Get Request Group Name.</summary>
    /// <returns>Name.</returns>
    public string GetGroupName()
    {
        var grp = GetGroup();
        if (grp is null)
        {
            return "";
        }

        return grp.Name ?? "";
    }	//	getGroupName

    /// <summary>Get Status.</summary>
    /// <returns>Status.</returns>
    public MStatus? GetStatus()
    {
        if (R_Status_ID == 0)
        {
            return null;
        }

        return MStatus.Get(GetCtx(), R_Status_ID);
    }	//	getStatus

    /// <summary>Get Request Status Name.</summary>
    /// <returns>Name.</returns>
    public string GetStatusName()
    {
        var sta = GetStatus();
        if (sta is null)
        {
            return "?";
        }

        return sta.Name ?? "";
    }	//	getStatusName

    /// <summary>Get Request Resolution.</summary>
    /// <returns>Resolution.</returns>
    public MResolution? GetResolution()
    {
        if (R_Resolution_ID == 0)
        {
            return null;
        }

        return MResolution.Get(GetCtx(), R_Resolution_ID);
    }	//	getResolution

    /// <summary>Get Request Resolution Name.</summary>
    /// <returns>Name.</returns>
    public string GetResolutionName()
    {
        var res = GetResolution();
        if (res is null)
        {
            return "";
        }

        return res.Name ?? "";
    }	//	getResolutionName

    /// <summary>Is Overdue.</summary>
    /// <returns>True if overdue.</returns>
    public bool IsOverdue()
    {
        return DUETYPE_Overdue.Equals(DueType);
    }	//	isOverdue

    /// <summary>Is due.</summary>
    /// <returns>True if due.</returns>
    public bool IsDue()
    {
        return DUETYPE_Due.Equals(DueType);
    }	//	isDue

    /// <summary>Get DueType Text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetDueTypeText()
    {
        return MRefList.GetListName(GetCtx(), DUETYPE_AD_Reference_ID, DueType);
    }	//	getDueTypeText

    /// <summary>Get Priority Text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetPriorityText()
    {
        return MRefList.GetListName(GetCtx(), PRIORITY_AD_Reference_ID, Priority);
    }	//	getPriorityText

    /// <summary>Get Importance Text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetPriorityUserText()
    {
        return MRefList.GetListName(GetCtx(), PRIORITYUSER_AD_Reference_ID, PriorityUser);
    }	//	getPriorityUserText

    /// <summary>Get Confidential Text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetConfidentialText()
    {
        return MRefList.GetListName(GetCtx(), CONFIDENTIALTYPE_AD_Reference_ID, ConfidentialType);
    }	//	getConfidentialText

    /// <summary>Get Confidential Entry Text (for jsp).</summary>
    /// <returns>Text.</returns>
    public string GetConfidentialEntryText()
    {
        return MRefList.GetListName(GetCtx(), CONFIDENTIALTYPEENTRY_AD_Reference_ID, ConfidentialTypeEntry);
    }	//	getConfidentialTextEntry

    /// <summary>Set Date Last Alert to today.</summary>
    public void SetDateLastAlert()
    {
        DateLastAlert = DateTime.Now; //	super.setDateLastAlert (new Timestamp(System.currentTimeMillis()));
    }	//	setDateLastAlert

    /// <summary>Get Sales Rep.</summary>
    /// <returns>Sales Rep User.</returns>
    public MUser? GetSalesRep()
    {
        if (SalesRep_ID == 0)
        {
            return null;
        }

        return MUser.Get(GetCtx(), SalesRep_ID);
    }	//	getSalesRep

    /// <summary>Get Sales Rep Name.</summary>
    /// <returns>Sales Rep User.</returns>
    public string GetSalesRepName()
    {
        var sr = GetSalesRep();
        if (sr is null)
        {
            return "n/a";
        }

        return sr.Name ?? "";
    }	//	getSalesRepName

    /// <summary>Get Name of creator.</summary>
    /// <returns>Name.</returns>
    public string? GetCreatedByName()
    {
        var createdByUser = MUser.Get(GetCtx(), CreatedBy);
        return createdByUser.Name;
    }	//	getCreatedByName

    /// <summary>Get Contact (may be not defined).</summary>
    /// <returns>Sales Rep User.</returns>
    public MUser? GetUser()
    {
        if (AD_User_ID == 0)
        {
            return null;
        }

        if (user is not null && user.AD_User_ID != AD_User_ID)
        {
            user = null;
        }

        if (user is null)
        {
            user = new MUser(GetCtx(), AD_User_ID, Get_TrxName());
        }

        return user;
    }	//	getUser

    /// <summary>Get BPartner (may be not defined).</summary>
    /// <returns>Sales Rep User.</returns>
    public MBPartner? GetBPartner()
    {
        if (C_BPartner_ID == 0)
        {
            return null;
        }

        if (partner is not null && partner.C_BPartner_ID != C_BPartner_ID)
        {
            partner = null;
        }

        if (partner is null)
        {
            partner = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        }

        return partner;
    }	//	getBPartner

    /// <summary>Web Can Update Request.</summary>
    /// <returns>True if Web can update.</returns>
    public bool IsWebCanUpdate()
    {
        if (Processed == "Y")
        {
            return false;
        }

        if (R_Status_ID == 0)
        {
            SetR_Status_ID();
        }

        if (R_Status_ID == 0)
        {
            return false;
        }

        var status = MStatus.Get(GetCtx(), R_Status_ID);
        if (status is null)
        {
            return false;
        }

        return status.IsWebCanUpdate == "Y";
    }	//	isWebCanUpdate

    /// <summary>Set Priority.</summary>
    private void SetPriority()
    {
        if (PriorityUser is null)
        {
            PriorityUser = PRIORITYUSER_Low;
        }

        //
        var bPartner = GetBPartner();
        if (bPartner is not null)
        {
            var bpg = MBPGroup.Get(GetCtx(), bPartner.C_BP_Group_ID);
            var prioBase = bpg.PriorityBase;
            if (prioBase is not null && !PRIORITYBASE_Same.Equals(prioBase))
            {
                var currentPriorityUser = PriorityUser;
                if (currentPriorityUser is not null)
                {
                    var targetPrio = (int)currentPriorityUser[0];
                    if (PRIORITYBASE_Lower.Equals(prioBase))
                    {
                        targetPrio += 2;
                    }
                    else
                    {
                        targetPrio -= 2;
                    }

                    if (targetPrio < PRIORITY_High[0])	//	1
                    {
                        targetPrio = PRIORITY_High[0];
                    }

                    if (targetPrio > PRIORITY_Low[0])	//	9
                    {
                        targetPrio = PRIORITY_Low[0];
                    }

                    var currentPriority = Priority;
                    if (currentPriority is null)
                    {
                        Set_Value("Priority", ((char)targetPrio).ToString());
                    }
                    else	//	previous priority
                    {
                        if (targetPrio < currentPriority[0])
                        {
                            Set_Value("Priority", ((char)targetPrio).ToString());
                        }
                    }
                }
            }
        }

        //	Same if nothing else
        if (Priority is null)
        {
            Set_Value("Priority", PriorityUser);
        }
    }	//	setPriority

    /// <summary>Set Confidential Type Entry.</summary>
    /// <remarks>Java overrides the generated setter; C# properties cannot be overridden, so the logic lives here and
    /// every call site uses this method.</remarks>
    /// <param name="confidentialTypeEntry">Confidentiality.</param>
    public void SetConfidentialTypeEntry(string? confidentialTypeEntry)
    {
        if (confidentialTypeEntry is null)
        {
            confidentialTypeEntry = ConfidentialType;
        }

        //
        if (CONFIDENTIALTYPE_Internal.Equals(ConfidentialType))
        {
            Set_Value("ConfidentialTypeEntry", CONFIDENTIALTYPE_Internal);
        }
        else if (CONFIDENTIALTYPE_PrivateInformation.Equals(ConfidentialType))
        {
            if (CONFIDENTIALTYPE_Internal.Equals(confidentialTypeEntry)
                || CONFIDENTIALTYPE_PrivateInformation.Equals(confidentialTypeEntry))
            {
                Set_Value("ConfidentialTypeEntry", confidentialTypeEntry);
            }
            else
            {
                Set_Value("ConfidentialTypeEntry", CONFIDENTIALTYPE_PrivateInformation);
            }
        }
        else if (CONFIDENTIALTYPE_PartnerConfidential.Equals(ConfidentialType))
        {
            if (CONFIDENTIALTYPE_Internal.Equals(confidentialTypeEntry)
                || CONFIDENTIALTYPE_PrivateInformation.Equals(confidentialTypeEntry)
                || CONFIDENTIALTYPE_PartnerConfidential.Equals(confidentialTypeEntry))
            {
                Set_Value("ConfidentialTypeEntry", confidentialTypeEntry);
            }
            else
            {
                Set_Value("ConfidentialTypeEntry", CONFIDENTIALTYPE_PartnerConfidential);
            }
        }
        else if (CONFIDENTIALTYPE_PublicInformation.Equals(ConfidentialType))
        {
            Set_Value("ConfidentialTypeEntry", confidentialTypeEntry);
        }
    }	//	setConfidentialTypeEntry

    /// <summary>Web Update.</summary>
    /// <param name="result">Result.</param>
    /// <returns>True if updated.</returns>
    public bool WebUpdate(string? result)
    {
        //	Java dereferences the status here, so a missing status is a NullReferenceException.
        var status = MStatus.Get(GetCtx(), R_Status_ID)!;
        if (status.IsWebCanUpdate != "Y")
        {
            return false;
        }

        if (status.Update_Status_ID > 0)
        {
            R_Status_ID = status.Update_Status_ID;
        }

        Result = result;
        return true;
    }	//	webUpdate

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRequest[");
        sb.Append(GetID()).Append('-').Append(DocumentNo).Append('-').Append(Summary).Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>Create PDF.</summary>
    /// <returns>PDF or null.</returns>
    /// <remarks>Java's body is commented out (globalqss: bug [ 1688794 ] System is generating lots of temp files) and
    /// returns <see langword="null"/>.</remarks>
    public string? CreatePDF()
    {
        return null;
    }	//	getPDF

    /// <summary>Create PDF file.</summary>
    /// <param name="file">Output file.</param>
    /// <returns>File if success.</returns>
    public string? CreatePDF(string? file)
    {
        _ = file;
        return null; //	ReportEngine is commented out in Java as well.
    }	//	createPDF

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord || Is_ValueChanged("R_RequestType_ID"))
        {
            var requestTypeRow = GetRequestType();
            if (requestTypeRow is not null)
            {
                if ((IsInvoiced == "Y") != (requestTypeRow.IsInvoiced == "Y"))
                {
                    IsInvoiced = requestTypeRow.IsInvoiced;
                }

                if (DateNextAction is null && requestTypeRow.AutoDueDateDays > 0)
                {
                    DateNextAction = TimeUtil.AddDays(DateTime.Now, requestTypeRow.AutoDueDateDays);
                }
            }

            //	Is Status Valid
            if (R_Status_ID != 0)
            {
                var status = MStatus.Get(GetCtx(), R_Status_ID);
                var requestTypeRow2 = GetRequestType();
                if (status is not null && requestTypeRow2 is not null
                    && status.R_StatusCategory_ID != requestTypeRow2.R_StatusCategory_ID)
                {
                    SetR_Status_ID();	//	set to default
                }
            }
        }

        if (IsInvoiced == "Y")
        {
            if (Result is not null)
            {
                var maybeQuantityToInvoice = QtyInvoiced;
                if (maybeQuantityToInvoice is not null && maybeQuantityToInvoice == 0m)
                {
                    throw new AdempiereException("@R_Request_ID@ @IsInvoiced@ @And@ @QtyInvoiced@ @NotFound@");
                }
            }
        }

        //	Request Status
        if (R_Status_ID == 0)
        {
            SetR_Status_ID();
        }

        //	Validate/Update Due Type
        SetDueType();
        var statusRow = MStatus.Get(GetCtx(), R_Status_ID);
        //	Close/Open
        if (statusRow is not null)
        {
            if (statusRow.IsOpen == "Y")
            {
                if (StartDate is null)
                {
                    StartDate = DateTime.Now;
                }

                if (CloseDate is not null)
                {
                    CloseDate = null;
                }
            }

            if (statusRow.IsClosed == "Y"
                && CloseDate is null)
            {
                CloseDate = DateTime.Now;
            }

            if (statusRow.IsFinalClose == "Y")
            {
                Processed = "Y";
            }
        }

        //	Confidential Info
        if (ConfidentialType is null)
        {
            var requestTypeRow = GetRequestType();
            if (requestTypeRow is not null)
            {
                var ct = requestTypeRow.ConfidentialType;
                if (ct is not null)
                {
                    ConfidentialType = ct;
                }
            }

            if (ConfidentialType is null)
            {
                ConfidentialType = CONFIDENTIALTYPEENTRY_PublicInformation;
            }
        }

        if (ConfidentialTypeEntry is null)
        {
            SetConfidentialTypeEntry(ConfidentialType);
        }
        else
        {
            SetConfidentialTypeEntry(ConfidentialTypeEntry);
        }

        //	Importance / Priority
        SetPriority();

        if (C_ProjectPhase_ID > 0)
        {
            var projectPhase = new X_C_ProjectPhase(GetCtx(), C_ProjectPhase_ID, Get_TrxName());
            if (projectPhase is not null && C_Project_ID <= 0)
            {
                C_Project_ID = projectPhase.C_Project_ID;
            }
        }

        if (C_ProjectTask_ID > 0)
        {
            var projectTask = new X_C_ProjectTask(GetCtx(), C_ProjectTask_ID, Get_TrxName());
            if (projectTask is not null && C_ProjectPhase_ID <= 0)
            {
                C_ProjectPhase_ID = projectTask.C_ProjectPhase_ID;
            }
        }

        //	New
        if (newRecord)
        {
            return true;
        }

        //	Change Log
        changed = false;
        var sendInfo = new List<string>();
        var requestAction = new MRequestAction(this, false);
        //
        if (CheckChange(requestAction, "R_RequestType_ID"))
        {
            sendInfo.Add("R_RequestType_ID");
        }

        if (CheckChange(requestAction, "R_Group_ID"))
        {
            sendInfo.Add("R_Group_ID");
        }

        if (CheckChange(requestAction, "R_Category_ID"))
        {
            sendInfo.Add("R_Category_ID");
        }

        if (CheckChange(requestAction, "R_Status_ID"))
        {
            sendInfo.Add("R_Status_ID");
        }

        if (CheckChange(requestAction, "R_Resolution_ID"))
        {
            sendInfo.Add("R_Resolution_ID");
        }

        //
        if (CheckChange(requestAction, "SalesRep_ID"))
        {
            //	Sender
            var adUserId = Env.GetContextAsInt(p_ctx, Env.AD_USER_ID);
            if (adUserId == 0)
            {
                adUserId = UpdatedBy;
            }

            //	Old
            var oldValue = Get_ValueOld("SalesRep_ID");
            var oldSalesRepId = 0;
            if (oldValue is int oldId)
            {
                oldSalesRepId = oldId;
            }

            if (oldSalesRepId != 0)
            {
                //  RequestActionTransfer - Request {0} was transfered by {1} from {2} to {3}
                object?[] args =
                [
                    DocumentNo,
                    MUser.GetNameOfUser(adUserId),
                    MUser.GetNameOfUser(oldSalesRepId),
                    MUser.GetNameOfUser(SalesRep_ID)
                ];
                var msg = Msg.GetMsg(GetCtx(), "RequestActionTransfer", args);
                AddToResult(msg);
                sendInfo.Add("SalesRep_ID");
            }
        }

        CheckChange(requestAction, "AD_Role_ID");
        //
        CheckChange(requestAction, "Priority");
        if (CheckChange(requestAction, "PriorityUser"))
        {
            sendInfo.Add("PriorityUser");
        }

        if (CheckChange(requestAction, "IsEscalated"))
        {
            sendInfo.Add("IsEscalated");
        }

        //
        CheckChange(requestAction, "ConfidentialType");
        CheckChange(requestAction, "Summary");
        CheckChange(requestAction, "IsSelfService");
        CheckChange(requestAction, "C_BPartner_ID");
        CheckChange(requestAction, "AD_User_ID");
        CheckChange(requestAction, "C_Project_ID");
        CheckChange(requestAction, "A_Asset_ID");
        CheckChange(requestAction, "C_Order_ID");
        CheckChange(requestAction, "C_Invoice_ID");
        CheckChange(requestAction, "M_Product_ID");
        CheckChange(requestAction, "C_Payment_ID");
        CheckChange(requestAction, "M_InOut_ID");
        CheckChange(requestAction, "M_RMA_ID");
        CheckChange(requestAction, "C_Campaign_ID");
        CheckChange(requestAction, "RequestAmt");
        CheckChange(requestAction, "IsInvoiced");
        CheckChange(requestAction, "C_Activity_ID");
        CheckChange(requestAction, "DateNextAction");
        CheckChange(requestAction, "M_ProductSpent_ID");
        CheckChange(requestAction, "QtySpent");
        CheckChange(requestAction, "QtyInvoiced");
        CheckChange(requestAction, "StartDate");
        CheckChange(requestAction, "CloseDate");
        CheckChange(requestAction, "TaskStatus");
        CheckChange(requestAction, "DateStartPlan");
        CheckChange(requestAction, "DateCompletePlan");
        //
        if (changed)
        {
            requestAction.SaveEx();
        }

        //	Current Info
        MRequestUpdate? requestUpdate = new MRequestUpdate(this);
        // Link Request Action  with Request Update
        if (requestAction.R_RequestAction_ID > 0)
        {
            requestUpdate.R_RequestAction_ID = requestAction.R_RequestAction_ID;
        }

        if (requestUpdate.IsNewInfo())
        {
            requestUpdate.SaveEx();
        }
        else
        {
            requestUpdate = null;
        }

        //	m_emailTo = new StringBuffer() and the three sendNotices(...) calls belong to the omitted notice path.
        if (requestUpdate is not null || sendInfo.Count > 0)
        {
            //	Update
            Set_Value("DateLastAction", Updated); //	setDateLastAction(getUpdated());
            LastResult = Result; //	setLastResult(getResult());
            SetDueType();
            //	Reset
            SetConfidentialTypeEntry(ConfidentialType);
            // setStartDate(null);  //red1 - bug [ 1743159 ] Requests - Start Date is not retained.
            EndTime = null;
            R_StandardResponse_ID = 0;
            R_MailText_ID = 0;
            Result = null;
            // globalqss - these fields must be cleared (waiting to open bug in sf)
            //	setM_ProductSpent_ID(0);
            //	setQtySpent(null);
            //	setQtyInvoiced(null);
        }

        return true;
    }	//	beforeSave

    /// <summary>Check for changes.</summary>
    /// <param name="requestAction">Request action.</param>
    /// <param name="columnName">Column.</param>
    /// <returns>True if changes.</returns>
    private bool CheckChange(MRequestAction requestAction, string columnName)
    {
        if (Is_ValueChanged(columnName))
        {
            var value = Get_ValueOld(columnName);
            if (value is null)
            {
                requestAction.AddNullColumn(columnName);
            }
            else
            {
                requestAction.SetChangeValue(columnName, value);
            }

            changed = true;
            return true;
        }

        return false;
    }	//	checkChange

    /// <summary>Set SalesRep_ID.</summary>
    /// <param name="salesRepId">Id.</param>
    public void SetSalesRep_ID(int salesRepId)
    {
        if (salesRepId != 0)
        {
            SalesRep_ID = salesRepId;
        }
        else if (SalesRep_ID != 0)
        {
            s_log.Warning("Ignored - Tried to set SalesRep_ID to 0 from " + SalesRep_ID);
        }
    }	//	setSalesRep_ID

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        //	Create Update
        if (newRecord && Result is not null)
        {
            var update = new MRequestUpdate(this);
            update.SaveEx();
        }

        //	Initial Mail: sendNotices(new ArrayList<String>(), EVENTTYPE_EndUserNewRequestNotice) is not ported - see the
        //	type remarks (MRNoticeTemplate/DefaultNotifier/QueueLoader are absent).
        //	ChangeRequest - created in Request Processor: MChangeRequest is not on disk and the generated
        //	X_M_ChangeRequest lacks the columns the block writes (PP_Product_BOM_ID/M_ChangeNotice_ID/
        //	M_FixChangeNotice_ID), so the ECN re-assignment block is omitted with it.
        if (M_ChangeRequest_ID != 0
            && Is_ValueChanged(COLUMNNAME_R_Group_ID))	//	different ECN assignment?
        {
            //	int oldID = get_ValueOldAsInt(COLUMNNAME_R_Group_ID);
            //	MGroup oldG = MGroup.get(getCtx(), oldID);
            //	MGroup newG = MGroup.get(getCtx(), getR_Group_ID());
            //	MChangeRequest ecr = new MChangeRequest(getCtx(), getM_ChangeRequest_ID(), get_TrxName());
            //	... see the type remarks: MChangeRequest is absent.
        }

        //	if (m_emailTo.Length > 0) log.saveInfo("RequestActionEMailOK", m_emailTo.toString()); - notice path.

        return success;
    }	//	afterSave

    /// <summary>Get MailID.</summary>
    /// <param name="serverAddress">Server address.</param>
    /// <returns>Mail Trailer.</returns>
    public string GetMailTrailer(string? serverAddress)
    {
        var sb = new StringBuilder("\n").Append(SEPARATOR)
            .Append(Msg.Translate(GetCtx(), "R_Request_ID"))
            .Append(": ").Append(DocumentNo)
            .Append("  ").Append(GetMailTag())
            .Append("\nSent by AdempiereMail");
        if (serverAddress is not null)
        {
            sb.Append(" from ").Append(serverAddress);
        }

        return sb.ToString();
    }	//	getMailTrailer

    /// <summary>Get Mail Tag.</summary>
    /// <returns>[Req@{id}@].</returns>
    public string GetMailTag()
    {
        return TAG_START + GetID() + TAG_END;
    }	//	getMailTag

    /// <summary>(Soft) Close request. Must be called after webUpdate.</summary>
    public void DoClose()
    {
        //	Java dereferences the status here, so a missing status is a NullReferenceException.
        var status = MStatus.Get(GetCtx(), R_Status_ID)!;
        if (status.IsClosed != "Y")
        {
            var closed = MStatus.GetClosed(GetCtx());
            MStatus? newStatus = null;
            for (var i = 0; i < closed.Length; i++)
            {
                if (closed[i].IsFinalClose != "Y")
                {
                    newStatus = closed[i];
                    break;
                }
            }

            if (newStatus is null && closed.Length > 0)
            {
                newStatus = closed[0];
            }

            if (newStatus is not null)
            {
                R_Status_ID = newStatus.R_Status_ID;
            }
        }
    }	//	doClose

    /// <summary>Escalate request.</summary>
    /// <param name="user">True if user escalated - otherwise system.</param>
    public void DoEscalate(bool user)
    {
        if (user)
        {
            var importance = PriorityUser;
            if (PRIORITYUSER_Urgent.Equals(importance))
            {
                //	high as it goes
            }
            else if (PRIORITYUSER_High.Equals(importance))
            {
                PriorityUser = PRIORITYUSER_Urgent;
            }
            else if (PRIORITYUSER_Medium.Equals(importance))
            {
                PriorityUser = PRIORITYUSER_High;
            }
            else if (PRIORITYUSER_Low.Equals(importance))
            {
                PriorityUser = PRIORITYUSER_Medium;
            }
            else if (PRIORITYUSER_Minor.Equals(importance))
            {
                PriorityUser = PRIORITYUSER_Low;
            }
        }
        else
        {
            var importance = Priority;
            if (PRIORITY_Urgent.Equals(importance))
            {
                //	high as it goes
            }
            else if (PRIORITY_High.Equals(importance))
            {
                Priority = PRIORITY_Urgent;
            }
            else if (PRIORITY_Medium.Equals(importance))
            {
                Priority = PRIORITY_High;
            }
            else if (PRIORITY_Low.Equals(importance))
            {
                Priority = PRIORITY_Medium;
            }
            else if (PRIORITY_Minor.Equals(importance))
            {
                Priority = PRIORITY_Low;
            }
        }
    }	//	doEscalate
}

using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Shipment Confirmation Model.
/// Port of <c>org.compiere.model.MInOutConfirm</c> (840 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>Env.ZERO</c> → <c>0m</c>; <c>java.io.File</c> (PDF creation)
/// is not ported, so <see cref="CreatePDF"/> returns <see langword="null"/> (the Java failure path).
/// <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>.</para>
/// <para>Absent class — <c>MInOutLineConfirm</c>: the port has no <c>MInOutLineConfirm</c> class, so its generated
/// row <see cref="X_M_InOutLineConfirm"/> is used throughout, and the few behaviours of the absent class that this
/// file needs are reproduced inline (documented at each site):</para>
/// <list type="bullet">
/// <item><see cref="GetLines"/> returns <see cref="X_M_InOutLineConfirm"/>[] instead of
/// <c>MInOutLineConfirm</c>[] (generic <see cref="Query"/> load of the same table).</item>
/// <item><c>MInOutLineConfirm(MInOutConfirm)</c> + <c>setInOutLine(MInOutLine)</c> (defaults, client/org,
/// confirm id, shipment line, <c>TargetQty=movementQty</c>, <c>ConfirmedQty=target</c>) are inlined in
/// <see cref="Create"/> / <see cref="CreateConfirmLine"/>.</item>
/// <item><c>MInOutLineConfirm.isFullyConfirmed</c> (target = confirmed) is <see cref="IsFullyConfirmed"/>;
/// its <c>beforeSave</c> difference calculation
/// (<c>difference = target - confirmed - scrapped</c>) is <see cref="RecalculateDifference"/> and is applied
/// explicitly before every save of a confirmation line.</item>
/// <item><c>MInOutLineConfirm.processLine</c> is <see cref="ProcessLine"/> (same confirm-type switch and same
/// shipment-line updates).</item>
/// <item><c>MInOutLineConfirm.getLine</c> is <see cref="GetConfirmLine"/> (a fresh <see cref="MInOutLine"/>
/// load; the absent class cached it).</item>
/// </list>
/// <para>Absent class — <c>MInventory</c>/<c>MInventoryLine</c>: the scrapped-quantity inventory document of
/// <c>createDifferenceDoc</c> cannot be created. That block is a documented <c>GAP</c>: it logs and returns
/// <see langword="false"/>, which is the Java failure path (<c>"Inventory Line not created"</c>). The
/// <c>m_inventory</c> field and the <c>M_Inventory_ID</c> assignment are omitted with it. The credit-memo part of
/// <c>createDifferenceDoc</c> is ported (<see cref="MInvoice"/>/<see cref="MInvoiceLine"/> exist).</para>
/// <para><c>MInOutConfirm</c> itself is not used by the ported <see cref="MInOut"/>: that class returns the
/// generated <see cref="X_M_InOutConfirm"/> records from <c>getConfirmations</c>. <see cref="Create"/> therefore
/// uses <c>MInOut.GetConfirmations(false)</c> and wraps an existing row in a <see cref="MInOutConfirm"/> instance
/// when one is found; the split logic likewise wraps the generated confirmation rows.</para>
/// <para>Document processing: the Java class implements <c>org.compiere.process.DocAction</c> and delegates
/// <c>processIt</c> to <c>DocumentEngine</c>. The ported <see cref="Compiere.Process.DocAction"/> contract exists,
/// so it is implemented; the missing engine is reproduced locally as
/// <see cref="ProcessIt"/>/<c>ProcessAction</c>/<c>GetActionOptions</c>/<c>IsValidAction</c> exactly as the sibling
/// port <see cref="MInOut"/> does. Posting (<c>Doc</c>) is not ported: <c>ACTION_Post</c> returns
/// <see langword="false"/>. <c>ModelValidationEngine</c>/<c>ModelValidator</c> are not ported, so every
/// <c>fireDocValidate</c> hook is a documented no-op; <c>MPeriod</c> is not needed here (the Java period check in
/// <c>prepareIt</c> is commented out in Java as well).</para>
/// <para>Generated-base surrogates: <c>X_M_InOutConfirm</c> exposes <c>M_InOut_ID</c>, <c>M_InOutConfirm_ID</c> and
/// <c>X_M_InOutLineConfirm</c> exposes <c>M_InOutConfirm_ID</c>, <c>M_InOutLine_ID</c> and <c>TargetQty</c> as
/// getter-only properties, so those Java generated setters are written through the public
/// <c>Set_ValueOfColumn</c>. <c>setConfirmType</c>/<c>setProcessed</c> etc. are the generated settable properties.
/// Flag columns are "Y"/"N" strings.</para>
/// <para>Omitted Java members: <c>m_inventory</c> (see the inventory GAP above), the commented-out period check
/// (kept as a comment) and <c>getM_InOut()</c> (the PO relation loader is replaced by a fresh
/// <see cref="MInOut"/> load with the same id). Everything else is ported.</para>
/// <para>Java's <c>new Timestamp(System.currentTimeMillis())</c> in <c>setIsApproved</c> is written as
/// <c>DateTime.Now</c>; the appended text therefore uses the current-culture date/time format rather than
/// <c>java.sql.Timestamp.toString()</c>. Likewise C# string concatenation renders <see langword="null"/> as the
/// empty string, whereas Java renders it as <c>"null"</c> in the process message built by <c>completeIt</c>.</para>
/// </remarks>
public class MInOutConfirm : X_M_InOutConfirm, DocActionInterface
{
    /// <summary>ConfirmType AD_Reference_ID=320 (Java <c>MInOutConfirm.CONFIRMTYPE_AD_Reference_ID</c>).</summary>
    private const int CONFIRMTYPE_AD_Reference_ID = 320;

    /// <summary>Confirm type: vendor confirmation ("XV").</summary>
    public const string CONFIRMTYPE_VendorConfirmation = "XV";

    /// <summary>Confirm type: customer confirmation ("XC").</summary>
    public const string CONFIRMTYPE_CustomerConfirmation = "XC";

    /// <summary>Confirm type: drop-ship confirmation ("DS").</summary>
    public const string CONFIRMTYPE_DropShipConfirm = "DS";

    /// <summary>Confirm type: ship/receipt confirmation ("SC").</summary>
    public const string CONFIRMTYPE_ShipReceiptConfirm = "SC";

    /// <summary>Confirm type: pick/QA confirmation ("PC").</summary>
    public const string CONFIRMTYPE_PickQAConfirm = "PC";

    /// <summary>Static Logger (Java's static <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MInOutConfirm));

    /// <summary>Logger (Java's inherited instance <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInOutConfirm));

    /// <summary>Confirm Lines.</summary>
    private X_M_InOutLineConfirm[]? m_lines;

    /// <summary>Credit Memo to create.</summary>
    private MInvoice? m_creditMemo;

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Create Confirmation or return existing one.</summary>
    public static MInOutConfirm Create(MInOut ship, string? confirmType, bool checkExisting)
    {
        if (checkExisting)
        {
            var confirmations = ship.GetConfirmations(false);
            foreach (var confirm in confirmations)
            {
                if (string.Equals(confirm.ConfirmType, confirmType, StringComparison.Ordinal))
                {
                    // Java returns its MInOutConfirm instance; here the peer MInOut API returns generated rows, so
                    // the existing confirmation is re-wrapped in the document model.
                    var existing = new MInOutConfirm(ship.GetCtx(), confirm.M_InOutConfirm_ID, ship.Get_TrxName());
                    s_log.Info("create - existing: " + existing);
                    return existing;
                }
            }
        }

        var created = new MInOutConfirm(ship, confirmType);
        created.SaveEx();
        var shipLines = ship.GetLines(false);
        foreach (var sLine in shipLines)
        {
            var cLine = CreateConfirmLine(created, sLine);
            cLine.SaveEx();
        }

        s_log.Info("New: " + created);
        return created;
    }

    /// <summary>Standard Constructor.</summary>
    public MInOutConfirm(IDictionary<string, object?> ctx, int M_InOutConfirm_ID, string? trxName)
        : base(ctx, M_InOutConfirm_ID, trxName)
    {
        if (M_InOutConfirm_ID == 0)
        {
            //	setConfirmType (null);
            SetDocAction(DocActionInterface.ACTION_Complete); // CO
            SetDocStatus(DocActionInterface.STATUS_Drafted); // DR
            IsApproved = "N";
            IsCancelled = "N";
            IsInDispute = "N";
            Processed = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    public MInOutConfirm(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    public MInOutConfirm(MInOut ship, string? confirmType)
        : this(ship.GetCtx(), 0, ship.Get_TrxName())
    {
        SetClientOrg(ship);
        SetM_InOut_ID(ship.GetM_InOut_ID());
        ConfirmType = confirmType;
    }

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the shipment id (Java <c>setM_InOut_ID</c>; the generated property is getter-only).</summary>
    public void SetM_InOut_ID(int mInOutId) => Set_ValueOfColumn(COLUMNNAME_M_InOut_ID, mInOutId);

    // ---------------------------------------------------------------- DocAction contract

    /// <inheritdoc />
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <inheritdoc />
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>setDocAction</c>).</summary>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <inheritdoc />
    public string? GetDocAction() => DocAction;

    /// <inheritdoc />
    public string? GetDocumentNo() => DocumentNo;

    /// <inheritdoc />
    public int GetTableID() => Get_Table_ID();

    /// <inheritdoc />
    public CLogger GetLogger() => Get_Logger();

    /// <inheritdoc />
    public string? GetTrxName() => Get_TrxName();

    // ---------------------------------------------------------------- data access

    /// <summary>Get Lines.</summary>
    public X_M_InOutLineConfirm[] GetLines(bool requery)
    {
        var lines = m_lines;
        if (lines is not null && !requery)
        {
            foreach (var line in lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return lines;
        }

        var whereClause = X_M_InOutLineConfirm.COLUMNNAME_M_InOutConfirm_ID + "=?";
        var list = new Query(GetCtx(), X_M_InOutLineConfirm.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_InOutConfirm_ID)
            .List<X_M_InOutLineConfirm>();
        m_lines = [.. list];
        return m_lines;
    }

    /// <summary>Add to Description.</summary>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>Get Name of ConfirmType.</summary>
    public string GetConfirmTypeName()
        => MRefList.GetListName(GetCtx(), CONFIRMTYPE_AD_Reference_ID, ConfirmType);

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MInOutConfirm[");
        sb.Append(GetID()).Append("-").Append(GetSummary())
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Get Document Info (untranslated).</summary>
    public string? GetDocumentInfo()
        => Msg.GetElement(GetCtx(), "M_InOutConfirm_ID") + " " + GetDocumentNo();

    /// <summary>Create PDF.</summary>
    /// <remarks>Java's <c>ReportEngine</c> is not ported; the Java null/failure path is returned.</remarks>
    public string? CreatePDF()
    {
        s_log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <summary>Set Approved.</summary>
    public void SetIsApproved(bool approved)
    {
        if (approved && IsApproved != "Y")
        {
            var AD_User_ID = Env.GetAD_User_ID(GetCtx());
            var user = MUser.Get(GetCtx(), AD_User_ID);
            var info = user.Name
                       + ": "
                       + Msg.Translate(GetCtx(), "IsApproved")
                       + " - " + DateTime.Now;
            AddDescription(info);
        }

        IsApproved = approved ? "Y" : "N";
    }

    // ---------------------------------------------------------------- helpers for the absent MInOutLineConfirm

    /// <summary>Loads the shipment line of a confirmation line (Java <c>MInOutLineConfirm.getLine</c>).</summary>
    private MInOutLine GetConfirmLine(X_M_InOutLineConfirm confirmLine)
        => new(GetCtx(), confirmLine.M_InOutLine_ID, Get_TrxName());

    /// <summary>Java <c>MInOutLineConfirm.isFullyConfirmed</c>.</summary>
    private static bool IsFullyConfirmed(X_M_InOutLineConfirm confirmLine)
        => (confirmLine.TargetQty ?? 0m) == (confirmLine.ConfirmedQty ?? 0m);

    /// <summary>
    /// Java <c>MInOutLineConfirm.beforeSave</c>: difference = target - confirmed - scrapped. The generated
    /// <see cref="X_M_InOutLineConfirm"/> has no persistence hook, so it is applied before every save.
    /// </summary>
    private static void RecalculateDifference(X_M_InOutLineConfirm confirmLine)
        => confirmLine.DifferenceQty = (confirmLine.TargetQty ?? 0m)
                                       - (confirmLine.ConfirmedQty ?? 0m)
                                       - (confirmLine.ScrappedQty ?? 0m);

    /// <summary>
    /// Creates a confirmation line for a shipment line. Reproduces the absent <c>MInOutLineConfirm</c> parent
    /// constructor (defaults, client/org, confirm id) plus <c>setInOutLine</c> (line id, target and suggested
    /// confirmed qty).
    /// </summary>
    private static X_M_InOutLineConfirm CreateConfirmLine(MInOutConfirm confirm, MInOutLine sLine)
    {
        var cLine = new X_M_InOutLineConfirm(confirm.GetCtx(), 0, confirm.Get_TrxName());
        cLine.SetClientOrg(confirm);
        cLine.Set_ValueOfColumn(X_M_InOutLineConfirm.COLUMNNAME_M_InOutConfirm_ID, confirm.GetID());
        cLine.Set_ValueOfColumn(X_M_InOutLineConfirm.COLUMNNAME_M_InOutLine_ID, sLine.GetM_InOutLine_ID());
        cLine.Set_ValueOfColumn(X_M_InOutLineConfirm.COLUMNNAME_TargetQty, sLine.GetMovementQty());
        cLine.ConfirmedQty = sLine.GetMovementQty(); //	suggestion
        cLine.DifferenceQty = 0m;
        cLine.ScrappedQty = 0m;
        cLine.Processed = "N";
        RecalculateDifference(cLine);
        return cLine;
    }

    /// <summary>Process Confirmation Line (reproduces the absent <c>MInOutLineConfirm.processLine</c>).</summary>
    private bool ProcessLine(X_M_InOutLineConfirm confirmLine, bool isSOTrx, string? confirmType)
    {
        var line = GetConfirmLine(confirmLine);

        //	Customer
        if (CONFIRMTYPE_CustomerConfirmation == confirmType)
        {
            line.ConfirmedQty = confirmLine.ConfirmedQty;
        }

        //	Drop Ship
        else if (CONFIRMTYPE_DropShipConfirm == confirmType)
        {
        }

        //	Pick or QA
        else if (CONFIRMTYPE_PickQAConfirm == confirmType)
        {
            line.TargetQty = confirmLine.TargetQty;
            line.SetMovementQty(confirmLine.ConfirmedQty); //	Entered NOT changed
            line.PickedQty = confirmLine.ConfirmedQty;
            //
            line.ScrappedQty = confirmLine.ScrappedQty;
        }

        //	Ship or Receipt
        else if (CONFIRMTYPE_ShipReceiptConfirm == confirmType)
        {
            line.TargetQty = confirmLine.TargetQty;
            var qty = confirmLine.ConfirmedQty ?? 0m;
            if (!isSOTrx) //	In PO, we have the responsibility for scapped
            {
                qty += confirmLine.ScrappedQty ?? 0m;
            }

            line.SetMovementQty(qty); //	Entered NOT changed
            //
            line.ScrappedQty = confirmLine.ScrappedQty;
        }

        //	Vendor
        else if (CONFIRMTYPE_VendorConfirmation == confirmType)
        {
            line.ConfirmedQty = confirmLine.ConfirmedQty;
        }

        return line.Save(Get_TrxName());
    }

    // ---------------------------------------------------------------- document engine (local reproduction)

    /// <summary>Process document (Java <c>processIt</c>).</summary>
    /// <remarks>
    /// Java delegates to <c>DocumentEngine(this, getDocStatus()).processIt(processAction, getDocAction())</c>,
    /// which is not ported. This reproduces the engine's action parsing, dispatch and status transitions; role
    /// access, record locking and posting are absent.
    /// </remarks>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        string? action = null;
        if (IsValidAction(processAction)) //	WF Selection first
        {
            action = processAction;
        }
        else if (IsValidAction(GetDocAction() ?? "")) //	User Selection second
        {
            action = GetDocAction();
        }

        //	Nothing to do
        if (action is null)
        {
            if (DocActionInterface.ACTION_None == processAction
                || DocActionInterface.ACTION_None == GetDocAction())
            {
                Log.Info("**** No Action (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
                return true;
            }

            throw new InvalidOperationException("Status=" + GetDocStatus()
                                                + " - Invalid Actions: Process=" + processAction
                                                + ", Doc=" + GetDocAction());
        }

        Log.Info("**** Action=" + action + " (Prc=" + processAction + "/Doc=" + GetDocAction() + ") " + this);
        var success = ProcessAction(action);
        Log.Fine("**** Action=" + action + " - Success=" + success);
        return success;
    }

    /// <summary>Dispatches one validated document action.</summary>
    private bool ProcessAction(string action)
    {
        switch (action)
        {
            case DocActionInterface.ACTION_Unlock:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!UnlockIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Drafted);
                return true;

            case DocActionInterface.ACTION_Invalidate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!InvalidateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Invalid);
                return true;

            case DocActionInterface.ACTION_Prepare:
                if (!IsValidAction(action))
                {
                    return false;
                }

                var preparedStatus = PrepareIt();
                SetDocStatus(preparedStatus);
                return DocActionInterface.STATUS_InProgress == preparedStatus;

            case DocActionInterface.ACTION_Approve:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ApproveIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Approved);
                return true;

            case DocActionInterface.ACTION_Reject:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!RejectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_NotApproved);
                return true;

            case DocActionInterface.ACTION_Complete:
            case DocActionInterface.ACTION_WaitComplete:
                if (!IsValidAction(action))
                {
                    return false;
                }

                return PrepareThenCompleteIt();

            case DocActionInterface.ACTION_ReActivate:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReActivateIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_InProgress);
                return true;

            case DocActionInterface.ACTION_Reverse_Accrual:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseAccrualIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Reverse_Correct:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!ReverseCorrectIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Reversed);
                return true;

            case DocActionInterface.ACTION_Close:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!CloseIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Closed);
                return true;

            case DocActionInterface.ACTION_Void:
                if (!IsValidAction(action))
                {
                    return false;
                }

                if (!VoidIt())
                {
                    return false;
                }

                SetDocStatus(DocActionInterface.STATUS_Voided);
                return true;

            case DocActionInterface.ACTION_Post:
                // GAP: the posting engine (Doc) is not ported.
                Log.Warning("Posting engine is not ported - ACTION_Post returns false for " + this);
                return false;

            default:
                return false;
        }
    }

    /// <summary>Prepare the document if needed, then complete it.</summary>
    private bool PrepareThenCompleteIt()
    {
        if (GetDocStatus() == DocActionInterface.STATUS_Drafted
            || GetDocStatus() == DocActionInterface.STATUS_Invalid) //	prepare if not prepared yet
        {
            var status = PrepareIt();
            SetDocStatus(status);
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return false;
            }
        }

        var completedStatus = CompleteIt();
        SetDocStatus(completedStatus);
        return DocActionInterface.STATUS_Completed == completedStatus
               || DocActionInterface.STATUS_InProgress == completedStatus
               || DocActionInterface.STATUS_WaitingPayment == completedStatus
               || DocActionInterface.STATUS_WaitingConfirmation == completedStatus;
    }

    /// <summary>The actions valid for the current document status (Java <c>DocumentEngine.getActionOptions</c>).</summary>
    private string[] GetActionOptions()
    {
        var status = GetDocStatus();
        if (DocActionInterface.STATUS_Invalid == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Drafted == status)
        {
            return
            [
                DocActionInterface.ACTION_Prepare, DocActionInterface.ACTION_Invalidate,
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_InProgress == status || DocActionInterface.STATUS_Approved == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_Approve, DocActionInterface.ACTION_Reject,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Prepare
            ];
        }

        if (DocActionInterface.STATUS_NotApproved == status)
        {
            return
            [
                DocActionInterface.ACTION_Reject, DocActionInterface.ACTION_Prepare,
                DocActionInterface.ACTION_Unlock, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_WaitingPayment == status
            || DocActionInterface.STATUS_WaitingConfirmation == status)
        {
            return
            [
                DocActionInterface.ACTION_Complete, DocActionInterface.ACTION_WaitComplete,
                DocActionInterface.ACTION_ReActivate, DocActionInterface.ACTION_Void,
                DocActionInterface.ACTION_Close
            ];
        }

        if (DocActionInterface.STATUS_Completed == status)
        {
            return
            [
                DocActionInterface.ACTION_Close, DocActionInterface.ACTION_ReActivate,
                DocActionInterface.ACTION_Reverse_Accrual, DocActionInterface.ACTION_Reverse_Correct,
                DocActionInterface.ACTION_Post, DocActionInterface.ACTION_Void
            ];
        }

        if (DocActionInterface.STATUS_Closed == status)
        {
            return [DocActionInterface.ACTION_Post, DocActionInterface.ACTION_ReOpen];
        }

        if (DocActionInterface.STATUS_Reversed == status || DocActionInterface.STATUS_Voided == status)
        {
            return [DocActionInterface.ACTION_Post];
        }

        return [];
    }

    /// <summary>Whether the action is valid for the current status (Java <c>DocumentEngine.isValidAction</c>).</summary>
    private bool IsValidAction(string action)
    {
        foreach (var option in GetActionOptions())
        {
            if (option == action)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Unlock Document.</summary>
    public bool UnlockIt()
    {
        Log.Info(ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    public bool InvalidateIt()
    {
        Log.Info(ToString());
        SetDocAction(DocActionInterface.ACTION_Prepare);
        return true;
    }

    /// <summary>Prepare Document.</summary>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_PREPARE) is not ported.

        /*
        MDocType dt = MDocType.get(getCtx(), getC_DocTypeTarget_ID());

        //	Std Period open?
        if (!MPeriod.isOpen(getCtx(), getDateAcct(), dt.getDocBaseType()))
        {
            m_processMsg = "@PeriodClosed@";
            return DocAction.STATUS_Invalid;
        }
        */

        var lines = GetLines(true);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Set dispute if not fully confirmed
        var difference = false;
        foreach (var line in lines)
        {
            if (!IsFullyConfirmed(line))
            {
                difference = true;
                break;
            }
        }

        IsInDispute = difference ? "Y" : "N";

        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_PREPARE) is not ported.
        //
        m_justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocActionInterface.ACTION_Complete);
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        SetIsApproved(true);
        return true;
    }

    /// <summary>Reject Approval.</summary>
    public bool RejectIt()
    {
        Log.Info(ToString());
        SetIsApproved(false);
        return true;
    }

    /// <summary>Complete Document.</summary>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return status;
            }
        }

        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_COMPLETE) is not ported.

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        Log.Info(ToString());
        //
        var inout = new MInOut(GetCtx(), M_InOut_ID, Get_TrxName());
        var lines = GetLines(false);

        //	Check if we need to split Shipment
        if (IsInDispute == "Y")
        {
            var dt = MDocType.Get(GetCtx(), inout.C_DocType_ID);
            if (dt.IsSplitWhenDifference == "Y")
            {
                if (dt.C_DocTypeDifference_ID == 0)
                {
                    m_processMsg = "No Split Document Type defined for: " + dt.Name;
                    return DocActionInterface.STATUS_Invalid;
                }

                SplitInOut(inout, dt.C_DocTypeDifference_ID, lines);
                m_lines = null;
            }
        }

        //	All lines
        foreach (var confirmLine in lines)
        {
            confirmLine.Set_TrxName(Get_TrxName());
            if (!ProcessLine(confirmLine, inout.IsSOTrx == "Y", ConfirmType))
            {
                m_processMsg = "ShipLine not saved - " + confirmLine;
                return DocActionInterface.STATUS_Invalid;
            }

            if (IsFullyConfirmed(confirmLine))
            {
                confirmLine.Processed = "Y";
                RecalculateDifference(confirmLine);
                confirmLine.SaveEx();
            }
            else
            {
                if (CreateDifferenceDoc(inout, confirmLine))
                {
                    confirmLine.Processed = "Y";
                    RecalculateDifference(confirmLine);
                    confirmLine.SaveEx();
                }
                else
                {
                    Log.Severe("Scrapped=" + confirmLine.ScrappedQty
                               + " - Difference=" + confirmLine.DifferenceQty);
                    return DocActionInterface.STATUS_Invalid;
                }
            }
        } //	for all lines

        if (m_creditMemo is not null)
        {
            m_processMsg += " @C_Invoice_ID@=" + m_creditMemo.DocumentNo;
        }

        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_COMPLETE) is not ported.

        Processed = "Y";
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Split Shipment into confirmed and dispute.</summary>
    private void SplitInOut(MInOut original, int C_DocType_ID, X_M_InOutLineConfirm[] confirmLines)
    {
        MInOut? split = null;
        //	Go through confirmations
        foreach (var confirmLine in confirmLines)
        {
            var differenceQty = confirmLine.DifferenceQty ?? 0m;
            if (differenceQty == 0m)
            {
                continue;
            }

            //
            var oldLine = GetConfirmLine(confirmLine);
            Log.Fine("Qty=" + differenceQty + ", Old=" + oldLine);
            //
            // Create Header
            if (split is null)
            {
                split = new MInOut(original, C_DocType_ID, original.MovementDate);
                split.AddDescription("Splitted from " + original.GetDocumentNo());
                split.IsInDispute = "Y";
                split.SaveEx();
                original.AddDescription("Split: " + split.GetDocumentNo());
                original.SaveEx();
            }

            //
            var splitLine = new MInOutLine(split);
            splitLine.SetC_OrderLine_ID(oldLine.C_OrderLine_ID);
            splitLine.SetC_UOM_ID(oldLine.C_UOM_ID);
            splitLine.Description = oldLine.Description;
            splitLine.IsDescription = oldLine.IsDescription == "Y" ? "Y" : "N";
            splitLine.Line = oldLine.Line;
            splitLine.M_AttributeSetInstance_ID = oldLine.M_AttributeSetInstance_ID;
            splitLine.SetM_Locator_ID(oldLine.M_Locator_ID);
            splitLine.M_Product_ID = oldLine.M_Product_ID;
            splitLine.SetM_Warehouse_ID(oldLine.GetM_Warehouse_ID());
            splitLine.Ref_InOutLine_ID = oldLine.Ref_InOutLine_ID;
            splitLine.AddDescription("Split: from " + oldLine.GetMovementQty());
            //	Qtys
            splitLine.SetQty(differenceQty); //	Entered/Movement
            splitLine.SaveEx();
            //	Old
            oldLine.AddDescription("Splitted: from " + oldLine.GetMovementQty());
            oldLine.SetQty((oldLine.GetMovementQty() ?? 0m) - differenceQty);
            oldLine.SaveEx();
            //	Update Confirmation Line
            confirmLine.Set_ValueOfColumn(X_M_InOutLineConfirm.COLUMNNAME_TargetQty,
                (confirmLine.TargetQty ?? 0m) - differenceQty);
            confirmLine.DifferenceQty = 0m;
            RecalculateDifference(confirmLine);
            confirmLine.SaveEx();
        } //	for all confirmations

        // Nothing to split
        if (split is null)
        {
            return;
        }

        m_processMsg = "Split @M_InOut_ID@=" + split.GetDocumentNo()
                                                     + " - @M_InOutConfirm_ID@=";

        var dt = MDocType.Get(GetCtx(), original.C_DocType_ID);
        if (dt.IsPrepareSplitDocument != "Y")
        {
            return;
        }

        //	Create Dispute Confirmation
        if (!split.ProcessIt(DocActionInterface.ACTION_Prepare))
        {
            throw new AdempiereException(split.GetProcessMsg());
        }

        //	split.createConfirmation();
        split.SaveEx();
        var splitConfirms = split.GetConfirmations(true);
        if (splitConfirms.Length > 0)
        {
            var index = 0;
            if (splitConfirms[index].Processed == "Y")
            {
                if (splitConfirms.Length > 1)
                {
                    index++; //	try just next
                }

                if (splitConfirms[index].Processed == "Y")
                {
                    m_processMsg += splitConfirms[index].DocumentNo + " processed??";
                    return;
                }
            }

            splitConfirms[index].IsInDispute = "Y";
            splitConfirms[index].SaveEx();
            m_processMsg += splitConfirms[index].DocumentNo;
            //	Set Lines to unconfirmed
            var splitConfirm = new MInOutConfirm(GetCtx(), splitConfirms[index].M_InOutConfirm_ID, Get_TrxName());
            var splitConfirmLines = splitConfirm.GetLines(false);
            foreach (var splitConfirmLine in splitConfirmLines)
            {
                splitConfirmLine.ScrappedQty = 0m;
                splitConfirmLine.ConfirmedQty = 0m;
                RecalculateDifference(splitConfirmLine);
                splitConfirmLine.SaveEx();
            }
        }
        else
        {
            m_processMsg += "??";
        }
    }

    /// <summary>Create Difference Document.</summary>
    private bool CreateDifferenceDoc(MInOut inout, X_M_InOutLineConfirm confirm)
    {
        if (m_processMsg is null)
        {
            m_processMsg = "";
        }
        else if (m_processMsg.Length > 0)
        {
            m_processMsg += "; ";
        }

        //	Credit Memo if linked Document
        if ((confirm.DifferenceQty ?? 0m) != 0m
            && inout.IsSOTrx != "Y" && inout.Ref_InOut_ID != 0)
        {
            Log.Info("Difference=" + confirm.DifferenceQty);
            if (m_creditMemo is null)
            {
                m_creditMemo = new MInvoice(inout, null);
                m_creditMemo.Description = Msg.Translate(GetCtx(), "M_InOutConfirm_ID") + " " + GetDocumentNo();
                m_creditMemo.setC_DocTypeTarget_ID(MDocType.DOCBASETYPE_APCreditMemo);
                m_creditMemo.SaveEx();
                C_Invoice_ID = m_creditMemo.C_Invoice_ID;
            }

            var line = new MInvoiceLine(m_creditMemo);
            var ioLine = GetConfirmLine(confirm);
            line.setShipLine(ioLine);
            if (ioLine.GetProduct() is { } product)
            {
                // use product UOM in case the shipment hasn't the same uom than the order
                line.setC_UOM_ID(product.C_UOM_ID);
            }

            // Note: confirmation is always in the qty according to the product UOM
            line.setQty(confirm.DifferenceQty); //	Entered/Invoiced
            line.SaveEx();
            confirm.C_InvoiceLine_ID = line.C_InvoiceLine_ID;
        }

        //	Create Inventory Difference
        if ((confirm.ScrappedQty ?? 0m) != 0m)
        {
            Log.Info("Scrapped=" + confirm.ScrappedQty);
            // GAP: MInventory/MInventoryLine are not ported, so the inventory document and its line cannot be
            // created. The Java failure path is returned ("Inventory Line not created").
            m_processMsg += "Inventory Line not created (MInventory/MInventoryLine are not ported)";
            return false;
        }

        //
        RecalculateDifference(confirm);
        if (!confirm.Save(Get_TrxName()))
        {
            m_processMsg += "Confirmation Line not saved";
            return false;
        }

        return true;
    }

    /// <summary>Void Document.</summary>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_VOID) is not ported.

        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            m_processMsg = "Document Closed: " + GetDocStatus();
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted == GetDocStatus()
            || DocActionInterface.STATUS_Invalid == GetDocStatus()
            || DocActionInterface.STATUS_InProgress == GetDocStatus()
            || DocActionInterface.STATUS_Approved == GetDocStatus()
            || DocActionInterface.STATUS_NotApproved == GetDocStatus())
        {
            // Java's PO relation loader getM_InOut() is replaced by a plain MInOut load.
            var inout = new MInOut(GetCtx(), M_InOut_ID, Get_TrxName());
            if (DocActionInterface.STATUS_Voided != inout.GetDocStatus()
                && DocActionInterface.STATUS_Reversed != inout.GetDocStatus())
            {
                throw new AdempiereException("@M_InOut_ID@ @DocStatus@<>VO");
            }

            foreach (var confirmLine in GetLines(true))
            {
                confirmLine.Set_ValueOfColumn(X_M_InOutLineConfirm.COLUMNNAME_TargetQty, 0m);
                confirmLine.ConfirmedQty = 0m;
                confirmLine.ScrappedQty = 0m;
                confirmLine.DifferenceQty = 0m;
                confirmLine.Processed = "Y";
                RecalculateDifference(confirmLine);
                confirmLine.SaveEx();
            }

            IsCancelled = "Y";
        }
        else
        {
            return ReverseCorrectIt();
        }

        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_VOID) is not ported.

        Processed = "Y";
        SetDocAction(DocActionInterface.ACTION_None);

        return true;
    }

    /// <summary>Close Document.</summary>
    public bool CloseIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_CLOSE) is not ported.

        SetDocAction(DocActionInterface.ACTION_None);

        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_CLOSE) is not ported.

        return true;
    }

    /// <summary>Reverse Correction.</summary>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_REVERSECORRECT) is not ported.
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_REVERSECORRECT) is not ported.
        return false;
    }

    /// <summary>Reverse Accrual - none.</summary>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_REVERSEACCRUAL) is not ported.
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_REVERSEACCRUAL) is not ported.
        return false;
    }

    /// <summary>Re-activate.</summary>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_BEFORE_REACTIVATE) is not ported.
        // GAP: ModelValidationEngine.fireDocValidate(TIMING_AFTER_REACTIVATE) is not ported.
        return false;
    }

    /// <summary>Get Summary.</summary>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "ApprovalAmt")).Append("=").Append(GetApprovalAmt())
            .Append(" (#").Append(GetLines(false).Length).Append(")");
        //	 - Description
        var description = Description;
        if (description is not null && description.Length > 0)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    }

    /// <summary>Get Process Message.</summary>
    public string? GetProcessMsg() => m_processMsg;

    /// <summary>Get Document Owner (Responsible).</summary>
    public int GetDoc_User_ID() => UpdatedBy;

    /// <summary>Get Document Currency.</summary>
    public int GetC_Currency_ID()
    {
        //	MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID());
        //	return pl.getC_Currency_ID();
        return 0;
    }

    /// <summary>Get Document Approval Amount.</summary>
    public decimal? GetApprovalAmt() => ApprovalAmt;
}

using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_MovementConfirm exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Inventory Movement Confirmation.
/// Port of <c>org.compiere.model.MMovementConfirm</c> (771 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently removes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>Env.ZERO</c> -&gt; <c>0m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants); <c>System.currentTimeMillis()</c> -&gt;
/// <see cref="DateTime.Now"/>; <c>java.io.File</c> (PDF creation) is not ported, so <see cref="CreatePDF"/>
/// returns <see langword="null"/>, which is the value Java's <c>createPDF(File)</c> returns.</description></item>
/// <item><description><c>java.util.Arrays.stream(...).forEach(...)</c> pipelines in <see cref="VoidIt"/> and
/// <see cref="ReverseCorrectIt"/> are written as plain <c>foreach</c> loops with the same order of effects.</description></item>
/// <item><description>The Java generated <c>X_M_MovementConfirm</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c>
/// are not emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. <c>MDocType.DOCBASETYPE_MaterialMovement</c> is not declared by the ported <see cref="MDocType"/>, so
/// <c>DOCBASETYPE_MaterialMovement</c> is declared here with the Java value (<c>"MMM"</c>), exactly as
/// <see cref="MMovement"/> does.</description></item>
/// <item><description><c>PO.copyValues(from, to, AD_Client_ID, AD_Org_ID)</c> has no four-argument counterpart in the
/// ported <see cref="PO"/>; <see cref="PO.CopyValues(PO, PO, bool)"/> is used with <c>force</c> set, which copies the
/// same columns (both skip keys and the client/organization/stamp columns).</description></item>
/// <item><description>Java's <c>DB.prepareStatement(sql, trxName)</c> + <c>setInt</c> + <c>executeQuery</c> /
/// <c>close</c> sequence is written as
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> with the positional parameter bound at
/// creation, and <c>using</c> declarations replace Java's two <c>try/catch</c> close blocks
/// (<see cref="SqlStatement"/> is <see cref="IDisposable"/>).</description></item>
/// <item><description><c>getUpdated()</c>/<c>getCreatedBy()</c>/<c>getUpdatedBy()</c> are the generated
/// <c>Updated</c>/<c>CreatedBy</c>/<c>UpdatedBy</c> properties. String concatenation of a <see langword="null"/>
/// accumulator differs from Java: where Java appends to a <see langword="null"/> process message (producing the literal
/// text <c>"null..."</c>), <see cref="CreateDifferenceDoc"/> normalises the accumulator to the empty string first, the
/// same convention the <see cref="MInOutConfirm"/> port uses; the <c>inventoryInfo</c> accumulator is only ever
/// appended to after it has been assigned by the first created inventory, as in Java.</description></item>
/// <item><description>Java's <c>MLocator.get</c>/<c>MWarehouse.get</c> return a model instance (never
/// <see langword="null"/>), while the ported <see cref="MLocator.Get(IDictionary{string,object},int)"/>/
/// <see cref="MWarehouse.Get(IDictionary{string,object},int)"/> return nullable references; the two call sites use the
/// null-forgiving operator (<c>!</c>), which is where Java would throw a <c>NullPointerException</c> on a missing
/// row.</description></item>
/// </list>
/// <para>Absent classes (never invented here; their generated rows plus <see cref="Query"/> are used instead):</para>
/// <list type="bullet">
/// <item><description><c>MMovementLineConfirm</c>: <see cref="GetLines"/> returns
/// <see cref="X_M_MovementLineConfirm"/>[] (a generic <see cref="Query"/> over the same table) instead of
/// <c>MMovementLineConfirm</c>[]. The behaviours of the absent class that this file needs are reproduced as
/// helpers, documented at each site: its parent constructor plus <c>setMovementLine</c> is
/// <see cref="CreateConfirmLine"/>; <c>isFullyConfirmed</c> is <see cref="IsFullyConfirmed"/>; <c>processLine</c> is
/// <see cref="ProcessLine"/>; <c>getLine</c> is <see cref="GetConfirmLine"/>; its <c>beforeSave</c> difference
/// calculation (<c>difference = target - confirmed - scrapped</c>) is <see cref="RecalculateDifference"/> and is
/// applied explicitly before every save of a confirmation line.</description></item>
/// <item><description><c>MMovementLine</c>: the confirmed quantity is written to the generated
/// <see cref="X_M_MovementLine"/> row (same <c>TargetQty</c>/<c>ConfirmedQty</c>/<c>ScrappedQty</c> columns and the
/// same <c>save</c> as the absent model).</description></item>
/// <item><description><c>MInventoryLine</c>: the inventory-difference line created by
/// <see cref="CreateDifferenceDoc"/> is a generated <see cref="X_M_InventoryLine"/> row built by
/// <see cref="CreateInventoryLine"/>, which reproduces the absent detail constructor (header/client-org,
/// locator, product, attribute set instance, <c>QtyBook</c>, <c>QtyCount</c>, inventory type
/// "D" and the not-yet-saved header check). The inventory <em>header</em> is the ported
/// <see cref="MInventory"/>. The generated <c>M_Inventory_ID</c>/<c>QtyBook</c> columns are getter-only, so
/// they are written through the public <c>Set_ValueOfColumn</c> (Java's protected <c>set_ValueNoCheck</c>
/// semantics).</description></item>
/// </list>
/// <para>Callers may be rebased later: <see cref="MMovement.GetConfirmations"/> and <see cref="MMovement.GetLines"/>
/// currently return the generated <see cref="X_M_MovementConfirm"/>/<see cref="X_M_MovementLine"/> rows because these
/// two model classes were absent when <see cref="MMovement"/> was ported; now that <see cref="MMovementConfirm"/>
/// exists, those call sites can be rebased onto it without changing the persisted columns.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization), Java's never-taken
/// <c>if (pstmt != null)</c> re-close block (replaced by <c>using</c>), and the private-by-convention
/// <c>createPDF(File)</c> split (folded into <see cref="CreatePDF"/>, which returns <see langword="null"/> because the
/// report engine is not ported). Java's unused <c>difference</c> flag in <see cref="PrepareIt"/> is kept as written and
/// discarded explicitly, because the Java method only uses it to break out of the loop. The copied-but-discarded
/// confirmation created by <c>reverseAccrualIt</c> is kept as Java writes it.</para>
/// <para>Document processing: the class implements <see cref="Compiere.Process.DocAction"/> and delegates
/// <see cref="ProcessIt"/> to the ported <see cref="DocumentEngine"/> (as <see cref="MMovement"/> does);
/// <c>ModelValidationEngine</c>/<c>ModelValidator</c> and <c>MPeriod</c> are ported, so every
/// <c>fireDocValidate</c> hook and the period check are the real ported calls.</para>
/// </remarks>
public class MMovementConfirm : X_M_MovementConfirm, DocActionInterface
{
    /// <summary>Document base type of an inventory movement (Java <c>MDocType.DOCBASETYPE_MaterialMovement</c>).</summary>
    private const string DOCBASETYPE_MaterialMovement = "MMM";

    /// <summary>Reversal indicator appended to the document number of a reversal.</summary>
    public const string REVERSE_INDICATOR = "^";

    /// <summary>Inventory type of an inventory-difference line (Java <c>MInventoryLine.INVENTORYTYPE_InventoryDifference</c>).</summary>
    private const string INVENTORYTYPE_InventoryDifference = "D";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMovementConfirm));

    /// <summary>Confirm Lines.</summary>
    private X_M_MovementLineConfirm[]? movementLineConfirms;

    /// <summary>Physical Inventory From.</summary>
    private MInventory? inventoryFrom;

    /// <summary>Physical Inventory To.</summary>
    private MInventory? inventoryTo;

    /// <summary>Physical Inventory Info.</summary>
    private string? inventoryInfo;

    /// <summary>Process Message.</summary>
    private string? processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool justPrepared;

    /// <summary>Create Confirmation or return existing one.</summary>
    /// <param name="move">Movement.</param>
    /// <param name="checkExisting">If false, a new confirmation is created.</param>
    /// <returns>Confirmation.</returns>
    /// <remarks>Java returns <c>MMovementConfirm</c>; the peer <see cref="MMovement"/> API returns the generated rows,
    /// so an existing confirmation is re-wrapped in the document model (the same approach as the
    /// <see cref="MInOutConfirm"/> port). The confirmation line is the absent <c>MMovementLineConfirm</c>, whose
    /// parent constructor plus <c>setMovementLine</c> are reproduced by <see cref="CreateConfirmLine"/>.</remarks>
    public static MMovementConfirm Create(MMovement move, bool checkExisting)
    {
        if (checkExisting)
        {
            var confirmations = move.GetConfirmations(false);
            foreach (var confirmRow in confirmations)
            {
                var existing = new MMovementConfirm(move.GetCtx(), confirmRow.M_MovementConfirm_ID, move.Get_TrxName());
                Log.Fine("create - existing: " + existing);
                return existing;
            }
        }

        var confirm = new MMovementConfirm(move);
        confirm.Save(move.Get_TrxName());
        var moveLines = move.GetLines(false);
        foreach (var mLine in moveLines)
        {
            var cLine = CreateConfirmLine(confirm, mLine);
            cLine.Save(move.Get_TrxName());
        }

        return confirm;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_MovementConfirm_ID">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MMovementConfirm(IDictionary<string, object?> ctx, int M_MovementConfirm_ID, string? trxName)
        : base(ctx, M_MovementConfirm_ID, trxName)
    {
        if (M_MovementConfirm_ID == 0)
        {
            //	setM_Movement_ID (0);
            SetDocAction(DocActionInterface.ACTION_Complete);
            SetDocStatus(DocActionInterface.STATUS_Drafted);
            SetIsApproved(false); //	N
            Processed = "N"; //	setProcessed (false)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MMovementConfirm(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="move">Movement.</param>
    public MMovementConfirm(MMovement move)
        : this(move.GetCtx(), 0, move.Get_TrxName())
    {
        SetClientOrg(move);
        M_Movement_ID = move.M_Movement_ID;
    }

    // ---------------------------------------------------------------- absent MMovementLineConfirm surrogates

    /// <summary>
    /// Creates a confirmation line for a movement line. Reproduces the absent <c>MMovementLineConfirm</c> parent
    /// constructor (defaults, client/org, confirmation id) plus <c>setMovementLine</c> (line id,
    /// <c>TargetQty = movement qty</c>, <c>ConfirmedQty = target</c>).
    /// </summary>
    /// <param name="confirm">Parent confirmation.</param>
    /// <param name="moveLine">Movement line.</param>
    /// <returns>The confirmation line (not yet saved).</returns>
    private static X_M_MovementLineConfirm CreateConfirmLine(MMovementConfirm confirm, X_M_MovementLine moveLine)
    {
        var cLine = new X_M_MovementLineConfirm(confirm.GetCtx(), 0, confirm.Get_TrxName());
        cLine.SetClientOrg(confirm);
        cLine.Set_ValueOfColumn(X_M_MovementLineConfirm.COLUMNNAME_M_MovementConfirm_ID, confirm.GetID());
        //	Parent constructor defaults.
        cLine.ConfirmedQty = 0m;
        cLine.DifferenceQty = 0m;
        cLine.ScrappedQty = 0m;
        cLine.TargetQty = 0m;
        cLine.Processed = "N";
        //	setMovementLine (line, target qty, suggested confirmed qty).
        cLine.M_MovementLine_ID = moveLine.M_MovementLine_ID;
        cLine.TargetQty = moveLine.MovementQty;
        cLine.ConfirmedQty = cLine.TargetQty ?? 0m; //	suggestion
        RecalculateDifference(cLine);
        return cLine;
    }

    /// <summary>Loads the movement line of a confirmation line (Java <c>MMovementLineConfirm.getLine</c>).</summary>
    /// <param name="confirmLine">Confirmation line.</param>
    /// <returns>The movement line.</returns>
    /// <remarks>The absent <c>MMovementLine</c> is replaced by a fresh generated <see cref="X_M_MovementLine"/> load.</remarks>
    private X_M_MovementLine GetConfirmLine(X_M_MovementLineConfirm confirmLine)
        => new(GetCtx(), confirmLine.M_MovementLine_ID, Get_TrxName());

    /// <summary>Java <c>MMovementLineConfirm.isFullyConfirmed</c>.</summary>
    /// <param name="confirmLine">Confirmation line.</param>
    /// <returns>True if target = confirmed qty.</returns>
    private static bool IsFullyConfirmed(X_M_MovementLineConfirm confirmLine)
        => (confirmLine.TargetQty ?? 0m) == (confirmLine.ConfirmedQty ?? 0m);

    /// <summary>
    /// Java <c>MMovementLineConfirm.beforeSave</c>: difference = target - confirmed - scrapped. The generated
    /// <see cref="X_M_MovementLineConfirm"/> has no persistence hook, so it is applied before every save.
    /// </summary>
    /// <param name="confirmLine">Confirmation line.</param>
    private static void RecalculateDifference(X_M_MovementLineConfirm confirmLine)
        => confirmLine.DifferenceQty = (confirmLine.TargetQty ?? 0m)
                                       - (confirmLine.ConfirmedQty ?? 0m)
                                       - (confirmLine.ScrappedQty ?? 0m);

    /// <summary>Process Confirmation Line (reproduces the absent <c>MMovementLineConfirm.processLine</c>).</summary>
    /// <param name="confirmLine">Confirmation line.</param>
    /// <returns>True if the movement line was saved.</returns>
    private bool ProcessLine(X_M_MovementLineConfirm confirmLine)
    {
        var line = GetConfirmLine(confirmLine);
        //	Java (Adempiere-186): line.setTargetQty(getTargetQty()) / line.setMovementQty(getConfirmedQty()) are
        //	commented out; the confirmed quantity is the target and the confirmed quantity of the movement line.
        line.TargetQty = confirmLine.ConfirmedQty;
        line.ConfirmedQty = confirmLine.ConfirmedQty;
        line.ScrappedQty = confirmLine.ScrappedQty;
        return line.Save(Get_TrxName());
    }

    // ---------------------------------------------------------------- data access

    /// <summary>Get Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Array of lines.</returns>
    /// <remarks>Java returns <c>MMovementLineConfirm</c>[]; the absent model class is replaced by the generated record
    /// of the same table.</remarks>
    public X_M_MovementLineConfirm[] GetLines(bool requery)
    {
        var lines = movementLineConfirms;
        if (lines is not null && !requery)
        {
            foreach (var confirmLine in lines)
            {
                confirmLine.Set_TrxName(Get_TrxName());
            }

            return lines;
        }

        const string sql = "SELECT * FROM M_MovementLineConfirm "
                           + "WHERE M_MovementConfirm_ID=?";
        var list = new List<X_M_MovementLineConfirm>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { M_MovementConfirm_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_M_MovementLineConfirm(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        movementLineConfirms = [.. list];
        return movementLineConfirms;
    }

    /// <summary>Add to Description.</summary>
    /// <param name="description">Text.</param>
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

    /// <summary>Set Approved.</summary>
    /// <param name="approved">Approval.</param>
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

    /// <summary>Get Document Info (untranslated).</summary>
    /// <returns>Document info.</returns>
    public string? GetDocumentInfo()
        => Msg.GetElement(GetCtx(), "M_MovementConfirm_ID") + " " + GetDocumentNo();

    /// <summary>Create PDF.</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body only returns <see langword="null"/> (the report engine call is
    /// commented out); the temp-file creation of <c>createPDF()</c> is therefore omitted together with the file
    /// system side effect.</remarks>
    public string? CreatePDF()
    {
        Log.Warning("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    // ---------------------------------------------------------------- document processing

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        processMessage = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N"; //	setProcessing(false)
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        SetDocAction(DocActionInterface.ACTION_Prepare);
        return true;
    }

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), Updated, DOCBASETYPE_MaterialMovement, AD_Org_ID))
        {
            processMessage = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        var movementLineConfirms = GetLines(true);
        if (movementLineConfirms.Length == 0)
        {
            processMessage = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        var difference = false;
        foreach (var confirmLine in movementLineConfirms)
        {
            if (!IsFullyConfirmed(confirmLine))
            {
                difference = true;
                break;
            }
        }

        //	Java computes the difference flag and does not use it further (the dispute flag is an MInOutConfirm
        //	column only); the loop above is kept as it is written in Java.
        _ = difference;

        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //
        justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocActionInterface.ACTION_Complete);
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        SetIsApproved(true);
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        SetIsApproved(false);
        return true;
    }

    /// <summary>Complete Document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
            {
                return status;
            }
        }

        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        Log.Info("completeIt - " + ToString());
        //
        var movement = new MMovement(GetCtx(), M_Movement_ID, Get_TrxName());
        var movementLineConfirms = GetLines(false);
        foreach (var movementLineConfirm in movementLineConfirms)
        {
            movementLineConfirm.Set_TrxName(Get_TrxName());
            if (!ProcessLine(movementLineConfirm))
            {
                processMessage = "ShipLine not saved - " + movementLineConfirm;
                return DocActionInterface.STATUS_Invalid;
            }

            if (IsFullyConfirmed(movementLineConfirm))
            {
                movementLineConfirm.Processed = "Y";
                RecalculateDifference(movementLineConfirm);
                movementLineConfirm.SaveEx();
            }
            else
            {
                if (CreateDifferenceDoc(movement, movementLineConfirm))
                {
                    movementLineConfirm.Processed = "Y";
                    RecalculateDifference(movementLineConfirm);
                    movementLineConfirm.SaveEx();
                }
                else
                {
                    Log.Log(LogLevel.Severe, "completeIt - Scrapped=" + movementLineConfirm.ScrappedQty
                                             + " - Difference=" + movementLineConfirm.DifferenceQty);

                    processMessage = "Differnce Doc not created";
                    return DocActionInterface.STATUS_Invalid;
                }
            }
        } //	for all lines

        if (inventoryInfo is not null)
        {
            processMessage = " @M_Inventory_ID@: " + inventoryInfo;
            AddDescription(Msg.Translate(GetCtx(), "M_Inventory_ID")
                           + ": " + inventoryInfo);
        }

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            processMessage = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        Processed = "Y";
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Create Difference Document. Creates one or two inventory lines.</summary>
    /// <param name="move">Movement.</param>
    /// <param name="confirm">Confirm line.</param>
    /// <returns>True if created.</returns>
    private bool CreateDifferenceDoc(MMovement move, X_M_MovementLineConfirm confirm)
    {
        //	Java appends to a possibly null process message; the port normalises the accumulator first (see remarks).
        if (processMessage is null)
        {
            processMessage = "";
        }

        var movementLine = GetConfirmLine(confirm);

        //	Difference - Create Inventory Difference for Source Location
        if (0m != (confirm.DifferenceQty ?? 0m)) //	Env.ZERO.compareTo(getDifferenceQty()) != 0
        {
            //	Get Warehouse for Source
            var locator = MLocator.Get(GetCtx(), movementLine.M_Locator_ID)!;
            if (inventoryFrom is not null
                && inventoryFrom.M_Warehouse_ID != locator.M_Warehouse_ID)
            {
                inventoryFrom = null;
            }

            if (inventoryFrom is null)
            {
                var warehouse = MWarehouse.Get(GetCtx(), locator.M_Warehouse_ID)!;
                inventoryFrom = new MInventory(warehouse);
                inventoryFrom.Description = Msg.Translate(GetCtx(), "M_MovementConfirm_ID") + " " + GetDocumentNo();
                if (!inventoryFrom.Save(Get_TrxName()))
                {
                    processMessage += "Inventory not created";
                    return false;
                }

                //	First Inventory
                if (M_Inventory_ID == 0)
                {
                    M_Inventory_ID = inventoryFrom.M_Inventory_ID;
                    inventoryInfo = inventoryFrom.DocumentNo;
                }
                else
                {
                    inventoryInfo += "," + inventoryFrom.DocumentNo;
                }
            }

            Log.Info("createDifferenceDoc - Difference=" + confirm.DifferenceQty);
            var inventoryLine = CreateInventoryLine(inventoryFrom,
                movementLine.M_Locator_ID, movementLine.M_Product_ID, movementLine.M_AttributeSetInstance_ID,
                confirm.DifferenceQty, 0m);
            inventoryLine.Description = Msg.Translate(GetCtx(), "DifferenceQty");
            if (!inventoryLine.Save(Get_TrxName()))
            {
                processMessage += "Inventory Line not created";
                return false;
            }

            confirm.M_InventoryLine_ID = inventoryLine.M_InventoryLine_ID;
        } //	Difference

        //	Scrapped - Create Inventory Difference for Target Location
        if (0m != (confirm.ScrappedQty ?? 0m)) //	Env.ZERO.compareTo(getScrappedQty()) != 0
        {
            //	Get Warehouse for Target
            var locator = MLocator.Get(GetCtx(), movementLine.M_LocatorTo_ID)!;
            if (inventoryTo is not null
                && inventoryTo.M_Warehouse_ID != locator.M_Warehouse_ID)
            {
                inventoryTo = null;
            }

            if (inventoryTo is null)
            {
                var warehouse = MWarehouse.Get(GetCtx(), locator.M_Warehouse_ID)!;
                inventoryTo = new MInventory(warehouse);
                inventoryTo.Description = Msg.Translate(GetCtx(), "M_MovementConfirm_ID") + " " + GetDocumentNo();
                if (!inventoryTo.Save(Get_TrxName()))
                {
                    processMessage += "Inventory not created";
                    return false;
                }

                //	First Inventory
                if (M_Inventory_ID == 0)
                {
                    M_Inventory_ID = inventoryTo.M_Inventory_ID;
                    inventoryInfo = inventoryTo.DocumentNo;
                }
                else
                {
                    inventoryInfo += "," + inventoryTo.DocumentNo;
                }
            }

            Log.Info("createDifferenceDoc - Scrapped=" + confirm.ScrappedQty);
            var inventoryLine = CreateInventoryLine(inventoryTo,
                movementLine.M_LocatorTo_ID, movementLine.M_Product_ID, movementLine.M_AttributeSetInstance_ID,
                confirm.ScrappedQty, 0m);
            inventoryLine.Description = Msg.Translate(GetCtx(), "ScrappedQty");
            if (!inventoryLine.Save(Get_TrxName()))
            {
                processMessage += "Inventory Line not created";
                return false;
            }

            confirm.M_InventoryLine_ID = inventoryLine.M_InventoryLine_ID;
        } //	Scrapped

        return true;
    }

    /// <summary>
    /// Creates an inventory-difference line. Reproduces the absent <c>MInventoryLine</c> detail constructor:
    /// header check, parent id, client/organization, locator, product, attribute set instance, book/count quantities.
    /// </summary>
    /// <param name="inventory">Inventory header (must be saved).</param>
    /// <param name="locatorId">Locator.</param>
    /// <param name="productId">Product.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance.</param>
    /// <param name="qtyBook">Book value (null leaves Java's default).</param>
    /// <param name="qtyCount">Count value (null or zero leaves Java's default).</param>
    /// <returns>The inventory line (not yet saved).</returns>
    private X_M_InventoryLine CreateInventoryLine(MInventory inventory, int locatorId, int productId,
        int attributeSetInstanceId, decimal? qtyBook, decimal? qtyCount)
    {
        var inventoryLine = new X_M_InventoryLine(inventory.GetCtx(), 0, inventory.Get_TrxName());
        if (inventory.GetID() == 0)
        {
            throw new ArgumentException("Header not saved");
        }

        //	MInventoryLine(ctx, 0, trx) defaults.
        inventoryLine.Line = 0;
        inventoryLine.M_AttributeSetInstance_ID = 0;
        inventoryLine.InventoryType = INVENTORYTYPE_InventoryDifference;
        inventoryLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_QtyBook, 0m);
        inventoryLine.QtyCount = 0m;
        inventoryLine.Processed = "N";
        //
        inventoryLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_M_Inventory_ID, inventory.M_Inventory_ID);
        inventoryLine.SetClientOrg(inventory.AD_Client_ID, inventory.AD_Org_ID);
        inventoryLine.M_Locator_ID = locatorId;
        inventoryLine.M_Product_ID = productId;
        inventoryLine.M_AttributeSetInstance_ID = attributeSetInstanceId;
        //
        if (qtyBook is not null)
        {
            inventoryLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_QtyBook, qtyBook);
        }

        if (qtyCount is not null
            && qtyCount != 0m)
        {
            inventoryLine.QtyCount = qtyCount;
        }

        return inventoryLine;
    }

    /// <summary>Void Document.</summary>
    /// <returns>False.</returns>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        // Before Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            processMessage = "Document Closed: " + GetDocStatus();
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted == GetDocStatus()
            || DocActionInterface.STATUS_Invalid == GetDocStatus()
            || DocActionInterface.STATUS_InProgress == GetDocStatus()
            || DocActionInterface.STATUS_Approved == GetDocStatus()
            || DocActionInterface.STATUS_NotApproved == GetDocStatus())
        {
            //	Set lines to 0
            var movementLineConfirms = GetLines(false);
            foreach (var line in movementLineConfirms)
            {
                var oldConfirmedQty = line.ConfirmedQty;
                if ((oldConfirmedQty ?? 0m) != 0m) //	oldConfirmedQty.compareTo(Env.ZERO) != 0
                {
                    line.ConfirmedQty = 0m;
                    line.Description = "Void (" + oldConfirmedQty + ")";
                    RecalculateDifference(line);
                    line.SaveEx();
                }
            }
        }
        else
        {
            return ReverseCorrectIt();
        }

        // After Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        Processed = "Y";
        SetDocAction(DocActionInterface.ACTION_None);
        return true;
    }

    /// <summary>Close Document. Cancel not delivered Quantities.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());
        // Before Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        //	Close Not delivered Qty
        SetDocAction(DocActionInterface.ACTION_None);

        // After Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        // Before reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        var reversalMovementConfirm = new MMovementConfirm(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(this, reversalMovementConfirm, force: true);
        reversalMovementConfirm.Reversal_ID = M_MovementConfirm_ID;
        reversalMovementConfirm.M_Movement_ID = M_Movement_ID;
        reversalMovementConfirm.DocStatus = DocActionInterface.STATUS_Drafted;
        reversalMovementConfirm.DocAction = DocActionInterface.ACTION_Complete;
        reversalMovementConfirm.SetIsApproved(false);
        reversalMovementConfirm.Processed = "N";
        reversalMovementConfirm.DocumentNo = GetDocumentNo() + REVERSE_INDICATOR; //	indicate reversals
        reversalMovementConfirm.AddDescription("{->" + GetDocumentNo() + ")");
        reversalMovementConfirm.IsReversal = "Y";
        reversalMovementConfirm.SaveEx();

        //	Reverse Line Qty
        foreach (var movementLineConfirm in GetLines(true))
        {
            var reverseMovementLineConfirm = new X_M_MovementLineConfirm(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(movementLineConfirm, reverseMovementLineConfirm, force: true);
            reverseMovementLineConfirm.Set_ValueOfColumn(X_M_MovementLineConfirm.COLUMNNAME_M_MovementConfirm_ID,
                reversalMovementConfirm.M_MovementConfirm_ID);
            reverseMovementLineConfirm.ReversalLine_ID = movementLineConfirm.M_MovementLineConfirm_ID;
            reverseMovementLineConfirm.M_MovementLine_ID = movementLineConfirm.M_MovementLine_ID;
            reverseMovementLineConfirm.ConfirmedQty = -(movementLineConfirm.ConfirmedQty ?? 0m);
            reverseMovementLineConfirm.TargetQty = -(movementLineConfirm.TargetQty ?? 0m);
            reverseMovementLineConfirm.ScrappedQty = -(movementLineConfirm.ScrappedQty ?? 0m);
            reverseMovementLineConfirm.Processed = "N";
            RecalculateDifference(reverseMovementLineConfirm);
            reverseMovementLineConfirm.SaveEx();
        }

        if (!reversalMovementConfirm.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            processMessage = "Reversal ERROR: " + reversalMovementConfirm.GetProcessMsg();
            return false;
        }

        reversalMovementConfirm.CloseIt();
        reversalMovementConfirm.DocStatus = DocActionInterface.STATUS_Reversed;
        reversalMovementConfirm.DocAction = DocActionInterface.ACTION_None;
        reversalMovementConfirm.SaveEx();
        processMessage = reversalMovementConfirm.DocumentNo;

        // After reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        //	Update Reversed (this)
        Description = "(" + reversalMovementConfirm.DocumentNo + "<-)";
        IsReversal = "Y";
        Processed = "Y";
        DocStatus = DocActionInterface.STATUS_Reversed;
        DocAction = DocActionInterface.ACTION_None;
        SaveEx();
        return true;
    }

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        // Before reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        var movementConfirm = new MMovementConfirm(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(this, movementConfirm, force: true);

        // After reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Re-activate.</summary>
    /// <returns>False.</returns>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());
        // Before reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        // After reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        return false;
    }

    // ---------------------------------------------------------------- summary / document info

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "ApprovalAmt")).Append("=").Append(ApprovalAmt)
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
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => processMessage;

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID() => UpdatedBy;

    /// <summary>Get Document Currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        //	MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID());
        //	return pl.getC_Currency_ID();
        return 0;
    }

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt() => ApprovalAmt;

    // ---------------------------------------------------------------- DocAction contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docAction">Document action.</param>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}

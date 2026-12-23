using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Asset.Model;

/// <summary>
/// Fixed Asset Addition model.
/// Reduced port of <c>org.compiere.asset.model.MAssetAddition</c> (1422 Java lines): constructors, the document-status constants and the
/// members the ported <see cref="Compiere.Asset.Model.Validator.FixedAsset"/> validator uses.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors, the Java document status/action constants (from the Java <c>X_A_Asset_Addition</c>: Drafted "DR",
/// InProgress "IP", Completed "CO", Closed "CL", Invalid "IN", Approved "AP", NotApproved "NA", Voided "VO"; DOCACTION_Void "VO"),
/// <see cref="GetDocStatus"/>, <see cref="GetProcessMsg"/>, <see cref="ProcessIt"/>.</para>
/// <para><b>Not ported</b> (documented gap): the asset-addition lifecycle of the 1422-line Java class - <c>createAsset(MMatchInv)</c>,
/// <c>createAsset(MIFixedAsset)</c>, <c>createAsset(MProject, MProduct)</c>, <c>processIt</c>'s workflow (it completes/reverses the asset
/// addition and creates the asset), the accounting and depreciation fields: <see cref="CreateAsset(MMatchInv)"/> logs a warning and returns
/// <see langword="null"/> and <see cref="ProcessIt"/> logs a warning and returns <see langword="false"/> (no data is changed).</para>
/// </remarks>
public class MAssetAddition : X_A_Asset_Addition
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAssetAddition));

    /// <summary>Document action: complete (Java <c>DOCACTION_Complete</c>).</summary>
    public const string DOCACTION_Complete = "CO";

    /// <summary>Document action: void (Java <c>DOCACTION_Void</c>).</summary>
    public const string DOCACTION_Void = "VO";

    /// <summary>Document action: close (Java <c>DOCACTION_Close</c>).</summary>
    public const string DOCACTION_Close = "CL";

    /// <summary>Document status: drafted (Java <c>DOCSTATUS_Drafted</c>).</summary>
    public const string DOCSTATUS_Drafted = "DR";

    /// <summary>Document status: in progress (Java <c>DOCSTATUS_InProgress</c>).</summary>
    public const string DOCSTATUS_InProgress = "IP";

    /// <summary>Document status: completed (Java <c>DOCSTATUS_Completed</c>).</summary>
    public const string DOCSTATUS_Completed = "CO";

    /// <summary>Document status: approved (Java <c>DOCSTATUS_Approved</c>).</summary>
    public const string DOCSTATUS_Approved = "AP";

    /// <summary>Document status: not approved (Java <c>DOCSTATUS_NotApproved</c>).</summary>
    public const string DOCSTATUS_NotApproved = "NA";

    /// <summary>Document status: voided (Java <c>DOCSTATUS_Voided</c>).</summary>
    public const string DOCSTATUS_Voided = "VO";

    /// <summary>Document status: invalid (Java <c>DOCSTATUS_Invalid</c>).</summary>
    public const string DOCSTATUS_Invalid = "IN";

    /// <summary>Document status: reversed (Java <c>DOCSTATUS_Reversed</c>).</summary>
    public const string DOCSTATUS_Reversed = "RE";

    /// <summary>Document status: closed (Java <c>DOCSTATUS_Closed</c>).</summary>
    public const string DOCSTATUS_Closed = "CL";

    /// <summary>Document status: unknown (Java <c>DOCSTATUS_Unknown</c>).</summary>
    public const string DOCSTATUS_Unknown = "??";

    /// <summary>Document status: waiting payment (Java <c>DOCSTATUS_WaitingPayment</c>).</summary>
    public const string DOCSTATUS_WaitingPayment = "WP";

    private string? m_processMsg;

    /// <summary>Loads an asset addition by ID (Java <c>MAssetAddition(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_Addition_ID">the record id.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetAddition(IDictionary<string, object?> ctx, int A_Asset_Addition_ID, string? trxName = null)
        : base(ctx, A_Asset_Addition_ID, trxName)
    {
    }

    /// <summary>Creates an asset addition from the current reader row (Java <c>MAssetAddition(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetAddition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>The document status (Java <c>getDocStatus()</c>).</summary>
    /// <returns>the status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>The process message (Java <c>getProcessMsg()</c>).</summary>
    /// <returns>the message.</returns>
    public string? GetProcessMsg() => m_processMsg;

    /// <summary>
    /// Runs the document action (Java <c>processIt(String)</c>). Reduced: the asset-addition workflow is not ported - logs a warning and
    /// returns <see langword="false"/> without changing data.
    /// </summary>
    /// <param name="processAction">the document action.</param>
    /// <returns>always <see langword="false"/>.</returns>
    public bool ProcessIt(string? processAction)
    {
        m_processMsg = "MAssetAddition.processIt(" + processAction + ") is not ported (reduced asset module port)";
        Log.Warning(m_processMsg);
        return false;
    }

    /// <summary>
    /// Creates the asset addition for a match invoice (Java <c>createAsset(MMatchInv)</c>). Reduced: the asset-creation logic is not ported -
    /// logs a warning and returns <see langword="null"/>.
    /// </summary>
    /// <param name="matchInvoice">the match invoice.</param>
    /// <returns><see langword="null"/>.</returns>
    public static MAssetAddition? CreateAsset(MMatchInv matchInvoice)
    {
        Log.Warning("MAssetAddition.createAsset is not ported (reduced asset module port) - M_MatchInv#" + matchInvoice.GetID());
        return null;
    }
}

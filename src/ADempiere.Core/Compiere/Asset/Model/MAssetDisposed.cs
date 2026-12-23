using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Asset.Model;

/// <summary>
/// Fixed Asset Disposal model.
/// Reduced port of <c>org.compiere.asset.model.MAssetDisposed</c> (455 Java lines): constructors and the static factory the ported
/// <see cref="Compiere.Asset.Model.Validator.FixedAsset"/> validator uses.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors and the document-status constants (from the Java <c>X_A_Asset_Disposed</c>).</para>
/// <para><b>Not ported</b> (documented gap): <c>createAssetDisposed(MInvoiceLine)</c> (it builds the disposal record and its accounting lines)
/// logs a warning and returns <see langword="null"/>; the rest of the 455-line Java class (beforeSave/afterSave, accounting, processIt) is
/// not ported.</para>
/// </remarks>
public class MAssetDisposed : X_A_Asset_Disposed
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAssetDisposed));

    /// <summary>Document status: drafted (Java <c>X_A_Asset_Disposed.DOCSTATUS_Drafted</c>).</summary>
    public const string DOCSTATUS_Drafted = "DR";

    /// <summary>Loads an asset disposal by ID.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_Disposed_ID">the record id.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetDisposed(IDictionary<string, object?> ctx, int A_Asset_Disposed_ID, string? trxName = null)
        : base(ctx, A_Asset_Disposed_ID, trxName)
    {
    }

    /// <summary>Creates a disposal from the current reader row.</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetDisposed(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Creates the asset disposal for an invoice line (Java <c>createAssetDisposed(MInvoiceLine)</c>). Reduced: the disposal creation is not
    /// ported - logs a warning and returns <see langword="null"/>.
    /// </summary>
    /// <param name="invLine">the invoice line.</param>
    /// <returns><see langword="null"/>.</returns>
    public static MAssetDisposed? CreateAssetDisposed(MInvoiceLine invLine)
    {
        Log.Warning("MAssetDisposed.createAssetDisposed is not ported (reduced asset module port) - C_InvoiceLine#" + invLine.GetID());
        return null;
    }
}

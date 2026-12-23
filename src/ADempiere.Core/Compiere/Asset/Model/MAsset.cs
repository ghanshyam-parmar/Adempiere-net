using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Asset.Model;

/// <summary>
/// Fixed Asset model.
/// Reduced port of <c>org.compiere.asset.model.MAsset</c> (827 Java lines): constructors, the static lookups and the members the ported
/// <see cref="Compiere.Asset.Model.Validator.FixedAsset"/> validator uses.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors (by id / from a reader row / from a shipment: the Java shipment constructor sets the ownership and
/// possession flags, the creation date, the help text and the description - <c>DateAcct</c> is not a column of the ported
/// <see cref="X_A_Asset"/>), <see cref="Get"/>, <see cref="GetFromShipment"/>, <see cref="IsFixedAsset"/> (the group flag) and the generated
/// accessors (<c>A_Asset_ID</c>, <c>A_Asset_Group_ID</c>, <c>M_Product_ID</c>, <c>Description</c>, <c>IsActive</c>).</para>
/// <para><b>Not ported</b> (documented gap): the asset-lifecycle logic of the 827-line Java class - <c>beforeSave</c>/<c>afterSave</c>,
/// depreciation, transfer, split, retirement, <c>forASI</c>, <c>createFromInventory</c>, <c>getSummary</c>, the accounting and reporting
/// helpers; they depend on the rest of the asset module (MAssetType, MAssetClass, MAssetAcct, ...).</para>
/// </remarks>
public class MAsset : X_A_Asset
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAsset));

    /// <summary>Loads an asset by ID (Java <c>MAsset(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_ID">the asset id.</param>
    /// <param name="trxName">the transaction.</param>
    public MAsset(IDictionary<string, object?> ctx, int A_Asset_ID, string? trxName = null)
        : base(ctx, A_Asset_ID, trxName)
    {
        if (A_Asset_ID == 0)
        {
            //	Java: setA_Asset_Status(A_ASSET_STATUS_New) - the status constant lives on the Java X_A_Asset; the ported model has the
            //	column only. The new value is the dictionary default (the generated constructor already sets the defaults).
        }
    }

    /// <summary>Creates an asset from the current reader row (Java <c>MAsset(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MAsset(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Creates an asset from a shipment line (Java <c>MAsset(MInOut, MInOutLine, int)</c>): ownership/possession flags off, creation date now,
    /// the "CreatedFromShipment" help text and the line description.
    /// </summary>
    /// <param name="mInOut">the shipment.</param>
    /// <param name="sLine">the shipment line.</param>
    /// <param name="deliveryCount">the delivery count.</param>
    public MAsset(MInOut mInOut, MInOutLine sLine, int deliveryCount)
        : this(mInOut.GetCtx(), 0, mInOut.Get_TrxName())
    {
        _ = deliveryCount;
        IsOwned = "N";
        IsInPosession = "N";
        Set_ValueOfColumn(COLUMNNAME_A_Asset_CreateDate, DateTime.Now);
        var client = MClient.Get(GetCtx());
        Help = Msg.GetMsg(client.GetAD_Language(), "CreatedFromShipment: ", new object[] { mInOut.DocumentNo ?? string.Empty });
        Description = sLine.Description;
        //	Java also sets DateAcct; the ported A_Asset table has no DateAcct column.
    }

    /// <summary>Gets an asset by ID (Java <c>get</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_ID">the asset id.</param>
    /// <param name="trxName">the transaction.</param>
    /// <returns>the asset, or <see langword="null"/>.</returns>
    public static MAsset? Get(IDictionary<string, object?> ctx, int A_Asset_ID, string? trxName)
        => A_Asset_ID <= 0 ? null : new MAsset(ctx, A_Asset_ID, trxName);

    /// <summary>Gets the asset created from a shipment line (Java <c>getFromShipment</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="M_InOutLine_ID">the shipment line id.</param>
    /// <param name="trxName">the transaction.</param>
    /// <returns>the asset, or <see langword="null"/>.</returns>
    public static MAsset? GetFromShipment(IDictionary<string, object?> ctx, int M_InOutLine_ID, string? trxName)
    {
        const string whereClause = X_A_Asset.COLUMNNAME_M_InOutLine_ID + "=?";
        return new Query(ctx, X_A_Asset.Table_Name, whereClause, trxName)
            .SetParameters(M_InOutLine_ID)
            .First<MAsset>();
    }

    /// <summary>Whether the asset's group is a fixed-asset group (Java's <c>!assetGroup.isFixedAsset()</c> check uses the group directly).</summary>
    /// <returns><see langword="true"/> when the group's <c>IsFixedAsset = Y</c>.</returns>
    public bool IsFixedAsset()
    {
        var group = MAssetGroup.Get(GetCtx(), A_Asset_Group_ID);
        return group?.IsFixedAssetGroup() ?? false;
    }

    /// <summary>The product of the asset (Java <c>getM_Product()</c> navigation substitute).</summary>
    /// <returns>the product, or <see langword="null"/>.</returns>
    public MProduct? GetM_Product() => MProduct.Get(GetCtx(), M_Product_ID, Get_TrxName());
}

using Adempiere.Core.Domains.Models;

namespace Compiere.Asset.Model;

/// <summary>
/// Asset Group model.
/// Reduced port of <c>org.compiere.asset.model.MAssetGroup</c> (189 Java lines): constructors, <see cref="Get"/> and the predicate helpers
/// the ported <see cref="Compiere.Asset.Model.Validator.FixedAsset"/> validator uses.
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors, <see cref="Get"/>, <see cref="IsDefault"/> (<c>IsDefault == "Y"</c>), <see cref="IsFixedAsset"/>
/// (<c>IsFixedAsset == "Y"</c>).</para>
/// <para><b>Not ported</b> (documented gap): <c>getDefault_ID</c>, <c>updateAsset</c>, <c>updateAsset</c> cache and the class helpers that
/// depend on the asset-class/type models.</para>
/// </remarks>
public class MAssetGroup : X_A_Asset_Group
{
    /// <summary>Loads an asset group by ID (Java <c>MAssetGroup(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_Group_ID">the group id.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetGroup(IDictionary<string, object?> ctx, int A_Asset_Group_ID, string? trxName = null)
        : base(ctx, A_Asset_Group_ID, trxName)
    {
    }

    /// <summary>Creates a group from the current reader row (Java <c>MAssetGroup(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MAssetGroup(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Gets an asset group by ID (Java <c>get(ctx, A_Asset_Group_ID)</c>; returns <see langword="null"/> for an id &lt;= 0).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="A_Asset_Group_ID">the group id.</param>
    /// <returns>the group, or <see langword="null"/>.</returns>
    public static MAssetGroup? Get(IDictionary<string, object?> ctx, int A_Asset_Group_ID)
    {
        if (A_Asset_Group_ID <= 0)
        {
            return null;
        }

        var group = new MAssetGroup(ctx, A_Asset_Group_ID, null);
        return group.GetID() == A_Asset_Group_ID ? group : null;
    }

    /// <summary>Whether this is the default group (Java <c>isDefault()</c>; named <c>IsDefaultGroup</c> because the generated column property is <c>IsDefault</c>).</summary>
    /// <returns><see langword="true"/> when <c>IsDefault = Y</c>.</returns>
    public bool IsDefaultGroup() => IsDefault == "Y";

    /// <summary>Whether this is a fixed-asset group (Java <c>isFixedAsset()</c>; named <c>IsFixedAssetGroup</c> because the generated property is <c>IsFixedAsset</c>).</summary>
    /// <returns><see langword="true"/> when <c>IsFixedAsset = Y</c>.</returns>
    public bool IsFixedAssetGroup() => IsFixedAsset == "Y";
}

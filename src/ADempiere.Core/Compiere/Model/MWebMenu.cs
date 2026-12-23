using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Web menu entry.
/// Port of <c>org.compiere.model.MWebMenu</c>.
/// </summary>
public class MWebMenu : X_U_WebMenu
{
    /// <summary>Loads the record by ID.</summary>
    public MWebMenu(IDictionary<string, object?> ctx, int uWebMenuId, string? trxName = null)
        : base(ctx, uWebMenuId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MWebMenu(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
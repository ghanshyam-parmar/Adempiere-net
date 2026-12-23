using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Model;

/// <summary>
/// Replenishment calculation contract.
/// Port of <c>org.compiere.model.ReplenishInterface</c>.
/// </summary>
public interface ReplenishInterface
{
    /// <summary>The quantity to order for a replenish record.</summary>
    decimal? GetQtyToOrder(MWarehouse wh, X_T_Replenish replenish);
}

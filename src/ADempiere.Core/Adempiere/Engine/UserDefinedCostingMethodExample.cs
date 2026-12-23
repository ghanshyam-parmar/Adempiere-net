using System.Runtime.InteropServices;
using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Example of a user-defined costing method: creates one cost detail at 100% of the transaction cost.
/// Port of <c>org.adempiere.engine.UserDefinedCostingMethodExample</c> (121 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Env.ZERO</c>/<c>Env.ONEHUNDRED</c> → <c>0m</c>/<c>100m</c>; the Java transaction parameter is the ported
/// <see cref="X_M_Transaction"/> row; <c>MCostDetail.getByTransaction(model, transaction, …)</c> →
/// <see cref="MCostDetail.GetByTransaction(IDocumentLine,X_M_Transaction,int,int,int)"/> (same arguments).</para>
/// <para>The methods the Java class leaves as <c>TODO</c> stubs return <see langword="null"/> / do nothing, exactly as
/// in Java.</para>
/// </remarks>
public class UserDefinedCostingMethodExample : AbstractCostingMethod, ICostingMethod
{
    /// <inheritdoc />
    public override void SetCostingMethod(MAcctSchema accountSchema, X_M_Transaction transaction,
        IDocumentLine model, MCost? dimension, decimal? costThisLevel, decimal? costLowLevel,
        bool? isSalesTransaction)
    {
        this.accountSchema = accountSchema;
        this.transaction = transaction;
        this.dimension = dimension;
        this.costThisLevel = costThisLevel ?? 0m;
        this.costLowLevel = costLowLevel ?? 0m;
        this.model = model;
        this.costingLevel = MProduct.Get(transaction.GetCtx(), transaction.M_Product_ID)!
            .GetCostingLevel(accountSchema, transaction.AD_Org_ID);
        // find if this transaction exist into cost detail
        this.costDetail = MCostDetail.GetByTransaction(model, transaction,
            accountSchema.C_AcctSchema_ID, dimension?.M_CostType_ID ?? 0,
            dimension?.M_CostElement_ID ?? 0);
        this.movementQuantity = transaction.MovementQty;
    }

    /// <inheritdoc />
    public override MCostDetail? Process()
    {
        costDetail = new MCostDetail(transaction!, accountSchema!.C_AcctSchema_ID,
            dimension?.M_CostType_ID ?? 0,
            dimension?.M_CostElement_ID ?? 0, 100m * costThisLevel,
            100m * costThisLevel,
            movementQuantity, transaction!.Get_TrxName());
        costDetail.Set_ValueOfColumn("Description", "Example User Defined Costing Method");
        costDetail.DateAcct = model!.GetDateAcct();
        costDetail.SaveEx();
        return costDetail;
    }

    /// <inheritdoc />
    protected override List<CostComponent> GetCalculatedCosts() => [];

    /// <inheritdoc />
    public override void UpdateAmountCost()
    {
    }

    /// <inheritdoc />
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, int roundingMode) => null;

    /// <inheritdoc />
    public override decimal? GetNewCurrentCostPrice(MCostDetail cost, int scale, MidpointRounding roundingMode)
        => null;

    /// <inheritdoc />
    public override decimal? GetNewAccumulatedAmount(MCostDetail cost) => null;

    /// <inheritdoc />
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale, int roundingMode) => null;

    /// <inheritdoc />
    public override decimal? GetNewCurrentCostPriceLowerLevel(MCostDetail cost, int scale,
        MidpointRounding roundingMode) => null;

    /// <inheritdoc />
    public override decimal? GetNewAccumulatedAmountLowerLevel(MCostDetail cost) => null;

    /// <inheritdoc />
    public override decimal? GetNewAccumulatedQuantity(MCostDetail cost) => null;
}

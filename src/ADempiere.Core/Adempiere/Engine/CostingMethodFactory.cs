using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Adempiere.Engine;

/// <summary>
/// Factory resolving a costing-method implementation for a costing method code.
/// Port of <c>org.adempiere.engine.CostingMethodFactory</c>.
/// </summary>
/// <remarks>
/// Documented substitutions: the Java singleton populates a <c>Class&lt;? extends ICostingMethod&gt;</c> map via
/// <c>Class.forName</c> over <c>MCostType.Classname</c>. The port registers the built-in implementations as
/// <see cref="Type"/> values, then overlays the configured class names through <see cref="Type.GetType(string)"/>.
/// </remarks>
public class CostingMethodFactory
{
    private static readonly CostingMethodFactory s_instance = new();
    private readonly Dictionary<string, Type> s_map = [];

    private CostingMethodFactory()
    {
        s_map[MCostType.COSTINGMETHOD_Fifo] = typeof(FifoLifoCostingMethod);
        s_map[MCostType.COSTINGMETHOD_Lifo] = typeof(FifoLifoCostingMethod);
        s_map[MCostType.COSTINGMETHOD_AverageInvoice] = typeof(AverageInvoiceCostingMethod);
        s_map[MCostType.COSTINGMETHOD_AveragePO] = typeof(AveragePOCostingMethod);
        s_map[MCostType.COSTINGMETHOD_LastInvoice] = typeof(LastInvoiceCostingMethod);
        s_map[MCostType.COSTINGMETHOD_LastPOPrice] = typeof(LastPOPriceCostingMethod);
        s_map[MCostType.COSTINGMETHOD_StandardCosting] = typeof(StandardCostingMethod);
        foreach (var costType in new Query(Env.GetCtx(), I_M_CostType.Table_Name, "", null)
                     .SetOnlyActiveRecords(true)
                     .SetClient_ID()
                     .List<MCostType>())
        {
            var className = costType.Classname;
            if (!string.IsNullOrEmpty(className))
            {
                var type = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
                if (type is null)
                {
                    throw new AdempiereException("No implementation found for costing method "
                                                 + costType.CostingMethod + " - " + className);
                }

                s_map[costType.CostingMethod ?? ""] = type;
            }
        }
    }

    /// <summary>The singleton factory.</summary>
    public static CostingMethodFactory Get() => s_instance;

    /// <summary>A new instance of the costing method implementation.</summary>
    public ICostingMethod GetCostingMethod(string costingMethod)
    {
        if (!s_map.TryGetValue(costingMethod, out var cl))
        {
            throw new AdempiereException("No implementation found for costing method " + costingMethod);
        }

        try
        {
            return (ICostingMethod)Activator.CreateInstance(cl)!;
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }
    }
}

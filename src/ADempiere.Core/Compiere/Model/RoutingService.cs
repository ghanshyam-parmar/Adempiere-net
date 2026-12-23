using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Routing-service contract for manufacturing duration estimates.
/// Port of <c>org.compiere.model.RoutingService</c>.
/// </summary>
public interface RoutingService
{
    /// <summary>Estimates the working time of an order node.</summary>
    decimal? EstimateWorkingTime(I_PP_Order_Node? node, decimal? qty);

    /// <summary>Estimates the working time of a cost collector.</summary>
    decimal? EstimateWorkingTime(I_PP_Cost_Collector? cc);

    /// <summary>Calculates the duration of a workflow node.</summary>
    decimal? CalculateDuration(I_AD_WF_Node? node);

    /// <summary>Calculates the duration of a workflow on a plant.</summary>
    decimal? CalculateDuration(I_AD_Workflow? wf, I_S_Resource? plant, decimal? qty);

    /// <summary>Calculates the duration of a cost collector.</summary>
    decimal? CalculateDuration(I_PP_Cost_Collector? cc);

    /// <summary>The resource base value.</summary>
    decimal? GetResourceBaseValue(int sResourceId, I_PP_Cost_Collector? cc);
}

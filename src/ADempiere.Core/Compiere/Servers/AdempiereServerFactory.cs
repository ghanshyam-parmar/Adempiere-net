using Adempiere.Eevolution.Model;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Factory for the background servers (Java <c>AdempiereServer.create(AdempiereProcessor)</c> and
/// <c>AdempiereServerMgr.startServers</c>).
/// </summary>
/// <remarks>
/// Java's <c>AdempiereServer.create</c> maps every processor model to its server class (<c>RequestProcessor</c>, <c>WorkflowProcessor</c>,
/// <c>AcctProcessor</c>, <c>AlertProcessor</c>, <c>Scheduler</c>, <c>LdapProcessor</c>, <c>ImpProcessor</c>, <c>ProjectProcessor</c>).
/// Java's mapping includes the replication processor (MIMPProcessor -> ReplicationProcessor) and <see cref="Scheduler"/>, <see cref="AcctProcessor"/>, <see cref="WorkflowProcessor"/>, <see cref="AlertProcessor"/>, <see cref="RequestProcessor"/> and <see cref="ProjectProcessor"/> are implemented in this port so far; the other processor types are reported as not ported instead of
/// returning a server that would silently do nothing.
/// </remarks>
public static class AdempiereServerFactory
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AdempiereServerFactory));

    /// <summary>Creates the server for a processor model (Java <c>AdempiereServer.create</c>).</summary>
    /// <param name="model">the processor model (<c>AD_Scheduler</c>, ...).</param>
    /// <returns>the server, or <see langword="null"/> when the processor type is not ported.</returns>
    public static AdempiereServer? Create(object? model)
    {
        switch (model)
        {
            case MScheduler scheduler:
                return new Scheduler(scheduler);
            case MAcctProcessor acctProcessor:
                return new AcctProcessor(acctProcessor);
            case MWorkflowProcessor workflowProcessor:
                return new WorkflowProcessor(workflowProcessor);
            case MAlertProcessor alertProcessor:
                return new AlertProcessor(alertProcessor);
            case MRequestProcessor requestProcessor:
                return new RequestProcessor(requestProcessor);
            case MProjectProcessor projectProcessor:
                return new ProjectProcessor(projectProcessor);
            case MIMPProcessor impProcessor:
                return new ReplicationProcessor(impProcessor);
            case MLdapProcessor ldapProcessor:
                return new LdapProcessor(ldapProcessor);
            case null:
                return null;
            default:
                Log.Warning("AdempiereServer.create: " + model.GetType().Name + " is not ported (only MScheduler/Scheduler and MAcctProcessor/AcctProcessor)");
                return null;
        }
    }
}
using Compiere.Process;

namespace Compiere.Interfaces;

/// <summary>
/// Adempiere application-server service (EJB remote interface): posting, processes, workflows, e-mail and cache.
/// Port of <c>org.compiere.interfaces.Server</c>.
/// </summary>
/// <remarks>
/// Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same
/// contract and the same JNDI/EJB name constants.
/// </remarks>
public interface Server
{
    /// <summary>The JNDI name.</summary>
    public const string JNDI_NAME = "adempiere/Server";

    /// <summary>The EJB name.</summary>
    public const string EJB_NAME = "adempiereServer";

    /// <summary>Posts a document immediately.</summary>
    string? PostImmediate(IDictionary<string, object?> ctx, int adClientId, int adTableId, int recordId,
        bool force, string? trxName);

    /// <summary>Runs a process.</summary>
    ProcessInfo Process(IDictionary<string, object?> ctx, ProcessInfo pi);

    /// <summary>Runs a workflow.</summary>
    ProcessInfo Workflow(IDictionary<string, object?> ctx, ProcessInfo pi, int adWorkflowId);

    /// <summary>Creates an e-mail for a client.</summary>
    Compiere.Util.EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, string? to,
        string? subject, string? message);

    /// <summary>Creates an e-mail for a client and user.</summary>
    Compiere.Util.EMail CreateEMail(IDictionary<string, object?> ctx, int adClientId, int adUserId, string? to,
        string? subject, string? message);

    /// <summary>Executes a task.</summary>
    string? ExecuteTask(int adTaskId);

    /// <summary>Resets the cache for a table/record.</summary>
    int CacheReset(string? tableName, int recordId);

    /// <summary>The server status.</summary>
    string? GetStatus();

    /// <summary>Runs a database procedure.</summary>
    ProcessInfo DbProcess(ProcessInfo processInfo, string? procedureName);
}

using Adempiere.Server.Grpc;
using Compiere.Interfaces;
using Compiere.Process;
using Compiere.Session;
using Compiere.Servers;
using Compiere.Util;
using Grpc.Core;


namespace Adempiere.Server.Services;

/// <summary>
/// gRPC implementation of the ported application-server contract (<see cref="Server"/> / <c>ServerBean</c>).
/// </summary>
/// <remarks>
/// Java exposes these calls through the RMI/EJB <c>ServerRemote</c> interface (JNDI <c>adempiere/Server</c>). .NET has no RMI, so the port
/// defines the same calls in <c>Protos/adempiere.proto</c> and implements them here on top of the in-process <see cref="ServerBean"/>.
/// </remarks>
public sealed class AdempiereServerService : Grpc.AdempiereServer.AdempiereServerBase
{
    private readonly ServerBean m_server;
    private readonly Func<int> m_serverCount;

    /// <summary>Creates the service.</summary>
    /// <param name="server">the server bean.</param>
    /// <param name="serverCount">supplies the number of running background servers.</param>
    public AdempiereServerService(ServerBean server, Func<int> serverCount)
    {
        m_server = server;
        m_serverCount = serverCount;
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<StatusReply> GetStatus(StatusRequest request, ServerCallContext context)
    {
        _ = request;
        _ = context;
        //	Java StatusBean: every value is read from the server's own CConnection (the server's Adempiere.properties).
        var connection = Compiere.Db.Core.CConnection.Get();
        return System.Threading.Tasks.Task.FromResult(new StatusReply
        {
            Ok = true,
            Status = m_server.GetStatus(),
            Servers = m_serverCount(),
            //	Java StatusBean: getDateVersion() = Adempiere.DATE_VERSION, getMainVersion() = Adempiere.MAIN_VERSION.
            Version = Compiere.Adempiere.DATE_VERSION,
            MainVersion = Compiere.Adempiere.MAIN_VERSION,
            Database = DB.GetDatabaseInfo() ?? string.Empty,
            DbType = connection.GetType(),
            DbHost = connection.GetDbHost(),
            DbPort = connection.GetDbPort(),
            DbName = connection.GetDbName() ?? string.Empty,
            DbUid = connection.GetDbUid() ?? string.Empty,
            DbPwd = connection.GetDbPwd() ?? string.Empty,
            ConnectionUrl = connection.GetConnectionURL(),
            FwHost = connection.GetFwHost() ?? string.Empty,
            FwPort = connection.GetFwPort(),
        });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<PostImmediateReply> PostImmediate(PostImmediateRequest request, ServerCallContext context)
    {
        _ = context;
        var clientId = request.ClientId != 0 ? request.ClientId : Env.GetAD_Client_ID(Env.GetCtx());
        var result = m_server.PostImmediate(Env.GetCtx(), clientId, request.TableId, request.RecordId, request.Force, null);
        return System.Threading.Tasks.Task.FromResult(new PostImmediateReply { Ok = true, Result = result ?? string.Empty });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<RunProcessReply> RunProcess(RunProcessRequest request, ServerCallContext context)
    {
        _ = context;
        var processInfo = new ProcessInfo("remote", request.ProcessId, request.TableId, request.RecordId,
            managedTransaction: false);
        _ = m_server.Process(Env.GetCtx(), processInfo);
        return System.Threading.Tasks.Task.FromResult(new RunProcessReply
        {
            Ok = true,
            Error = processInfo.IsError(),
            Summary = processInfo.GetSummary() ?? string.Empty,
            InstanceId = processInfo.GetAD_PInstance_ID(),
        });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<CacheResetReply> CacheReset(CacheResetRequest request, ServerCallContext context)
    {
        _ = context;
        return System.Threading.Tasks.Task.FromResult(new CacheResetReply { Ok = true, Count = m_server.CacheReset(request.Table, request.RecordId) });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<RunProcessReply> RunWorkflow(RunWorkflowRequest request, ServerCallContext context)
    {
        _ = context;
        var processInfo = new ProcessInfo("remote", request.ProcessId, request.TableId, request.RecordId,
            managedTransaction: false);
        _ = m_server.Workflow(Env.GetCtx(), processInfo, request.WorkflowId);
        return System.Threading.Tasks.Task.FromResult(new RunProcessReply
        {
            Ok = true,
            Error = processInfo.IsError(),
            Summary = processInfo.GetSummary() ?? string.Empty,
            InstanceId = processInfo.GetAD_PInstance_ID(),
        });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<RunProcessReply> DbProcess(DbProcessRequest request, ServerCallContext context)
    {
        _ = context;
        var processInfo = new ProcessInfo("remote", request.ProcessId, request.TableId, request.RecordId,
            managedTransaction: false);
        _ = m_server.DbProcess(processInfo, request.ProcedureName);
        return System.Threading.Tasks.Task.FromResult(new RunProcessReply
        {
            Ok = true,
            Error = processInfo.IsError(),
            Summary = processInfo.GetSummary() ?? string.Empty,
            InstanceId = processInfo.GetAD_PInstance_ID(),
        });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<TextReply> ExecuteTask(ExecuteTaskRequest request, ServerCallContext context)
    {
        _ = context;
        return System.Threading.Tasks.Task.FromResult(new TextReply
        {
            Ok = true,
            Text = m_server.ExecuteTask(request.TaskId) ?? string.Empty,
        });
    }

    /// <inheritdoc />
    public override System.Threading.Tasks.Task<EMailReply> CreateEMail(CreateEMailRequest request, ServerCallContext context)
    {
        _ = context;
        var clientId = request.ClientId != 0 ? request.ClientId : Env.GetAD_Client_ID(Env.GetCtx());
        var mail = request.UserId != 0
            ? m_server.CreateEMail(Env.GetCtx(), clientId, request.UserId, request.To, request.Subject, request.Message)
            : m_server.CreateEMail(Env.GetCtx(), clientId, request.To, request.Subject, request.Message);
        return System.Threading.Tasks.Task.FromResult(new EMailReply
        {
            Ok = true,
            SmtpHost = mail.GetSmtpHost() ?? string.Empty,
            SmtpPort = mail.GetPort(),
            Protocol = mail.GetProtocol() ?? string.Empty,
            EncryptionType = mail.GetEncryptionType() ?? string.Empty,
            AuthMechanism = mail.GetAuthMechanism() ?? string.Empty,
            From = mail.GetFrom()?.Address ?? string.Empty,
            To = mail.GetTo()?.Address ?? string.Empty,
            Subject = mail.GetSubject() ?? string.Empty,
            Message = mail.GetMessageHTML() ?? string.Empty,
            Html = true,
        });
    }
}

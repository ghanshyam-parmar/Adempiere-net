using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// OS task (external command) executed locally or on the server.
/// Port of <c>org.compiere.model.MTask</c>.
/// </summary>
public class MTask : X_AD_Task
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTask));

    private Compiere.Util.Task? m_task;

    /// <summary>Loads a task by ID.</summary>
    public MTask(IDictionary<string, object?> ctx, int adTaskId, string? trxName = null)
        : base(ctx, adTaskId, trxName)
    {
    }

    /// <summary>Creates a task from the current reader row.</summary>
    public MTask(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Executes the task's OS command, locally or remotely.</summary>
    public string Execute()
    {
        var cmd = Msg.ParseTranslation(Env.GetCtx(), OS_Command).Trim();
        if (string.IsNullOrEmpty(cmd))
        {
            return "Cannot execute '" + OS_Command + "'";
        }

        if (IsServerProcess == "Y")
        {
            return ExecuteRemote(cmd);
        }

        return ExecuteLocal(cmd);
    }

    /// <summary>Executes the command locally and collects its output.</summary>
    public string ExecuteLocal(string cmd)
    {
        Log.Config(cmd);
        if (m_task is not null && m_task.IsAlive())
        {
            m_task.Interrupt();
        }

        m_task = new Compiere.Util.Task(cmd);
        m_task.Start();

        var sb = new System.Text.StringBuilder();
        while (true)
        {
            // Give it a bit of time.
            try
            {
                Thread.Sleep(500);
            }
            catch (ThreadInterruptedException ie)
            {
                Log.Log(LogLevel.Severe, cmd, ie);
            }

            // Info to user.
            sb.Append(m_task.GetOut())
                .Append("\n-----------\n")
                .Append(m_task.GetErr())
                .Append("\n-----------");

            // Are we done?
            if (!m_task.IsAlive())
            {
                break;
            }
        }

        Log.Config("done");
        return sb.ToString();
    }

    /// <summary>Executes the command remotely (not implemented upstream â€” Java returns a stub string).</summary>
    public string ExecuteRemote(string cmd)
    {
        Log.Config(cmd);
        return "Remote:\n";
    }

    /// <inheritdoc />
    public override string ToString()
        => "MTask[" + GetID() + "-" + Name
           + ";Server=" + (IsServerProcess == "Y")
           + ";" + OS_Command
           + "]";
}

using Compiere.Model;
using Compiere.Process;

namespace Compiere.Util;

/// <summary>
/// State machine wrapper that starts/stops an <see cref="AdempiereServer"/> instance.
/// Port of <c>org.compiere.util.AdempiereService</c>.
/// </summary>
public class AdempiereService : StateEngine
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AdempiereService));

    private AdempiereServer? m_server;
    private readonly Type? m_serverClass;
    private readonly PO? m_processor;

    /// <summary>Creates a service for a processor and a server class.</summary>
    public AdempiereService(PO? processor, Type? serverClass)
    {
        m_processor = processor;
        m_serverClass = serverClass;
    }

    /// <summary>The current server instance (state refreshed first).</summary>
    public AdempiereServer? GetCompierServer()
    {
        GetState();
        return m_server;
    }

    /// <inheritdoc />
    public override string GetState()
    {
        if (IsRunning())
        {
            if (m_server is null || !m_server.IsAlive())
            {
                Terminate();
            }
        }

        return base.GetState();
    }

    /// <inheritdoc />
    public override bool Start()
    {
        if (!base.Start())
        {
            return false;
        }

        var ok = false;
        try
        {
            m_server = CreateServer();
            m_server?.SetProcessor(m_processor);
            m_server?.Start();
            ok = true;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "start", ex);
            ok = false;
        }

        if (!ok)
        {
            return Abort();
        }

        Log.Info("start - " + ok);
        GetState();
        return ok;
    }

    /// <inheritdoc />
    public override bool Resume()
    {
        if (!base.Resume())
        {
            return false;
        }

        var ok = false;
        try
        {
            m_server = CreateServer();
            m_server?.SetProcessor(m_processor);
            m_server?.Start();
            ok = true;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "resume", ex);
            ok = false;
        }

        if (!ok)
        {
            return Abort();
        }

        Log.Info("resume - " + ok);
        GetState();
        return ok;
    }

    /// <inheritdoc />
    public override bool Complete()
    {
        if (!base.Complete())
        {
            return false;
        }

        var ok = false;
        if (m_server is not null && m_server.IsAlive())
        {
            try
            {
                m_server.Interrupt();
                m_server.Join();
                ok = true;
            }
            catch
            {
                return Abort();
            }
        }

        Log.Info("complete - " + ok);
        return ok;
    }

    /// <inheritdoc />
    public override bool Suspend()
    {
        if (!base.Suspend())
        {
            return false;
        }

        var ok = false;
        if (m_server is not null && m_server.IsAlive())
        {
            try
            {
                m_server.Interrupt();
                m_server.Join();
                ok = true;
            }
            catch
            {
                return Abort();
            }
        }

        Log.Info("suspend - " + ok);
        return ok;
    }

    /// <inheritdoc />
    public override bool Abort()
    {
        if (base.Abort())
        {
            if (m_server is not null && m_server.IsAlive())
            {
                try
                {
                    m_server.Interrupt();
                }
                catch
                {
                    // Java also swallows this.
                }
            }

            Log.Info("abort - done");
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override bool Terminate()
    {
        if (base.Terminate())
        {
            if (m_server is not null && m_server.IsAlive())
            {
                try
                {
                    m_server.Interrupt();
                }
                catch
                {
                    // Java also swallows this.
                }
            }

            Log.Info("terminate - done");
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override string ToString() => "AdempiereService[" + GetStateInfo() + " - " + m_server + "]";

    private AdempiereServer? CreateServer()
    {
        if (m_serverClass is null)
        {
            return null;
        }

        return (AdempiereServer?)Activator.CreateInstance(m_serverClass);
    }
}

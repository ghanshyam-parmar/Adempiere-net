using Compiere.Util;

namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.SessionContextListener</c> (262 J): the ZK session-context listener.
/// The ZK Execution/Desktop/Session/ServerPush types are not ported; the listener takes the session/execution handle
/// directly (a session id string or a context dictionary).</summary>
public class SessionContextListener
{
    /// <summary>servlet.sessionId.</summary>
    public const string SERVLET_SESSION_ID = "servlet.sessionId";

    /// <summary>Java <c>init(Execution executionCleanup, Execution parentCleanup)</c> / <c>init(Component, Event)</c>:
    /// when a parent execution exists, refresh the context from the session; returns true.</summary>
    public bool init(object? executionCleanup, object? parentCleanup)
    {
        if (parentCleanup is not null && executionCleanup is not null)
        {
            setContextForSession(executionCleanup);
        }

        return true;
    }

    /// <summary>Java <c>cleanup(Execution executionCleanup, Execution parentCleanup, List errors)</c> /
    /// <c>cleanup(Component, Event, List)</c>: disposes the server context.</summary>
    public void cleanup(object? executionCleanup, object? parentCleanup, System.Collections.IList? errors)
        => ServerContext.dispose();

    /// <summary>Java <c>cleanup(Desktop desktopClean)</c>: disposes the server context.</summary>
    public void cleanup(object? desktopClean) => ServerContext.dispose();

    /// <summary>Java <c>prepare(Component component, Event event)</c>: refresh the context from the session.</summary>
    public void prepare(object? component, object? eventArg)
    {
        if (component is not null)
        {
            setContextForSession(component);
        }
    }

    /// <summary>Java <c>beforeResume(Component component, Event event)</c>: refresh the context from the session.</summary>
    public void beforeResume(object? component, object? eventArg)
    {
        if (component is not null)
        {
            setContextForSession(component);
        }
    }

    /// <summary>Java <c>afterResume(Component component, Event event)</c>: refresh the context from the session.</summary>
    public void afterResume(object? component, object? eventArg)
    {
        if (component is not null)
        {
            setContextForSession(component);
        }
    }

    /// <summary>Java <c>abortResume(Component component, Event event)</c>: refresh the context from the session.</summary>
    public void abortResume(object? component, object? eventArg)
    {
        if (component is not null)
        {
            setContextForSession(component);
        }
    }

    /// <summary>Java <c>complete(Component component, Event event)</c>: refresh the context from the session when the
    /// current server context is not valid for the execution.</summary>
    public void complete(object? component, object? eventArg)
    {
        if (component is not null && !isValidContext(component))
        {
            setContextForSession(component);
        }
    }

    /// <summary>Java <c>isValidContext(Execution execution)</c>: the server context must carry the execution's session
    /// id and the same AD_Client_ID / AD_User_ID / AD_Role_ID as the session context.</summary>
    public static bool isValidContext(object? execution)
    {
        var ctx = ServerContext.getCurrentInstance();
        if (ctx is null)
        {
            return false;
        }

        var sessionId = getSessionId(execution);
        if (sessionId is null)
        {
            return false;
        }

        //	verify ctx
        var existsSessionId = ctx.TryGetValue(SERVLET_SESSION_ID, out var value) ? value?.ToString() : null;
        if (existsSessionId is null || existsSessionId != sessionId)
        {
            return false;
        }

        var maybeSessionContext = SessionManager.getSessionContext(sessionId);
        if (maybeSessionContext is null)
        {
            return true;
        }

        if (Env.GetAD_Client_ID(maybeSessionContext) != Env.GetAD_Client_ID(ctx))
        {
            return false;
        }

        if (Env.GetAD_User_ID(maybeSessionContext) != Env.GetAD_User_ID(ctx))
        {
            return false;
        }

        if (Env.GetAD_Role_ID(maybeSessionContext) != Env.GetAD_Role_ID(ctx))
        {
            return false;
        }

        return true;
    }

    /// <summary>Java <c>setContextForSession(Execution execution)</c>: gets the servlet thread-local context from the
    /// session registry and makes it the current ServerContext.</summary>
    public static void setContextForSession(object? execution)
    {
        var sessionId = getSessionId(execution);
        if (sessionId is null)
        {
            return;
        }

        var sessionContext = SessionManager.getSessionContext(sessionId);
        if (sessionContext is not null)
        {
            ServerContext.setCurrentInstance(sessionContext);
        }
    }

    /// <summary>The session id of an execution handle: a session id string or a context dictionary carrying
    /// <see cref="SERVLET_SESSION_ID"/> (the ZK session/execution layer is not ported).</summary>
    private static string? getSessionId(object? execution)
    {
        if (execution is string sessionId)
        {
            return sessionId;
        }

        if (execution is IDictionary<string, object?> context
            && context.TryGetValue(SERVLET_SESSION_ID, out var value))
        {
            return value?.ToString();
        }

        return null;
    }
}

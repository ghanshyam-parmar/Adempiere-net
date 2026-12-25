namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.SessionContextListener</c> (262 J, partial): the ZK session-context listener.</summary>
public class SessionContextListener
{
    /// <summary>servlet.sessionId.</summary>
    public const string SERVLET_SESSION_ID = "servlet.sessionId";

    /// <summary>Java <c>init(Execution, Execution)</c>.</summary>
    public void init(object? executionCleanup, object? parentCleanup)
    {
    }

    /// <summary>Java <c>cleanup(Execution, Execution, List)</c>.</summary>
    public void cleanup(object? executionCleanup, object? parentCleanup, System.Collections.IList? errors)
    {
    }
}

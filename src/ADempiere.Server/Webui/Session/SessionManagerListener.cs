namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.SessionManagerListener</c> (96 J, partial): the HTTP session listener.</summary>
public class SessionManagerListener
{
    /// <summary>Java <c>sessionCreated(HttpSessionEvent)</c>.</summary>
    public void SessionCreated(string? sessionId) => SessionManager.CreateSession(sessionId);

    /// <summary>Java <c>sessionDestroyed(HttpSessionEvent)</c>.</summary>
    public void SessionDestroyed(string? sessionId)
    {
        if (sessionId is not null)
        {
            SessionManager.ClearSession(sessionId);
        }
    }
}

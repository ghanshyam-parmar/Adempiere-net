namespace org.adempiere.webui.@event;

public class TokenEvent : ZkEvent
{
    /// <summary>onUserToken.</summary>
    public const string ON_USER_TOKEN = "onUserToken";

    /// <summary>Creates the event.</summary>
    public TokenEvent(string name, object? target, object? data) : base(name, target, data)
    {
    }
}

/// <summary>Port of <c>ZoomEvent</c> (32 J; extends ZK Event).</summary>

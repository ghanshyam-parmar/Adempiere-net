using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Substitute for the ZK <c>Command</c> base used by TokenCommand/ZoomCommand/DrillCommand.</summary>
public abstract class Command
{
    /// <summary>The command id.</summary>
    public string Id { get; }

    /// <summary>The flags.</summary>
    public int Flags { get; }

    /// <summary>Java ctor.</summary>
    protected Command(string id, int flags)
    {
        Id = id;
        Flags = flags;
    }

    /// <summary>Java <c>process(AuRequest)</c> - the ZK AU request is not ported; the port takes the request data.</summary>
    protected abstract void process(object? request);
}

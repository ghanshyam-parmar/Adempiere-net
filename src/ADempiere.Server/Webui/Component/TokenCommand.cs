using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.TokenCommand</c> (50 J, partial): posts the TokenEvent (ZK event post not ported).</summary>
public class TokenCommand : Command
{
    /// <summary>Java ctor.</summary>
    public TokenCommand(string id, int flags) : base(id, flags)
    {
    }

    /// <inheritdoc />
    protected override void Process(object? request)
    {
    }
}

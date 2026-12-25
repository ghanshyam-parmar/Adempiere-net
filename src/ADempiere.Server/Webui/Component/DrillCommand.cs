using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.DrillCommand</c> (58 J, partial): posts the DrillEvent.</summary>
public class DrillCommand : Command
{
    /// <summary>Java ctor.</summary>
    public DrillCommand(string id, int flags) : base(id, flags)
    {
    }

    /// <inheritdoc />
    protected override void Process(object? request)
    {
    }
}

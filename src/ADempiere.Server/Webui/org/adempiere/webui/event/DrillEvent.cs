namespace org.adempiere.webui.@event;

public class DrillEvent : ZkEvent
{
    /// <summary>onDrillDown.</summary>
    public const string ON_DRILL_DOWN = "onDrillDown";

    /// <summary>onDrillAcross.</summary>
    public const string ON_DRILL_ACROSS = "onDrillAcross";

    /// <summary>Creates the event.</summary>
    public DrillEvent(string name, object? target, object? data) : base(name, target, data)
    {
    }
}

/// <summary>Port of <c>MenuListener</c> (29 J).</summary>

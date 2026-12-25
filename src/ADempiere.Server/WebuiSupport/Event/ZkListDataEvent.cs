namespace org.adempiere.webui.@event;

public class ZkListDataEvent
{
    /// <summary>CONTENTS_CHANGED.</summary>
    public const int CONTENTS_CHANGED = 0;

    /// <summary>INTERVAL_ADDED.</summary>
    public const int INTERVAL_ADDED = 1;

    /// <summary>INTERVAL_REMOVED.</summary>
    public const int INTERVAL_REMOVED = 2;

    /// <summary>The event type.</summary>
    public int Type { get; }

    /// <summary>Java <c>ListDataEvent(Object source, int type, int index0, int index1)</c>.</summary>
    protected ZkListDataEvent(int type)
    {
        Type = type;
    }
}

/// <summary>Port of <c>ActionEvent</c> (80 J).</summary>

namespace org.adempiere.webui.@event;

public interface ContextMenuListener
{
    /// <summary>Handles the menu event (Java <c>onMenu</c>).</summary>
    void onMenu(ContextMenuEvent evt);
}

/// <summary>Port of <c>DrillEvent</c> (33 J; extends ZK Event).</summary>

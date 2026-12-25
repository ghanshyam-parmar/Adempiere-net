namespace org.adempiere.webui;

/// <summary>Substitute for the ZK component <c>getUuid()</c> used by LayoutUtils.sendDeferLayoutEvent.</summary>
public interface ILayoutComponent
{
    /// <summary>Java <c>Component.getUuid()</c>.</summary>
    string? Uuid { get; }
}

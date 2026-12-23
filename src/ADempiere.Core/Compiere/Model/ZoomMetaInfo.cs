namespace Compiere.Model;

/// <summary>
/// Zoom target metadata (window/tab and names for a zoom action).
/// Port of <c>org.compiere.model.ZoomMetaInfo</c>.
/// </summary>
public class ZoomMetaInfo
{
    private readonly int pOWindowId;
    private readonly int windowId;
    private readonly int pOTabId;
    private readonly int tabId;
    private readonly string? pOName;
    private readonly string? name;
    private readonly string? targetTableName;

    /// <summary>Creates zoom metadata.</summary>
    public ZoomMetaInfo(int windowId, int pOWindowId, int tabId, int pOTabId, string? name, string? pOName,
        string? targetTableName)
    {
        this.windowId = windowId;
        this.pOWindowId = pOWindowId;
        this.tabId = tabId;
        this.pOTabId = pOTabId;
        this.name = name;
        this.pOName = pOName;
        this.targetTableName = targetTableName;
    }

    /// <summary>The target table name.</summary>
    public string? GetTargetTableName() => targetTableName;

    /// <summary>The parent window id.</summary>
    public int GetpOWindowId() => pOWindowId;

    /// <summary>The window id.</summary>
    public int GetWindowId() => windowId;

    /// <summary>The parent tab id.</summary>
    public int GetpOTabId() => pOTabId;

    /// <summary>The tab id.</summary>
    public int GetTabId() => tabId;

    /// <summary>The parent name.</summary>
    public string? GetpOName() => pOName;

    /// <summary>The name.</summary>
    public string? GetName() => name;

    /// <inheritdoc />
    public override string ToString()
        => "ZoomMetaInfo [pOWindowId=" + pOWindowId + ", windowId=" + windowId + ", pOTabId=" + pOTabId
           + ", tabId=" + tabId + ", pOName=" + pOName + ", name=" + name + "]";
}

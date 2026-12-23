using Compiere.MiniGrid;

namespace Compiere.Model;

/// <summary>
/// Embedded info-window descriptor (info window + table + link column).
/// Port of <c>org.compiere.model.EmbedWinInfo</c>.
/// </summary>
public class EmbedWinInfo
{
    private readonly MInfoWindow infowin;
    private readonly IMiniTable infoTbl;
    private readonly string? infoSql;
    private readonly string? linkColumnSql;
    private readonly MInfoColumn linkInfoColumn;
    private readonly string? linkColumnName;

    /// <summary>Creates the descriptor.</summary>
    public EmbedWinInfo(MInfoWindow iw, IMiniTable mt, string? isql, string? linkName, MInfoColumn linkColumn)
    {
        infowin = iw;
        infoTbl = mt;
        infoSql = isql;
        linkColumnSql = linkName;
        linkInfoColumn = linkColumn;
        linkColumnName = linkColumn.Name;
    }

    /// <summary>The info window.</summary>
    public MInfoWindow GetInfowin() => infowin;

    /// <summary>The info table.</summary>
    public IMiniTable GetInfoTbl() => infoTbl;

    /// <summary>The info SQL.</summary>
    public string? GetInfoSql() => infoSql;

    /// <summary>The link column definition.</summary>
    public MInfoColumn GetLinkColumn() => linkInfoColumn;

    /// <summary>The link column SQL.</summary>
    public string? GetLinkColumnSql() => linkColumnSql;

    /// <summary>The link column name.</summary>
    public string? GetLinkColumnName() => linkColumnName;
}

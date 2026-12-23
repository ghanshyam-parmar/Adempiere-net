using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Dashboard content entry.
/// Port of <c>org.compiere.model.MDashboardContent</c>.
/// </summary>
/// <remarks>
/// <c>getForSessionColumnCount</c> uses a direct <c>COUNT(DISTINCT ...)</c> because the port's
/// <see cref="Query"/> has no aggregate support, and the session query omits Java's
/// <c>setApplyAccessFilter(true, false)</c> (the access filter itself is a documented Query gap).
/// </remarks>
public class MDashboardContent : X_PA_DashboardContent
{
    private int? m_AD_Menu_ID;

    /// <summary>The number of columns used by the session dashboard.</summary>
    public static int GetForSessionColumnCount()
    {
        var sql = "SELECT COUNT(DISTINCT " + COLUMNNAME_ColumnNo + ") FROM " + Table_Name
                  + " WHERE IsActive='Y'";
        return DB.GetSQLValue(null, sql);
    }

    /// <summary>The dashboard contents of the session, ordered by column/client/line.</summary>
    public static MDashboardContent[] GetForSession()
        => [.. GetForSessionQuery().List<MDashboardContent>()];

    /// <summary>The session query (active records, ordered).</summary>
    public static Query GetForSessionQuery()
        => new Query(Env.GetCtx(), Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(COLUMNNAME_ColumnNo + "," + COLUMNNAME_AD_Client_ID + "," + COLUMNNAME_Line);

    /// <summary>Loads dashboard content by ID.</summary>
    public MDashboardContent(IDictionary<string, object?> ctx, int paDashboardContentId, string? trxName = null)
        : base(ctx, paDashboardContentId, trxName)
    {
    }

    /// <summary>Creates dashboard content from the current reader row.</summary>
    public MDashboardContent(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The menu id of the dashboard's window (-1 when it has none).</summary>
    public int GetAD_Menu_ID()
    {
        if (m_AD_Menu_ID is not null)
        {
            return m_AD_Menu_ID.Value;
        }

        var adWindowId = Get_ValueAsInt(GetColumnIndex("AD_Window_ID"));
        if (adWindowId <= 0)
        {
            m_AD_Menu_ID = -1;
            return m_AD_Menu_ID.Value;
        }

        var menu = new Query(GetCtx(), MMenu.Table_Name, MMenu.COLUMNNAME_AD_Window_ID + "=?", null)
            .SetParameters(adWindowId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MMenu.COLUMNNAME_AD_Menu_ID + " DESC")
            .First<MMenu>();

        m_AD_Menu_ID = menu?.GetID() ?? 0;
        return m_AD_Menu_ID.Value;
    }

    /// <summary>The menu of the dashboard window, or <see langword="null"/>.</summary>
    public I_AD_Menu? GetAD_Menu()
        => (I_AD_Menu?)MTable.Get(GetCtx(), I_AD_Menu.Table_Name)
            ?.GetPO(GetAD_Menu_ID(), Get_TrxName());
}

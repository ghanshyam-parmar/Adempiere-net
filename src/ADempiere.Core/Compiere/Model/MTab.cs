using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Window tab.
/// Port of <c>org.compiere.model.MTab</c>.
/// </summary>
/// <remarks>
/// Documented substitutions: <c>M_Element</c> is not ported, so <see cref="MField"/> resolves its terminology through a
/// generic <c>AD_Element</c> query; the ASP field filter is the Java SQL verbatim; <c>getDuplicated()</c> uses
/// <see cref="PO.ShallowClone"/> instead of Java's deep <c>clone()</c>.
/// </remarks>
public class MTab : X_AD_Tab
{
    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    private static readonly CCache<string, List<MField>> cacheASPFields = new(I_AD_Field.Table_Name, 20);
    private static readonly CCache<int, MTab> s_cache = new(Table_Name, 20);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MTab));

    private MField[]? m_fields;

    /// <summary>Loads a tab by ID.</summary>
    public MTab(IDictionary<string, object?> ctx, int adTabId, string? trxName = null)
        : base(ctx, adTabId, trxName)
    {
        if (adTabId == 0)
        {
            EntityType = ENTITYTYPE_UserMaintained; // U
            HasTree = "N";
            IsReadOnly = "N";
            IsSingleRow = "N";
            IsSortTab = "N"; // N
            IsTranslationTab = "N";
            SeqNo = 0;
            TabLevel = 0;
            IsInsertRecord = "Y";
            IsAdvancedTab = "N";
        }
    }

    /// <summary>Creates a tab from the current reader row.</summary>
    public MTab(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a tab for a window.</summary>
    public MTab(MWindow parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_Window_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("AD_Window_ID")));
        EntityType = parent.EntityType;
    }

    /// <summary>Creates a tab by copying another tab into a window.</summary>
    public MTab(MWindow parent, MTab from)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        CopyValues(from, this);
        SetClientOrg(parent);
        Set_ValueNoCheck("AD_Window_ID", parent.Get_ValueAsInt(parent.GetColumnIndex("AD_Window_ID")));
        EntityType = parent.EntityType;
    }

    /// <summary>The fields of the tab, ordered by sequence.</summary>
    public MField[] GetFields(bool reload, string? trxName)
    {
        if (m_fields is not null && !reload)
        {
            return m_fields;
        }

        const string Sql = "SELECT * FROM AD_Field WHERE AD_Tab_ID=? ORDER BY SeqNo";
        var list = new List<MField>();
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [Get_ValueAsInt(GetColumnIndex("AD_Tab_ID"))], trxName);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MField(GetCtx(), reader, trxName));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        //
        m_fields = [.. list];
        return m_fields;
    }

    private static CLogger Log => s_log;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // UPDATE AD_Tab SET IsInsertRecord='N' WHERE IsInsertRecord='Y' AND IsReadOnly='Y'.
        if (IsReadOnly == "Y" && IsInsertRecord == "Y")
        {
            IsInsertRecord = "N";
        }

        // RF[2826384].
        if (IsSortTab == "Y")
        {
            if (Get_ValueAsInt(GetColumnIndex("AD_ColumnSortOrder_ID")) == 0)
            {
                throw new FillMandatoryException("AD_ColumnSortOrder_ID");
            }
        }

        return true;
    }

    /// <summary>The tab id of a window and tab name, or -1 on error.</summary>
    public static int GetTab_ID(int adWindowId, string? tabName)
    {
        var retValue = 0;
        const string Sql = "SELECT AD_Tab_ID FROM AD_Tab WHERE AD_Window_ID= ?  AND Name = ?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adWindowId, tabName]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
            retValue = -1;
        }

        return retValue;
    }

    /// <summary>A shallow copy of the tab, or <see langword="null"/>.</summary>
    public MTab? GetDuplicated()
    {
        try
        {
            return (MTab)ShallowClone();
        }
        catch (Exception e)
        {
            s_log.Warning("Error " + e.Message);
        }

        // Default.
        return null;
    }

    /// <inheritdoc />
    public override string ToString()
        => Get_ValueAsInt(GetColumnIndex("AD_Tab_ID")) + " " + Name + " - " + IsActive;

    /// <summary>The cached tab, or <see langword="null"/>.</summary>
    public static MTab? Get(IDictionary<string, object?> ctx, int tabId)
    {
        var cached = s_cache.Get(tabId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MTab(ctx, tabId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(tabId, retValue);
        }

        return retValue;
    }

    /// <summary>The ASP-visible fields of the tab.</summary>
    public List<MField> GetASPFields()
    {
        var client = MClient.Get(GetCtx());
        var key = Get_ValueAsInt(GetColumnIndex("AD_Tab_ID")) + "|" + client.AD_Client_ID + "|"
                  + Env.GetAD_Language(GetCtx());
        var cached = cacheASPFields.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var whereClause = new System.Text.StringBuilder(COLUMNNAME_AD_Tab_ID + " = ?");
        if (client.IsUseASP == "Y")
        {
            var aSPFilter =
                " AND ((AD_Field_ID IN ( "
                // ASP subscribed fields for client.
                + "              SELECT f.AD_Field_ID "
                + "                FROM ASP_Field f, ASP_Tab t, ASP_Window w, ASP_Level l, ASP_ClientLevel cl "
                + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND cl.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND f.ASP_Tab_ID = t.ASP_Tab_ID "
                + "                 AND t.ASP_Window_ID = w.ASP_Window_ID "
                + "                 AND f.IsActive = 'Y' "
                + "                 AND t.IsActive = 'Y' "
                + "                 AND w.IsActive = 'Y' "
                + "                 AND l.IsActive = 'Y' "
                + "                 AND cl.IsActive = 'Y' "
                + "                 AND f.ASP_Status = 'S') "
                + "        OR AD_Tab_ID IN ( "
                // ASP subscribed fields for client.
                + "              SELECT t.AD_Tab_ID "
                + "                FROM ASP_Tab t, ASP_Window w, ASP_Level l, ASP_ClientLevel cl "
                + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND cl.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND t.ASP_Window_ID = w.ASP_Window_ID "
                + "                 AND t.IsActive = 'Y' "
                + "                 AND w.IsActive = 'Y' "
                + "                 AND l.IsActive = 'Y' "
                + "                 AND cl.IsActive = 'Y' "
                + "                 AND t.AllFields = 'Y' "
                + "                 AND t.ASP_Status = 'S') "
                + "        OR AD_Field_ID IN ( "
                // ASP show exceptions for client.
                + "              SELECT AD_Field_ID "
                + "                FROM ASP_ClientException ce "
                + "               WHERE ce.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND ce.IsActive = 'Y' "
                + "                 AND ce.AD_Field_ID IS NOT NULL "
                + "                 AND ce.ASP_Status = 'S') "
                + "       ) "
                + "   AND AD_Field_ID NOT IN ( "
                // Minus ASP hide exceptions for client.
                + "          SELECT AD_Field_ID "
                + "            FROM ASP_ClientException ce "
                + "           WHERE ce.AD_Client_ID = " + client.AD_Client_ID
                + "             AND ce.IsActive = 'Y' "
                + "             AND ce.AD_Field_ID IS NOT NULL "
                + "             AND ce.ASP_Status = 'H')" // Hide
                // Just customization.
                + " OR EXISTS(SELECT 1 FROM ASP_Level l "
                + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
                + "				WHERE cl.AD_Client_ID = " + client.AD_Client_ID
                + "				AND l.IsActive = 'Y' "
                + "				AND cl.IsActive = 'Y' "
                + "				AND l.Type = 'C') " // Show
                + ")";
            whereClause.Append(aSPFilter);
        }

        // Get from query.
        var retValue = new Query(GetCtx(), I_AD_Field.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Tab_ID")))
            .SetOrderBy(I_AD_Field.COLUMNNAME_SeqNo)
            .List<MField>();
        if (retValue.Count > 0)
        {
            cacheASPFields.Put(key, retValue);
        }

        // Default return.
        return retValue;
    }
}

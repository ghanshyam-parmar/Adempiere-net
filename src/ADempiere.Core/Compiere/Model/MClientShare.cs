using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Client data sharing rules per table.
/// Port of <c>org.compiere.model.MClientShare</c>.
/// </summary>
public class MClientShare : X_AD_ClientShare
{
    /// <summary>All records are shared at client level.</summary>
    public const string SHARETYPE_ClientAllShared = "C";

    /// <summary>Records are not shared across organizations.</summary>
    public const string SHARETYPE_OrgNotShared = "O";

    private static readonly CCache<string, bool> Shares = new("AD_ClientShare", 10, 120); // 2h
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MClientShare));

    private MTable? m_table;

    /// <summary>Loads a client share rule by ID.</summary>
    public MClientShare(IDictionary<string, object?> ctx, int adClientShareId, string? trxName = null)
        : base(ctx, adClientShareId, trxName)
    {
    }

    /// <summary>Creates a client share rule from the current reader row.</summary>
    public MClientShare(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Whether the table is shared at client level only.</summary>
    public static bool IsClientLevelOnly(int adClientId, int adTableId)
    {
        var share = IsShared(adClientId, adTableId);
        return share is true;
    }

    /// <summary>Whether the table is organization level only.</summary>
    public static bool IsOrgLevelOnly(int adClientId, int adTableId)
    {
        var share = IsShared(adClientId, adTableId);
        return share is false;
    }

    /// <summary>Loads the share flag of a client/table pair, or <see langword="null"/>.</summary>
    private static bool? IsShared(int adClientId, int adTableId)
    {
        // Load.
        if (Shares.Size() == 0)
        {
            const string Sql = "SELECT AD_Client_ID, AD_Table_ID, ShareType "
                               + "FROM AD_ClientShare WHERE ShareType<>'x' AND IsActive='Y'";
            try
            {
                using var statement = DB.PrepareStatement(Sql);
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    var clientId = reader.GetInt32(0);
                    var tableId = reader.GetInt32(1);
                    var key = clientId.ToString(CultureInfo.InvariantCulture) + "_"
                              + tableId.ToString(CultureInfo.InvariantCulture);
                    var shareType = reader.GetString(2);
                    if (shareType == SHARETYPE_ClientAllShared)
                    {
                        Shares.Put(key, true);
                    }
                    else if (shareType == SHARETYPE_OrgNotShared)
                    {
                        Shares.Put(key, false);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, Sql, ex);
            }

            if (Shares.Size() == 0) // Put in something
            {
                Shares.Put("0_0", true);
            }
        }

        var lookupKey = adClientId.ToString(CultureInfo.InvariantCulture) + "_"
                        + adTableId.ToString(CultureInfo.InvariantCulture);
        return Shares.ContainsKey(lookupKey) ? Shares.Get(lookupKey) : null;
    }

    /// <summary>Clears the share cache.</summary>
    public static void ResetCache() => Shares.Clear();

    /// <summary>Whether all records are shared at client level.</summary>
    public bool IsClientLevelOnly() => ShareType == SHARETYPE_ClientAllShared;

    /// <summary>Whether records are not shared across organizations.</summary>
    public bool IsOrgLevelOnly() => ShareType == SHARETYPE_OrgNotShared;

    /// <summary>The table of this rule.</summary>
    public MTable? GetTable()
    {
        m_table ??= MTable.Get(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Table_ID")));
        return m_table;
    }

    /// <summary>The table name of this rule.</summary>
    public string? GetTableName() => GetTable()?.GetTableName();

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (IsActive == "Y")
        {
            SetDataToLevel();
            ListChildRecords();
        }

        return true;
    }

    /// <summary>Applies the share level to the records of the table.</summary>
    public string SetDataToLevel()
    {
        var info = "-";
        if (IsClientLevelOnly())
        {
            var sql = new StringBuilder("UPDATE ")
                .Append(GetTableName())
                .Append(" SET AD_Org_ID=0 WHERE AD_Org_ID<>0 AND AD_Client_ID=?");
            var no = DB.ExecuteUpdate(sql.ToString(), new object?[] { Get_ValueAsInt(GetColumnIndex("AD_Client_ID")) },
                Get_TrxName());
            info = GetTableName() + " set to Shared #" + no;
            Log.Info(info);
        }
        else if (IsOrgLevelOnly())
        {
            var sql = new StringBuilder("SELECT COUNT(*) FROM ")
                .Append(GetTableName())
                .Append(" WHERE AD_Org_ID=0 AND AD_Client_ID=?");
            var no = DB.GetSQLValue(Get_TrxName(), sql.ToString(), Get_ValueAsInt(GetColumnIndex("AD_Client_ID")));
            info = GetTableName() + " Shared records #" + no;
            Log.Info(info);
        }

        return info;
    }

    /// <summary>Lists the child tables of this table.</summary>
    public string ListChildRecords()
    {
        var info = new StringBuilder();
        const string Sql = "SELECT AD_Table_ID, TableName "
                           + "FROM AD_Table t "
                           + "WHERE AccessLevel='3' AND IsView='N'"
                           + " AND EXISTS (SELECT * FROM AD_Column c "
                           + "WHERE t.AD_Table_ID=c.AD_Table_ID"
                           + " AND c.IsParent='Y'"
                           + " AND c.ColumnName IN (SELECT ColumnName FROM AD_Column cc "
                           + "WHERE cc.IsKey='Y' AND cc.AD_Table_ID=?))";

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { Get_ValueAsInt(GetColumnIndex("AD_Table_ID")) });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var tableName = reader.GetString(1);
                if (info.Length != 0)
                {
                    info.Append(", ");
                }

                info.Append(tableName);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        Log.Info(info.ToString());
        return info.ToString();
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        return true;
    }
}

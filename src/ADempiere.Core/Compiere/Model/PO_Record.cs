using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Table/record relationship validation and cascade deletion for <c>AD_Table_ID</c>/<c>Record_ID</c> links.
/// Port of <c>org.compiere.model.PO_Record</c>.
/// </summary>
public static class PO_Record
{
    /// <summary>Parent tables.</summary>
    private static readonly int[] s_parents =
    [
        X_C_Order.Table_ID,
        X_CM_Container.Table_ID
    ];

    /// <summary>Parent table names.</summary>
    private static readonly string[] s_parentNames =
    [
        X_C_Order.Table_Name,
        X_CM_Container.Table_Name
    ];

    /// <summary>Parent child tables.</summary>
    private static readonly int[] s_parentChilds =
    [
        X_C_OrderLine.Table_ID,
        X_CM_Container_Element.Table_ID
    ];

    /// <summary>Parent child table names.</summary>
    private static readonly string[] s_parentChildNames =
    [
        X_C_OrderLine.Table_Name,
        X_CM_Container_Element.Table_Name
    ];

    /// <summary>Cascade table ids.</summary>
    private static readonly int[] s_cascades =
    [
        X_AD_Attachment.Table_ID,
        X_AD_Archive.Table_ID,
        X_K_Index.Table_ID,
        X_AD_Note.Table_ID,
        X_AD_RecentItem.Table_ID
    ];

    /// <summary>Cascade table names.</summary>
    private static readonly string[] s_cascadeNames =
    [
        X_AD_Attachment.Table_Name,
        X_AD_Archive.Table_Name,
        X_K_Index.Table_Name,
        X_AD_Note.Table_Name,
        X_AD_RecentItem.Table_Name
    ];

    /// <summary>Restrict table ids.</summary>
    private static readonly int[] s_restricts =
    [
        X_R_Request.Table_ID,
        X_CM_Chat.Table_ID
    ];

    /// <summary>Restrict table names.</summary>
    private static readonly string[] s_restrictNames =
    [
        X_R_Request.Table_Name,
        X_CM_Chat.Table_Name
    ];

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PO_Record));

    /// <summary>Deletes the cascaded records of a table/record pair, including parent relationships.</summary>
    internal static bool DeleteCascade(int adTableId, int recordId, string? trxName)
    {
        // Table loop.
        for (var i = 0; i < s_cascades.Length; i++)
        {
            if (s_cascades[i] != adTableId)
            {
                var sql = new StringBuilder("DELETE FROM ")
                    .Append(s_cascadeNames[i])
                    .Append(" WHERE AD_Table_ID=? AND Record_ID=?");

                var no = DB.ExecuteUpdate(sql.ToString(), new object?[] { adTableId, recordId }, trxName);
                if (no > 0)
                {
                    Log.Config(s_cascadeNames[i] + " (" + adTableId + "/" + recordId + ") #" + no);
                }
                else if (no < 0)
                {
                    Log.Severe(s_cascadeNames[i] + " (" + adTableId + "/" + recordId + ") #" + no);
                    return false;
                }
            }
        }

        // Parent loop.
        for (var j = 0; j < s_parents.Length; j++)
        {
            if (s_parents[j] != adTableId)
            {
                continue;
            }

            var adTableIdChild = s_parentChilds[j];
            for (var i = 0; i < s_cascades.Length; i++)
            {
                var sql = new StringBuilder("DELETE FROM ")
                    .Append(s_cascadeNames[i])
                    .Append(" WHERE AD_Table_ID=? AND Record_ID IN (SELECT ")
                    .Append(s_parentChildNames[j]).Append("_ID FROM ")
                    .Append(s_parentChildNames[j]).Append(" WHERE ")
                    .Append(s_parentNames[j]).Append("_ID=?)");

                var no = DB.ExecuteUpdate(sql.ToString(), new object?[] { adTableIdChild, recordId }, trxName);
                if (no > 0)
                {
                    Log.Config(s_cascadeNames[i] + " " + s_parentNames[j]
                               + " (" + adTableId + "/" + recordId + ") #" + no);
                }
                else if (no < 0)
                {
                    Log.Severe(s_cascadeNames[i] + " " + s_parentNames[j]
                               + " (" + adTableId + "/" + recordId + ") #" + no);
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Returns the restricting table name when a reference exists, else <see langword="null"/>.</summary>
    internal static string? Exists(int adTableId, int recordId, string? trxName)
    {
        for (var i = 0; i < s_restricts.Length; i++)
        {
            var sql = new StringBuilder("SELECT COUNT(*) FROM ")
                .Append(s_restrictNames[i])
                .Append(" WHERE AD_Table_ID=? AND Record_ID=?");

            var no = DB.GetSQLValue(trxName, sql.ToString(), adTableId, recordId);
            if (no > 0)
            {
                return s_restrictNames[i];
            }
        }

        return null;
    }

    /// <summary>Validates every non-view table.</summary>
    internal static void Validate()
    {
        const string Sql = "SELECT AD_Table_ID, TableName FROM AD_Table WHERE IsView='N' ORDER BY TableName";

        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                Validate(reader.GetInt32(0), reader.GetString(1));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }
    }

    /// <summary>Validates the given table.</summary>
    internal static void Validate(int adTableId)
    {
        var table = new MTable(Env.GetCtx(), adTableId, null);
        if (table.IsView())
        {
            Log.Warning("Ignored - View " + table.GetTableName());
        }
        else
        {
            Validate(table.GetID(), table.GetTableName()!);
        }
    }

    /// <summary>Removes orphaned cascaded records of a table.</summary>
    private static void Validate(int adTableId, string tableName)
    {
        for (var i = 0; i < s_cascades.Length; i++)
        {
            var sql = new StringBuilder("DELETE FROM ")
                .Append(s_cascadeNames[i])
                .Append(" WHERE AD_Table_ID=").Append(adTableId)
                .Append(" AND Record_ID NOT IN (SELECT ")
                .Append(tableName).Append("_ID FROM ").Append(tableName).Append(')');

            var no = DB.ExecuteUpdate(sql.ToString());
            if (no > 0)
            {
                Log.Config(s_cascadeNames[i] + " (" + adTableId + "/" + tableName + ") Invalid #" + no);
            }
        }
    }
}

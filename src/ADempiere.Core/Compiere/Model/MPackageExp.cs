using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Package export definition (seeds its details from <c>AD_Package_Exp_Common</c>).
/// Port of <c>org.compiere.model.MPackageExp</c>.
/// </summary>
/// <remarks>
/// Java creates <c>X_AD_Package_Exp_Detail</c> objects, sets each column and calls <c>saveEx</c>. The generated port
/// class exposes its key columns as read-only properties, so the same rows are written with one set-based
/// <c>INSERT … SELECT</c> (line numbers 10, 20, … as Java assigns them). The stored data is identical.
/// </remarks>
public class MPackageExp : X_AD_Package_Exp
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPackageExp));

    /// <summary>Loads a package export by ID.</summary>
    public MPackageExp(IDictionary<string, object?> ctx, int adPackageExpId, string? trxName = null)
        : base(ctx, adPackageExpId, trxName)
    {
    }

    /// <summary>Creates a package export from the current reader row.</summary>
    public MPackageExp(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return false;
        }

        var packageExpId = Get_ValueAsInt(GetColumnIndex("AD_Package_Exp_ID"));
        const string CountSql = "SELECT count(*) FROM AD_Package_Exp_Detail WHERE AD_Package_Exp_ID = ?";
        var recordCount = DB.GetSQLValue(Get_TrxName(), CountSql, packageExpId);

        if (recordCount == 0)
        {
            var sql = "INSERT INTO AD_Package_Exp_Detail "
                      + "(AD_Client_ID, AD_Org_ID, AD_Package_Exp_ID, Line, Type, FileName, Description, "
                      + "Target_Directory, File_Directory, Destination_Directory, SQLStatement, "
                      + "AD_Workflow_ID, AD_Window_ID, AD_Role_ID, AD_Process_ID, AD_Menu_ID, DBType, "
                      + "AD_ImpFormat_ID, AD_Workbench_ID, AD_Table_ID, AD_Form_ID, AD_ReportView_ID, "
                      + "IsActive, Created, CreatedBy, Updated, UpdatedBy) "
                      + "SELECT ?, ?, ?, 10 * ROW_NUMBER() OVER (ORDER BY (SELECT 1)), TYPE, FILENAME, DESCRIPTION, "
                      + "TARGET_DIRECTORY, FILE_DIRECTORY, DESTINATION_DIRECTORY, SQLSTATEMENT, "
                      + "AD_WORKFLOW_ID, AD_WINDOW_ID, AD_ROLE_ID, AD_PROCESS_ID, AD_MENU_ID, DBTYPE, "
                      + "AD_IMPFORMAT_ID, AD_WORKBENCH_ID, AD_TABLE_ID, AD_FORM_ID, AD_REPORTVIEW_ID, "
                      + "'Y', CURRENT_TIMESTAMP, ?, CURRENT_TIMESTAMP, ? "
                      + "FROM AD_Package_Exp_Common";

            try
            {
                var createdBy = Get_ValueAsInt(GetColumnIndex("CreatedBy"));
                DB.ExecuteUpdate(sql,
                    [
                        Get_ValueAsInt(GetColumnIndex("AD_Client_ID")),
                        Get_ValueAsInt(GetColumnIndex("AD_Org_ID")),
                        packageExpId,
                        createdBy,
                        Get_ValueAsInt(GetColumnIndex("UpdatedBy"))
                    ],
                    Get_TrxName());
                Log.Fine("Seeded AD_Package_Exp_Detail from AD_Package_Exp_Common");
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, sql, ex);
            }
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        var sql = "DELETE FROM AD_Package_Exp_Detail WHERE AD_Package_Exp_ID = "
                  + Get_ValueAsInt(GetColumnIndex("AD_Package_Exp_ID"));
        var deleteSuccess = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        return deleteSuccess != -1;
    }
}

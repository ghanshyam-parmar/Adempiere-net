using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Document status definition.
/// Port of <c>org.compiere.model.MDocumentStatus</c>.
/// </summary>
/// <remarks>
/// Java calls the generated <c>X_PA_DocumentStatus.copyValues</c>, which delegates to <see cref="PO.CopyValues"/>;
/// the port calls that directly.
/// </remarks>
public class MDocumentStatus : X_PA_DocumentStatus
{
    /// <summary>Loads a document status by ID.</summary>
    public MDocumentStatus(IDictionary<string, object?> ctx, int paDocumentStatusId, string? trxName = null)
        : base(ctx, paDocumentStatusId, trxName)
    {
    }

    /// <summary>Creates a document status from the current reader row.</summary>
    public MDocumentStatus(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Copies the system document-status templates into a client.</summary>
    /// <returns>The number of records created.</returns>
    public static int Setup(IDictionary<string, object?> ctx, int adClientId, string? trxName)
    {
        const string Sql = "AD_Client_ID=?";
        var n = 0;

        var templates = new Query(ctx, X_PA_DocumentStatus.Table_Name, Sql, trxName)
            .SetParameters(0)
            .SetOnlyActiveRecords(true)
            .List<X_PA_DocumentStatus>();

        foreach (var from in templates)
        {
            var to = new X_PA_DocumentStatus(ctx, 0, trxName);
            PO.CopyValues(from, to);
            to.Set_ValueOfColumn("AD_Client_ID", adClientId);
            to.Set_ValueOfColumn("AD_Org_ID", 0);
            to.SaveEx();
            n++;
        }

        return n;
    }

    /// <summary>Java <c>getWhereClause(IDocumentStatus)</c>: AD_Client_ID + optional project/org + the extra where clause.</summary>
    public static string getWhereClause(IDocumentStatus documentStatus)
    {
        var where = new System.Text.StringBuilder(" AD_Client_ID= " + documentStatus.GetAD_Client_ID());
        if (documentStatus.GetC_Project_ID() > 0)
        {
            where.Append(" AND C_Project_ID=").Append(documentStatus.GetC_Project_ID());
        }

        if (documentStatus.GetAD_Org_ID() > 0)
        {
            where.Append(" AND AD_Org_ID=").Append(documentStatus.GetAD_Org_ID());
        }

        var extra = documentStatus.GetWhereClause();
        if (!string.IsNullOrWhiteSpace(extra))
        {
            where.Append(" AND ( ").Append(extra).Append(" ) ");
        }

        return where.ToString();
    }

    /// <summary>Java <c>evaluate(IDocumentStatus)</c>: COUNT(*) of the status table with the status where clause + role access SQL.</summary>
    public static int evaluate(IDocumentStatus documentStatus)
    {
        var sql = new System.Text.StringBuilder("SELECT Count(*) FROM ");
        var tableName = MTable.GetTableName(Compiere.Util.Env.GetCtx(), documentStatus.GetAD_Table_ID());
        sql.Append(tableName);
        var where = getWhereClause(documentStatus);
        if (!string.IsNullOrWhiteSpace(where))
        {
            sql.Append(" WHERE ").Append(where);
        }

        var parsedSql = Compiere.Model.Core.MRole.GetDefault().AddAccessSQL(sql.ToString(), tableName ?? string.Empty,
            Compiere.Model.Core.MRole.SQL_FULLYQUALIFIED, Compiere.Model.Core.MRole.SQL_RO);
        return Compiere.Util.DB.GetSQLValue(null, parsedSql);
    }
}

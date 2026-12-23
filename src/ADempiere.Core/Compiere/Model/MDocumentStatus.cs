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
}

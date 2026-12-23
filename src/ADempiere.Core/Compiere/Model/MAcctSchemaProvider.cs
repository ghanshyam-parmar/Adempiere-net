using Compiere.Model.Acct.Core;

namespace Compiere.Model;

/// <summary>
/// Provider of accounting schemas (delegates to <see cref="MAcctSchema"/>).
/// Port of <c>org.compiere.model.MAcctSchemaProvider</c>.
/// </summary>
public class MAcctSchemaProvider
{
    /// <summary>The schema by ID.</summary>
    public MAcctSchema Get(IDictionary<string, object?> ctx, int schemaId, string? trxName)
        => MAcctSchema.Get(ctx, schemaId, trxName);

    /// <summary>The schemas of the context client (or one by id).</summary>
    public MAcctSchema[] GetAcctSchemas(IDictionary<string, object?> ctx, int schemaId, string? trxName)
        => MAcctSchema.GetAcctSchema(ctx, schemaId, trxName);

    /// <summary>The schemas of a specific client (or one by id).</summary>
    public MAcctSchema[] GetAcctSchemas(IDictionary<string, object?> ctx, int specificClientId, int schemaId,
        string? trxName)
        => MAcctSchema.GetAcctSchema(ctx, specificClientId, schemaId, trxName);
}

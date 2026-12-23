using Adempiere.Core.Domains.Models;
using Adempiere.Process;
using Compiere.Acct;
using Compiere.Model;
using Compiere.Model.Acct.Core;

namespace Adempiere.Process;

/// <summary>
/// Client accounting processor: posts the pending documents of the client with the given accounting schema/table.
/// Port of <c>org.adempiere.process.ClientAcctProcessor</c> (91 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>Msg.getMsg</c> → <see cref="Compiere.Util.Msg.GetMsg"/>;
/// <c>AdempiereUserError</c> → <see cref="Adempiere.Exceptions.AdempiereException"/> with the same message;
/// the fluent <see cref="SessionPoster"/>/<see cref="MAcctSchemaProvider"/> calls keep their Java shape.</para>
/// <para><c>MClient.isClientAccounting()</c> is ported as the static <see cref="MClient.IsClientAccounting"/> on the
/// model (reading the <c>CLIENT_ACCOUNTING</c> system configuration), so this class calls it directly.</para>
/// </remarks>
public class ClientAcctProcessor : ClientAcctProcessorAbstract
{
    /// <summary>Session poster (Java <c>sessionPoster</c>).</summary>
    private readonly SessionPoster sessionPoster = new();

    /// <summary>Accounting schema provider (Java <c>provider</c>).</summary>
    private readonly MAcctSchemaProvider provider = new();

    /// <summary>Gets the accounting schema provider (Java <c>getAcctSchemaProvider</c>).</summary>
    /// <returns>provider.</returns>
    private MAcctSchemaProvider GetAcctSchemaProvider() => provider;

    /// <summary>Gets the session poster (Java <c>getSessionPoster</c>).</summary>
    /// <returns>poster.</returns>
    private SessionPoster GetSessionPoster() => sessionPoster;

    /// <summary>Throws when client accounting is not enabled (Java <c>checkClientAccountingIsEnabled</c>).</summary>
    private void CheckClientAccountingIsEnabled()
    {
        if (!IsClientAccountingEnabled())
        {
            throw new Adempiere.Exceptions.AdempiereException(
                Compiere.Util.Msg.GetMsg(GetCtx(), "ClientAccountingNotEnabled"));
        }
    }

    /// <summary>Is client accounting enabled? (Java <c>isClientAccountingEnabled</c>).</summary>
    /// <returns>true when enabled.</returns>
    private static bool IsClientAccountingEnabled() => MClient.IsClientAccounting();

    /// <summary>Gets the accounting schemas to post (Java <c>getAcctSchema</c>).</summary>
    /// <returns>accounting schemas.</returns>
    private MAcctSchema[] GetAcctSchema()
        => GetAcctSchemaProvider().GetAcctSchemas(GetCtx(), GetAcctSchemaId(), Get_TrxName());

    /// <inheritdoc />
    protected override string? DoIt()
    {
        CheckClientAccountingIsEnabled();
        var results = GetSessionPoster()
            .WithTransactionName(Get_TrxName())
            .WithAccountingSchemas(GetAcctSchema())
            .WithTableId(GetTableId())
            .Post();
        AddLog(results);
        return results;
    }
}

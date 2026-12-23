using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Client (tenant) model.
/// First slice of <c>org.compiere.model.MClient</c>.
/// </summary>
/// <remarks>
/// Ported: the cache and <c>get</c>/<c>getAll</c> lookups, both constructors, the language fallback and
/// <c>getLanguage</c>/<c>getLocale</c>.
/// <para>Not ported: client creation/initialisation (trees, client info, mail, roles), <c>isMultiLingual</c>,
/// server/connection wiring and the e-mail helpers, which need <c>MTree</c>, <c>MClientInfo</c>, <c>MLanguage</c>,
/// <c>CConnection</c> and <c>EMail</c>.</para>
/// <para>Java calls <c>Env.verifyLanguage</c> from <c>getLanguage</c>; that needs <c>MLanguage</c>, so the port omits
/// it — the returned language object is otherwise identical.</para>
/// </remarks>
public class MClient : X_AD_Client
{
    private static readonly CCache<int, MClient> Cache = new(Table_Name, 3);

    private Language? m_language;

    /// <summary>Loads a client by ID.</summary>
    public MClient(IDictionary<string, object?> ctx, int adClientId, string? trxName = null)
        : base(ctx, adClientId, trxName)
    {
    }

    /// <summary>Creates a client from the current reader row.</summary>
    public MClient(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the client of the current context.</summary>
    public static MClient Get(IDictionary<string, object?> ctx) => Get(ctx, Env.GetAD_Client_ID(ctx));

    /// <summary>Returns the client with <paramref name="adClientId"/>.</summary>
    public static MClient Get(IDictionary<string, object?> ctx, int adClientId)
    {
        var cached = Cache.Get(adClientId);
        if (cached is not null)
        {
            return cached;
        }

        var client = new MClient(ctx, adClientId, null);
        Cache.Put(adClientId, client);
        return client;
    }

    /// <summary>Returns all clients, populating the cache.</summary>
    public static MClient[] GetAll(IDictionary<string, object?> ctx)
    {
        var list = new Query(ctx, Table_Name, null, null).List<MClient>();
        foreach (var client in list)
        {
            Cache.Put(client.GetID(), client);
        }

        return [.. list];
    }

    /// <summary>Clears the client cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>The client language, falling back to the base language.</summary>
    /// <remarks>
    /// Read through the value layer rather than the generated property: <c>AD_Client.AD_Language</c> is a TableDir in
    /// the dictionary, but <c>POInfoColumn</c> forces that column to a String (ADEMPIERE-101), so the runtime value is
    /// always text.
    /// </remarks>
    public string GetAD_Language()
    {
        var language = Get_ValueAsString(GetColumnIndex("AD_Language"));
        return string.IsNullOrEmpty(language) ? Language.GetBaseAD_Language() : language;
    }

    /// <summary>The client language.</summary>
    public Language GetLanguage()
    {
        m_language ??= Language.GetLanguage(GetAD_Language());
        return m_language;
    }

    /// <summary>The client locale.</summary>
    public CultureInfo GetLocale() => GetLanguage().GetLocale();

    /// <inheritdoc />
    public override string ToString() => "MClient[" + GetID() + "," + Name + "]";

    /// <summary>Whether SMTP authorization is used, from the client's mail configuration (Java's <c>isSmtpAuthorization</c>).</summary>
    public bool IsSmtpAuthorization()
    {
        var eMailConfig = MEMailConfig.Get(GetCtx(), AD_EMailConfig_ID);
        return eMailConfig.GetID() != 0 && eMailConfig.IsSmtpAuthorization == "Y";
    }

    /// <summary>Client accounting disabled (Java <c>CLIENT_ACCOUNTING_DISABLED</c>).</summary>
    private const string CLIENT_ACCOUNTING_DISABLED = "D";

    /// <summary>Client accounting enabled to queue (Java <c>CLIENT_ACCOUNTING_QUEUE</c>).</summary>
    private const string CLIENT_ACCOUNTING_QUEUE = "Q";

    /// <summary>Client accounting enabled immediately (Java <c>CLIENT_ACCOUNTING_IMMEDIATE</c>).</summary>
    private const string CLIENT_ACCOUNTING_IMMEDIATE = "I";

    /// <summary>Client accounting enabled? <c>CLIENT_ACCOUNTING</c> allows D (disabled, default), Q (queue), I (immediate).</summary>
    /// <returns>true when enabled.</returns>
    public static bool IsClientAccounting()
    {
        var clientAccounting = MSysConfig.GetValue("CLIENT_ACCOUNTING", CLIENT_ACCOUNTING_DISABLED,
            Env.GetAD_Client_ID(Env.GetCtx()));
        return string.Equals(clientAccounting, CLIENT_ACCOUNTING_IMMEDIATE, StringComparison.OrdinalIgnoreCase)
               || string.Equals(clientAccounting, CLIENT_ACCOUNTING_QUEUE, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Client accounting configured to queue? (Java <c>isClientAccountingQueue</c>).</summary>
    /// <returns>true when configured as Q.</returns>
    public static bool IsClientAccountingQueue()
    {
        var clientAccounting = MSysConfig.GetValue("CLIENT_ACCOUNTING", CLIENT_ACCOUNTING_DISABLED,
            Env.GetAD_Client_ID(Env.GetCtx()));
        return string.Equals(clientAccounting, CLIENT_ACCOUNTING_QUEUE, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Client accounting immediate? (Java <c>isClientAccountingImmediate</c>).</summary>
    /// <returns>true when configured as I.</returns>
    public static bool IsClientAccountingImmediate()
    {
        var clientAccounting = MSysConfig.GetValue("CLIENT_ACCOUNTING", CLIENT_ACCOUNTING_DISABLED,
            Env.GetAD_Client_ID(Env.GetCtx()));
        return string.Equals(clientAccounting, CLIENT_ACCOUNTING_IMMEDIATE, StringComparison.OrdinalIgnoreCase);
    }
}

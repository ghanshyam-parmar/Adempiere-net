using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// E-mail configuration.
/// Port of <c>org.compiere.model.MEMailConfig</c>.
/// </summary>
public class MEMailConfig : X_AD_EMailConfig
{
    private static readonly CCache<int, MEMailConfig> s_cache = new("AD_EMailConfig", 3);

    /// <summary>Default SMTP port.</summary>
    public const int DEFAULT_SMTP_PORT = 25;

    /// <summary>Default SMTP SSL port.</summary>
    public const int DEFAULT_SMTP_SSL_PORT = 587;

    /// <summary>Default POP3 port.</summary>
    public const int DEFAULT_POP3_PORT = 110;

    /// <summary>Default POP3 SSL port.</summary>
    public const int DEFAULT_POP3_SSL_PORT = 995;

    /// <summary>Default IMAP port.</summary>
    public const int DEFAULT_IMAP_PORT = 143;

    /// <summary>Default IMAP SSL port.</summary>
    public const int DEFAULT_IMAP_SSL_PORT = 993;

    // Reference-list constants that Java defines in X_AD_EMailConfig; the generator does not emit
    // reference-list constants, so they live here next to the ported base class.

    /// <summary>Protocol: SMTP.</summary>
    public const string PROTOCOL_SMTP = "S";

    /// <summary>Protocol: POP3.</summary>
    public const string PROTOCOL_POP3 = "P";

    /// <summary>Protocol: IMAP.</summary>
    public const string PROTOCOL_IMAP = "I";

    /// <summary>Encryption type: none.</summary>
    public const string ENCRYPTIONTYPE_None = "N";

    /// <summary>Encryption type: SSL.</summary>
    public const string ENCRYPTIONTYPE_SSL = "S";

    /// <summary>Encryption type: TLS.</summary>
    public const string ENCRYPTIONTYPE_TLS = "T";

    /// <summary>Encryption type: STARTTLS.</summary>
    public const string ENCRYPTIONTYPE_STARTTLS = "R";

    /// <summary>Authentication mechanism: login.</summary>
    public const string AUTHMECHANISM_Login = "L";

    /// <summary>Authentication mechanism: plain.</summary>
    public const string AUTHMECHANISM_Plain = "P";

    /// <summary>Authentication mechanism: digest MD5.</summary>
    public const string AUTHMECHANISM_Digest_MD5 = "D";

    /// <summary>Authentication mechanism: NTLM.</summary>
    public const string AUTHMECHANISM_NTLM = "N";

    /// <summary>Authentication mechanism: OAuth.</summary>
    public const string AUTHMECHANISM_OAuth = "O";
    /// <summary>Loads an e-mail configuration by ID.</summary>
    public MEMailConfig(IDictionary<string, object?> ctx, int adEMailConfigId, string? trxName = null)
        : base(ctx, adEMailConfigId, trxName)
    {
    }

    /// <summary>Creates an e-mail configuration from the current reader row.</summary>
    public MEMailConfig(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached configuration, loading it when needed.</summary>
    public static MEMailConfig Get(IDictionary<string, object?> ctx, int adEMailConfigId)
    {
        var cached = s_cache.Get(adEMailConfigId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MEMailConfig(ctx, adEMailConfigId, null);
        s_cache.Put(adEMailConfigId, retValue);
        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();
}

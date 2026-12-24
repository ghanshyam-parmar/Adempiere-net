using Compiere.Util;

namespace Compiere.Servers.Ldap;

/// <summary>
/// LDAP message: decodes the BER request envelope (bind, unbind, search) into its fields.
/// </summary>
/// <remarks>
/// Port of <c>org.compiere.ldap.LdapMessage</c> (serverRoot, 336 Java lines). Substitution: <c>com.sun.jndi.ldap.BerDecoder</c> →
/// <see cref="BerDecoder"/> (same method names).
/// </remarks>
public class LdapMessage
{
    /// <summary>Bind request protocol op.</summary>
    public const int BIND_REQUEST = 96;

    /// <summary>Bind response protocol op.</summary>
    public const int BIND_RESPONSE = 97;

    /// <summary>Unbind request protocol op.</summary>
    public const int UNBIND_REQUEST = 98;

    /// <summary>Search request protocol op.</summary>
    public const int SEARCH_REQUEST = 99;

    /// <summary>Search result entry protocol op.</summary>
    public const int SEARCH_REP_ENTRY = 100;

    /// <summary>Search result done protocol op.</summary>
    public const int SEARCH_RES_RESULT = 101;

    /// <summary>Simple authentication choice.</summary>
    public const int SIMPLE_AUTHENTICATION = 128;

    /// <summary>Filter AND.</summary>
    public const int FILTER_AND = 160;

    /// <summary>Filter OR.</summary>
    public const int FILTER_OR = 161;

    /// <summary>Filter NOT.</summary>
    public const int FILTER_NOT = 162;

    /// <summary>Filter equality match.</summary>
    public const int FILTER_EQUALITYMATCH = 163;

    /// <summary>ASN.1 sequence tag.</summary>
    public const int SEQUENCE = 48;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(LdapMessage));

    private BerDecoder? m_decoder;
    private int m_protocolOp = -1;
    private int m_msgId;
    private string? m_dn;
    private string? m_org;
    private string? m_orgUnit;
    private string? m_userId;
    private string? m_passwd;
    private string? m_baseObj;
    private LdapResult? m_result;

    /// <summary>Resets all attributes (Java <c>reset(LdapResult)</c>).</summary>
    /// <param name="result">the result object to report parse errors to.</param>
    public void Reset(LdapResult result)
    {
        m_result = result;
        m_decoder = null;
        m_protocolOp = -1;
        m_msgId = -1;
        m_dn = null;
        m_org = null;
        m_orgUnit = null;
        m_userId = null;
        m_passwd = null;
        m_baseObj = null;
    }

    /// <summary>Decodes a request message (Java <c>decode(byte[], int)</c>).</summary>
    /// <param name="data">the input buffer.</param>
    /// <param name="length">the buffer length.</param>
    public void Decode(byte[] data, int length)
    {
        Log.Fine("decode " + length + ": " + Convert.ToHexString(data, 0, length));
        try
        {
            m_decoder = new BerDecoder(data, 0, length);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "decode - " + exception.Message, exception);
            return;
        }

        try
        {
            //	Parse the message envelope.
            _ = m_decoder.ParseSeq(null);
            //	Parse message Id.
            m_msgId = m_decoder.ParseInt();
            //	Parse the operation protocol.
            m_protocolOp = m_decoder.ParseSeq(null);

            //	Payload.
            if (m_protocolOp == BIND_REQUEST)
            {
                HandleBind();
            }
            else if (m_protocolOp == UNBIND_REQUEST)
            {
                Log.Info("#" + m_msgId + ": unbind");
            }
            else if (m_protocolOp == SEARCH_REQUEST)
            {
                HandleSearch();
            }
            else
            {
                //	Only BIND, UNBIND and SEARCH are supported.
                m_result!.SetErrorNo(LdapResult.LDAP_PROTOCOL_ERROR);
                m_result.SetErrorString(": Unsupported Request");
                Log.Warning("#" + m_msgId + ": Unknown Op + " + m_protocolOp);
            }
        }
        catch (Exception exception)
        {
            m_result!.SetErrorNo(LdapResult.LDAP_PROTOCOL_ERROR);
            Log.Log(LogLevel.Severe, "decode - " + exception.Message, exception);
        }
    }

    private void HandleSearch()
    {
        try
        {
            m_baseObj = m_decoder!.ParseString(true);
            ParseDN(m_baseObj);

            _ = m_decoder.ParseEnumeration(); //	scope
            _ = m_decoder.ParseEnumeration(); //	derefAliases
            _ = m_decoder.ParseInt(); //	sizeLimit
            _ = m_decoder.ParseInt(); //	timeLimit
            _ = m_decoder.ParseBoolean(); //	typeOnly

            var equalityFilter = false;
            while (true)
            {
                var filter = m_decoder.ParseSeq(null); //	Filter
                if (filter == FILTER_EQUALITYMATCH)
                {
                    _ = m_decoder.ParseString(true);
                    m_userId = m_decoder.ParseString(true);
                    equalityFilter = true;
                    break;
                }
                else if (filter == FILTER_AND)
                {
                    _ = m_decoder.ParseStringWithTag(135, true, null);
                }
                else if (filter == SEQUENCE)
                {
                    break;
                }
            }

            if (!equalityFilter)
            {
                //	Didn't find it.
                m_result!.SetErrorNo(LdapResult.LDAP_PROTOCOL_ERROR);
                m_result.SetErrorString("Can't can't Filter - EqualityMatch");
            }
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "handleSearch - " + exception.Message, exception);
        }
    }

    private void HandleBind()
    {
        try
        {
            //	Parse LDAP version; only support v3.
            var version = m_decoder!.ParseInt();
            if (version != 3)
            {
                m_result!.SetErrorNo(LdapResult.LDAP_PROTOCOL_ERROR);
                m_result.SetErrorString("Unsupported LDAP version");
                Log.Info("#" + m_msgId + ": unsupported LDAP version - " + version);
                return;
            }

            //	Parse DN.
            m_dn = m_decoder.ParseString(true);

            //	Peek on AuthenticationChoice; only support simple authentication.
            var auth = m_decoder.PeekByte();
            if (auth != SIMPLE_AUTHENTICATION)
            {
                m_result!.SetErrorNo(LdapResult.LDAP_AUTH_METHOD_NOT_SUPPORTED);
                Log.Info("#" + m_msgId + ": unsupported authentication method - " + auth);
                return;
            }

            //	It is simple authentication, get the authentication string.
            m_passwd = m_decoder.ParseStringWithTag(SIMPLE_AUTHENTICATION, true, null);
            if (m_passwd is { Length: > 0 })
            {
                ParseDN(m_dn);
                if (m_userId is null || m_userId.Length <= 0)
                {
                    m_result!.SetErrorNo(LdapResult.LDAP_NO_SUCH_OBJECT);
                    m_result.SetErrorString(": \"cn\" not defined");
                    Log.Info("#" + m_msgId + ": \"cn\" not defined");
                    return;
                }
            }

            Log.Info("#" + m_msgId + ": bind - version=" + version + ", userId=" + m_userId);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "handleBind - " + exception.Message, exception);
        }
    }

    private void ParseDN(string? dName)
    {
        if (dName is null)
        {
            return;
        }

        var dnArray = dName.Split(',');
        foreach (var part in dnArray)
        {
            if (part.StartsWith("cn=", StringComparison.Ordinal))
            {
                m_userId = part.Split('=')[1];
            }
            else if (part.StartsWith("o=", StringComparison.Ordinal))
            {
                m_org = part.Split('=')[1];
            }
            else if (part.StartsWith("ou=", StringComparison.Ordinal))
            {
                m_orgUnit = part.Split('=')[1];
            }
        }
    }

    /// <summary>The protocol operation (Java <c>getOperation</c>).</summary>
    public int GetOperation() => m_protocolOp;

    /// <summary>The message id (Java <c>getMsgId</c>).</summary>
    public int GetMsgId() => m_msgId;

    /// <summary>The distinguished name (Java <c>getDN</c>).</summary>
    public string? GetDN() => m_dn;

    /// <summary>The user id (Java <c>getUserId</c>).</summary>
    public string? GetUserId() => m_userId;

    /// <summary>The password (Java <c>getUserPasswd</c>).</summary>
    public string? GetUserPasswd() => m_passwd;

    /// <summary>The base object (Java <c>getBaseObj</c>).</summary>
    public string? GetBaseObj() => m_baseObj;

    /// <summary>The organization (Java <c>getOrg</c>).</summary>
    public string? GetOrg() => m_org;

    /// <summary>The organization unit (Java <c>getOrgUnit</c>).</summary>
    public string? GetOrgUnit() => m_orgUnit;
}

using Compiere.Model;
using Compiere.Util;

namespace Compiere.Servers.Ldap;

/// <summary>
/// LDAP wire response: encodes the bind/search result of a request and authenticates the user through
/// <see cref="MLdapProcessor.Authenticate(MLdapUser?, string?, string?, string?)"/>.
/// </summary>
/// <remarks>
/// Port of <c>org.compiere.ldap.LdapResult</c> (serverRoot, 308 Java lines). <c>com.sun.jndi.ldap.BerEncoder</c> → <see cref="BerEncoder"/>.
/// </remarks>
public class LdapResult
{
    /// <summary>LDAP_SUCCESS.</summary>
    public const int LDAP_SUCCESS = 0;

    /// <summary>LDAP_OPERATIONS_ERROR.</summary>
    public const int LDAP_OPERATIONS_ERROR = 1;

    /// <summary>LDAP_PROTOCOL_ERROR.</summary>
    public const int LDAP_PROTOCOL_ERROR = 2;

    /// <summary>LDAP_TIME_LIMIT_EXCEEDED.</summary>
    public const int LDAP_TIME_LIMIT_EXCEEDED = 3;

    /// <summary>LDAP_SIZE_LIMIT_EXCEEDED.</summary>
    public const int LDAP_SIZE_LIMIT_EXCEEDED = 4;

    /// <summary>LDAP_COMPARE_FALSE.</summary>
    public const int LDAP_COMPARE_FALSE = 5;

    /// <summary>LDAP_COMPARE_TRUE.</summary>
    public const int LDAP_COMPARE_TRUE = 6;

    /// <summary>LDAP_AUTH_METHOD_NOT_SUPPORTED.</summary>
    public const int LDAP_AUTH_METHOD_NOT_SUPPORTED = 7;

    /// <summary>LDAP_STRONG_AUTH_REQUIRED.</summary>
    public const int LDAP_STRONG_AUTH_REQUIRED = 8;

    /// <summary>LDAP_PARTIAL_RESULTS.</summary>
    public const int LDAP_PARTIAL_RESULTS = 9;

    /// <summary>LDAP_REFERRAL.</summary>
    public const int LDAP_REFERRAL = 10;

    /// <summary>LDAP_ADMIN_LIMIT_EXCEEDED.</summary>
    public const int LDAP_ADMIN_LIMIT_EXCEEDED = 11;

    /// <summary>LDAP_UNAVAILABLE_CRITICAL_EXTENSION.</summary>
    public const int LDAP_UNAVAILABLE_CRITICAL_EXTENSION = 12;

    /// <summary>LDAP_CONFIDENTIALITY_REQUIRED.</summary>
    public const int LDAP_CONFIDENTIALITY_REQUIRED = 13;

    /// <summary>LDAP_SASL_BIND_IN_PROGRESS.</summary>
    public const int LDAP_SASL_BIND_IN_PROGRESS = 14;

    /// <summary>LDAP_NO_SUCH_ATTRIBUTE.</summary>
    public const int LDAP_NO_SUCH_ATTRIBUTE = 16;

    /// <summary>LDAP_UNDEFINED_ATTRIBUTE_TYPE.</summary>
    public const int LDAP_UNDEFINED_ATTRIBUTE_TYPE = 17;

    /// <summary>LDAP_INAPPROPRIATE_MATCHING.</summary>
    public const int LDAP_INAPPROPRIATE_MATCHING = 18;

    /// <summary>LDAP_CONSTRAINT_VIOLATION.</summary>
    public const int LDAP_CONSTRAINT_VIOLATION = 19;

    /// <summary>LDAP_ATTRIBUTE_OR_VALUE_EXISTS.</summary>
    public const int LDAP_ATTRIBUTE_OR_VALUE_EXISTS = 20;

    /// <summary>LDAP_INVALID_ATTRIBUTE_SYNTAX.</summary>
    public const int LDAP_INVALID_ATTRIBUTE_SYNTAX = 21;

    /// <summary>LDAP_NO_SUCH_OBJECT.</summary>
    public const int LDAP_NO_SUCH_OBJECT = 32;

    /// <summary>LDAP_ALIAS_PROBLEM.</summary>
    public const int LDAP_ALIAS_PROBLEM = 33;

    /// <summary>LDAP_INVALID_DN_SYNTAX.</summary>
    public const int LDAP_INVALID_DN_SYNTAX = 34;

    /// <summary>LDAP_IS_LEAF.</summary>
    public const int LDAP_IS_LEAF = 35;

    /// <summary>LDAP_ALIAS_DEREFERENCING_PROBLEM.</summary>
    public const int LDAP_ALIAS_DEREFERENCING_PROBLEM = 36;

    /// <summary>LDAP_INAPPROPRIATE_AUTHENTICATION.</summary>
    public const int LDAP_INAPPROPRIATE_AUTHENTICATION = 48;

    /// <summary>LDAP_INVALID_CREDENTIALS.</summary>
    public const int LDAP_INVALID_CREDENTIALS = 49;

    /// <summary>LDAP_INSUFFICIENT_ACCESS_RIGHTS.</summary>
    public const int LDAP_INSUFFICIENT_ACCESS_RIGHTS = 50;

    /// <summary>LDAP_BUSY.</summary>
    public const int LDAP_BUSY = 51;

    /// <summary>LDAP_UNAVAILABLE.</summary>
    public const int LDAP_UNAVAILABLE = 52;

    /// <summary>LDAP_UNWILLING_TO_PERFORM.</summary>
    public const int LDAP_UNWILLING_TO_PERFORM = 53;

    /// <summary>LDAP_LOOP_DETECT.</summary>
    public const int LDAP_LOOP_DETECT = 54;

    /// <summary>LDAP_NAMING_VIOLATION.</summary>
    public const int LDAP_NAMING_VIOLATION = 64;

    /// <summary>LDAP_OBJECT_CLASS_VIOLATION.</summary>
    public const int LDAP_OBJECT_CLASS_VIOLATION = 65;

    /// <summary>LDAP_NOT_ALLOWED_ON_NON_LEAF.</summary>
    public const int LDAP_NOT_ALLOWED_ON_NON_LEAF = 66;

    /// <summary>LDAP_NOT_ALLOWED_ON_RDN.</summary>
    public const int LDAP_NOT_ALLOWED_ON_RDN = 67;

    /// <summary>LDAP_ENTRY_ALREADY_EXISTS.</summary>
    public const int LDAP_ENTRY_ALREADY_EXISTS = 68;

    /// <summary>LDAP_OBJECT_CLASS_MODS_PROHIBITED.</summary>
    public const int LDAP_OBJECT_CLASS_MODS_PROHIBITED = 69;

    /// <summary>LDAP_AFFECTS_MULTIPLE_DSAS.</summary>
    public const int LDAP_AFFECTS_MULTIPLE_DSAS = 71;

    /// <summary>LDAP_OTHER.</summary>
    public const int LDAP_OTHER = 80;

    /// <summary>The Java error message table (index = result code).</summary>
    public static readonly string?[] LdapErrorMessage =
    [
        "Success", "Operations Error", "Protocol Error", "Timelimit Exceeded",
        "Sizelimit Exceeded", "Compare False", "Compare True",
        "Authentication Method Not Supported", "Strong Authentication Required", null,
        "Referral", "Administrative Limit Exceeded", "Unavailable Critical Extension",
        "Confidentiality Required", "SASL Bind In Progress", null, "No Such Attribute",
        "Undefined Attribute Type", "Inappropriate Matching", "Constraint Violation",
        "Attribute Or Value Exists", "Invalid Attribute Syntax", null, null, null,
        null, null, null, null, null, null, null, "No Such Object", "Alias Problem",
        "Invalid DN Syntax", null, "Alias Dereferencing Problem", null, null, null,
        null, null, null, null, null, null, null, null, "Inappropriate Authentication",
        "Invalid Credentials", "Insufficient Access Rights", "Busy", "Unavailable",
        "Unwilling To Perform", "Loop Detect", null, null, null, null, null,
        null, null, null, null, "Naming Violation", "Object Class Violation",
        "Not Allowed On Non-leaf", "Not Allowed On RDN", "Entry Already Exists",
        "Object Class Modifications Prohibited", null, "Affects Multiple DSAs", null,
        null, null, null, null, null, null, null, "Other", null, null, null, null,
        null, null, null, null, null, null,
    ];

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(LdapResult));

    private LdapMessage? m_ldapMsg;
    private BerEncoder? m_encoder;
    private int m_errNo = LDAP_SUCCESS;
    private string m_errStr = string.Empty;
    private MLdapUser? m_ldapUser;
    private bool m_disconnect;

    /// <summary>Resets the attributes (Java <c>reset(LdapMessage, MLdapUser)</c>).</summary>
    /// <param name="ldapMsg">the request message.</param>
    /// <param name="ldapUser">the user.</param>
    public void Reset(LdapMessage ldapMsg, MLdapUser ldapUser)
    {
        m_ldapMsg = ldapMsg;
        m_encoder = new BerEncoder();
        m_errNo = LDAP_SUCCESS;
        m_errStr = string.Empty;
        m_ldapUser = ldapUser;
    }

    /// <summary>Builds the response for the request (Java <c>getResult(MLdapProcessor)</c>).</summary>
    /// <param name="model">the LDAP processor model.</param>
    /// <returns>the encoded LDAP response bytes.</returns>
    public byte[] GetResult(MLdapProcessor model)
    {
        if (m_errNo != LDAP_SUCCESS)
        {
            GenerateResult(string.Empty,
                m_ldapMsg!.GetOperation() == LdapMessage.BIND_REQUEST
                    ? LdapMessage.BIND_RESPONSE
                    : LdapMessage.SEARCH_RES_RESULT,
                m_errNo,
                (LdapErrorMessage[m_errNo] ?? string.Empty) + m_errStr);
            _ = m_encoder!.GetTrimmedBuf();
        }

        try
        {
            var usrId = m_ldapMsg!.GetUserId() ?? string.Empty;
            var org = m_ldapMsg.GetOrg();
            var orgUnit = m_ldapMsg.GetOrgUnit();

            //	Adding the Application 1 Sequence.
            if (m_ldapMsg.GetOperation() == LdapMessage.BIND_REQUEST)
            {
                var pwd = m_ldapMsg.GetUserPasswd();
                if (string.IsNullOrEmpty(pwd))
                {
                    //	1st anonymous bind.
                    GenerateResult(m_ldapMsg.GetDN() ?? string.Empty, LdapMessage.BIND_RESPONSE, LDAP_SUCCESS, null);
                    Log.Info("Success");
                    return m_encoder!.GetTrimmedBuf();
                }

                //	Authenticate with Adempiere data.
                if (m_ldapUser!.GetUserId() is null)
                {
                    //	Try to authenticate on the 1st bind, must be java client.
                    m_ldapUser.Reset();
                    _ = model.Authenticate(m_ldapUser, usrId, org, orgUnit);
                    if (m_ldapUser.GetErrorMsg() is not null)
                    {
                        //	Failed to authenticate with Adempiere.
                        m_errNo = LDAP_NO_SUCH_OBJECT;
                        GenerateResult(m_ldapMsg.GetBaseObj() ?? string.Empty, LdapMessage.SEARCH_RES_RESULT,
                            LDAP_NO_SUCH_OBJECT,
                            LdapErrorMessage[LDAP_NO_SUCH_OBJECT] + m_ldapUser.GetErrorMsg());
                        Log.Info("Failed");
                        return m_encoder!.GetTrimmedBuf();
                    }
                }

                //	Check whether the input password matches the one in the Adempiere database.
                if (string.Equals(usrId, m_ldapUser.GetUserId(), StringComparison.Ordinal)
                    && string.Equals(pwd, m_ldapUser.GetPassword(), StringComparison.Ordinal))
                {
                    //	Successfully authenticated.
                    GenerateResult(string.Empty, LdapMessage.BIND_RESPONSE, LDAP_SUCCESS, null);
                    //	Close the connection to the client.
                    m_disconnect = true;
                    Log.Info("Success");
                }
                else
                {
                    //	Unsuccessfully authenticated.
                    m_errNo = LDAP_INAPPROPRIATE_AUTHENTICATION;
                    GenerateResult(string.Empty, LdapMessage.BIND_RESPONSE,
                        LDAP_INAPPROPRIATE_AUTHENTICATION,
                        LdapErrorMessage[LDAP_INAPPROPRIATE_AUTHENTICATION]);
                    Log.Info("Failed : " + LdapErrorMessage[LDAP_INAPPROPRIATE_AUTHENTICATION]);
                }
            }
            else if (m_ldapMsg.GetOperation() == LdapMessage.SEARCH_REQUEST)
            {
                //	Authenticate with Adempiere database.
                m_ldapUser!.Reset();
                _ = model.Authenticate(m_ldapUser, usrId, org, orgUnit);
                if (m_ldapUser.GetErrorMsg() is not null)
                {
                    m_errNo = LDAP_NO_SUCH_OBJECT;
                    GenerateResult(m_ldapMsg.GetBaseObj() ?? string.Empty, LdapMessage.SEARCH_RES_RESULT,
                        LDAP_NO_SUCH_OBJECT,
                        LdapErrorMessage[LDAP_NO_SUCH_OBJECT] + m_ldapUser.GetErrorMsg());
                    Log.Info("Failed");
                    return m_encoder!.GetTrimmedBuf();
                }

                m_encoder!.BeginSeq(48); //	Hard coded here for Envelope header
                m_encoder.EncodeInt(m_ldapMsg.GetMsgId());
                m_encoder.BeginSeq(LdapMessage.SEARCH_REP_ENTRY); //	Application 4
                m_encoder.EncodeString("cn=" + m_ldapMsg.GetUserId(), true); //	this should be object name
                //	not going to put in any attributes for this
                m_encoder.BeginSeq(48);
                m_encoder.EndSeq();
                m_encoder.EndSeq();
                m_encoder.EndSeq();

                //	SearchResultDone Application 5 for bind.
                //	Result 0 = success, no error message.
                GenerateResult(m_ldapMsg.GetBaseObj() ?? string.Empty, LdapMessage.SEARCH_RES_RESULT,
                    LDAP_SUCCESS, null);
                Log.Info("Success");
            }

            return m_encoder!.GetTrimmedBuf();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "getResult - " + exception.Message, exception);
        }

        return m_encoder!.GetTrimmedBuf();
    }

    private void GenerateResult(string dn, int resultProtocol, int resultCode, string? errMsg)
    {
        try
        {
            m_encoder!.BeginSeq(48); //	Hard coded here for Envelope header
            m_encoder.EncodeInt(m_ldapMsg!.GetMsgId());
            m_encoder.BeginSeq(resultProtocol);
            m_encoder.EncodeInt(resultCode, 10); //	Enumeration - 10
            //	Adding LDAPDN.
            m_encoder.EncodeString(dn, true);
            //	Adding error message.
            m_encoder.EncodeString(errMsg ?? string.Empty, true);
            m_encoder.EndSeq();
            m_encoder.EndSeq();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "generateResult - " + exception.Message, exception);
        }
    }

    /// <summary>Whether the connection should be closed after the response (Java <c>getDone()</c>).</summary>
    public bool GetDone()
    {
        if (m_errNo != LDAP_SUCCESS)
        {
            return true;
        }

        return m_disconnect;
    }

    /// <summary>Sets the error number (Java <c>setErrorNo</c>).</summary>
    public void SetErrorNo(int errNo) => m_errNo = errNo;

    /// <summary>The error number (Java <c>getErrorNo</c>).</summary>
    public int GetErrorNo() => m_errNo;

    /// <summary>Sets the error string (Java <c>setErrorString</c>).</summary>
    public void SetErrorString(string errStr) => m_errStr = errStr;
}

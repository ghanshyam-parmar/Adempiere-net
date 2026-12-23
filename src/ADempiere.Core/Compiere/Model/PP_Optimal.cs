using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Optimal Payment Processor Services Interface.
/// Line-for-line port of <c>org.compiere.model.PP_Optimal</c> (346 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <c>Compiere.Model</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage11</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere/Model/Stage11/**</c> from compilation, so this file is staged rather than built. Its base class
/// <see cref="PaymentProcessor"/> is ported (<c>Compiere.Model.Stage9</c>) and supplies <c>p_mpp</c>, <c>p_mp</c>,
/// <c>log</c>, <c>AMP</c>, <c>createPair</c>, <c>setEncoded</c>, <c>getTimeout</c> and
/// <c>getConnectPostProperties</c>.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="string"/> (the same key/value string map
/// Java's <c>Properties</c> holds here; the static tables keep the Java names and are filled in the static
/// constructor, the C# counterpart of Java's static initializer); <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.math.BigDecimal</c> is not used directly (the amount pair goes through the
/// inherited <c>createPair(string, int, int)</c> overload, because Java's <c>MPayment.getPayAmtInCents()</c> returns
/// <c>int</c> and the port has the same method); <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (C# has no checked
/// exceptions, so the <c>throws</c> clause has no counterpart).</para>
/// <para><b>Payment model access</b>: Java calls the generated/PO getters (<c>getHostAddress()</c>,
/// <c>getCreditCardNumber()</c>, <c>getA_Name()</c>, …); the port exposes the same generated columns as properties
/// (<c>HostAddress</c>, <c>CreditCardNumber</c>, <c>A_Name</c>, …). <c>MPayment.getCreditCardExp("/")</c> and
/// <c>MPayment.getPayAmtInCents()</c> are ported methods and are called unchanged.</para>
/// <para><b>Null handling</b>: Java dereferences the factory-filled public fields <c>p_mpp</c>/<c>p_mp</c> directly, so
/// a missing value throws a <c>NullPointerException</c> at that point; the port captures them in locals with the
/// null-forgiving operator at the same first use, which keeps that failure point. Java's string concatenation renders a
/// null <c>HostAddress</c> as the text <c>"null"</c> (and the URL as <c>"null:port"</c>); the port builds the URL from
/// <c>HostAddress ?? string.Empty</c>, which yields an equally unusable <c>":port"</c> URL that
/// <c>GetConnectPostProperties</c> catches and reports as a failed POST, exactly as Java does for the malformed URL. The
/// log line keeps the normal Java concatenation.</para>
/// <para><b>Omitted members</b>:</para>
/// <list type="bullet">
/// <item><c>implements Serializable</c> and the <c>serialVersionUID</c> field: there is no CLR equivalent on a plain
/// (non <see cref="System.Runtime.Serialization.ISerializable"/>) class, and Java's serialization contract is not used
/// by any caller.</item>
/// <item><c>main(String[])</c> (Java lines 289-344, a manual test harness that calls <c>CLogMgt.initialize(true)</c>,
/// <c>CLogMgt.setLevel(Level.ALL)</c>, <c>processCC()</c> and <c>isProcessedOK()</c>): the port keeps test harnesses out
/// of library code, as the already-ported classes (for example <c>ASPUtil</c>) document for their own <c>main</c>. The
/// class has no <c>main</c>-only behaviour.</item>
/// <item>In Java's <c>processCC</c> the response locals <c>authTime</c>, <c>errCode</c>, <c>subError</c>,
/// <c>subErrorString</c>, <c>actionCode</c>, <c>authorisedAmount</c>, <c>amount</c>, <c>avsInfo</c> and <c>cvdInfo</c>
/// are read from the response and never used (only <c>status</c>, <c>authCode</c> and <c>errString</c> reach the log).
/// Reading a dictionary key has no side effect, so the port drops those dead reads instead of declaring unused locals.
/// </item>
/// <item>The Java <c>log.log(Level.SEVERE, …)</c> call becomes <c>log.Log(LogLevel.Severe, …)</c>; <c>log.fine</c> →
/// <c>log.Fine</c> and <c>log.warning</c> → <c>log.Warning</c>. Java's <c>Properties.toString()</c> rendering used by
/// <c>log.warning("&lt;- " + prop)</c> is reproduced by <see cref="FormatProperties"/> with the same
/// <c>{key=value, …}</c> shape.</item>
/// </list>
/// </remarks>
public class PP_Optimal : PaymentProcessor
{
    /// <summary>Status.</summary>
    private bool m_ok = false;

    /// <summary>Optimal Client Version.</summary>
    private const string _CLIENT_VERSION = "1.1";

    //	Mandatory parameters
    protected const string MERCHANT_ID = "merchantId";
    protected const string MERCHANT_PWD = "merchantPwd";
    protected const string ACCOUNT_ID = "account";
    protected const string CIPHER = "Cipher";
    protected const string PAYMENT_SERVER = "PaymentServerURL";
    protected const string PAYMENT_SERVER_PORT = "PaymentServerPort";
    protected const string PROXY_SERVER = "ProxyServer";
    protected const string PROXY_PORT = "ProxyPort";
    protected const string PROXY_USERID = "ProxyUserId";
    protected const string PROXY_PWD = "ProxyPwd";
    protected const string ACTIVE_RECOVERY = "ActiveRecovery";
    protected const string HTTPVERSION = "HTTPVersion";

    //	Optional parameters
    protected const string RETRIES = "Retries";
    protected const string TIMEOUT = "Timeout";
    protected const string LOGLEVEL = "LogLevel";
    protected const string LOG_BASE_PATH = "LogBasePath";
    protected const string LOG_FILENAME = "LogFilename";
    protected const string LOG_MAX_SIZE = "LogMaxSize";
    protected const string LOG_MAX_BACKUP = "LogMaxBackupFiles";

    //	some request parameters
    protected const string MERCHANT_TXN = "merchantTxn";
    protected const string MERCHANT_DATA = "merchantData";
    protected const string CLIENT_VERSION = "clientVersion";
    protected const string TXN_NUMBER = "txnNumber";
    protected const string CARD_NUMBER = "cardNumber";
    protected const string CARD_EXPIRATION = "cardExp";
    protected const string CARD_TYPE = "cardType";
    protected const string STREET = "streetAddr";
    protected const string STREET2 = "streetAddr2";
    protected const string EMAIL = "email";
    protected const string PHONE = "phone";
    protected const string PROVINCE = "province";
    protected const string COUNTRY = "country";
    protected const string CITY = "city";
    protected const string ZIP = "zip";
    protected const string CVD_INDICATOR = "cvdIndicator";
    protected const string CVD_INDICATOR_None = "0";
    protected const string CVD_INDICATOR_Provided = "1";
    protected const string CVD_VALUE = "cvdValue";
    protected const string CVD_INFO = "cvdInfo";
    protected const string CUST_NAME1 = "custName1";
    protected const string CUST_NAME2 = "custName2";

    //	some response parameters
    protected const string STATUS = "status";
    protected const string TXN_TYPE = "txnType";
    protected const string AMOUNT = "amount";
    protected const string CURRENT_AMOUNT = "curAmount";
    protected const string ERROR_CODE = "errCode";
    protected const string ERROR_STRING = "errString";
    protected const string SUB_ERROR = "subError";
    protected const string SUB_ERROR_STRING = "subErrorString";

    protected const string AUTH_CODE = "authCode";
    protected const string AUTH_TIME = "authTime";
    protected const string AVS_INFO = "avsInfo";

    //	some useful constants
    protected const string QUERY_OPERATION = "Q";
    protected const string FAILURE_LOOKUP_OPERATION = "FT";
    /// <summary>Operation p1-8.</summary>
    protected const string OPERATION = "operation";
    protected const string OPERATION_Purchase = "P";
    protected const string OPERATION_Authorization = "A";
    protected const string OPERATION_Settlement = "S";

    //	Stratus returned by Failure Lookup Request
    protected const string STATUS_SEARCH_COMPLETED = "status=C";
    //	Status returned by a Query Request
    protected const string REQUEST_PENDING = "status=P";
    protected const string REQUEST_COMPLETE = "status=C";
    protected const string REQUEST_FAILED = "status=F";
    protected const string AUTHORIZATION_COMPLETE = "status=A";
    protected const string AUTHORIZATION_FAILED = "status=AF";
    protected const string SETTLEMENT_COMPLETE = "status=S";
    protected const string SETTLEMENT_FAILED = "status=SF";
    protected const string MANUAL_INTERVENTION = "status=M";
    protected const string REQUEST_ABORTED = "status=AB";
    protected const string REQUEST_NOT_FOUND = "status=NF";
    protected const string UNKNOWN_TYPE = "status=U";
    protected const string REQUEST_ERROR = "status=E";
    /// <summary>AVS Codes.</summary>
    protected static readonly Dictionary<string, string> AVSCodes = new();
    /// <summary>Card Types.</summary>
    protected static readonly Dictionary<string, string> CARDTypes = new();
    /// <summary>CVD Info.</summary>
    protected static readonly Dictionary<string, string> CVDInfo = new();

    static PP_Optimal()
    {
        //	Page 1-9
        AVSCodes["X"] = "Exact. Nine digit zip and address match";
        AVSCodes["Y"] = "Yes. Five digit zip and address match";
        AVSCodes["A"] = "Address matches, Zip not";
        AVSCodes["W"] = "Nine digit zip matches, address not";
        AVSCodes["Z"] = "Five digit zip matches, address not";
        AVSCodes["N"] = "No Part matches";
        AVSCodes["U"] = "Address info unabailable";
        AVSCodes["R"] = "Retry";
        AVSCodes["S"] = "AVS not supported";
        AVSCodes["E"] = "AVS not supported for this industry";
        AVSCodes["B"] = "AVS not performed";
        AVSCodes["Q"] = "Unknown response from issuer";
        //	Page 1-14
        CARDTypes["AMEX"] = "AM";
        CARDTypes["DINERS"] = "DI";
        CARDTypes["VISA"] = "VI";
        //	CVD Info 1-20
        CVDInfo["M"] = "Match";
        CVDInfo["N"] = "No Match";
        CVDInfo["P"] = "Not Processed";
        CVDInfo["S"] = "Not Present";
        CVDInfo["U"] = "Issuer not certified";
    }

    /// <summary>
    /// PP_Optimal.
    /// </summary>
    public PP_Optimal()
        : base()
    {
    }	//	PP_Optimal

    /// <summary>
    /// Get Version.
    /// </summary>
    /// <returns>version.</returns>
    public string GetVersion()
    {
        return "Optimal " + _CLIENT_VERSION;
    }   //  getVersion

    /// <summary>
    /// Process CC.
    /// </summary>
    /// <returns>true if OK.</returns>
    /// <exception cref="ArgumentException">Java <c>IllegalArgumentException</c>.</exception>
    public override bool ProcessCC()
    {
        var mpp = p_mpp!;
        log.Fine(mpp.HostAddress + ":" + mpp.HostPort + ", Timeout=" + GetTimeout()
            + "; Proxy=" + mpp.ProxyAddress + ":" + mpp.ProxyPort + " " + mpp.ProxyLogon + " " + mpp.ProxyPassword);
        SetEncoded(true);

        var urlString = mpp.HostAddress ?? string.Empty;
            //	"https://realtime.firepay.com/servlet/DPServlet";
            //	"https://realtime.test.firepay.com/servlet/DPServlet";
        if (mpp.HostPort != 0)
            urlString += ":" + mpp.HostPort;

        /* General Parameters			*/
        var param = new StringBuilder(200);
        //	 Merchant username and password.
        param.Append(CreatePair(MERCHANT_ID, mpp.UserID, 80))
            .Append(AMP).Append(CreatePair(MERCHANT_PWD, mpp.Password, 20))
            .Append(AMP).Append(CreatePair(ACCOUNT_ID, mpp.PartnerID, 10));
    //	param.Append(AMP).Append(CreatePair(MERCHANT_DATA, "comment", 255));

        /*	Cipher supported : 	SSL_RSA_WITH_RC4_128_MD5, SSL_RSA_WITH_RC4_128_SHA,	SSL_RSA_WITH_DES_CBC_SHA, SSL_RSA_WITH_3DES_EDE_CBC_SHA, SSL_RSA_EXPORT_WITH_RC4_40_MD5
        param.append("&Cipher=SSL_RSA_WITH_RC4_128_MD5");
        //	HTTP Version
        param.append("&HTTPVersion=1.0");
        //	Path to the keystore (cacerts) file.
        **/

        param.Append(AMP).Append(CreatePair(CARD_TYPE, "VI", 6));
        // Java dereferences p_mp from here on; the local keeps the same first-use failure point.
        var mp = p_mp!;
        param.Append(AMP).Append(CreatePair(CARD_NUMBER, mp.CreditCardNumber, 19));
        param.Append(AMP).Append(CreatePair(CARD_EXPIRATION, mp.GetCreditCardExp("/"), 5));
        param.Append(AMP).Append(CreatePair(AMOUNT, mp.GetPayAmtInCents(), 10));
        param.Append(AMP).Append(CreatePair(OPERATION, OPERATION_Purchase, 1));
        param.Append(AMP).Append(CreatePair(MERCHANT_TXN, mp.C_Payment_ID, 255));
        param.Append(AMP).Append(CreatePair(CLIENT_VERSION, _CLIENT_VERSION, 4));
        param.Append(AMP).Append(CreatePair(CUST_NAME1, mp.A_Name, 255));
        param.Append(AMP).Append(CreatePair(STREET, mp.A_Street, 255));
        param.Append(AMP).Append(CreatePair(CITY, mp.A_City, 255));
        param.Append(AMP).Append(CreatePair(PROVINCE, mp.A_State, 2));
        param.Append(AMP).Append(CreatePair(ZIP, mp.A_Zip, 10));
        param.Append(AMP).Append(CreatePair(COUNTRY, mp.A_Country, 2));
    //	param.append(AMP).append(createPair("&phone", p_mp.getA_Phone(), 40));
        param.Append(AMP).Append(CreatePair("&email", mp.A_EMail, 40));
        param.Append(AMP).Append(CreatePair(CVD_INDICATOR, CVD_INDICATOR_Provided, 1));
        param.Append(AMP).Append(CreatePair(CVD_VALUE, "123", 4));

        try
        {
            log.Fine("-> " + param.ToString());
            var prop = GetConnectPostProperties(urlString, param.ToString());
            m_ok = prop != null;
            //	authCode=, authTime=1132330817, subErrorString=Card has expired: 04/04, errCode=91, clientVersion=1.1, status=E, subError=0, actionCode=CP, errString=Invalid Payment Information. Please verify request parameters.
            //	authCode=197705, authTime=1132336527, curAmount=0, avsInfo=B, clientVersion=1.1, status=SP, amount=200, cvdInfo=M, txnNumber=1000000
            if (m_ok)
            {
                // Java dereferences the response here; m_ok is true only when the POST returned one.
                var response = prop!;
                string? status = response.TryGetValue(STATUS, out var statusValue) ? statusValue : null;
                m_ok = status != null && status.Equals("SP");	//	Successful Purchase
                string? authCode = response.TryGetValue(AUTH_CODE, out var authCodeValue) ? authCodeValue : null;
                string? errString = response.TryGetValue(ERROR_STRING, out var errStringValue) ? errStringValue : null;
                log.Fine("<- Status=" + status + ", AuthCode=" + authCode + ", Error=" + errString);
            }
            if (!m_ok)
                log.Warning("<- " + (prop is null ? "null" : FormatProperties(prop)));
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, param.ToString(), e);
            m_ok = false;
        }
        return m_ok;
    }	//	processCC

    /// <summary>
    /// Is Processed OK.
    /// </summary>
    /// <returns>true of ok.</returns>
    public override bool IsProcessedOK()
    {
        return m_ok;
    }	//	isProcessedOK

    /// <summary>
    /// Java's <c>Properties.toString()</c> rendering (<c>{key=value, …}</c>) for the log line.
    /// </summary>
    /// <param name="properties">properties.</param>
    /// <returns>Java-style rendering.</returns>
    private static string FormatProperties(IDictionary<string, string> properties)
    {
        var text = new StringBuilder("{");
        var first = true;
        foreach (var (key, value) in properties)
        {
            if (!first)
            {
                text.Append(", ");
            }
            first = false;
            text.Append(key).Append('=').Append(value);
        }
        return text.Append('}').ToString();
    }
}	//	PP_Optimal

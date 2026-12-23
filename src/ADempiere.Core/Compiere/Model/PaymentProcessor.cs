using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Processor Abstract Class.
/// Line-for-line port of <c>org.compiere.model.PaymentProcessor</c> (365 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage9</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage9/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="string"/> (that is what Java's
/// <c>Properties</c> holds here); <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?;
/// <c>RoundingMode.HALF_UP</c> -&gt; <see cref="MidpointRounding.AwayFromZero"/> through
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/>; <c>StringBuffer</c>/<c>String.valueOf</c> -&gt;
/// <see cref="StringBuilder"/>/<see cref="CultureInfo.InvariantCulture"/> formatting; <c>long
/// System.currentTimeMillis()</c> -&gt; <see cref="Environment.TickCount64"/>;
/// <c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/> (C# has no checked exceptions, so the
/// <c>throws</c> clauses have no counterpart).</para>
/// <para><b>Java networking substitutions</b> (no <c>javax.swing</c>/<c>java.awt</c> is involved; the network stack is
/// substituted, and nothing else of the Java platform is used):</para>
/// <list type="bullet">
/// <item><description><c>java.net.URL</c> + <c>javax.net.ssl.HttpsURLConnection</c> (POST with
/// <c>Content-Type: application/x-www-form-urlencoded</c>, <c>setDoOutput</c>, <c>setUseCaches(false)</c>) -&gt;
/// <see cref="HttpClient"/> + <see cref="HttpRequestMessage"/> + <see cref="StringContent"/> with the same content type
/// and a synchronous <see cref="HttpClient.Send(HttpRequestMessage)"/>; the response body is read with a
/// <see cref="StreamReader"/> and its first line returned, exactly like Java's <c>BufferedReader.readLine()</c>. The
/// ported callers of this class already use the same <c>HttpClient</c> + <c>GetAwaiter().GetResult()</c> style (see
/// <c>MProductDownload</c>), so no new pattern is introduced.</description></item>
/// <item><description><c>URLEncoder.encode(value, ENCODING)</c> -&gt; <see cref="WebUtility.UrlEncode(string)"/>, which
/// applies the same <c>application/x-www-form-urlencoded</c> rules (space → <c>+</c>, UTF-8 escapes). Java's
/// <c>UnsupportedEncodingException</c> branch is unreachable for <c>"UTF-8"</c> and the replacement does not throw, so
/// that <c>catch</c> block has no counterpart (documented deviation, no behaviour change). <c>URLDecoder.decode(result,
/// ENCODING)</c> -&gt; <see cref="WebUtility.UrlDecode(string)"/>.</description></item>
/// <item><description><c>java.util.StringTokenizer(info, "&amp;")</c> -&gt;
/// <see cref="string.Split(char, StringSplitOptions)"/>; <c>StringTokenizer</c> never yields empty tokens, so empty
/// segments are skipped. Java's <c>Properties.toString()</c> log line is rendered by <see cref="FormatProperties"/> with
/// the same <c>{key=value, ...}</c> shape.</description></item>
/// <item><description><c>out.write(parameter.getBytes())</c> -&gt; UTF-8 encoded
/// <see cref="StringContent"/> (the class' <c>ENCODING</c>, which is the Java default-charset assumption of that
/// line).</description></item>
/// </list>
/// <para><b>Absent dependency — <c>MPaymentProcessor</c></b>: that model is not ported, so the processor model is typed
/// as the generated <see cref="X_C_PaymentProcessor"/> row (same table; its <c>PayProcessorClass</c> column is what
/// Java's <c>mpp.getPayProcessorClass()</c> reads). The public field keeps Java's name <c>p_mpp</c>.</para>
/// <para><b>Absent generated constant</b>: <c>MPayment.TENDERTYPE_Account</c> is a generated reference-list constant
/// (<c>X_C_Payment.TENDERTYPE_Account</c>) that the C# generator does not emit and the ported <see cref="MPayment"/>
/// does not redeclare, so it is declared here with the identical Java value <c>"T"</c> (the same substitution
/// <c>MCashLine</c>/<c>MProjectLine</c> document for their reference-list constants).</para>
/// <para><b>Documented substitution — factory</b>: Java's <c>Class.forName(className).newInstance()</c> -&gt;
/// <see cref="Type.GetType(string)"/> + <see cref="Activator.CreateInstance(Type)"/>. <c>Type.GetType</c> resolves the
/// assembly-qualified or same-assembly name and returns <see langword="null"/> instead of throwing
/// <c>ClassNotFoundException</c>; Java's <c>Error</c>/<c>Exception</c> catch blocks are kept for the load/instantiate
/// failures that both platforms can raise. The class name stored in <c>C_PaymentProcessor.PayProcessorClass</c> must
/// therefore be a CLR type name in the port.</para>
/// <para><b>Logger</b>: Java initializes <c>log</c> with <c>CLogger.getCLogger(getClass())</c>, so every subclass logs
/// under its own name; the ported <c>log</c> field is assigned in the constructor from
/// <see cref="object.GetType"/> for exactly the same behaviour.</para>
/// <para>No Java member was omitted: <c>create</c>, the two abstract methods, the three validators, the timeout
/// accessors, the three <c>createPair</c> overloads, the encode flag accessors and the two POST helpers are all ported
/// (<c>serialVersionUID</c> does not exist on this class; Java's class is not serializable).</para>
/// </remarks>
public abstract class PaymentProcessor
{
    /// <summary>Encoding (ISO-8859-1 - UTF-8) — Java <c>ENCODING</c>.</summary>
    public const string ENCODING = "UTF-8";

    /// <summary>Ampersand — Java <c>AMP</c>.</summary>
    public const char AMP = '&';

    /// <summary>Equals — Java <c>EQ</c>.</summary>
    public const char EQ = '=';

    /// <summary>Tender type: account (Java <c>MPayment.TENDERTYPE_Account</c> = generated <c>X_C_Payment.TENDERTYPE_Account</c>).</summary>
    private const string TENDERTYPE_Account = "T";

    /// <summary>Payment Processor Logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(PaymentProcessor));

    /// <summary>Logger (Java <c>protected CLogger log = CLogger.getCLogger(getClass())</c>).</summary>
    protected readonly CLogger log;

    /// <summary>Encode Parameters (Java <c>m_encoded</c>).</summary>
    private bool m_encoded;

    /// <summary>Timeout (Java <c>m_timeout</c>, default 30).</summary>
    private int m_timeout = 30;

    /// <summary>Payment processor model (Java <c>MPaymentProcessor p_mpp</c>; that model is not ported).</summary>
    public X_C_PaymentProcessor? p_mpp;

    /// <summary>Payment model (Java <c>MPayment p_mp</c>).</summary>
    public MPayment? p_mp;

    /// <summary>
    /// Public Constructor.
    /// </summary>
    /// <remarks>Java initializes <c>log</c> with the runtime class of the instance.</remarks>
    protected PaymentProcessor()
    {
        log = CLogger.GetCLogger(GetType());
    }

    /// <summary>
    /// Factory.
    /// </summary>
    /// <param name="mpp">payment processor model (Java <c>MPaymentProcessor</c>, ported as the generated row).</param>
    /// <param name="mp">payment model.</param>
    /// <returns>initialized <see cref="PaymentProcessor"/>, or <see langword="null"/>.</returns>
    public static PaymentProcessor? Create(X_C_PaymentProcessor mpp, MPayment mp)
    {
        s_log.Info("create for " + mpp);
        var className = mpp.PayProcessorClass;
        if (string.IsNullOrEmpty(className))
        {
            s_log.Log(LogLevel.Severe, "No PaymentProcessor class name in " + mpp);
            return null;
        }

        //
        PaymentProcessor? myProcessor = null;
        try
        {
            var ppClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className);
            if (ppClass is not null)
            {
                myProcessor = (PaymentProcessor?)Activator.CreateInstance(ppClass);
            }
        }
        catch (TypeLoadException e1) //  NoClassDefFound
        {
            s_log.Log(LogLevel.Severe, className + " - Error=" + e1.Message);
            return null;
        }
        catch (Exception e2)
        {
            s_log.Log(LogLevel.Severe, className, e2);
            return null;
        }

        if (myProcessor is null)
        {
            s_log.Log(LogLevel.Severe, "no class");
            return null;
        }

        //  Initialize
        myProcessor.p_mpp = mpp;
        myProcessor.p_mp = mp;
        //
        return myProcessor;
    }

    /// <summary>
    /// Process CreditCard (no date check).
    /// </summary>
    /// <returns>true if processed successfully.</returns>
    /// <exception cref="ArgumentException">Java <c>IllegalArgumentException</c>.</exception>
    public abstract bool ProcessCC();

    /// <summary>
    /// Payment is processed successfully.
    /// </summary>
    /// <returns>true if OK.</returns>
    public abstract bool IsProcessedOK();

    /**************************************************************************/
    // Validation methods. Override if you have specific needs.

    /// <summary>
    /// Validate payment before process.
    /// </summary>
    /// <returns>"" or Error AD_Message.</returns>
    /// <exception cref="ArgumentException">Java <c>IllegalArgumentException</c>.</exception>
    public string? Validate()
    {
        string? msg = null;
        //	Java dereferences p_mp directly (NullPointerException when the factory did not set it); the port keeps that.
        var mp = p_mp!;
        if (MPayment.TENDERTYPE_CreditCard.Equals(mp.TenderType))
        {
            msg = ValidateCreditCard();
        }
        else if (MPayment.TENDERTYPE_Check.Equals(mp.TenderType))
        {
            msg = ValidateCheckNo();
        }
        else if (TENDERTYPE_Account.Equals(mp.TenderType))
        {
            msg = ValidateAccountNo();
        }

        return msg;
    }

    /// <summary>
    /// Standard account validation.
    /// </summary>
    /// <returns>"" or Error AD_Message.</returns>
    public string? ValidateAccountNo()
    {
        return MPaymentValidate.ValidateAccountNo(p_mp!.AccountNo);
    }

    /// <summary>
    /// Standard check-number validation.
    /// </summary>
    /// <returns>"" or Error AD_Message.</returns>
    public string? ValidateCheckNo()
    {
        return MPaymentValidate.ValidateCheckNo(p_mp!.CheckNo);
    }

    /// <summary>
    /// Standard credit-card validation.
    /// </summary>
    /// <returns>"" or Error AD_Message.</returns>
    /// <exception cref="ArgumentException">Java <c>IllegalArgumentException</c> with the translated message.</exception>
    public string? ValidateCreditCard()
    {
        var mp = p_mp!;
        var msg = MPaymentValidate.ValidateCreditCardNumber(mp.CreditCardNumber, mp.CreditCardType);
        if (!string.IsNullOrEmpty(msg))
        {
            throw new ArgumentException(Msg.GetMsg(Env.GetCtx(), msg));
        }

        msg = MPaymentValidate.ValidateCreditCardExp(mp.CreditCardExpMM, mp.CreditCardExpYY);
        if (!string.IsNullOrEmpty(msg))
        {
            throw new ArgumentException(Msg.GetMsg(Env.GetCtx(), msg));
        }

        var creditCardVV = mp.CreditCardVV;
        if (!string.IsNullOrEmpty(creditCardVV))
        {
            msg = MPaymentValidate.ValidateCreditCardVV(creditCardVV, mp.CreditCardType);
            if (!string.IsNullOrEmpty(msg))
            {
                throw new ArgumentException(Msg.GetMsg(Env.GetCtx(), msg));
            }
        }

        return msg;
    }

    /// <summary>
    /// Set Timeout.
    /// </summary>
    /// <param name="newTimeout">timeout.</param>
    public void SetTimeout(int newTimeout)
    {
        m_timeout = newTimeout;
    }

    /// <summary>
    /// Get Timeout.
    /// </summary>
    /// <returns>timeout.</returns>
    public int GetTimeout()
    {
        return m_timeout;
    }

    /// <summary>
    /// Check for delimiter fields &amp;= and add length of not encoded.
    /// </summary>
    /// <param name="name">name.</param>
    /// <param name="value">value.</param>
    /// <param name="maxLength">maximum length.</param>
    /// <returns>name[5]=value or name=value.</returns>
    protected string CreatePair(string name, decimal? value, int maxLength)
    {
        if (value is not { } amount)
        {
            return CreatePair(name, "0", maxLength);
        }

        //	Java: if (value.scale() < 2) value = value.setScale(2, RoundingMode.HALF_UP);
        if (DecimalScale(amount) < 2)
        {
            amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        }

        return CreatePair(name, amount.ToString(CultureInfo.InvariantCulture), maxLength);
    }

    /// <summary>
    /// Check for delimiter fields &amp;= and add length of not encoded.
    /// </summary>
    /// <param name="name">name.</param>
    /// <param name="value">value.</param>
    /// <param name="maxLength">maximum length.</param>
    /// <returns>name[5]=value or name=value.</returns>
    protected string CreatePair(string name, int value, int maxLength)
    {
        if (value == 0)
        {
            return "";
        }

        return CreatePair(name, value.ToString(CultureInfo.InvariantCulture), maxLength);
    }

    /// <summary>
    /// Check for delimiter fields &amp;= and add length of not encoded.
    /// </summary>
    /// <param name="name">name.</param>
    /// <param name="value">value.</param>
    /// <param name="maxLength">maximum length.</param>
    /// <returns>name[5]=value or name=value.</returns>
    protected string CreatePair(string name, string? value, int maxLength)
    {
        //  Nothing to say
        if (string.IsNullOrEmpty(name)
            || string.IsNullOrEmpty(value))
        {
            return "";
        }

        if (value.Length > maxLength)
        {
            value = value[..maxLength];
        }

        var retValue = new StringBuilder(name);
        if (m_encoded)
        {
            //	Java: URLEncoder.encode(value, ENCODING); WebUtility uses the same form-urlencoded rules.
            value = WebUtility.UrlEncode(value) ?? value;
        }
        else if (value.IndexOf(AMP) != -1 || value.IndexOf(EQ) != -1)
        {
            retValue.Append('[').Append(value.Length).Append(']');
        }

        //
        retValue.Append(EQ);
        retValue.Append(value);
        return retValue.ToString();
    }

    /// <summary>
    /// Set Encoded.
    /// </summary>
    /// <param name="doEncode">true if encode.</param>
    public void SetEncoded(bool doEncode)
    {
        m_encoded = doEncode;
    }

    /// <summary>
    /// Is Encoded.
    /// </summary>
    /// <returns>true if encoded.</returns>
    public bool IsEncoded()
    {
        return m_encoded;
    }

    /// <summary>
    /// Get Connect Post Properties.
    /// </summary>
    /// <param name="urlString">POST url string.</param>
    /// <param name="parameter">parameter.</param>
    /// <returns>result as properties, or <see langword="null"/> when the POST failed.</returns>
    protected IDictionary<string, string>? GetConnectPostProperties(string urlString, string? parameter)
    {
        var start = Environment.TickCount64;
        var result = ConnectPost(urlString, parameter);
        if (result is null)
        {
            return null;
        }

        var prop = new Dictionary<string, string>();
        try
        {
            //	Java: URLDecoder.decode(result, ENCODING) - the CLR helper returns null only for a null input.
            var info = WebUtility.UrlDecode(result) ?? result;
            //	Java: StringTokenizer st = new StringTokenizer(info, "&");  (no empty tokens)
            foreach (var token in info.Split(AMP, StringSplitOptions.RemoveEmptyEntries))
            {
                var index = token.IndexOf(EQ);
                if (index == -1)
                {
                    prop[token] = "";
                }
                else
                {
                    var key = token[..index];
                    var value = token[(index + 1)..];
                    prop[key] = value;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, result, e);
        }

        var ms = Environment.TickCount64 - start;
        log.Fine(ms + "ms - " + FormatProperties(prop));
        return prop;
    }

    /// <summary>
    /// Connect via Post.
    /// </summary>
    /// <param name="urlString">url destination (assuming https).</param>
    /// <param name="parameter">parameter.</param>
    /// <returns>response or null if failure.</returns>
    protected string? ConnectPost(string urlString, string? parameter)
    {
        string? response = null;
        try
        {
            // open secure connection
            using var client = new HttpClient();
            using var content = new StringContent(parameter ?? "", Encoding.GetEncoding(ENCODING),
                "application/x-www-form-urlencoded");
            using var request = new HttpRequestMessage(HttpMethod.Post, urlString) { Content = content };
            log.Fine(request.RequestUri!.ToString());

            // POST the parameter and process/read the gateway response
            using var result = client.Send(request);
            using var stream = result.Content.ReadAsStream();
            using var reader = new StreamReader(stream);
            response = reader.ReadLine();
            log.Finest(response ?? "null");
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, urlString, e);
        }
        //
        return response;
    }

    /// <summary>
    /// Java's <c>Properties.toString()</c> rendering ({key=value, ...}) for the log line.
    /// </summary>
    /// <param name="properties">properties.</param>
    /// <returns>Java-style rendering.</returns>
    private static string FormatProperties(IDictionary<string, string> properties)
        => "{" + string.Join(", ", properties.Select(pair => pair.Key + "=" + pair.Value)) + "}";

    /// <summary>Java <c>BigDecimal.scale()</c> for the CLR <see cref="decimal"/>.</summary>
    /// <param name="value">Value.</param>
    /// <returns>The scale (number of decimal places, 0-28).</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}

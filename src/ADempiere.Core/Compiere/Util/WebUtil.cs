using System.Globalization;
using System.Text;
using Compiere.Model.Support;

namespace Compiere.Util;

/// <summary>
/// Servlet Utilities.
/// Partial port of <c>org.compiere.util.WebUtil</c>.
/// </summary>
/// <remarks>
/// The members that carry pure data logic are ported line-for-line; the members whose only purpose is to produce an ECS
/// HTML element/page or to interact with the servlet API are omitted and listed below, because <c>javax.servlet</c> and
/// <c>org.adempiere.legacy.apache.ecs</c> are absent and are deliberately not invented.
/// <para>
/// Substitutions for the absent servlet API (the same approach as <c>WebEnv</c>/<c>WebSessionCtx</c>):
/// <list type="bullet">
/// <item><c>javax.servlet.http.HttpServletRequest</c> → the request parameter surface the method actually reads. The
/// parameter map is an <see cref="IDictionary{TKey,TValue}"/> of name/raw value; <c>getCharacterEncoding()</c> /
/// <c>setCharacterEncoding()</c> become the optional <c>characterEncoding</c> argument (Java mutates the request, a
/// dictionary cannot, so the encoding is passed in and <see cref="WebEnv.ENCODING"/> is used when it is
/// <see langword="null"/>). <c>getCookies()</c> becomes the cookie name/value sequence of
/// <see cref="GetCookieProperties"/>.</item>
/// <item><c>javax.servlet.http.HttpServletResponse</c> → the caller-provided <see cref="Stream"/> of
/// <see cref="StreamAttachment"/>/<see cref="StreamFile"/>; the response header calls
/// (<c>setContentType</c>/<c>setBufferSize</c>/<c>setContentLength</c>) have no counterpart and the caller sets them from
/// the attachment entry's content type. <c>addCookie(Cookie)</c> → the <c>Set-Cookie</c> header value returned by
/// <see cref="AddCookieWebUser"/>/<see cref="DeleteCookieWebUser"/>.</item>
/// <item><c>getServerName()</c>/<c>getContextPath()</c>/<c>getRemoteHost()</c>/<c>getRemoteAddr()</c> → explicit string
/// parameters where they appear (<see cref="GetFrom"/>); the e-mail message builder that also reads them is omitted
/// (see below).</item>
/// <item><c>javax.mail.internet.InternetAddress(email, true)</c> → <see cref="System.Net.Mail.MailAddress"/>: the same
/// strict address parse, with <see cref="FormatException"/> where Java raises <c>AddressException</c>.</item>
/// </list>
/// </para>
/// <para>
/// Omitted members (documented gaps, not stubs):
/// <list type="bullet">
/// <item><c>createTimeoutPage</c>, <c>createErrorPage</c>, <c>createLoginPage</c>, <c>createResponse</c>,
/// <c>createForwardPage</c>, <c>getForward</c>, <c>getLoginButton</c>, <c>getClearFrame</c>'s element wrapper,
/// <c>convertToOption</c>, <c>createField</c>, <c>createClosePopupButton</c>: they build/emit
/// <c>WebDoc</c>/<c>org.adempiere.legacy.apache.ecs.xhtml.*</c> elements and write them to an
/// <c>HttpServletResponse</c>. Neither the page builder (<c>WebDoc</c>/<c>HtmlCode</c>) nor the ECS HTML library is
/// ported, so there is nothing faithful to call. <see cref="GetClearFrame"/> keeps the complete Java script text
/// (Java only wrapped it in an ECS <c>script</c> element); the URL building of the omitted page members is
/// <c>WebEnv.GetBaseDirectory</c>, which <see cref="WebEnv"/> already exposes.</item>
/// <item><c>reload</c>: it stores the header message in the <c>HttpSession</c> and then calls
/// <c>ServletContext.getRequestDispatcher(jsp).forward(request, response)</c>; a session map could hold the attribute but
/// the request dispatcher/forward — the actual reason the method exists — has no counterpart.</item>
/// <item><c>sendEMail</c>, <c>resendCode</c>, <c>updateFields</c>: they require the unported <c>WebUser</c>,
/// <c>MStore</c> (mail message defaults, store footer/order e-mail, <c>createEMail</c> incl. AppsServer path),
/// <c>MMailMsg</c> and <c>MUserMail</c>, and <c>updateFields</c> additionally writes the WebUser's address/company data
/// that does not live on the <c>AD_User</c> row but on the business partner/location it wraps. Neither the password policy
/// messages nor that write-through can be reproduced, so these members are out of this port's scope.</item>
/// <item><c>getCookieProprties</c>/<c>propertiesEncode</c>/<c>propertiesDecode</c> are ported as
/// <see cref="GetCookieProperties"/>, <see cref="PropertiesEncode"/> and <see cref="PropertiesDecode"/>: Java serializes
/// <c>java.util.Properties</c> with the same "name=value" text format, URL-encoded with the
/// <c>WebEnv.ENCODING</c> charset. The port reproduces that format (header comment + date comment + escaped entries) and
/// the <c>URLEncoder</c>/<c>URLDecoder</c> rules; the date comment is rendered with
/// <see cref="CultureInfo.InvariantCulture"/> and Java's <c>\uXXXX</c> escapes cannot occur because
/// <c>Properties.store</c> does not emit them.</item>
/// </list>
/// </para>
/// </remarks>
public static class WebUtil
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebUtil));

    /**************************************************************************
     *  Get Cookie Properties
     *************************************************************************/

    /// <summary>
    /// Get Cookie Properties.
    /// </summary>
    /// <param name="cookies">Cookie name/value pairs (Java: <c>request.getCookies()</c>).</param>
    /// <returns>Properties; empty when the info cookie is absent.</returns>
    public static IDictionary<string, string> GetCookieProperties(IEnumerable<KeyValuePair<string, string?>>? cookies)
    {
        //  Get Properties
        if (cookies is not null)
        {
            foreach (var cookie in cookies)
            {
                if (string.Equals(cookie.Key, WebEnv.COOKIE_INFO, StringComparison.Ordinal))
                {
                    return PropertiesDecode(cookie.Value);
                }
            }
        }

        return new Dictionary<string, string>(StringComparer.Ordinal);
    }   //  getProperties

    /// <summary>
    /// Get String Parameter.
    /// </summary>
    /// <param name="request">Request parameter map (Java: <c>HttpServletRequest</c>).</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding (Java: <c>getCharacterEncoding()</c>).</param>
    /// <returns>String or <see langword="null"/>.</returns>
    public static string? GetParameter(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return null;
        }

        var enc = characterEncoding;
        if (enc is null)
        {
            //	Java: request.setCharacterEncoding(WebEnv.ENCODING) then getCharacterEncoding()
            enc = WebEnv.ENCODING;
        }

        request.TryGetValue(parameter, out var data);
        if (data is null || data.Length == 0)
        {
            return data;
        }

        //	Convert
        if (enc is not null && !WebEnv.ENCODING.Equals(enc, StringComparison.Ordinal))
        {
            try
            {
                var dataEnc = Encoding.UTF8.GetString(Encoding.GetEncoding(enc).GetBytes(data));
                Log.Log(LogLevel.Finer, "Convert " + data + " (" + enc + ")-> "
                    + dataEnc + " (" + WebEnv.ENCODING + ")");
                data = dataEnc;
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "Convert " + data + " (" + enc + ")->" + WebEnv.ENCODING, e);
            }
        }

        //	Convert &#000; to character (JSTL input)
        var inStr = data;
        var outStr = new StringBuilder();
        var i = inStr.IndexOf("&#", StringComparison.Ordinal);
        while (i != -1)
        {
            outStr.Append(inStr[..i]);			// up to &#
            inStr = inStr[(i + 2)..];			// from &#

            var j = inStr.IndexOf(';');					// next ;
            if (j < 0)										// no second tag
            {
                inStr = "&#" + inStr;
                break;
            }

            var token = inStr[..j];
            try
            {
                var intToken = int.Parse(token, CultureInfo.InvariantCulture);
                outStr.Append((char)intToken);				// replace context
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "Token=" + token, e);
                outStr.Append("&#").Append(token).Append(';');
            }

            inStr = inStr[(j + 1)..];	// from ;
            i = inStr.IndexOf("&#", StringComparison.Ordinal);
        }

        outStr.Append(inStr);           					//	add remainder
        var retValue = outStr.ToString();
        Log.Finest(parameter + "=" + data + " -> " + retValue);
        return retValue;
    }   //  getParameter

    /// <summary>
    /// Get integer Parameter - 0 if not defined.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>Int result or 0.</returns>
    public static int GetParameterAsInt(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return 0;
        }

        var data = GetParameter(request, parameter, characterEncoding);
        if (data is null || data.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(data, CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            Log.Warning(parameter + "=" + data + " - " + e.Message);
        }

        return 0;
    }   //  getParameterAsInt

    /// <summary>
    /// Get numeric Parameter - 0 if not defined.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>Big decimal result or 0.</returns>
    /// <remarks>
    /// Java first tries <c>new BigDecimal(data)</c> and then
    /// <c>DisplayType.getNumberFormat(DisplayType.Number).parseObject(data)</c>. The ported <see cref="DecimalFormat"/>
    /// has no <c>parseObject</c>, so the second attempt is <see cref="decimal.Parse(string,NumberStyles,IFormatProvider)"/>
    /// with the format's culture (the same grouping/decimal separators the Java parser used).
    /// </remarks>
    public static decimal GetParameterAsBD(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return 0m;
        }

        var data = GetParameter(request, parameter, characterEncoding);
        if (data is null || data.Length == 0)
        {
            return 0m;
        }

        try
        {
            return decimal.Parse(data, NumberStyles.Number, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
        }

        try
        {
            //	Java: DisplayType.getNumberFormat(DisplayType.Number).parseObject(data)
            var format = DisplayType.GetNumberFormat(DisplayType.Number);
            return decimal.Parse(data, NumberStyles.Number, format.Culture);
        }
        catch (Exception e)
        {
            Log.Fine(parameter + "=" + data + " - " + e.Message);
        }

        return 0m;
    }   //  getParameterAsBD

    /// <summary>
    /// Get date Parameter - <see langword="null"/> if not defined.
    /// <para>
    /// Date portion only.
    /// </para>
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>Timestamp result or <see langword="null"/>.</returns>
    public static DateTime? GetParameterAsDate(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        return GetParameterAsDate(request, parameter, null, characterEncoding);
    }	//	getParameterAsDate

    /// <summary>
    /// Get date Parameter - <see langword="null"/> if not defined.
    /// <para>
    /// Date portion only.
    /// </para>
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="language">Optional language.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>Timestamp result or <see langword="null"/>.</returns>
    public static DateTime? GetParameterAsDate(IDictionary<string, string?>? request, string? parameter,
        Language? language, string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return null;
        }

        var data = GetParameter(request, parameter, characterEncoding);
        if (data is null || data.Length == 0)
        {
            return null;
        }

        //	Language Date Format
        if (language is not null)
        {
            try
            {
                var format = DisplayType.GetDateFormat(DisplayType.Date, language);
                return format.Parse(data);
            }
            catch (Exception)
            {
            }
        }

        //	Default Simple Date Format
        try
        {
            var format = DisplayType.GetDateFormat(DisplayType.Date);
            return format.Parse(data);
        }
        catch (Exception)
        {
        }

        //	JDBC Format
        if (DateTime.TryParseExact(data, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var jdbcDate))
        {
            return jdbcDate;
        }

        if (DateTime.TryParseExact(data, "yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out jdbcDate))
        {
            return jdbcDate;
        }

        Log.Warning(parameter + " - cannot parse: " + data);
        return null;
    }   //  getParameterAsDate

    /// <summary>
    /// Get boolean Parameter.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>True if found.</returns>
    public static bool GetParameterAsBoolean(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        return GetParameterAsBoolean(request, parameter, null, characterEncoding);
    }	//	getParameterAsBoolean

    /// <summary>
    /// Get boolean Parameter.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="expected">Optional expected value.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>True if found and if optional value matches.</returns>
    public static bool GetParameterAsBoolean(IDictionary<string, string?>? request, string? parameter,
        string? expected, string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return false;
        }

        var data = GetParameter(request, parameter, characterEncoding);
        if (data is null || data.Length == 0)
        {
            return false;
        }

        //	Ignore actual value
        if (expected is null)
        {
            return true;
        }

        //
        return string.Equals(expected, data, StringComparison.OrdinalIgnoreCase);
    }   //  getParameterAsBoolean

    /// <summary>
    /// Get Parameter or Null if empty.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">Parameter name.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>Request value or <see langword="null"/>.</returns>
    public static string? GetParamOrNull(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        var value = GetParameter(request, parameter, characterEncoding);
        if (value is null)
        {
            return value;
        }

        if (value.Length == 0)
        {
            return null;
        }

        return value;
    }	//	getParamOrNull

    /// <summary>
    /// Does Test exist.
    /// </summary>
    /// <param name="test">String.</param>
    /// <returns>True if String with data.</returns>
    public static bool Exists(string? test)
    {
        if (test is null)
        {
            return false;
        }

        return test.Length > 0;
    }	//	exists

    /// <summary>
    /// Does Parameter exist.
    /// </summary>
    /// <param name="request">Request parameter map.</param>
    /// <param name="parameter">String.</param>
    /// <param name="characterEncoding">Request character encoding.</param>
    /// <returns>True if String with data.</returns>
    public static bool Exists(IDictionary<string, string?>? request, string? parameter,
        string? characterEncoding = null)
    {
        if (request is null || parameter is null)
        {
            return false;
        }

        return Exists(GetParameter(request, parameter, characterEncoding));
    }	//	exists

    /// <summary>
    /// Is EMail address valid.
    /// </summary>
    /// <param name="email">Mail address.</param>
    /// <returns>True if valid.</returns>
    /// <remarks>
    /// Java: <c>new InternetAddress(email, true)</c>. The port uses <see cref="System.Net.Mail.MailAddress"/>, whose
    /// constructor performs the same strict parse (Java raises <c>AddressException</c>, the port catches
    /// <see cref="FormatException"/>).
    /// </remarks>
    public static bool IsEmailValid(string? email)
    {
        if (email is null || email.Length == 0)
        {
            return false;
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email);
            if (address is not null)
            {
                return true;
            }
        }
        catch (FormatException ex)
        {
            Log.Warning(email + " - " + ex.Message);
        }

        return false;
    }	//	isEmailValid

    /**************************************************************************
     *  Decode Properties into String (URL encoded)
     *************************************************************************/

    /// <summary>
    /// Decode Properties into String (URL encoded).
    /// </summary>
    /// <param name="pp">Properties.</param>
    /// <returns>Encoded String.</returns>
    /// <remarks>
    /// Java stores with <c>Properties.store(bos, "adempiere")</c> (a "#adempiere" comment, a "#date" comment and the
    /// escaped <c>key=value</c> lines) and then URL-encodes the result with <see cref="WebEnv.ENCODING"/>. Both steps are
    /// reproduced; the <c>UnsupportedEncodingException</c> fallback of Java cannot occur because UTF-8 is always
    /// available.
    /// </remarks>
    public static string PropertiesEncode(IDictionary<string, string>? pp)
    {
        var bos = new StringBuilder();
        bos.Append('#').Append("adempiere").Append('\n');
        bos.Append('#').Append(DateTime.Now.ToString(CultureInfo.InvariantCulture)).Append('\n');
        if (pp is not null)
        {
            foreach (var entry in pp)
            {
                bos.Append(EscapeProperty(entry.Key, true))
                    .Append('=')
                    .Append(EscapeProperty(entry.Value, false))
                    .Append('\n');
            }
        }

        var result = bos.ToString();
        return UrlEncode(result);
    }   //  propertiesEncode

    /// <summary>
    /// Decode data String (URL encoded) into Properties.
    /// </summary>
    /// <param name="data">Data.</param>
    /// <returns>Properties.</returns>
    public static IDictionary<string, string> PropertiesDecode(string? data)
    {
        var pp = new Dictionary<string, string>(StringComparer.Ordinal);
        if (data is null)
        {
            return pp;
        }

        string result;
        try
        {
            result = UrlDecode(data);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "decode" + WebEnv.ENCODING, e);
            result = data;
        }

        var logicalLine = new StringBuilder();
        foreach (var rawLine in result.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (logicalLine.Length > 0)
            {
                //	The continued line is read with its leading whitespace removed.
                line = line.TrimStart();
            }

            if (line.EndsWith('\\'))
            {
                logicalLine.Append(line[..^1]);
                continue;
            }

            logicalLine.Append(line);
            var naturalLine = logicalLine.ToString();
            logicalLine.Clear();
            var trimmed = naturalLine.TrimStart();
            if (trimmed.Length == 0 || trimmed[0] is '#' or '!')
            {
                continue;
            }

            //	Key ends at the first unescaped '=', ':' or whitespace; the value is the rest.
            var keyEnd = -1;
            for (var i = 0; i < trimmed.Length; i++)
            {
                var c = trimmed[i];
                if (c == '\\')
                {
                    i++;
                    continue;
                }

                if (c is '=' or ':' || char.IsWhiteSpace(c))
                {
                    keyEnd = i;
                    break;
                }
            }

            var key = keyEnd == -1 ? trimmed : trimmed[..keyEnd];
            var value = "";
            if (keyEnd != -1)
            {
                var valueStart = keyEnd;
                while (valueStart < trimmed.Length
                       && (char.IsWhiteSpace(trimmed[valueStart]) || trimmed[valueStart] is '=' or ':'))
                {
                    valueStart++;
                }

                value = valueStart < trimmed.Length ? trimmed[valueStart..] : "";
            }

            pp[UnescapeProperty(key)] = UnescapeProperty(value);
        }

        return pp;
    }   //  propertiesDecode

    /**************************************************************************
     *  Create Java Script to clear Target frame
     *************************************************************************/

    /// <summary>
    /// Create Java Script to clear Target frame.
    /// </summary>
    /// <param name="targetFrame">Target frame.</param>
    /// <returns>Clear Frame Script text (Java returned the same text wrapped in an ECS <c>script</c> element).</returns>
    public static string GetClearFrame(string? targetFrame)
    {
        var cmd = new StringBuilder();
        cmd.Append("// <!-- clear frame\n")
            .Append("var d = parent.").Append(targetFrame).Append(".document;\n")
            .Append("d.open();\n")
            .Append("d.write('<link href=\"").Append(WebEnv.GetStylesheetURL()).Append("\" type=\"text/css\" rel=\"stylesheet\">');\n")
            .Append("d.write('<link href=\"/adempiere/css/window.css\" type=\"text/css\" rel=\"stylesheet\">');\n")
            .Append("d.write('<br><br><br><br><br><br><br>');")
            .Append("d.write('<div style=\"text-align: center;\"><img class=\"CenterImage\" style=\"vertical-align: middle; filter:alpha(opacity=50); -moz-opacity:0.5;\" src=\"Logo.gif\" /></div>');\n")
            .Append("d.close();\n")
            .Append("// -- clear frame -->");
        //
        return cmd.ToString();
    }   //  getClearFrame

    /**************************************************************************
     * 	Stream Attachment Entry
     *************************************************************************/

    /// <summary>
    /// Stream Attachment Entry.
    /// </summary>
    /// <param name="output">Response output stream (Java: <c>response.getOutputStream()</c>).</param>
    /// <param name="attachment">Attachment.</param>
    /// <param name="attachmentIndex">Logical index.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    /// <remarks>
    /// <c>response.setContentType(entry.getContentType())</c>, <c>setBufferSize(2048)</c> and
    /// <c>setContentLength(fileLength)</c> have no counterpart: the caller sets those headers from
    /// <see cref="MAttachmentEntry.GetContentType"/> and the entry data length. The stream itself is written, flushed and
    /// closed as Java did with the response stream.
    /// </remarks>
    public static string? StreamAttachment(Stream? output, MAttachment? attachment, int attachmentIndex)
    {
        if (attachment is null)
        {
            return "No Attachment";
        }

        var realIndex = -1;
        var entries = attachment.GetEntries();
        for (var i = 0; i < entries.Length; i++)
        {
            var candidate = entries[i];
            if (candidate.GetIndex() == attachmentIndex)
            {
                realIndex = i;
                break;
            }
        }

        if (realIndex < 0)
        {
            Log.Fine("No Attachment Entry for Index="
                + attachmentIndex + " - " + attachment);
            return "Attachment Entry not found";
        }

        var entry = entries[realIndex];
        var data = entry.GetData();
        if (data is null)
        {
            Log.Fine("Empty Attachment Entry for Index="
                + attachmentIndex + " - " + attachment);
            return "Attachment Entry empty";
        }

        //	Stream Attachment Entry
        try
        {
            //	Java: response.getOutputStream() — a null response is the Java NullPointerException.
            ArgumentNullException.ThrowIfNull(output, "response");
            var fileLength = data.Length;
            //
            Log.Fine(entry.ToString());
            var time = Environment.TickCount64;		//	timer start
            //
            output.Write(data, 0, data.Length);
            output.Flush();
            output.Close();
            //
            time = Environment.TickCount64 - time;
            var speed = (fileLength / 1024) / ((double)time / 1000);
            Log.Info("Length="
                + fileLength + " - "
                + time + " ms - "
                + speed + " kB/sec - " + entry.GetContentType());
        }
        catch (IOException ex)
        {
            Log.Log(LogLevel.Severe, ex.ToString());
            return "Streaming error - " + ex;
        }

        return null;
    }	//	streamAttachment

    /// <summary>
    /// Stream File.
    /// </summary>
    /// <param name="output">Response output stream (Java: <c>response.getOutputStream()</c>).</param>
    /// <param name="file">File to stream.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    /// <remarks>
    /// <c>response.setContentType(mimeType.getMimeType())</c>, <c>setBufferSize(2048)</c> and
    /// <c>setContentLength(fileLength)</c> have no counterpart: the caller sets the content type from
    /// <see cref="MimeType.Get(string)"/> and the length from the file. The byte-by-byte copy of Java's
    /// <c>FileInputStream</c> loop is kept.
    /// </remarks>
    public static string? StreamFile(Stream? output, FileInfo? file)
    {
        if (file is null)
        {
            return "No File";
        }

        if (!file.Exists)
        {
            return "File not found: " + file.FullName;
        }

        var mimeType = MimeType.Get(file.FullName);
        //	Stream File
        try
        {
            //	Java: response.getOutputStream() — a null response is the Java NullPointerException.
            ArgumentNullException.ThrowIfNull(output, "response");
            var fileLength = (int)file.Length;
            //
            Log.Fine(file.ToString());
            var time = Environment.TickCount64;		//	timer start
            //	Get Data
            using var input = file.OpenRead();
            int c;
            while ((c = input.ReadByte()) != -1)
            {
                output.WriteByte((byte)c);
            }
            //
            output.Flush();
            output.Close();
            //
            time = Environment.TickCount64 - time;
            var speed = (fileLength / 1024) / ((double)time / 1000);
            Log.Info("Length="
                + fileLength + " - "
                + time + " ms - "
                + speed + " kB/sec - " + mimeType);
        }
        catch (IOException ex)
        {
            Log.Log(LogLevel.Severe, ex.ToString());
            return "Streaming error - " + ex;
        }

        return null;
    }	//	streamFile

    /// <summary>
    /// Remove Cookie with web user by setting user to _.
    /// </summary>
    /// <param name="contextPath">Request context path (for the cookie path).</param>
    /// <param name="cookieName">Cookie name.</param>
    /// <returns>The <c>Set-Cookie</c> header value (Java added a <c>Cookie</c> to the response).</returns>
    public static string DeleteCookieWebUser(string? contextPath, string cookieName)
    {
        //	Cookie(cookieName, " "), comment "adempiere Web User", path contextPath, maxAge 1 second
        return cookieName + "= ; Path=" + contextPath + "; Max-Age=1";
    }	//	deleteCookieWebUser

    /// <summary>
    /// Add Cookie with web user.
    /// </summary>
    /// <param name="contextPath">Request context path (for the cookie path).</param>
    /// <param name="webUser">Web user e-mail address.</param>
    /// <param name="cookieName">Cookie name.</param>
    /// <returns>The <c>Set-Cookie</c> header value (Java added a <c>Cookie</c> to the response).</returns>
    public static string AddCookieWebUser(string? contextPath, string? webUser, string cookieName)
    {
        //	Cookie(cookieName, webUser), comment "adempiere Web User", path contextPath, maxAge 30 days
        return cookieName + "=" + webUser + "; Path=" + contextPath + "; Max-Age=2592000";
    }	//	setCookieWebUser

    /// <summary>
    /// Get Remote From info.
    /// </summary>
    /// <param name="remoteHost">Request remote host.</param>
    /// <param name="remoteAddr">Request remote address.</param>
    /// <returns>Remote info.</returns>
    public static string? GetFrom(string? remoteHost, string? remoteAddr)
    {
        //	Java dereferences request.getRemoteHost() (never null for a live request).
        var host = remoteHost!;
        if (!string.Equals(host, remoteAddr, StringComparison.Ordinal))
        {
            host += " (" + remoteAddr + ")";
        }

        return host;
    }	//	getFrom

    /**************************************************************************
     * 	Helper reproductions of java.util.Properties / URLEncoder / URLDecoder
     *************************************************************************/

    /// <summary>
    /// Java <c>java.util.Properties.store</c> entry escaping.
    /// </summary>
    /// <param name="value">Entry text.</param>
    /// <param name="escapeSpace">True for keys (spaces always escaped).</param>
    /// <returns>Escaped text.</returns>
    private static string EscapeProperty(string? value, bool escapeSpace)
    {
        if (value is null)
        {
            return "";
        }

        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            switch (c)
            {
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\f':
                    sb.Append("\\f");
                    break;
                case '=':
                case ':':
                case '#':
                case '!':
                    sb.Append('\\').Append(c);
                    break;
                case ' ':
                    if (escapeSpace || i == 0)
                    {
                        sb.Append("\\ ");
                    }
                    else
                    {
                        sb.Append(' ');
                    }

                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }	//	escapeProperty

    /// <summary>Java <c>java.util.Properties.load</c> entry unescaping.</summary>
    /// <param name="value">Escaped text.</param>
    /// <returns>Unescaped text.</returns>
    private static string UnescapeProperty(string? value)
    {
        if (value is null || value.IndexOf('\\') == -1)
        {
            return value ?? "";
        }

        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c != '\\' || i == value.Length - 1)
            {
                sb.Append(c);
                continue;
            }

            i++;
            var next = value[i];
            switch (next)
            {
                case 't':
                    sb.Append('\t');
                    break;
                case 'n':
                    sb.Append('\n');
                    break;
                case 'r':
                    sb.Append('\r');
                    break;
                case 'f':
                    sb.Append('\f');
                    break;
                case 'u':
                    //	Java's Properties.store never emits \uXXXX escapes, but load accepts them.
                    if (i + 4 < value.Length
                        && int.TryParse(value.AsSpan(i + 1, 4), NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture, out var code))
                    {
                        sb.Append((char)code);
                        i += 4;
                    }
                    else
                    {
                        sb.Append('u');
                    }

                    break;
                default:
                    sb.Append(next);
                    break;
            }
        }

        return sb.ToString();
    }	//	unescapeProperty

    /// <summary>Java <c>java.net.URLEncoder.encode(value, WebEnv.ENCODING)</c>.</summary>
    private static string UrlEncode(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            var c = (char)b;
            if (c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9')
                or '.' or '-' or '*' or '_')
            {
                sb.Append(c);
            }
            else if (c == ' ')
            {
                sb.Append('+');
            }
            else
            {
                sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }
        }

        return sb.ToString();
    }	//	urlEncode

    /// <summary>Java <c>java.net.URLDecoder.decode(value, WebEnv.ENCODING)</c>.</summary>
    /// <remarks>
    /// A malformed escape raises <see cref="FormatException"/>, which is what Java's
    /// <c>IllegalArgumentException</c> reports.
    /// </remarks>
    private static string UrlDecode(string value)
    {
        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c == '+')
            {
                sb.Append(' ');
                continue;
            }

            if (c != '%')
            {
                sb.Append(c);
                continue;
            }

            //	Decode a run of %XX bytes as UTF-8, as the Java decoder does for the whole string.
            var bytes = new List<byte>();
            while (i + 2 < value.Length && value[i] == '%')
            {
                if (!byte.TryParse(value.AsSpan(i + 1, 2), NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture, out var decoded))
                {
                    throw new FormatException("URLDecoder: Illegal hex characters in escape (%) pattern");
                }

                bytes.Add(decoded);
                i += 3;
            }

            if (bytes.Count == 0)
            {
                throw new FormatException("URLDecoder: Incomplete trailing escape (%) pattern");
            }

            i--;	//	the for loop advances past the last decoded character
            sb.Append(Encoding.UTF8.GetString(bytes.ToArray()));
        }

        return sb.ToString();
    }	//	urlDecode
}   //  WUtil

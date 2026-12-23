using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// System Registration.
/// Port of <c>org.compiere.process.RegisterSystem</c> (174 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>String.valueOf(int)</c> → invariant
/// <see cref="int.ToString(IFormatProvider)"/>; <c>String.valueOf(Timestamp)</c> → the invariant
/// <c>yyyy-MM-dd HH:mm:ss.f</c> shape of <c>java.sql.Timestamp.toString()</c> (the substitution the ported
/// <c>ImportPriceList</c> documents).</item>
/// <item><c>java.net.URL</c>/<c>URLConnection</c>/<c>InputStreamReader</c> → <see cref="Uri"/> and
/// <see cref="HttpClient"/> with a synchronous <c>GetAsync(...).GetAwaiter().GetResult()</c> and a
/// <see cref="StreamReader"/> over the response stream, the same substitution the ported
/// <c>AddressLookup</c>/<c>CacheHandler</c> use; <c>IOException</c>/<c>MalformedURLException</c> are ordinary
/// <see cref="Exception"/>s here.</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the CLR equivalent used elsewhere in the
/// port). <c>AdempiereUserError</c> is not ported as a separate type; the failures are thrown as
/// <see cref="AdempiereException"/> with the same messages (the project convention).</item>
/// <item><c>URLEncoder.encode(value, WebEnv.ENCODING)</c> → <see cref="UrlEncode"/>, which reproduces the Java form
/// encoding rules over the same UTF-8 bytes (<c>WebEnv.ENCODING</c> is the ported <c>"UTF-8"</c> constant).</item>
/// <item><c>log.info/fine/log(Level.SEVERE, msg)</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>/
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item>Java's nullable string reads (<c>sys.getName()</c>, <c>loc.getCity()</c>, the registration text fields) return
/// <see langword="null"/> from the generated columns in this port; the Java code would throw on those reads, while the port
/// coalesces/pattern-tests them so the same error branch is taken without a null dereference.</item>
/// </list>
/// <para><b>Absent dependency — <c>M_Registration</c>:</b> that model class is not ported, so the registration record is the
/// generated <see cref="X_AD_Registration"/> row (the same record). Java's boolean accessors <c>isInProduction()</c>/
/// <c>isAllowPublish()</c>/<c>isAllowStatistics()</c>/<c>isRegistered()</c> are the generated <c>"Y"</c>/<c>"N"</c> flag
/// properties compared to <c>"Y"</c>. The two getter-only columns written by Java's <c>setRecord_ID</c>/
/// <c>setIsRegistered</c> are written through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the same substitution
/// the ported generated-row users document).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). The Java <c>prepare()</c> parameter loop's
/// empty <c>if</c> branch is folded into a single null test; the branch bodies are unchanged.</para>
/// </remarks>
public class RegisterSystem : SvrProcess
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is not null)
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// DoIt.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        var adRegistrationId = GetRecord_ID();
        log.Info("doIt - AD_Registration_ID=" + adRegistrationId);
        //	Check Ststem
        //	Java: MSystem.get(getCtx()); MSystem.Get returns null where Java would fail on a missing AD_System row.
        var sys = MSystem.Get(GetCtx())!;
        var sysName = sys.Name ?? "";
        if (sysName == "?" || sysName.Length < 2)
        {
            throw new AdempiereException("Set System Name in System Record");
        }

        var userName = sys.UserName ?? "";
        if (userName == "?" || userName.Length < 2)
        {
            throw new AdempiereException("Set User Name (as in Web Store) in System Record");
        }

        var password = sys.Password ?? "";
        if (password == "?" || password.Length < 2)
        {
            throw new AdempiereException("Set Password (as in Web Store) in System Record");
        }

        //	Registration
        var reg = new X_AD_Registration(GetCtx(), adRegistrationId, Get_TrxName());
        //	Location
        MLocation? loc = null;
        if (reg.C_Location_ID > 0)
        {
            loc = new MLocation(GetCtx(), reg.C_Location_ID, Get_TrxName());
            var locCity = loc.City;
            if (locCity is null || locCity.Length < 2)
            {
                throw new AdempiereException("No City in Address");
            }
        }

        if (loc is null)
        {
            throw new AdempiereException("Please enter Address with City");
        }

        //	Create Query String
        //	Send GET Request
        var urlString = new StringBuilder("http://www.adempiere.net")
            .Append("/wstore/registrationServlet?");
        //	System Info
        urlString.Append("Name=").Append(UrlEncode(sysName))
            .Append("&UserName=").Append(UrlEncode(userName))
            .Append("&Password=").Append(UrlEncode(password));
        //	Registration Info
        if (reg.Description is { Length: > 0 } description)
        {
            urlString.Append("&Description=").Append(UrlEncode(description));
        }

        urlString.Append("&IsInProduction=").Append(reg.IsInProduction == "Y" ? "Y" : "N");	//	isInProduction()
        if (reg.StartProductionDate is { } startProductionDate)
        {
            urlString.Append("&StartProductionDate=").Append(UrlEncode(
                startProductionDate.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture)));
        }

        urlString.Append("&IsAllowPublish=").Append(reg.IsAllowPublish == "Y" ? "Y" : "N")	//	isAllowPublish()
            .Append("&NumberEmployees=").Append(UrlEncode(reg.NumberEmployees.ToString(CultureInfo.InvariantCulture)))
            .Append("&C_Currency_ID=").Append(UrlEncode(reg.C_Currency_ID.ToString(CultureInfo.InvariantCulture)))
            .Append("&SalesVolume=").Append(UrlEncode(reg.SalesVolume.ToString(CultureInfo.InvariantCulture)));
        if (reg.IndustryInfo is { Length: > 0 } industryInfo)
        {
            urlString.Append("&IndustryInfo=").Append(UrlEncode(industryInfo));
        }

        if (reg.PlatformInfo is { Length: > 0 } platformInfo)
        {
            urlString.Append("&PlatformInfo=").Append(UrlEncode(platformInfo));
        }

        urlString.Append("&IsRegistered=").Append(reg.IsRegistered == "Y" ? "Y" : "N")	//	isRegistered()
            .Append("&Record_ID=").Append(UrlEncode(reg.Record_ID.ToString(CultureInfo.InvariantCulture)));
        //	Address
        urlString.Append("&City=").Append(UrlEncode(loc.City ?? ""))
            .Append("&C_Country_ID=").Append(UrlEncode(loc.C_Country_ID.ToString(CultureInfo.InvariantCulture)));
        //	Statistics
        if (reg.IsAllowStatistics == "Y")	//	isAllowStatistics()
        {
            urlString.Append("&NumClient=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM AD_Client").ToString(CultureInfo.InvariantCulture)))
                .Append("&NumOrg=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM AD_Org").ToString(CultureInfo.InvariantCulture)))
                .Append("&NumBPartner=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM C_BPartner").ToString(CultureInfo.InvariantCulture)))
                .Append("&NumUser=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM AD_User").ToString(CultureInfo.InvariantCulture)))
                .Append("&NumProduct=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM M_Product").ToString(CultureInfo.InvariantCulture)))
                .Append("&NumInvoice=").Append(UrlEncode(
                    DB.GetSQLValue(null, "SELECT Count(*) FROM C_Invoice").ToString(CultureInfo.InvariantCulture)));
        }

        log.Fine(urlString.ToString());

        //	Send it
        var sb = new StringBuilder();
        try
        {
            using var http = new HttpClient();
            using var response = http.GetAsync(new Uri(urlString.ToString())).GetAwaiter().GetResult();
            using var stream = response.Content.ReadAsStream();
            using var reader = new StreamReader(stream);
            sb.Append(reader.ReadToEnd());
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Connect - " + e);
            throw new InvalidOperationException("Cannot connect to Server - Please try later");
        }

        //
        var info = sb.ToString();
        log.Info("Response=" + info);
        //	Record at the end
        var index = info.IndexOf("Record_ID=", StringComparison.Ordinal);
        if (index != -1)
        {
            try
            {
                var recordId = int.Parse(info.AsSpan(index + 10), CultureInfo.InvariantCulture);
                //	Java: reg.setRecord_ID(Record_ID); reg.setIsRegistered(true);
                reg.Set_ValueOfColumn(X_AD_Registration.COLUMNNAME_Record_ID, recordId);
                reg.Set_ValueOfColumn(X_AD_Registration.COLUMNNAME_IsRegistered, "Y");
                reg.SaveEx();
                //
                info = info.Substring(0, index);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "Record - ", e);
            }
        }

        return info;
    }	//	doIt

    /// <summary>
    /// Java <c>URLEncoder.encode(value, WebEnv.ENCODING)</c>; <c>WebEnv.ENCODING</c> is <c>UTF-8</c> in the port.
    /// </summary>
    /// <param name="value">Text to encode.</param>
    /// <returns>Form-urlencoded text.</returns>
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
}	//	RegisterSystem

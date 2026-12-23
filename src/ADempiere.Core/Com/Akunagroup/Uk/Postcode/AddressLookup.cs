using System.Globalization;
using System.Net;
using System.Xml;
using Adempiere.Tools;
using Compiere.Util;
using PostcodeData = Compiere.Util.Postcode;

namespace Com.Akunagroup.Uk.Postcode;

/// <summary>
/// Manages connections with the postcode server, retrieves the response and parses it.
/// Port of <c>com.akunagroup.uk.postcode.AddressLookup</c> (451 Java lines).
/// </summary>
/// <remarks>
/// The class implements the ported <see cref="AddressLookupInterface"/>, whose members are the same as Java's
/// package-local <c>com.akunagroup.uk.postcode.AddressLookupInterface</c> (the port keeps a single address-lookup
/// interface, in <c>Compiere.Util</c>), and returns the ported <see cref="PostcodeData"/> value object. Java's
/// package-local <c>com.akunagroup.uk.postcode.Postcode</c> is the same value object as the ported
/// <c>Compiere.Util.Postcode</c> (its Java twin <c>org.compiere.util.Postcode</c>); the port keeps that single class.
/// The type is imported under the <c>PostcodeData</c> alias because this file's own namespace ends in
/// <c>.Postcode</c>: inside <c>Com.Akunagroup.Uk.Postcode</c> the simple name <c>Postcode</c> would resolve to the
/// enclosing namespace <c>Com.Akunagroup.Uk.Postcode</c> (CS0118) instead of to <see cref="PostcodeData"/> - a
/// compiler-required C# alias, not a semantic change.
/// <para>Language and platform mappings:</para>
/// <list type="bullet">
/// <item><c>java.net.URL</c>/<c>URLConnection</c>/<c>HttpURLConnection</c> → <see cref="Uri"/> and
/// <see cref="HttpClient"/>; <c>MalformedURLException</c> → <see cref="UriFormatException"/>;</item>
/// <item><c>java.util.HashMap&lt;String,Object&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of string/object?.</item>
/// <item><c>javax.xml.parsers.DocumentBuilderFactory</c>/<c>DocumentBuilder</c> → <see cref="XmlDocument"/>;
/// <c>org.w3c.dom.Document</c>/<c>Element</c>/<c>Node</c>/<c>NodeList</c> → <see cref="XmlDocument"/>,
/// <see cref="XmlElement"/>, <see cref="XmlNode"/> and <see cref="XmlNodeList"/>. The
/// <c>org.spin.util.XMLUtils.setDefaultFeatures</c> hardening is not ported: .NET's <see cref="XmlDocument"/> defaults
/// to a null <see cref="XmlDocument.XmlResolver"/> and prohibits DTDs (the substitution the ported
/// <c>Compiere.Model.Support.MAttachment</c> documents).</item>
/// <item><c>org.xml.sax.SAXException</c> → <see cref="XmlException"/>.</item>
/// <item><c>Integer.valueOf(String)</c> + cast to <c>int</c> → <see cref="int.Parse(string, IFormatProvider)"/> with
/// the invariant culture; a malformed response value throws the same way.</item>
/// <item><c>String.replaceAll("\n","")</c> is a regular-expression call in Java; the pattern is the literal newline,
/// so the port uses <see cref="string.Replace(string, string)"/>.</item>
/// <item><c>String.trim()</c> → <see cref="string.Trim()"/>; <c>String.equals</c> → <see cref="string.Equals(string?, StringComparison)"/>
/// with the ordinal comparison.</item>
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</item>
/// </list>
/// <para><b>GUI gap (deliberate, no Swing):</b> the result codes that are errors call
/// <c>javax.swing.JOptionPane.showMessageDialog(..., ERROR_MESSAGE)</c>, which this headless port cannot show. Each call
/// is kept at the same point with the same message and title and goes to <see cref="ShowErrorMessage"/>, which writes
/// them to stderr and the logger. The remaining control flow (the returned status) is unchanged; the Java dialogs are
/// modal and their dismissal never changes the result.</para>
/// <para><b>Null-key gap:</b> Java's <c>HashMap</c> accepts a <see langword="null"/> key, a .NET
/// <see cref="Dictionary{TKey,TValue}"/> does not. When the response has no <c>POSTCODE</c> element (Java would store
/// the entry under a null key) the port uses the empty string; this is the only difference in
/// <see cref="GetAddressData"/>.</para>
/// <para><b>Service availability:</b> the class performs a real HTTP GET against the configured Capscan server URL,
/// exactly like Java. This repository ships no Capscan URL, credentials or offline postcode data, and Java has no
/// database fallback either, so <see cref="LookupPostcode"/> returns -1 or an error result code unless the web service
/// is configured and reachable.</para>
/// <para>Omitted members: none. Java's commented-out debug lines (<c>Root Node</c>, <c>Postcode NOT found!</c>) are not
/// executable code and are not reproduced.</para>
/// </remarks>
public class AddressLookup : AddressLookupInterface
{
    /// <summary>
    /// The logger. Java names <c>org.adempiere.util.GenerateModel</c>; the only <c>GenerateModel</c> on disk is
    /// <see cref="GenerateModel"/> (the ported <c>org.compiere.model.GenerateModel</c>), used here for its type name so
    /// the logger is not the lookup class.
    /// </summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(GenerateModel));

    /// <summary>
    /// The access code which is used along with clientID to authenticate the client.
    /// </summary>
    private string? accessCode;

    /// <summary>
    /// The clientID which is used along with accessCode to authenticate the client.
    /// </summary>
    private string? clientID;

    /// <summary>The URL of the server to lookup the postcode on.</summary>
    private string? serverUrl;

    /// <summary>
    /// Postcode lookup results.<br/>
    /// Keys are the postcode and the values the <see cref="PostcodeData"/> objects.
    /// </summary>
    private readonly Dictionary<string, object?> postcodeData = [];

    /// <summary>
    /// Creates a new instance of AddressLookup.
    /// </summary>
    public AddressLookup()
    {
        // Default constructor logic here - if any!
    }

    /// <summary>
    /// Creates a new instance of AddressLookup.
    /// </summary>
    /// <param name="serverUrl">URL of the postcode server.</param>
    /// <param name="serialNo">Serial no. (used in authentication along with password).</param>
    /// <param name="password">Password (used in authentication along with Serial no.).</param>
    /// <remarks>Java dereferences the arguments with <c>trim()</c>, so a null argument fails with a
    /// <c>NullPointerException</c>; the <c>!</c> keeps that behaviour.</remarks>
    public AddressLookup(string? serverUrl, string? serialNo, string? password)
    {
        this.serverUrl = serverUrl!.Trim();
        this.clientID = serialNo!.Trim();
        this.accessCode = password!.Trim();
    }

    /// <summary>
    /// Builds the URL of the appropriate application on the server.
    /// </summary>
    /// <param name="postcode">Postcode.</param>
    /// <returns>The URL, or <see langword="null"/> when the URL is malformed.</returns>
    private Uri? BuildUrl(string? postcode)
    {
        try
        {
            var urlStr = new System.Text.StringBuilder();
            urlStr.Append(serverUrl);
            urlStr.Append(serverUrl!.EndsWith("/", StringComparison.Ordinal) ? "" : "/");
            urlStr.Append("/query?op=query&");
            //	Java's string concatenation renders a null field as the literal text "null".
            urlStr.Append("cc=" + (clientID ?? "null") + "&");
            urlStr.Append("ac=" + (accessCode ?? "null") + "&");
            urlStr.Append("DSGID=1&AmbiguityId=1&MaxReturns=250&FieldList=&ParamList=&sAppID=Adempiere&MaxReturns=200");
            urlStr.Append("&Lookfor=" + (postcode ?? "null"));
            var url = new Uri(urlStr.ToString());
            return url;
        }
        catch (UriFormatException e)
        {
            log.Log(LogLevel.Severe, "Lookup URL: " + e.Message);
            Console.Error.WriteLine(e.ToString());
        }

        return null;
    } // buildUrl

    /// <summary>
    /// Extracts the information out of server postcode lookup response.
    /// </summary>
    /// <param name="xmlDoc">The result document from server.</param>
    /// <returns>The number of addresses extracted.</returns>
    private int ExtractPCodeInfo(XmlDocument xmlDoc)
    {
        var postcode = new PostcodeData();
        var resultCode = 0;

        xmlDoc.DocumentElement!.Normalize();

        // Get the root element.
        var doc = xmlDoc.DocumentElement!;

        // Get the children.
        var dataElements = doc.GetElementsByTagName("DataElement");
        Console.WriteLine("Number of DataElements: " + dataElements.Count);

        for (var i = 0; i < dataElements.Count; i++)
        {
            // need to loop through elements to find the
            var firstDataNode = dataElements.Item(i);

            if (firstDataNode!.NodeType == XmlNodeType.Element)
            {
                var firstElement = (XmlElement)firstDataNode;
                var firstNameList = firstElement.GetElementsByTagName("Name");
                var nameElement = (XmlElement)firstNameList.Item(0)!;
                log.Log(LogLevel.Fine, "Name: " + nameElement.ChildNodes.Item(0)!.Value!.Trim() + " Node: " + i);

                // Found and ADDR Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("ADDR", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetAddr(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and STREET Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("STREET", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetStreet1(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                //	Found and LOCALITY Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("LOCALITY", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetStreet2(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and POSTTOWN Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("POSTTOWN", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetCity(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and COUNTY Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("COUNTY", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetRegion(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and POSTCODE Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("POSTCODE", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetPostcode(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and COUNTRY Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("COUNTRY", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetCountry(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and COUNTRYCODE Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("COUNTRYCODE", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetCountryCode(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and TRADCOUNTY Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("TRADCOUNTY", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetTradCounty(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and LONLOCOUT Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("LONLOCOUT", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetLonLocation(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                // Found and ADMINCOUNTY Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("ADMINCOUNTY", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    postcode.SetAdminCounty(valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim());
                }

                //	Found and RESCODE Node
                if (nameElement.ChildNodes.Item(0)!.Value!.Trim().Equals("RESCODE", StringComparison.Ordinal))
                {
                    var firstValueList = firstElement.GetElementsByTagName("Value");
                    var valueElement = (XmlElement)firstValueList.Item(0)!;
                    log.Log(LogLevel.Fine, "Value: " + valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim() + " Node: " + i);
                    resultCode = int.Parse(
                        valueElement.ChildNodes.Item(0)!.Value!.Replace("\n", "").Trim(),
                        CultureInfo.InvariantCulture);
                }
            }
        }

        var returnValue = 0;

        switch (resultCode)
        {
            case 0:	// internal error
            {
                const string errorMsg = "An internal error occurred when connecting to Capscan Service";
                const string errorTitle = "Error";
                ShowErrorMessage(errorMsg, errorTitle);
                break;
            }
            case 1:	// address matched to postcode
            {
                returnValue = 1;
                break;
            }
            case 2:	// No hits found
            {
                const string errorMsg = "No matching addresses found for this post code";
                const string errorTitle = "Error";
                ShowErrorMessage(errorMsg, errorTitle);
                break;
            }
            case 3:	// Insufficient information to determine postcode
            {
                const string errorMsg = "Insufficient information provided to determin post code";
                const string errorTitle = "Error";
                ShowErrorMessage(errorMsg, errorTitle);
                break;
            }
            case 4:	// Results cover more than one postcode
            {
                const string errorMsg = "The results cover more than one postcode";
                const string errorTitle = "Error";
                ShowErrorMessage(errorMsg, errorTitle);
                break;
            }
            case 5:	// Not a UK address
            {
                const string errorMsg = "Not a UK address";
                const string errorTitle = "Error";
                ShowErrorMessage(errorMsg, errorTitle);
                break;
            }
        }

        if (returnValue == 1)	// address found
        {
            // put the London Location in to the City where the County is London and the Country is the UK
            if (postcode.GetRegion()!.Equals("London", StringComparison.Ordinal)
                && (postcode.GetCountryCode()!.Equals("UK", StringComparison.Ordinal)
                    || postcode.GetCountryCode()!.Equals("GB", StringComparison.Ordinal)))
            {
                postcode.SetCity(postcode.GetLonLocation());
            }
            else
            {
                postcode.SetRegion(postcode.GetAdminCounty());
            }

            //	Java stores a null key for a response without a POSTCODE element; see the null-key gap above.
            postcodeData[postcode.GetPostcode() ?? ""] = postcode;
        }
        else
        {
            log.Log(LogLevel.Warning, "Postcode lookup error: " + postcode.GetPostcode());
        }

        return returnValue;
    }

    /// <summary>
    /// Reports an error the way Java's modal <c>JOptionPane.showMessageDialog</c> did. See the GUI gap above.
    /// </summary>
    /// <param name="errorMsg">Message text.</param>
    /// <param name="errorTitle">Dialog title.</param>
    private static void ShowErrorMessage(string errorMsg, string errorTitle)
    {
        log.Log(LogLevel.Severe, errorTitle + ": " + errorMsg);
        Console.Error.WriteLine(errorTitle + ": " + errorMsg);
    }

    /// <summary>
    /// Fetch the lookup result from server.
    /// </summary>
    /// <param name="cgiUrl">The URL of the CGI or application to call on server.</param>
    /// <returns>The result in form of a document, or <see langword="null"/> on failure.</returns>
    private XmlDocument? FetchResult(Uri cgiUrl)
    {
        try
        {
            // Get document builder (Java: DocumentBuilderFactory + XMLUtils.setDefaultFeatures).
            var doc = new XmlDocument();
            doc.XmlResolver = null;
            // Get the connection.
            using var http = new HttpClient();
            using var response = http.GetAsync(cgiUrl).GetAwaiter().GetResult();
            // TODO try block here to catch connection (java.net) exceptions
            var responseCode = response.StatusCode;
            // Fetch the result.
            if (responseCode == HttpStatusCode.OK)
            {
                using var inStream = response.Content.ReadAsStream();
                try
                {
                    doc.Load(inStream);
                    return doc;
                }
                catch (XmlException e)
                {
                    log.Log(LogLevel.Severe, "Fetch Result: " + e.Message);
                    Console.Error.WriteLine(e.ToString());
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Fetch Result: " + e.Message);
            Console.Error.WriteLine(e.ToString());
        }

        return null;
    } // fetchResult

    /// <summary>
    /// Returns the access code (Java <c>getPassword</c>; the method is not part of the interface).
    /// </summary>
    /// <returns>The access code.</returns>
    public string? GetPassword() => accessCode;

    /// <summary>
    /// The postcode lookup results, keyed by postcode.
    /// </summary>
    /// <returns>The lookup results.</returns>
    /// <remarks>Java casts the field to the same map type; the cast is redundant and omitted.</remarks>
    public Dictionary<string, object?> GetAddressData() => postcodeData;

    /// <summary>
    /// Returns the client id (the method is not part of the interface).
    /// </summary>
    /// <returns>The client id.</returns>
    public string? GetClientID() => clientID;

    /// <summary>
    /// Returns the server URL (the method is not part of the interface).
    /// </summary>
    /// <returns>The server URL.</returns>
    public string? GetServerUrl() => serverUrl;

    /// <summary>
    /// Performs a postcode lookup fetching a set of addresses from server.
    /// </summary>
    /// <param name="postcode">The postcode to lookup for.</param>
    /// <returns>The number of addresses fetched or -1 in case of error.</returns>
    public int LookupPostcode(string? postcode)
    {
        // Build server application URL.
        var url = BuildUrl(postcode);
        if (url is null)
        {
            log.Log(LogLevel.Severe, "URL: Can't build URL.");
            return -1;
        }

        // Fetch the lookup result from server.
        var resultDoc = FetchResult(url);
        if (resultDoc is null)
        {
            log.Log(LogLevel.Severe, "Result document is null.");
            return -1;
        }

        // Extract addresses and postkeys out of lookup results.
        return ExtractPCodeInfo(resultDoc);
    }

    /// <summary>
    /// Sets the access code.
    /// </summary>
    /// <param name="password">The access code to set.</param>
    /// <remarks>Java dereferences the argument with <c>trim()</c>, so a null argument fails with a
    /// <c>NullPointerException</c>; the <c>!</c> keeps that behaviour.</remarks>
    public void SetPassword(string? password)
    {
        accessCode = password!.Trim();
    }

    /// <summary>
    /// Sets the client id.
    /// </summary>
    /// <param name="clientId">The clientID to set.</param>
    /// <remarks>Java dereferences the argument with <c>trim()</c>; see <see cref="SetPassword"/>.</remarks>
    public void SetClientID(string? clientId)
    {
        clientID = clientId!.Trim();
    }

    /// <summary>
    /// Sets the server URL.
    /// </summary>
    /// <param name="serverUrl">The serverUrl to set.</param>
    /// <remarks>Java dereferences the argument with <c>trim()</c>; see <see cref="SetPassword"/>.</remarks>
    public void SetServerUrl(string? serverUrl)
    {
        this.serverUrl = serverUrl!.Trim();
    }

    /// <summary>
    /// Creates a new instance of PostcodeLookup.
    /// </summary>
    /// <returns>A new lookup instance.</returns>
    public AddressLookupInterface NewInstance() => new AddressLookup();
} // PostcodeLookup

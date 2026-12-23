using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using Adempiere.Apps;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Adempiere.Spin.Util.Support.Webdav;

/// <summary>
/// WebDAV implementation of the resource store over plain HTTP (the operations of the Sardine client).
/// Port of <c>org.spin.util.support.webdav.SardineAPI</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Sardine absent (precise gap)</b>: Java uses <c>com.github.sardine.Sardine</c> /
/// <c>SardineFactory</c> / <c>DavResource</c>. That library is not available and no package is added; the same DAV
/// operations are issued over <see cref="HttpClient"/>:
/// <list type="bullet">
/// <item><c>sardine.get(url)</c> → <c>GET</c>;</item>
/// <item><c>sardine.put(url, InputStream|byte[])</c> → <c>PUT</c> with a <see cref="StreamContent"/> /
/// <see cref="ByteArrayContent"/>;</item>
/// <item><c>sardine.delete(url)</c> → <c>DELETE</c>;</item>
/// <item><c>sardine.createDirectory(url)</c> → <c>MKCOL</c>;</item>
/// <item><c>sardine.move(src, dst)</c> → <c>MOVE</c> with the <c>Destination</c> header;</item>
/// <item><c>sardine.copy(src, dst)</c> → <c>COPY</c> with the <c>Destination</c> header;</item>
/// <item><c>sardine.exists(url)</c> → <c>HEAD</c> (404 = absent, other errors thrown);</item>
/// <item><c>sardine.list(url)</c> → <c>PROPFIND</c> (Depth: 1) requesting <c>DAV:displayname</c>,
/// <c>DAV:creationdate</c> and <c>DAV:getlastmodified</c>, parsed from the <c>multistatus</c> response into
/// <see cref="SardineResource"/> objects.</item>
/// </list>
/// <c>SardineFactory.begin(userName, password)</c> → an <see cref="HttpClient"/> whose default
/// <c>Authorization</c> header carries the same Basic credentials (Sardine also authenticates pre-emptively).</item>
/// <item><b>Sardine behaviour not reproduced</b>: Sardine's HTTP connection pool/configuration (proxy/SOCKS
/// selection, custom socket factory, redirect policy) and its <c>DavResource</c> metadata beyond the three properties
/// requested above. <c>MOVE</c>/<c>COPY</c> send only the <c>Destination</c> header (Sardine's overloads used here pass
/// no <c>Overwrite</c> flag, so the server default applies). The response body of a successful <c>GET</c> is buffered
/// into a <see cref="MemoryStream"/> before being returned (Java returns Sardine's live stream that owns the
/// connection); PUT stream bodies are streamed. Errors (<c>IOException</c>/Sardine exceptions) →
/// <see cref="AdempiereException"/> with the HTTP status/reason/body.</item>
/// <item><c>java.io.InputStream</c> → <see cref="Stream"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>Env.getCtx</c> → <see cref="Env.GetCtx"/>;
/// <c>Env.NL</c> → <see cref="Env.NL"/>; <c>MADAppRegistration.getById</c> → <see cref="MADAppRegistration.GetById"/>
/// (nullable in the port; the null-forgiving operator preserves Java's immediate dereference);
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// </list>
/// </remarks>
public class SardineAPI : IWebDav
{
    /// <summary>DAV PROPFIND request body (the properties read by <see cref="SardineResource"/>).</summary>
    private const string PropFindBody =
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
        + "<d:propfind xmlns:d=\"DAV:\"><d:prop><d:displayname/><d:creationdate/><d:getlastmodified/>"
        + "</d:prop></d:propfind>";

    /// <summary>Registration id.</summary>
    private int registrationId = 0;

    /// <summary>Connection (Java's <c>Sardine</c> instance; here an authenticated <see cref="HttpClient"/>).</summary>
    private HttpClient? connection = null;

    /// <summary>Base URL.</summary>
    private string? baseURL = null;

    /// <summary>Creates the WebDAV support object.</summary>
    public SardineAPI()
    {
        //	Constructor
    }

    /// <summary>
    /// Gets the path from a relative path and the base path.
    /// </summary>
    /// <param name="relativePath">Relative path.</param>
    /// <returns>The absolute URL (Java's path).</returns>
    private string GetPath(string? relativePath)
    {
        //	LoadConnection has already validated baseURL (non-empty) before every call.
        var path = baseURL!;
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return path;
        }

        //	Else
        if (baseURL!.EndsWith('/'))
        {
            path = path[..^1];
        }

        if (relativePath!.StartsWith('/'))
        {
            relativePath = relativePath[1..];
        }

        //	Return
        return path + "/" + relativePath;
    }

    /// <summary>
    /// Loads the connection from the registration values.
    /// </summary>
    private void LoadConnection()
    {
        if (connection is not null)
        {
            return;
        }

        if (GetAppRegistrationId() <= 0)
        {
            throw new AdempiereException("@AD_AppRegistration_ID@ @NotFound@");
        }

        //	
        var registration = MADAppRegistration.GetById(Env.GetCtx(), GetAppRegistrationId(), null)!;
        var userName = registration.GetParameterValue("UserName");
        var password = registration.GetParameterValue("Password");
        baseURL = registration.GetParameterValue("BaseURL");
        if (global::Compiere.Util.Util.IsEmpty(userName))
        {
            throw new AdempiereException("@AD_User_ID@ @NotFound@");
        }

        if (global::Compiere.Util.Util.IsEmpty(password))
        {
            throw new AdempiereException("@Password@ @NotFound@");
        }

        if (global::Compiere.Util.Util.IsEmpty(baseURL))
        {
            throw new AdempiereException("@URL@ @NotFound@");
        }

        //	SardineFactory.begin(userName, password): pre-emptive Basic authentication.
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(userName + ":" + password));
        var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        connection = client;
    }

    /// <inheritdoc />
    public void SetAppRegistrationId(int registrationId) => this.registrationId = registrationId;

    /// <inheritdoc />
    public int GetAppRegistrationId() => registrationId;

    /// <inheritdoc />
    public Stream? GetResource(string relativePath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return null;
        }

        LoadConnection();
        using var response = Send(HttpMethod.Get, GetPath(relativePath));
        EnsureSuccess(response);
        var buffer = new MemoryStream();
        using var stream = response.Content.ReadAsStream();
        stream.CopyTo(buffer);
        buffer.Position = 0;
        return buffer;
    }

    /// <inheritdoc />
    public void PutResource(string relativePath, Stream resource)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath)
            || resource is null)
        {
            return;
        }

        LoadConnection();
        using var response = Send(HttpMethod.Put, GetPath(relativePath), new StreamContent(resource));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public void DeleteResource(string relativePath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return;
        }

        LoadConnection();
        using var response = Send(HttpMethod.Delete, GetPath(relativePath));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public void CreateDirectory(string relativePathName)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePathName))
        {
            return;
        }

        LoadConnection();
        using var response = Send(new HttpMethod("MKCOL"), GetPath(relativePathName));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public void MoveResource(string relativeSourcePath, string relativeTargetPath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativeSourcePath)
            || global::Compiere.Util.Util.IsEmpty(relativeTargetPath))
        {
            return;
        }

        LoadConnection();
        using var response = Send(new HttpMethod("MOVE"), GetPath(relativeSourcePath), null,
            GetPath(relativeTargetPath));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public void CopyResource(string relativeSourcePath, string relativeTargetPath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativeSourcePath)
            || global::Compiere.Util.Util.IsEmpty(relativeTargetPath))
        {
            return;
        }

        LoadConnection();
        using var response = Send(new HttpMethod("COPY"), GetPath(relativeSourcePath), null,
            GetPath(relativeTargetPath));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public bool Exists(string relativePath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return false;
        }

        LoadConnection();
        using var response = Send(HttpMethod.Head, GetPath(relativePath));
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        EnsureSuccess(response);
        return true;
    }

    /// <inheritdoc />
    public List<IWebDavResource> GetResourceList(string relativePath)
    {
        LoadConnection();
        var resources = new List<IWebDavResource>();
        using var content = new StringContent(PropFindBody, Encoding.UTF8, "application/xml");
        using var response = Send(new HttpMethod("PROPFIND"), GetPath(relativePath), content, null, "1");
        EnsureSuccess(response);
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = XDocument.Parse(body);
        var ns = XNamespace.Get("DAV:");
        foreach (var responseElement in document.Descendants(ns + "response"))
        {
            var href = responseElement.Element(ns + "href")?.Value;
            if (href is null)
            {
                continue;
            }

            var prop = responseElement.Elements(ns + "propstat")
                .Select(propstat => propstat.Element(ns + "prop"))
                .FirstOrDefault(element => element is not null);
            var displayName = prop?.Element(ns + "displayname")?.Value;
            var created = ParseDate(prop?.Element(ns + "creationdate")?.Value);
            var updated = ParseDate(prop?.Element(ns + "getlastmodified")?.Value);
            resources.Add(new SardineResource(displayName, GetNameFromHref(href), href, created, updated));
        }

        return resources;
    }

    /// <inheritdoc />
    public void PutResource(string relativePath, byte[] resource)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath)
            || resource is null)
        {
            return;
        }

        LoadConnection();
        using var response = Send(HttpMethod.Put, GetPath(relativePath), new ByteArrayContent(resource));
        EnsureSuccess(response);
    }

    /// <inheritdoc />
    public string TestConnection()
    {
        var message = new StringBuilder();
        try
        {
            var resources = GetResourceList(null!);
            foreach (var resource in resources)
            {
                if (message.Length > 0)
                {
                    message.Append(Env.NL);
                }

                message.Append(resource);
            }
        }
        catch (Exception e)
        {
            message.Append(e.Message);
        }

        return message.ToString();
    }

    /// <summary>
    /// Sends an authenticated DAV request.
    /// </summary>
    /// <param name="method">HTTP/DAV method.</param>
    /// <param name="url">Absolute URL.</param>
    /// <param name="content">Request content, or <see langword="null"/>.</param>
    /// <param name="destination">DAV <c>Destination</c> header (MOVE/COPY), or <see langword="null"/>.</param>
    /// <param name="depth">DAV <c>Depth</c> header (PROPFIND), or <see langword="null"/>.</param>
    /// <returns>The HTTP response.</returns>
    private HttpResponseMessage Send(HttpMethod method, string url, HttpContent? content = null,
        string? destination = null, string? depth = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        if (destination is not null)
        {
            request.Headers.TryAddWithoutValidation("Destination", destination);
        }

        if (depth is not null)
        {
            request.Headers.TryAddWithoutValidation("Depth", depth);
        }

        try
        {
            return connection!.Send(request);
        }
        catch (Exception e)
        {
            //	The absent Sardine client's IOException counterpart.
            throw new AdempiereException(e);
        }
    }

    /// <summary>
    /// Verifies the response status (the absent Sardine exception mapping).
    /// </summary>
    /// <param name="response">Response.</param>
    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        throw new AdempiereException("WebDAV request failed: " + (int)response.StatusCode + " "
                                     + response.ReasonPhrase
                                     + (global::Compiere.Util.Util.IsEmpty(body) ? "" : " - " + body));
    }

    /// <summary>
    /// Extracts the resource name from a DAV <c>href</c> (Sardine's <c>DavResource.getName()</c>).
    /// </summary>
    /// <param name="href">DAV href.</param>
    /// <returns>The last path segment, or <see langword="null"/>.</returns>
    private static string? GetNameFromHref(string? href)
    {
        if (global::Compiere.Util.Util.IsEmpty(href))
        {
            return href;
        }

        var path = href!;
        var queryIndex = path.IndexOf('?');
        if (queryIndex != -1)
        {
            path = path[..queryIndex];
        }

        path = Uri.UnescapeDataString(path).TrimEnd('/');
        var index = path.LastIndexOf('/');
        return index == -1 ? path : path[(index + 1)..];
    }

    /// <summary>
    /// Parses a DAV date property (<c>creationdate</c> is ISO-8601, <c>getlastmodified</c> is RFC 1123).
    /// </summary>
    /// <param name="value">Date text.</param>
    /// <returns>The UTC timestamp, or <see langword="null"/> when absent/unparsable.</returns>
    private static DateTime? ParseDate(string? value)
    {
        if (global::Compiere.Util.Util.IsEmpty(value))
        {
            return null;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : null;
    }
} //	SardineAPI

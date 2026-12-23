using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Adempiere.Apps;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Adempiere.Spin.Util.Support.Aws3;

/// <summary>
/// Amazon S3 implementation of the WebDAV-style resource store, talking the S3 REST API directly.
/// Port of <c>org.spin.util.support.aws3.AmazonWS3</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>AWS SDK absent (precise gap)</b>: Java uses the AWS SDK for Java v1
/// (<c>AmazonS3ClientBuilder</c>, <c>BasicAWSCredentials</c>, <c>AmazonS3</c>, <c>GetObjectRequest</c>,
/// <c>ObjectMetadata</c>, <c>PutObjectRequest</c>, <c>CopyObjectRequest</c>, <c>DeleteObjectRequest</c>,
/// <c>S3Object</c>, <c>S3ObjectSummary</c>). No AWS SDK is added to this port. The calls used by the class are
/// reproduced over <see cref="HttpClient"/> against the same S3 REST operations, signed with
/// <b>AWS Signature Version 4</b> (HMAC-SHA256, <c>s3</c> service, the configured region):
/// <list type="bullet">
/// <item><c>getObject(GetObjectRequest)</c> → <c>GET /{bucket}/{key}</c>;</item>
/// <item><c>putObject(bucket,key,InputStream,ObjectMetadata)</c> → <c>PUT /{bucket}/{key}</c> with the recovered
/// content type and content length;</item>
/// <item><c>deleteObject(DeleteObjectRequest)</c> → <c>DELETE /{bucket}/{key}</c>;</item>
/// <item><c>copyObject(CopyObjectRequest)</c> → <c>PUT /{bucket}/{key}</c> with the signed
/// <c>x-amz-copy-source</c> header;</item>
/// <item><c>doesObjectExist(bucket,key)</c> → <c>HEAD /{bucket}/{key}</c> (404 = absent, other errors thrown);</item>
/// <item><c>listObjects(bucket,prefix).getObjectSummaries()</c> → <c>GET /{bucket}?prefix=…</c> (S3 ListObjects v1,
/// the API the Java SDK call maps to), parsing <c>Contents/Key</c> and <c>Contents/LastModified</c> from the XML
/// response.</item>
/// </list>
/// The SigV4 pieces implemented are exactly those needed above: canonical request (method, URI, query, signed
/// headers <c>host</c>, <c>x-amz-content-sha256</c>, <c>x-amz-date</c>, plus <c>x-amz-copy-source</c> for copies),
/// string-to-sign, derived signing key and <c>Authorization</c> header. No SDK class is simulated beyond the private
/// nested <see cref="S3Client"/>.</item>
/// <item><b>Addressing style</b>: the Java SDK resolves the bucket to path-style or virtual-host style from the
/// endpoint and bucket name. The port always uses <b>path-style</b> (<c>{endpoint}/{bucket}/{key}</c>), which is what
/// a custom (non-AWS) endpoint such as a MinIO server expects; this is the only addressing difference. The endpoint
/// is taken from <c>MADAppRegistration.Host</c>; when that value has no scheme, <c>https://</c> is assumed (the Java
/// SDK also requires a URL endpoint), and any path part of the host URL is ignored (S3 endpoints have none).</item>
/// <item><b>Streaming</b>: Java returns the live <c>S3Object.getObjectContent()</c> stream which owns the HTTP
/// connection. The port reads the object body into a <see cref="MemoryStream"/> before returning (the response is
/// disposed), so callers receive the same bytes without an open network stream; PUT bodies are likewise buffered so
/// their SHA-256 payload hash can be computed. This is a memory-behaviour difference only.</item>
/// <item><b>Error mapping</b>: <c>AmazonServiceException</c>/<c>AmazonClientException</c> → <see cref="AdempiereException"/>
/// carrying the HTTP status, reason and error body (or a SigV4/connection error message).</item>
/// <item><c>java.util.List</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.io.InputStream</c> → <see cref="Stream"/>; <c>java.io.ByteArrayInputStream</c> → <see cref="MemoryStream"/>;
/// <c>MimeType.getMimeType</c> → <see cref="MimeType.GetMimeType"/>; <c>Env.getCtx</c> → <see cref="Env.GetCtx"/>;
/// <c>Env.NL</c> → <see cref="Env.NL"/>; <c>String.replaceAll(regex, replacement)</c> → <see cref="Regex.Replace(string,string,string)"/>.</item>
/// <item><b>Empty-key quirk preserved</b>: Java's <c>baseURL</c> field is always the empty string (no setter is ever
/// called), so <c>getPath(relativePath)</c> returns the relative path itself (with a trailing <c>/</c> when it has no
/// dot). The port keeps the field and the same branch, so the S3 object keys are identical.</item>
/// <item>The Java <c>main(String[])</c> test harness is omitted; it is empty in Java.</item>
/// </list>
/// </remarks>
public class AmazonWS3 : IWebDav
{
    /// <summary>Registration id.</summary>
    private int registrationId = 0;

    /// <summary>Bucket name.</summary>
    private string? bucketName = null;

    /// <summary>Base URL (always empty, exactly as in Java; kept for the same path logic).</summary>
    private string baseURL = "";

    /// <summary>Access-key parameter name.</summary>
    private const string ACCESS_KEY = "ACCESS_KEY";

    /// <summary>Secret-key parameter name.</summary>
    private const string SECRET_KEY = "SECRET_KEY";

    /// <summary>Bucket-region parameter name.</summary>
    private const string BUCKET_REGION = "BUCKET_REGION";

    /// <summary>Bucket-name parameter name.</summary>
    private const string BUCKET_NAME = "BUCKET_NAME";

    /// <summary>Creates the Amazon S3 support object.</summary>
    public AmazonWS3()
    {
        //	Constructor
    }

    /// <summary>
    /// Gets the path from a relative path and the base path.
    /// </summary>
    /// <param name="relativePath">Relative path.</param>
    /// <returns>The object key (Java's path).</returns>
    private string GetPath(string? relativePath)
    {
        var path = baseURL;
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return path;
        }

        if (global::Compiere.Util.Util.IsEmpty(path))
        {
            if (relativePath!.LastIndexOf('.') == -1)
            {
                relativePath += "/";
            }

            return relativePath!;
        }

        //	Else
        if (baseURL.EndsWith('/'))
        {
            path = path[..^1];
        }

        if (relativePath!.StartsWith('/'))
        {
            relativePath = relativePath[1..];
        }

        if (relativePath!.LastIndexOf('.') == -1)
        {
            relativePath += "/";
        }

        //	Return
        return path + "/" + relativePath;
    }

    /// <summary>
    /// Loads the connection from the registration values.
    /// </summary>
    /// <returns>The application registration.</returns>
    private MADAppRegistration GetRegistrationInstance()
    {
        if (GetAppRegistrationId() <= 0)
        {
            throw new AdempiereException("@AD_AppRegistration_ID@ @NotFound@");
        }

        var registration = MADAppRegistration.GetById(Env.GetCtx(), GetAppRegistrationId(), null)!;
        //	Access Key
        if (global::Compiere.Util.Util.IsEmpty(registration.GetParameterValue(ACCESS_KEY)))
        {
            throw new AdempiereException(ACCESS_KEY + " @NotFound@");
        }

        //	Secret Key
        if (global::Compiere.Util.Util.IsEmpty(registration.GetParameterValue(SECRET_KEY)))
        {
            throw new AdempiereException(SECRET_KEY + " @NotFound@");
        }

        //	Bucket End Point
        if (global::Compiere.Util.Util.IsEmpty(registration.Host))
        {
            throw new AdempiereException("@Host@ @NotFound@");
        }

        //	Region Name
        if (global::Compiere.Util.Util.IsEmpty(registration.GetParameterValue(BUCKET_REGION)))
        {
            throw new AdempiereException(BUCKET_REGION + " @NotFound@");
        }

        //	Bucket Name
        if (global::Compiere.Util.Util.IsEmpty(registration.GetParameterValue(BUCKET_NAME)))
        {
            throw new AdempiereException(BUCKET_NAME + " @NotFound@");
        }

        //	Set bucket name
        bucketName = registration.GetParameterValue(BUCKET_NAME);
        //	Return registration
        return registration;
    }

    /// <summary>
    /// Gets the bucket name from the configuration.
    /// </summary>
    /// <returns>The bucket name.</returns>
    private string GetBucketName()
    {
        if (global::Compiere.Util.Util.IsEmpty(bucketName))
        {
            GetRegistrationInstance();
        }

        return bucketName!;
    }

    /// <summary>
    /// Gets a valid file name.
    /// </summary>
    /// <param name="fileName">Source file name.</param>
    /// <returns>The masked file name (Java's body, including the empty-input branch).</returns>
    private static string? GetValidFileName(string? fileName)
    {
        if (global::Compiere.Util.Util.IsEmpty(fileName))
        {
            return fileName;
        }

        var index = fileName!.LastIndexOf('/');
        if (index == -1)
        {
            index = fileName.LastIndexOf('\\');
        }

        if (index != -1)
        {
            fileName = fileName[(index + 1)..];
        }

        return Regex.Replace(fileName,
                    "[+^:&áàäéèëíìïóòöúùñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$()*#/><]", "")
            .Replace(" ", "-");
    }

    /// <summary>
    /// Gets the S3 client instance (port of Java's <c>getS3Instance()</c>; see the type remarks for the SDK mapping).
    /// </summary>
    /// <returns>The REST client for the configured registration.</returns>
    private S3Client GetS3Instance()
    {
        var registration = GetRegistrationInstance();
        return new S3Client(
            registration.GetParameterValue(ACCESS_KEY)!,
            registration.GetParameterValue(SECRET_KEY)!,
            registration.Host!,
            registration.GetParameterValue(BUCKET_REGION)!);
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

        var s3Client = GetS3Instance();
        //	Retrieve object
        var resource = s3Client.GetObject(GetBucketName(), GetPath(relativePath));
        //	Prevent NPE
        if (resource is null)
        {
            return null;
        }

        return resource;
    }

    /// <inheritdoc />
    public void PutResource(string relativePath, Stream resource)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath)
            || resource is null)
        {
            return;
        }

        //	Java repeats the same guard here; kept for line-to-line parity.
        if (global::Compiere.Util.Util.IsEmpty(relativePath)
            || resource is null)
        {
            return;
        }

        var s3Client = GetS3Instance();
        //	Set metadata
        var fileName = GetValidFileName(relativePath);
        var contentType = MimeType.GetMimeType(fileName);
        //	Put object for bucket
        s3Client.PutObject(GetBucketName(), GetPath(relativePath), resource, contentType);
    }

    /// <inheritdoc />
    public void DeleteResource(string relativePath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return;
        }

        var s3Client = GetS3Instance();
        //	Delete object
        s3Client.DeleteObject(GetBucketName(), GetPath(relativePath));
    }

    /// <inheritdoc />
    public void CreateDirectory(string relativePathName)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePathName))
        {
            return;
        }

        var s3Client = GetS3Instance();
        //	Empty content (Java's ObjectMetadata with contentLength 0 and no content type)
        //	Create
        s3Client.PutObject(GetBucketName(), GetPath(relativePathName), [], null);
    }

    /// <inheritdoc />
    public void MoveResource(string relativeSourcePath, string relativeTargetPath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativeSourcePath)
            || global::Compiere.Util.Util.IsEmpty(relativeTargetPath))
        {
            return;
        }

        CopyResource(relativeSourcePath, relativeTargetPath);
        DeleteResource(relativeSourcePath);
    }

    /// <inheritdoc />
    public void CopyResource(string relativeSourcePath, string relativeTargetPath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativeSourcePath)
            || global::Compiere.Util.Util.IsEmpty(relativeTargetPath))
        {
            return;
        }

        var s3Client = GetS3Instance();
        //	Copy object
        s3Client.CopyObject(GetBucketName(), GetPath(relativeSourcePath), GetBucketName(),
            GetPath(relativeTargetPath));
    }

    /// <inheritdoc />
    public bool Exists(string relativePath)
    {
        if (global::Compiere.Util.Util.IsEmpty(relativePath))
        {
            return false;
        }

        //	Verify if exist an object
        return GetS3Instance().DoesObjectExist(GetBucketName(), GetPath(relativePath));
    }

    /// <inheritdoc />
    public List<IWebDavResource> GetResourceList(string relativePath)
    {
        var s3Client = GetS3Instance();
        var resources = new List<IWebDavResource>();
        foreach (var resource in s3Client.ListObjects(GetBucketName(), GetPath(relativePath)))
        {
            resources.Add(new AmazonWS3Resource(resource.Key, resource.LastModified));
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

        var s3Client = GetS3Instance();
        //	Set metadata
        var fileName = GetValidFileName(relativePath);
        var contentType = MimeType.GetMimeType(fileName);
        //	Put object for bucket
        s3Client.PutObject(GetBucketName(), GetPath(relativePath), resource, contentType);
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
    /// Object summary parsed from the S3 ListObjects XML (Java's <c>S3ObjectSummary</c>).
    /// </summary>
    private sealed class S3ObjectSummary
    {
        /// <summary>Creates an object summary.</summary>
        /// <param name="key">Object key.</param>
        /// <param name="lastModified">Last-modified timestamp, or <see langword="null"/>.</param>
        public S3ObjectSummary(string key, DateTime? lastModified)
        {
            Key = key;
            LastModified = lastModified;
        }

        /// <summary>Object key.</summary>
        public string Key { get; }

        /// <summary>Last-modified timestamp, or <see langword="null"/>.</summary>
        public DateTime? LastModified { get; }
    }

    /// <summary>
    /// Minimal S3 REST client: the operations of <c>com.amazonaws.services.s3.AmazonS3</c> used by this class, signed
    /// with AWS Signature Version 4. This replaces the absent AWS SDK for Java v1; see the type remarks.
    /// </summary>
    private sealed class S3Client
    {
        /// <summary>Shared HTTP client (HttpClient is intended to be reused).</summary>
        private static readonly HttpClient httpClient = new();

        /// <summary>Access key.</summary>
        private readonly string accessKey;

        /// <summary>Secret key.</summary>
        private readonly string secretKey;

        /// <summary>Endpoint scheme.</summary>
        private readonly string scheme;

        /// <summary>Endpoint authority (host, plus port when non-default).</summary>
        private readonly string authority;

        /// <summary>Bucket region (used in the SigV4 credential scope).</summary>
        private readonly string region;

        /// <summary>
        /// Creates the client from the registration values (Java's
        /// <c>AmazonS3ClientBuilder.withCredentials(...).withEndpointConfiguration(...).build()</c>).
        /// </summary>
        /// <param name="accessKey">Access key.</param>
        /// <param name="secretKey">Secret key.</param>
        /// <param name="host">Endpoint host/URL.</param>
        /// <param name="region">Bucket region.</param>
        public S3Client(string accessKey, string secretKey, string host, string region)
        {
            this.accessKey = accessKey;
            this.secretKey = secretKey;
            this.region = region;
            var endpoint = host;
            if (!endpoint.Contains("://", StringComparison.Ordinal))
            {
                endpoint = "https://" + endpoint;
            }

            var endpointUri = new Uri(endpoint);
            scheme = endpointUri.Scheme;
            authority = endpointUri.Authority;
        }

        /// <summary>Retrieves an object (Java's <c>getObject(GetObjectRequest)</c>).</summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key.</param>
        /// <returns>The object content, buffered in memory.</returns>
        public Stream? GetObject(string bucketName, string key)
        {
            using var response = Send(HttpMethod.Get, bucketName, key, null, null, null);
            EnsureSuccess(response);
            var buffer = new MemoryStream();
            using var stream = response.Content.ReadAsStream();
            stream.CopyTo(buffer);
            buffer.Position = 0;
            return buffer;
        }

        /// <summary>Writes an object from a stream (Java's <c>putObject(bucket, key, InputStream, metadata)</c>).</summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key.</param>
        /// <param name="resource">Content (Java's metadata content length is <c>resource.available()</c>).</param>
        /// <param name="contentType">Content type (Java's metadata).</param>
        public void PutObject(string bucketName, string key, Stream resource, string? contentType)
        {
            using var buffer = new MemoryStream();
            resource.CopyTo(buffer);
            PutObject(bucketName, key, buffer.ToArray(), contentType);
        }

        /// <summary>Writes an object from bytes (Java's <c>putObject(bucket, key, InputStream, metadata)</c>).</summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key.</param>
        /// <param name="resource">Content bytes.</param>
        /// <param name="contentType">Content type (Java's metadata), or <see langword="null"/> (directory creation).</param>
        public void PutObject(string bucketName, string key, byte[] resource, string? contentType)
        {
            using var response = Send(HttpMethod.Put, bucketName, key, resource, contentType, null);
            EnsureSuccess(response);
        }

        /// <summary>Deletes an object (Java's <c>deleteObject(DeleteObjectRequest)</c>).</summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key.</param>
        public void DeleteObject(string bucketName, string key)
        {
            using var response = Send(HttpMethod.Delete, bucketName, key, null, null, null);
            EnsureSuccess(response);
        }

        /// <summary>Copies an object (Java's <c>copyObject(CopyObjectRequest)</c>).</summary>
        /// <param name="sourceBucketName">Source bucket.</param>
        /// <param name="sourceKey">Source key.</param>
        /// <param name="targetBucketName">Target bucket.</param>
        /// <param name="targetKey">Target key.</param>
        public void CopyObject(string sourceBucketName, string sourceKey, string targetBucketName, string targetKey)
        {
            var copySource = "/" + EncodePath(sourceBucketName) + "/" + EncodePath(sourceKey);
            using var response = Send(HttpMethod.Put, targetBucketName, targetKey, [], null, copySource);
            EnsureSuccess(response);
        }

        /// <summary>Checks whether an object exists (Java's <c>doesObjectExist(bucket, key)</c>).</summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key.</param>
        /// <returns>Whether the object exists.</returns>
        public bool DoesObjectExist(string bucketName, string key)
        {
            using var response = Send(HttpMethod.Head, bucketName, key, null, null, null);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            EnsureSuccess(response);
            return true;
        }

        /// <summary>
        /// Lists objects under a prefix (Java's <c>listObjects(bucket, prefix).getObjectSummaries()</c>, S3 ListObjects
        /// v1).
        /// </summary>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="prefix">Key prefix.</param>
        /// <returns>The object summaries of the first page (as the Java SDK call returns one page).</returns>
        public List<S3ObjectSummary> ListObjects(string bucketName, string? prefix)
        {
            var queryString = "prefix=" + Uri.EscapeDataString(prefix ?? "");
            using var response = Send(HttpMethod.Get, bucketName, null, null, null, null, queryString);
            EnsureSuccess(response);
            var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            var summaries = new List<S3ObjectSummary>();
            var document = XDocument.Parse(body);
            foreach (var content in document.Descendants().Where(element => element.Name.LocalName == "Contents"))
            {
                var key = content.Elements().FirstOrDefault(element => element.Name.LocalName == "Key")?.Value ?? "";
                var lastModifiedText = content.Elements()
                    .FirstOrDefault(element => element.Name.LocalName == "LastModified")?.Value;
                DateTime? lastModified = null;
                if (lastModifiedText is not null
                    && DateTime.TryParse(lastModifiedText, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
                {
                    lastModified = parsed;
                }

                summaries.Add(new S3ObjectSummary(key, lastModified));
            }

            return summaries;
        }

        /// <summary>
        /// Sends a signed S3 REST request.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="bucketName">Bucket.</param>
        /// <param name="key">Object key, or <see langword="null"/> for a bucket-level request.</param>
        /// <param name="body">Request body, or <see langword="null"/> for no body.</param>
        /// <param name="contentType">Content type, or <see langword="null"/>.</param>
        /// <param name="copySource">Signed <c>x-amz-copy-source</c> value, or <see langword="null"/>.</param>
        /// <param name="queryString">Canonical query string, or <see langword="null"/>.</param>
        /// <returns>The HTTP response.</returns>
        private HttpResponseMessage Send(HttpMethod method, string bucketName, string? key, byte[]? body,
            string? contentType, string? copySource, string? queryString = null)
        {
            var canonicalUri = "/" + EncodePath(bucketName);
            if (!global::Compiere.Util.Util.IsEmpty(key))
            {
                canonicalUri += "/" + EncodePath(key!);
            }

            var url = scheme + "://" + authority + canonicalUri;
            if (!global::Compiere.Util.Util.IsEmpty(queryString))
            {
                url += "?" + queryString;
            }

            var uri = new Uri(url);
            using var request = new HttpRequestMessage(method, uri);
            if (body is not null)
            {
                request.Content = new ByteArrayContent(body);
                if (!global::Compiere.Util.Util.IsEmpty(contentType))
                {
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType!);
                }
            }

            Sign(request, uri, canonicalUri, queryString, body ?? Array.Empty<byte>(), copySource);
            try
            {
                return httpClient.Send(request);
            }
            catch (Exception e)
            {
                //	The absent SDK's AmazonClientException counterpart.
                throw new AdempiereException(e);
            }
        }

        /// <summary>
        /// Adds the AWS Signature Version 4 headers to a request.
        /// </summary>
        /// <param name="request">Request to sign.</param>
        /// <param name="uri">Request URI.</param>
        /// <param name="canonicalUri">Encoded canonical URI.</param>
        /// <param name="queryString">Canonical query string, or <see langword="null"/>.</param>
        /// <param name="body">Request payload.</param>
        /// <param name="copySource">Signed <c>x-amz-copy-source</c> value, or <see langword="null"/>.</param>
        private void Sign(HttpRequestMessage request, Uri uri, string canonicalUri, string? queryString, byte[] body,
            string? copySource)
        {
            var amzDate = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
            var dateStamp = amzDate[..8];
            var payloadHash = Sha256Hex(body);
            var hostHeader = uri.IsDefaultPort ? uri.Host : uri.Authority;
            var canonicalHeaders = new StringBuilder();
            canonicalHeaders.Append("host:").Append(hostHeader).Append('\n');
            canonicalHeaders.Append("x-amz-content-sha256:").Append(payloadHash).Append('\n');
            var signedHeaders = "host;x-amz-content-sha256";
            if (!global::Compiere.Util.Util.IsEmpty(copySource))
            {
                canonicalHeaders.Append("x-amz-copy-source:").Append(copySource).Append('\n');
                signedHeaders += ";x-amz-copy-source";
                request.Headers.TryAddWithoutValidation("x-amz-copy-source", copySource);
            }

            canonicalHeaders.Append("x-amz-date:").Append(amzDate).Append('\n');
            signedHeaders += ";x-amz-date";
            request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
            request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
            //	Canonical request (the canonical-header block already ends with a newline).
            var canonicalRequest = request.Method.Method + "\n"
                + canonicalUri + "\n"
                + (queryString ?? "") + "\n"
                + canonicalHeaders + "\n"
                + signedHeaders + "\n"
                + payloadHash;
            var scope = dateStamp + "/" + region + "/s3/aws4_request";
            var stringToSign = "AWS4-HMAC-SHA256\n"
                + amzDate + "\n"
                + scope + "\n"
                + Sha256Hex(Encoding.UTF8.GetBytes(canonicalRequest));
            var signingKey = GetSignatureKey(secretKey, dateStamp, region, "s3");
            var signature = Hex(HmacSha256(signingKey, stringToSign));
            var authorization = "AWS4-HMAC-SHA256 Credential=" + accessKey + "/" + scope
                + ", SignedHeaders=" + signedHeaders + ", Signature=" + signature;
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        /// <summary>
        /// Verifies the response status (the absent SDK's service-exception mapping).
        /// </summary>
        /// <param name="response">Response.</param>
        private static void EnsureSuccess(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            throw new AdempiereException("Amazon S3 request failed: " + (int)response.StatusCode + " "
                                         + response.ReasonPhrase
                                         + (global::Compiere.Util.Util.IsEmpty(body) ? "" : " - " + body));
        }

        /// <summary>
        /// URL-encodes a path keeping <c>/</c> as the segment separator (SigV4 canonical URI encoding).
        /// </summary>
        /// <param name="value">Path value.</param>
        /// <returns>The encoded path.</returns>
        private static string EncodePath(string value)
            => string.Join("/", value.Split('/').Select(segment => Uri.EscapeDataString(segment)));

        /// <summary>Computes the lowercase hexadecimal SHA-256 of a payload.</summary>
        /// <param name="data">Payload bytes.</param>
        /// <returns>Hex digest.</returns>
        private static string Sha256Hex(byte[] data) => Hex(SHA256.HashData(data));

        /// <summary>Converts bytes to lowercase hexadecimal.</summary>
        /// <param name="data">Bytes.</param>
        /// <returns>Hex string.</returns>
        private static string Hex(byte[] data) => Convert.ToHexString(data).ToLowerInvariant();

        /// <summary>Computes HMAC-SHA256.</summary>
        /// <param name="key">Key.</param>
        /// <param name="data">Data.</param>
        /// <returns>Digest.</returns>
        private static byte[] HmacSha256(byte[] key, string data)
        {
            using var hmac = new HMACSHA256(key);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        }

        /// <summary>
        /// Derives the SigV4 signing key (the AWS <c>AWS4</c> key-derivation chain).
        /// </summary>
        /// <param name="secret">Secret key.</param>
        /// <param name="dateStamp"><c>yyyyMMdd</c> date.</param>
        /// <param name="regionName">Region.</param>
        /// <param name="service">Service name (<c>s3</c>).</param>
        /// <returns>The signing key.</returns>
        private static byte[] GetSignatureKey(string secret, string dateStamp, string regionName, string service)
        {
            var dateKey = HmacSha256(Encoding.UTF8.GetBytes("AWS4" + secret), dateStamp);
            var dateRegionKey = HmacSha256(dateKey, regionName);
            var dateRegionServiceKey = HmacSha256(dateRegionKey, service);
            return HmacSha256(dateRegionServiceKey, "aws4_request");
        }
    } //	S3Client
} //	AmazonWS3

using Adempiere.Apps;
using Adempiere.Exceptions;

namespace Adempiere.Spin.Util.Support.Aws3;

/// <summary>
/// Resource wrapper for an Amazon S3 object.
/// Port of <c>org.spin.util.support.aws3.AmazonWS3Resource</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>SDK type gap</b>: Java wraps a <c>com.amazonaws.services.s3.model.S3ObjectSummary</c>. The AWS SDK is not
/// available in this port (and is deliberately not added), so the wrapper stores the two values the Java class reads
/// from the summary — the object <c>key</c> and its <c>lastModified</c> date — as supplied by the SigV4
/// <c>ListObjects</c> XML parse in <see cref="AmazonWS3"/>. The Java constructor's
/// <c>@Resource@ @NotFound@</c> guard is preserved against a missing key.</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/> (nullable, matching the Java <see langword="null"/>
/// branch); Java builds a fresh <c>Timestamp</c> per call, .NET's <see cref="DateTime"/> is a value type so the value
/// is returned directly.</item>
/// <item><c>toString()</c> delegated to <c>S3ObjectSummary.toString()</c>: that SDK formatting is not reproduced (it
/// is diagnostic only); the port returns the object key.</item>
/// <item><c>getDisplayName()</c>/<c>getName()</c>/<c>getPath()</c> all return the key, exactly as in Java.</item>
/// </list>
/// </remarks>
public class AmazonWS3Resource : IWebDavResource
{
    /// <summary>Object key.</summary>
    private readonly string key;

    /// <summary>Object last-modified timestamp, or <see langword="null"/>.</summary>
    private readonly DateTime? lastModified;

    /// <summary>
    /// Creates a resource wrapper.
    /// </summary>
    /// <param name="key">S3 object key; <see langword="null"/> throws Java's <c>@Resource@ @NotFound@</c>.</param>
    /// <param name="lastModified">Object last-modified timestamp (Java's <c>S3ObjectSummary.getLastModified()</c>).</param>
    public AmazonWS3Resource(string? key, DateTime? lastModified)
    {
        if (key is null)
        {
            throw new AdempiereException("@Resource@ @NotFound@");
        }

        this.key = key;
        this.lastModified = lastModified;
    }

    /// <inheritdoc />
    public string? GetDisplayName() => key;

    /// <inheritdoc />
    public string? GetName() => key;

    /// <inheritdoc />
    public string? GetPath() => key;

    /// <inheritdoc />
    public DateTime? GetCreated() => lastModified;

    /// <inheritdoc />
    public DateTime? GetUpdated() => lastModified;

    /// <inheritdoc />
    public override string ToString() => key;
} //	AmazonWS3Resource

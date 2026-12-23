using Adempiere.Apps;
using Adempiere.Exceptions;

namespace Adempiere.Spin.Util.Support.Webdav;

/// <summary>
/// Resource wrapper for a WebDAV resource.
/// Port of <c>org.spin.util.support.webdav.SardineResource</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Sardine type gap</b>: Java wraps a <c>com.github.sardine.DavResource</c>. The Sardine library is not
/// available (and is not added) in this port, so the wrapper stores the DAV properties parsed by
/// <see cref="SardineAPI"/>'s <c>PROPFIND</c>: <c>displayname</c>, the resource name, the <c>href</c> path,
/// <c>creationdate</c> and <c>getlastmodified</c>. Java's constructor guard
/// (<c>@Resource@ @NotFound@</c> for a null resource) is preserved against a missing <c>href</c>.</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/> (nullable, matching Java's null branch); Java wraps the
/// <c>Date</c> in a fresh <c>Timestamp</c>, .NET's <see cref="DateTime"/> is a value type returned directly.</item>
/// <item><c>toString()</c> delegated to <c>DavResource.toString()</c> (diagnostic only, and its exact Sardine format is
/// not reproduced): the port returns the resource path.</item>
/// </list>
/// </remarks>
public class SardineResource : IWebDavResource
{
    /// <summary>DAV display name.</summary>
    private readonly string? displayName;

    /// <summary>Resource name (last segment of the href).</summary>
    private readonly string? name;

    /// <summary>Resource path (the href).</summary>
    private readonly string path;

    /// <summary>Creation timestamp, or <see langword="null"/>.</summary>
    private readonly DateTime? created;

    /// <summary>Last-modified timestamp, or <see langword="null"/>.</summary>
    private readonly DateTime? updated;

    /// <summary>
    /// Creates a resource wrapper from the DAV properties.
    /// </summary>
    /// <param name="displayName">DAV <c>displayname</c> (may be <see langword="null"/>).</param>
    /// <param name="name">Resource name (last href segment; may be <see langword="null"/>).</param>
    /// <param name="path">Resource href/path; <see langword="null"/> throws Java's <c>@Resource@ @NotFound@</c>.</param>
    /// <param name="created">DAV <c>creationdate</c>, or <see langword="null"/>.</param>
    /// <param name="updated">DAV <c>getlastmodified</c>, or <see langword="null"/>.</param>
    public SardineResource(string? displayName, string? name, string? path, DateTime? created, DateTime? updated)
    {
        if (path is null)
        {
            throw new AdempiereException("@Resource@ @NotFound@");
        }

        this.displayName = displayName;
        this.name = name;
        this.path = path;
        this.created = created;
        this.updated = updated;
    }

    /// <inheritdoc />
    public string? GetDisplayName() => displayName;

    /// <inheritdoc />
    public string? GetName() => name;

    /// <inheritdoc />
    public string? GetPath() => path;

    /// <inheritdoc />
    public DateTime? GetCreated() => created;

    /// <inheritdoc />
    public DateTime? GetUpdated() => updated;

    /// <inheritdoc />
    public override string ToString() => path;
} //	SardineResource

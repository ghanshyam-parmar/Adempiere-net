namespace Adempiere.Apps;

/// <summary>
/// A resource of a WebDAV-like store.
/// Port of <c>org.spin.util.IWebDavResource</c>.
/// </summary>
public interface IWebDavResource
{
    /// <summary>The display name.</summary>
    string? GetDisplayName();

    /// <summary>The name.</summary>
    string? GetName();

    /// <summary>The path.</summary>
    string? GetPath();

    /// <summary>The creation timestamp.</summary>
    DateTime? GetCreated();

    /// <summary>The update timestamp.</summary>
    DateTime? GetUpdated();
}

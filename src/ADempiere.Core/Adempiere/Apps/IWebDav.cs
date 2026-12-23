namespace Adempiere.Apps;

/// <summary>
/// WebDAV-like resource store.
/// Port of <c>org.spin.util.IWebDav</c>.
/// </summary>
public interface IWebDav : IAppSupport
{
    /// <summary>Reads a resource.</summary>
    Stream? GetResource(string relativePath);

    /// <summary>Writes a resource from a stream.</summary>
    void PutResource(string relativePath, Stream resource);

    /// <summary>Writes a resource from bytes.</summary>
    void PutResource(string relativePath, byte[] resource);

    /// <summary>Deletes a resource.</summary>
    void DeleteResource(string relativePath);

    /// <summary>Creates a directory.</summary>
    void CreateDirectory(string relativePathName);

    /// <summary>Moves a resource.</summary>
    void MoveResource(string relativeSourcePath, string relativeTargetPath);

    /// <summary>Copies a resource.</summary>
    void CopyResource(string relativeSourcePath, string relativeTargetPath);

    /// <summary>Whether a resource exists.</summary>
    bool Exists(string relativePath);

    /// <summary>The resources of a path.</summary>
    List<IWebDavResource> GetResourceList(string relativePath);
}

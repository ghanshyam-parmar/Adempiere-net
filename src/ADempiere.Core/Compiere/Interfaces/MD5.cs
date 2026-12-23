namespace Compiere.Interfaces;

/// <summary>
/// Remote MD5 file-digest service (EJB remote interface).
/// Port of <c>org.compiere.interfaces.MD5</c>.
/// </summary>
public interface MD5
{
    /// <summary>The JNDI name.</summary>
    public const string JNDI_NAME = "ejb/compiere/MD5";

    /// <summary>The EJB name.</summary>
    public const string EJB_NAME = "compiereMD5";

    /// <summary>The absolute path of a file.</summary>
    string? GetFileAsolutePath(string? filename);

    /// <summary>The MD5 digest of a file.</summary>
    string? GetFileMD5(string? fileName);
}

using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Mime/content-type map.
/// Port of <c>org.compiere.util.MimeType</c>.
/// </summary>
/// <remarks>
/// Deviation: Java falls back to <c>Files.probeContentType</c> when the extension is not in the table; .NET has no
/// equivalent content probing without an extra package, so the port returns <see cref="BINARY"/> in that case (which is
/// also Java's documented default). Java's <c>main</c> is not ported.
/// </remarks>
public partial class MimeType
{
    /// <summary>System-config key for the allowed attachment file types.</summary>
    public const string ATTACHMENT_FILE_TYPES_ALLOWED = "ATTACHMENT_FILE_TYPES_ALLOWED";

    /// <summary>System-config key for the restricted attachment file types.</summary>
    public const string ATTACHMENT_FILE_TYPES_RESTRICTED = "ATTACHMENT_FILE_TYPES_RESTRICTED";

    /// <summary>application/octet-stream.</summary>
    public static string BINARY = "application/octet-stream";

    private string? m_extension;
    private string? m_mimeType;

    /// <summary>Creates an extension/MIME-type pair.</summary>
    public MimeType(string? extension, string? mimeType)
    {
        SetExtension(extension);
        SetMimeType(mimeType);
    }

    /// <summary>The MIME type of a file name.</summary>
    public static string GetMimeType(string? fileName)
    {
        if (Util.IsEmpty(fileName) || !fileName!.Contains('.', StringComparison.Ordinal))
        {
            return BINARY;
        }

        var extension = fileName[fileName.LastIndexOf('.')..];

        foreach (var type in TYPES)
        {
            if (type[0] == extension.ToLowerInvariant())
            {
                return type[1];
            }
        }

        // Default (Java probes the content type here; see the class remarks).
        return BINARY;
    }

    /// <summary>Whether the file type is allowed by the configured policy.</summary>
    public static bool IsValidMimeType(string? sourcePath)
    {
        var allowedTypes = GetAllowedFileTypes();
        var restrictedTypes = GetRestrictedFileTypes();
        if (Util.IsEmpty(sourcePath) || (Util.IsEmpty(allowedTypes) && Util.IsEmpty(restrictedTypes)))
        {
            return false;
        }

        // Get the extension.
        var sourceExtension = sourcePath;
        if (sourcePath!.LastIndexOf('.') > 0)
        {
            sourceExtension = sourcePath[sourcePath.LastIndexOf('.')..].Trim();
        }

        // Restricted types.
        foreach (var restrictedExtension in (restrictedTypes ?? "").Split(','))
        {
            if (sourceExtension == restrictedExtension.Trim())
            {
                return false;
            }
        }

        // Allowed types.
        if (Util.IsEmpty(allowedTypes))
        {
            return true;
        }

        foreach (var allowedExtension in allowedTypes!.Split(','))
        {
            if (sourceExtension == allowedExtension.Trim())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The configured allowed file types.</summary>
    public static string? GetAllowedFileTypes()
        => MSysConfig.GetValue(ATTACHMENT_FILE_TYPES_ALLOWED,
            ".pdf, .png, .jpg, .jpeg, .xls, .xlsx, .doc, .docx, .txt, .log, .properties",
            Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>The configured restricted file types.</summary>
    public static string? GetRestrictedFileTypes()
        => MSysConfig.GetValue(ATTACHMENT_FILE_TYPES_RESTRICTED,
            ".exe, .sh, .py, .run, .msi, .bat",
            Env.GetAD_Client_ID(Env.GetCtx()));

    /// <summary>Creates the MIME type descriptor for a file name.</summary>
    public static MimeType Get(string? fileName) => new(fileName, GetMimeType(fileName));

    /// <summary>The extension (with dot).</summary>
    public string? GetExtension() => m_extension;

    /// <summary>Sets the extension.</summary>
    public void SetExtension(string? extension) => m_extension = extension;

    /// <summary>The MIME type (content type).</summary>
    public string? GetMimeType() => m_mimeType;

    /// <summary>Sets the MIME type.</summary>
    public void SetMimeType(string? mimeType) => m_mimeType = mimeType;

    /// <inheritdoc />
    public override string ToString() => m_mimeType + "(" + m_extension + ")";
}

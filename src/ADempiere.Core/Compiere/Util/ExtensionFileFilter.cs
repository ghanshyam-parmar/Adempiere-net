using System.IO;

namespace Compiere.Util;

/// <summary>
/// Extension file chooser filter: accepts directories and files whose extension matches, and can complete a file name
/// with the configured extension.
/// Port of <c>org.compiere.util.ExtensionFileFilter</c> (174 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitution</b>: Java extends <c>javax.swing.filechooser.FileFilter</c>; the port has no Swing,
/// so the two-member contract is the ported <see cref="FileFilter"/> abstract class and the file type is
/// <see cref="FileInfo"/> (Java's <c>java.io.File</c>). <c>File.isDirectory()</c> →
/// <see cref="Directory.Exists(string)"/>; <c>File.getName()</c> → <see cref="FileSystemInfo.Name"/>;
/// <c>File.getAbsolutePath()</c> → <see cref="FileSystemInfo.FullName"/>.</para>
/// <para><c>serialVersionUID</c> is omitted (no Java serialization). Java's quirks are preserved: the directory test
/// runs before the extension test, a name without a dot is rejected, and <see cref="GetFile"/> appends
/// <c>'.' + extension</c> to the <b>absolute path</b> (so a name that already contains a different extension gets a second
/// one, exactly as in Java).</para>
/// </remarks>
public class ExtensionFileFilter : FileFilter
{
    /// <summary>Extension (Java <c>m_extension</c>).</summary>
    private string extension = string.Empty;

    /// <summary>Description (Java <c>m_description</c>).</summary>
    private string? description;

    /// <summary>Creates an empty filter (Java <c>ExtensionFileFilter()</c>).</summary>
    public ExtensionFileFilter()
        : this(string.Empty, string.Empty)
    {
    }

    /// <summary>Creates the filter (Java <c>ExtensionFileFilter(String, String)</c>).</summary>
    /// <param name="extension">extension (without the dot).</param>
    /// <param name="description">description.</param>
    public ExtensionFileFilter(string? extension, string? description)
    {
        SetDescription(description);
        SetExtension(extension);
    }

    /// <summary>Gets the description (Java <c>getDescription</c>).</summary>
    /// <returns>description.</returns>
    public override string? GetDescription() => description;

    /// <summary>Sets the description (Java <c>setDescription</c>).</summary>
    /// <param name="newDescription">description.</param>
    public void SetDescription(string? newDescription) => description = newDescription;

    /// <summary>Sets the extension (Java <c>setExtension</c>).</summary>
    /// <param name="newExtension">extension.</param>
    public void SetExtension(string? newExtension) => extension = newExtension ?? string.Empty;

    /// <summary>Gets the extension (Java <c>getExtension</c>).</summary>
    /// <returns>extension.</returns>
    public string GetExtension() => extension;

    /// <summary>Accepts directories and matching extensions (Java <c>accept</c>).</summary>
    /// <param name="file">file to test.</param>
    /// <returns>true when OK.</returns>
    public override bool Accept(FileInfo file)
    {
        //	Need to accept directories
        if (Directory.Exists(file.FullName))
        {
            return true;
        }

        var name = file.Name;
        var pos = name.LastIndexOf('.');

        //	No extension
        if (pos == -1)
        {
            return false;
        }

        var nameExtension = name[(pos + 1)..];
        return extension.Equals(nameExtension, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Verifies a file name with the filter (Java <c>getFileName</c>).</summary>
    /// <param name="file">file.</param>
    /// <param name="filter">filter.</param>
    /// <returns>absolute file name.</returns>
    public static string GetFileName(FileInfo file, FileFilter? filter)
        => GetFile(file, filter).FullName;

    /// <summary>Verifies a file with the filter (Java <c>getFile</c>).</summary>
    /// <param name="file">file.</param>
    /// <param name="filter">filter.</param>
    /// <returns>the file, with the filter's extension appended when missing or different.</returns>
    public static FileInfo GetFile(FileInfo file, FileFilter? filter)
    {
        var fileName = file.FullName;
        if (string.IsNullOrEmpty(fileName))
        {
            fileName = "Adempiere";
        }

        if (filter is not ExtensionFileFilter extensionFilter)
        {
            return file;
        }

        var pos = fileName.LastIndexOf('.');

        //	No extension
        if (pos == -1)
        {
            fileName += '.' + extensionFilter.GetExtension();
            return new FileInfo(fileName);
        }

        var fileNameExtension = fileName[(pos + 1)..];

        //	correct extension
        if (fileNameExtension.Equals(extensionFilter.GetExtension(), StringComparison.OrdinalIgnoreCase))
        {
            return file;
        }

        fileName += '.' + extensionFilter.GetExtension();
        return new FileInfo(fileName);
    }
}

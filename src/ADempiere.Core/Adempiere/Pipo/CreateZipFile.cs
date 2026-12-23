using System.Formats.Tar;
using System.IO.Compression;

namespace Adempiere.Pipo;

/// <summary>
/// Compresses and expands the 2pack package archives (zip, tar, tar.gz).
/// Port of <c>org.adempiere.pipo.CreateZipFile</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java delegates to the Apache Ant tasks <c>Zip</c>, <c>Tar</c>, <c>GZip</c> and <c>Expand</c>. The port uses the
/// framework instead: <c>Zip</c> → <see cref="ZipArchive"/>,
/// <c>Tar</c> → <see cref="TarWriter"/> (PAX entries), <c>GZip</c> → <see cref="GZipStream"/>, <c>Expand</c> →
/// <see cref="ZipFile.ExtractToDirectory(string,string,bool)"/>.</item>
/// <item>The Ant <c>includes</c> attribute (<c>setIncludes</c>) is an Ant pattern; this port supports the only shape the
/// pack-out process produces (<c>&lt;folder&gt;/**</c>) by keeping the files whose relative path starts with that folder.
/// Combined with Ant's <c>setCaseSensitive(false)</c>, the comparison is case-insensitive.</item>
/// <item><c>setFilesonly(false)</c> (directory entries in the archives) is not reproduced: both
/// <see cref="ZipArchive"/> and <see cref="TarWriter"/> write the same files, and extraction does not need the explicit
/// directory entries.</item>
/// <item><c>setUpdate(true)</c> (reuse an existing archive) becomes "delete then create", which produces the same final
/// archive for the pack-out use (the caller has already deleted the old file).</item>
/// <item><c>java.util.zip.ZipFile</c> → <see cref="ZipFile.OpenRead(string)"/>; the topmost path component of the first
/// entry (Java's parent walk) is computed by splitting the entry name on the path separators.</item>
/// <item><c>System.err.println</c>/<c>printStackTrace</c> → <see cref="Console.Error"/>.</item>
/// </list>
/// </remarks>
public static class CreateZipFile
{
    /// <summary>
    /// Zip the source folder into the destination zip file. All files of the included subtrees are added with their
    /// folder-relative path.
    /// </summary>
    /// <param name="srcFolder">Source folder.</param>
    /// <param name="destZipFile">Destination zip file (created or replaced).</param>
    /// <param name="includesdir">Ant-style include pattern of the form <c>folder/**</c>.</param>
    public static void ZipFolder(DirectoryInfo srcFolder, FileInfo destZipFile, string includesdir)
    {
        if (destZipFile.Exists)
        {
            destZipFile.Delete();
        }

        using (var archive = ZipFile.Open(destZipFile.FullName, ZipArchiveMode.Create))
        {
            foreach (var file in EnumerateIncluded(srcFolder, includesdir))
            {
                archive.CreateEntryFromFile(file.FullName, GetRelativePosixPath(srcFolder, file),
                    CompressionLevel.Optimal);
            }
        }

        Console.WriteLine(destZipFile);
    }

    /// <summary>Tar the source folder into the destination tar file.</summary>
    /// <param name="srcFolder">Source folder.</param>
    /// <param name="destTarFile">Destination tar file (created or replaced).</param>
    /// <param name="includesdir">Ant-style include pattern of the form <c>folder/**</c>.</param>
    public static void TarFolder(DirectoryInfo srcFolder, FileInfo destTarFile, string includesdir)
    {
        if (destTarFile.Exists)
        {
            destTarFile.Delete();
        }

        using var output = destTarFile.Create();
        using var writer = new TarWriter(output, TarEntryFormat.Pax);
        foreach (var file in EnumerateIncluded(srcFolder, includesdir))
        {
            var entry = new PaxTarEntry(TarEntryType.RegularFile, GetRelativePosixPath(srcFolder, file));
            using (var data = file.OpenRead())
            {
                entry.DataStream = data;
                writer.WriteEntry(entry);
            }
        }
    }

    /// <summary>Gzip a file into the destination file.</summary>
    /// <param name="srcFile">Source file.</param>
    /// <param name="destFile">Destination gzip file.</param>
    public static void GzipFile(FileInfo srcFile, FileInfo destFile)
    {
        using var input = srcFile.OpenRead();
        using var output = destFile.Create();
        using var gzip = new GZipStream(output, CompressionLevel.Optimal);
        input.CopyTo(gzip);
    }

    /// <summary>Expand a zip archive into the destination folder.</summary>
    /// <param name="zipFilepath">Zip file.</param>
    /// <param name="destinationDir">Destination folder.</param>
    public static void UnpackFile(FileInfo zipFilepath, DirectoryInfo destinationDir)
        => ZipFile.ExtractToDirectory(zipFilepath.FullName, destinationDir.FullName, overwriteFiles: true);

    /// <summary>Get the topmost folder name of the first entry of a zip file.</summary>
    /// <param name="zipFilepath">Zip file.</param>
    /// <returns>The topmost folder name, or <c>""</c> when the archive cannot be read.</returns>
    public static string GetParentDir(FileInfo zipFilepath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(zipFilepath.FullName);
            if (archive.Entries.Count == 0)
            {
                return "";
            }

            var entryName = archive.Entries[0].FullName.Replace('\\', '/');
            var separator = entryName.IndexOf('/', StringComparison.Ordinal);
            return separator < 0 ? entryName : entryName[..separator];
        }
        catch (IOException ioe)
        {
            Console.Error.WriteLine("Unhandled exception:");
            Console.Error.WriteLine(ioe.StackTrace);
            return "";
        }
    }

    /// <summary>Enumerate the files of the source folder that match the include pattern.</summary>
    /// <param name="srcFolder">Source folder.</param>
    /// <param name="includesdir">Ant-style include pattern of the form <c>folder/**</c>.</param>
    /// <returns>The matching files.</returns>
    private static IEnumerable<FileInfo> EnumerateIncluded(DirectoryInfo srcFolder, string includesdir)
    {
        var pattern = includesdir.Replace('\\', '/');
        var wildcard = pattern.IndexOf("**", StringComparison.Ordinal);
        var prefix = (wildcard >= 0 ? pattern[..wildcard] : pattern).TrimEnd('/');
        foreach (var file in srcFolder.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            var relative = GetRelativePosixPath(srcFolder, file);
            if (prefix.Length == 0
                || relative.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)
                || string.Equals(relative, prefix, StringComparison.OrdinalIgnoreCase))
            {
                yield return file;
            }
        }
    }

    /// <summary>Relative path of a file with '/' separators (the archive entry name).</summary>
    /// <param name="srcFolder">Source folder.</param>
    /// <param name="file">File.</param>
    /// <returns>The relative path.</returns>
    private static string GetRelativePosixPath(DirectoryInfo srcFolder, FileInfo file)
        => Path.GetRelativePath(srcFolder.FullName, file.FullName).Replace('\\', '/');
}

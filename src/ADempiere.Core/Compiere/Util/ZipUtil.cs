using System.IO.Compression;
using System.Globalization;

namespace Compiere.Util;

/// <summary>Detached copy of a zip entry's metadata (stands in for <c>java.util.zip.ZipEntry</c>).</summary>
public sealed record ZipEntryInfo(string Name, long Length, DateTimeOffset LastWriteTime);

/// <summary>
/// Zip/Jar reading utilities.
/// Port of the zip-reading half of <c>org.compiere.util.ZipUtil</c>.
/// </summary>
/// <remarks>
/// Java's class is built on <c>java.util.zip.ZipFile</c> and <c>java.util.jar.JarFile</c>. .NET has no jar/manifest
/// concept, so the members that expose <c>JarFile</c>, <c>JarEntry</c> and <c>Manifest</c>
/// (<c>getJar</c>, <c>getManifest</c>, <c>getJarEntry</c>, <c>dumpManifest</c>) are not ported. Everything else —
/// open/close, entry enumeration, content listing, entry lookup and entry info — is preserved.
/// <para>
/// <see cref="IsJar"/> is approximated from the file extension, because <c>ZipArchive</c> does not distinguish the
/// two formats.
/// </para>
/// </remarks>
public class ZipUtil : IDisposable
{
    private FileInfo? file;
    private ZipArchive? zipFile;

    /// <summary>Creates a closed instance.</summary>
    public ZipUtil()
    {
    }

    /// <summary>Creates an instance and opens <paramref name="fileName"/>.</summary>
    public ZipUtil(string fileName) => Open(fileName);

    /// <summary>Creates an instance and opens <paramref name="fileInfo"/>.</summary>
    public ZipUtil(FileInfo fileInfo) => Open(fileInfo);

    /// <summary>Opens a zip file for reading.</summary>
    public bool Open(string? fileName)
    {
        if (fileName is null)
        {
            return false;
        }

        try
        {
            return Open(new FileInfo(fileName));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ZipUtil.open - " + ex.Message);
        }

        return false;
    }

    /// <summary>Opens a zip file for reading.</summary>
    public bool Open(FileInfo? fileInfo)
    {
        if (fileInfo is null)
        {
            return false;
        }

        file = fileInfo;
        try
        {
            zipFile = ZipFile.OpenRead(fileInfo.FullName);
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine("ZipUtil.open - " + ex.Message);
            zipFile = null;
            return false;
        }

        return true;
    }

    /// <summary>Closes the zip file.</summary>
    public void Close()
    {
        zipFile?.Dispose();
        zipFile = null;
    }

    /// <inheritdoc />
    public void Dispose() => Close();

    /// <summary>Returns whether the file is open.</summary>
    public bool IsOpen() => zipFile is not null;

    /// <summary>Returns whether the file has a <c>.jar</c> extension.</summary>
    public bool IsJar()
        => zipFile is not null && file is not null
           && file.Name.EndsWith("jar", StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override string ToString() => zipFile is not null ? file?.FullName ?? "ZipUtil" : "ZipUtil";

    /// <summary>Returns the entry names, sorted.</summary>
    public string[]? GetContent()
    {
        if (!IsOpen())
        {
            return null;
        }

        var entries = zipFile!.Entries;
        var retValue = new string[entries.Count];
        for (var i = 0; i < retValue.Length; i++)
        {
            retValue[i] = entries[i].FullName;
        }

        Array.Sort(retValue, StringComparer.Ordinal);
        return retValue;
    }

    /// <summary>Returns the entry names in their natural order.</summary>
    public IEnumerable<string>? Entries()
    {
        if (!IsOpen())
        {
            return null;
        }

        return zipFile!.Entries.Select(static e => e.FullName);
    }

    /// <summary>Returns the named entry, or <see langword="null"/> when absent.</summary>
    public ZipArchiveEntry? GetEntry(string? name)
    {
        if (!IsOpen() || name is null)
        {
            return null;
        }

        return zipFile!.GetEntry(name);
    }

    /// <summary>Returns the entry's time and size, or <c>"name: -"</c> when absent.</summary>
    public string GetEntryInfo(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var sb = new System.Text.StringBuilder(name);
        var entry = GetEntry(name);
        if (entry is null)
        {
            sb.Append(": -");
        }
        else
        {
            var timestamp = entry.LastWriteTime;
            sb.Append(": ").Append(timestamp.ToString(CultureInfo.InvariantCulture)).Append(" - ").Append(entry.Length);
        }

        return sb.ToString();
    }

    /// <summary>Returns the named entry from a zip/jar file, looking along the search path when not found.</summary>
    /// <remarks>
    /// Java returns a detached <c>ZipEntry</c>. A .NET <c>ZipArchiveEntry</c> dies with its archive, so the port
    /// returns a <see cref="ZipEntryInfo"/> copy with the same information.
    /// </remarks>
    public static ZipEntryInfo? GetEntry(string? fileName, string? entryName)
    {
        if (fileName is null || entryName is null)
        {
            return null;
        }

        var fileInfo = new FileInfo(fileName);
        if (!fileInfo.Exists)
        {
            var fn = FindInPath(fileName);
            if (fn is null)
            {
                return null; // File not found.
            }

            fileInfo = new FileInfo(fn);
        }

        using var zu = new ZipUtil(fileInfo);
        if (!zu.IsOpen())
        {
            return null;
        }

        var entry = zu.GetEntry(entryName);
        if (entry is null)
        {
            foreach (var candidate in zu.zipFile!.Entries)
            {
                if (candidate.FullName.Contains(entryName, StringComparison.Ordinal))
                {
                    entry = candidate;
                    break;
                }
            }
        }

        return entry is null
            ? null
            : new ZipEntryInfo(entry.FullName, entry.Length, entry.LastWriteTime);
    }

    /// <summary>Returns the entry's timestamp as text, or <see langword="null"/>.</summary>
    public static string? GetEntryTime(string? fileName, string? entryName)
        => GetEntry(fileName, entryName)?.LastWriteTime.ToString(CultureInfo.InvariantCulture);

    /// <summary>Finds <paramref name="jarFile"/> in the current directory or the application base directory.</summary>
    /// <remarks>
    /// Java searches <c>java.class.path</c>; .NET has no class path, so the port searches the application base
    /// directory and the current directory instead.
    /// </remarks>
    public static string? FindInPath(string? jarFile)
    {
        if (jarFile is null)
        {
            return null;
        }

        foreach (var directory in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var candidate = Path.Combine(directory, jarFile);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}

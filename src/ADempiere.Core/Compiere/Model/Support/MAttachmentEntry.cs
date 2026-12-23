using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model.Support;

/// <summary>
/// Individual attachment entry of <see cref="MAttachment"/>.
/// Port of <c>org.compiere.model.MAttachmentEntry</c>.
/// </summary>
/// <remarks>
/// Java's class is a plain (non-persistent) holder; the entries are packed into the parent attachment, so there is no
/// generated <c>X_AD_AttachmentEntry</c> base class.
/// <para>Documented substitutions / deviations:</para>
/// <list type="bullet">
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>java.io.FileOutputStream</c> → <see cref="FileStream"/>.</item>
/// <item><c>java.io.ByteArrayInputStream</c> → <see cref="MemoryStream"/> (the return type is <see cref="Stream"/>).</item>
/// <item><c>System.out.print</c>/<c>System.out.println</c> → <see cref="Console"/>.</item>
/// <item><c>java.util.Random.nextInt</c> may return negative values while <see cref="Random"/>'s <c>Next()</c> cannot. The
/// index is only an identity, so the changed sign does not matter.</item>
/// <item>Java wraps an <see cref="IOException"/> of <c>getFile</c> in a <c>RuntimeException</c>; C# has no checked
/// exceptions, so the original exception is rethrown after logging.</item>
/// <item><c>dump</c> stops when the array is exhausted; Java runs off the start of the array when every trailing byte is
/// zero (and when the data array is empty) and throws <c>ArrayIndexOutOfBoundsException</c>.</item>
/// </list>
/// </remarks>
public class MAttachmentEntry
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MAttachmentEntry));

    /// <summary>Random seed.</summary>
    private static long s_seed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>Random number generator.</summary>
    private static Random s_random = new(unchecked((int)s_seed));

    /// <summary>The name.</summary>
    private string m_name = "?";

    /// <summary>The data.</summary>
    private byte[]? m_data;

    /// <summary>The index.</summary>
    private int m_index = 0;

    /// <summary>Creates an attachment entry.</summary>
    /// <param name="name">The file name.</param>
    /// <param name="data">The binary data.</param>
    /// <param name="index">When greater than zero, the index to use; otherwise a random index.</param>
    public MAttachmentEntry(string? name, byte[]? data, int index)
    {
        SetName(name);
        SetData(data);
        if (index > 0)
        {
            m_index = index;
        }
        else
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (s_seed + 3_600_000L < now) // older than 1 hour
            {
                s_seed = now;
                s_random = new Random(unchecked((int)s_seed));
            }

            m_index = s_random.Next();
        }
    }

    /// <summary>Creates an attachment entry with a random index.</summary>
    /// <param name="name">The file name.</param>
    /// <param name="data">The binary data.</param>
    public MAttachmentEntry(string? name, byte[]? data)
        : this(name, data, 0)
    {
    }

    /// <summary>The binary data (Java's <c>getData</c>).</summary>
    public byte[]? GetData() => m_data;

    /// <summary>Sets the binary data (Java's <c>setData</c>).</summary>
    public void SetData(byte[]? data) => m_data = data;

    /// <summary>The name (Java's <c>getName</c>).</summary>
    public string GetName() => m_name;

    /// <summary>Sets the name; a null name keeps the current one (Java's <c>setName</c>).</summary>
    public void SetName(string? name)
    {
        if (name is not null)
        {
            m_name = name;
        }

        // Java's second null check can never fire: m_name starts as "?" and is only ever set to a non-null value.
        if (m_name is null)
        {
            m_name = "?";
        }
    }

    /// <summary>The attachment index (Java's <c>getIndex</c>).</summary>
    public int GetIndex() => m_index;

    /// <summary>The name (Java's <c>toString</c>).</summary>
    public override string ToString() => m_name;

    /// <summary>The name, size and content type (Java's <c>toStringX</c>).</summary>
    public string ToStringX()
    {
        var sb = new StringBuilder(m_name);
        var data = m_data;
        if (data is not null)
        {
            sb.Append(" (");
            //
            var size = (float)data.Length;
            if (size <= 1024)
            {
                sb.Append(data.Length).Append(" B");
            }
            else
            {
                size /= 1024;
                if (size > 1024)
                {
                    size /= 1024;
                    sb.Append(size.ToString(CultureInfo.InvariantCulture)).Append(" MB");
                }
                else
                {
                    sb.Append(size.ToString(CultureInfo.InvariantCulture)).Append(" kB");
                }
            }

            //
            sb.Append(")");
        }

        sb.Append(" - ").Append(GetContentType());
        return sb.ToString();
    }

    /// <summary>Dumps the data to the console (Java's <c>dump</c>).</summary>
    public void Dump()
    {
        var hdr = "----- " + GetName() + " -----";
        Console.WriteLine(hdr);
        var data = m_data;
        if (data is null)
        {
            Console.WriteLine("----- no data -----");
            return;
        }

        // Raw data.
        for (var i = 0; i < data.Length; i++)
        {
            var value = (char)data[i];
            Console.Write(value);
        }

        Console.WriteLine();
        Console.WriteLine(hdr);
        // Count nulls at the end.
        var ii = data.Length - 1;
        var nullCount = 0;
        while (ii >= 0 && data[ii--] == 0)
        {
            nullCount++;
        }

        Console.WriteLine("----- Length=" + data.Length + ", EndNulls=" + nullCount
            + ", RealLength=" + (data.Length - nullCount));
    }

    /// <summary>Gets the file with the default name (Java's <c>getFile</c>).</summary>
    public FileInfo? GetFile() => GetFile(GetName());

    /// <summary>Gets the file with the given name (Java's <c>getFile(String)</c>).</summary>
    public FileInfo? GetFile(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            fileName = GetName();
        }

        return GetFile(new FileInfo(fileName));
    }

    /// <summary>Writes the data to <paramref name="file"/> and returns it, or null when there is no data.</summary>
    public FileInfo? GetFile(FileInfo file)
    {
        var data = m_data;
        if (data is null || data.Length == 0)
        {
            return null;
        }

        try
        {
            using var fileOutputStream = new FileStream(file.FullName, FileMode.Create, FileAccess.Write);
            fileOutputStream.Write(data, 0, data.Length);
        }
        catch (IOException ioe)
        {
            Log.Log(LogLevel.Severe, "getFile", ioe);
            // Java wraps the checked IOException in a RuntimeException; C# has no checked exceptions.
            throw;
        }

        return file;
    }

    /// <summary>Whether the entry is a PDF (Java's <c>isPDF</c>).</summary>
    public bool IsPDF() => m_name.ToLowerInvariant().EndsWith(".pdf", StringComparison.Ordinal);

    /// <summary>Whether the entry is a graphic (<c>*.gif</c>, <c>*.jpg</c>, <c>*.png</c>; Java's <c>isGraphic</c>).</summary>
    public bool IsGraphic()
    {
        var lowName = m_name.ToLowerInvariant();
        return lowName.EndsWith(".gif", StringComparison.Ordinal)
               || lowName.EndsWith(".jpg", StringComparison.Ordinal)
               || lowName.EndsWith(".png", StringComparison.Ordinal);
    }

    /// <summary>The content (MIME) type (Java's <c>getContentType</c>).</summary>
    public string GetContentType() => MimeType.GetMimeType(m_name);

    /// <summary>The data as a read-only stream, or null (Java's <c>getInputStream</c>).</summary>
    public Stream? GetInputStream()
    {
        var data = m_data;
        return data is null ? null : new MemoryStream(data, writable: false);
    }
}

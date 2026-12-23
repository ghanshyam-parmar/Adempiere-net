using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// In-memory data source for mail attachments.
/// Port of <c>org.compiere.util.ByteArrayDataSource</c>.
/// </summary>
/// <remarks>
/// Java implements <c>javax.activation.DataSource</c>; the port exposes the same operations as plain methods
/// (<see cref="GetInputStream"/>, <see cref="GetContentType"/>, <see cref="GetName"/>) since .NET has no such base type.
/// </remarks>
public class ByteArrayDataSource
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ByteArrayDataSource));

    private byte[]? m_data;
    private string m_type = "text/plain";
    private string? m_name;

    /// <summary>Creates a data source by reading a stream.</summary>
    public ByteArrayDataSource(Stream? inputStream, string? type)
    {
        try
        {
            if (inputStream is not null)
            {
                using var os = new MemoryStream();
                var ch = inputStream.ReadByte();
                while (ch != -1)
                {
                    os.WriteByte((byte)ch);
                    ch = inputStream.ReadByte();
                }

                m_data = os.ToArray();
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, "", ex);
        }

        if (!string.IsNullOrEmpty(type))
        {
            m_type = type;
        }
    }

    /// <summary>Creates a data source from bytes.</summary>
    public ByteArrayDataSource(byte[]? data, string? type)
    {
        m_data = data;
        if (!string.IsNullOrEmpty(type))
        {
            m_type = type;
        }
    }

    /// <summary>Creates a data source from text in the given charset.</summary>
    public ByteArrayDataSource(string? stringData, string? charSetName, string? type)
    {
        if (string.IsNullOrEmpty(charSetName))
        {
            charSetName = "UTF-8";
        }

        try
        {
            m_data = System.Text.Encoding.GetEncoding(charSetName).GetBytes(stringData ?? "");
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Warning, "CharSetName=" + charSetName, ex);
        }

        if (!string.IsNullOrEmpty(type))
        {
            m_type = type;
        }
    }

    /// <summary>A new stream over the data.</summary>
    public Stream GetInputStream()
    {
        if (m_data is null)
        {
            throw new IOException("no data");
        }

        // A new stream must be returned each time.
        return new MemoryStream(m_data, writable: false);
    }

    /// <summary>Always fails, as in Java.</summary>
    public Stream GetOutputStream() => throw new IOException("cannot do this");

    /// <summary>The content type.</summary>
    public string GetContentType() => m_type;

    /// <summary>Sets the attachment name.</summary>
    public ByteArrayDataSource SetName(string? name)
    {
        m_name = name;
        return this;
    }

    /// <summary>The attachment name.</summary>
    public string? GetName() => m_name ?? "ByteArrayDataStream " + m_type;

    /// <summary>The raw data.</summary>
    public byte[]? GetData() => m_data;
}

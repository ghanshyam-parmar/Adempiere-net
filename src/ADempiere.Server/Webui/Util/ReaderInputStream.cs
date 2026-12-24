using System.Text;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.ReaderInputStream</c> (204 J, adapted from Ant's ReaderInputStream): an <see cref="Stream"/>
/// that reads the bytes of a <see cref="TextReader"/> through an encoding.
/// </summary>
/// <remarks>
/// The Java class extends <c>java.io.InputStream</c> and uses the platform file encoding by default
/// (<c>System.getProperty("file.encoding")</c>); the port uses <see cref="Encoding.Default"/> in the one-argument ctor and
/// <c>Encoding.GetEncoding(encoding)</c> in the two-argument ctor. mark/reset are not supported in .NET streams - the Java
/// mark/reset pair is kept as no-ops that throw <see cref="NotSupportedException"/> like <see cref="Stream"/> does.
/// </remarks>
public class ReaderInputStream : Stream
{
    private const int ByteMask = 0xFF;

    /// <summary>Source reader (Java <c>in</c>).</summary>
    private readonly TextReader _in;

    private readonly Encoding _encoding;

    private byte[] _slack = [];

    private int _begin;

    /// <summary>Creates the stream with the default encoding (Java <c>ReaderInputStream(Reader)</c>).</summary>
    public ReaderInputStream(TextReader reader) : this(reader, Encoding.Default.WebName)
    {
    }

    /// <summary>Creates the stream with an encoding (Java <c>ReaderInputStream(Reader, String)</c>).</summary>
    public ReaderInputStream(TextReader reader, string encoding)
    {
        _in = reader ?? throw new ArgumentNullException(nameof(reader));
        _encoding = Encoding.GetEncoding(encoding);
    }

    /// <summary>Always readable.</summary>
    public override bool CanRead => true;

    /// <summary>Not seekable.</summary>
    public override bool CanSeek => false;

    /// <summary>Not writable.</summary>
    public override bool CanWrite => false;

    /// <summary>The length is not supported.</summary>
    public override long Length => throw new NotSupportedException();

    /// <summary>The position is not supported.</summary>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Reads the next byte (Java <c>read()</c> (Stream.ReadByte)).</summary>
    public override int ReadByte()
    {
        if (_begin >= _slack.Length)
        {
            _slack = FillBuffer();
            _begin = 0;
            if (_slack.Length == 0)
            {
                return -1;
            }
        }

        return _slack[_begin++] & ByteMask;
    }

    /// <summary>Reads bytes (Java <c>read(byte[], int, int)</c>).</summary>
    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (count == 0)
        {
            return 0;
        }

        var total = 0;
        while (total < count)
        {
            if (_begin >= _slack.Length)
            {
                _slack = FillBuffer();
                _begin = 0;
                if (_slack.Length == 0)
                {
                    break;
                }
            }

            var available = Math.Min(count - total, _slack.Length - _begin);
            Array.Copy(_slack, _begin, buffer, offset + total, available);
            _begin += available;
            total += available;
        }

        return total;
    }

    private byte[] FillBuffer()
    {
        var chars = new char[4096];
        var read = _in.Read(chars, 0, chars.Length);
        if (read <= 0)
        {
            return [];
        }

        return _encoding.GetBytes(chars, 0, read);
    }

    /// <summary>Bytes available (Java <c>available()</c>: the slack still to return).</summary>
    public int Available() => _slack.Length - _begin;

    /// <summary>Closes the reader (Java <c>close()</c>).</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _in.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Not supported (Java <c>mark</c> stores the limit).</summary>
    public override void Flush()
    {
    }

    /// <summary>Not seekable (Java <c>markSupported()</c> returns true).</summary>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <summary>Not supported.</summary>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>Not supported (Java <c>mark(int)</c>).</summary>
    public bool MarkSupported() => false;

    /// <summary>Not supported (Java <c>reset()</c>).</summary>
    public void Reset() => throw new NotSupportedException();

    /// <summary>Not supported.</summary>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}


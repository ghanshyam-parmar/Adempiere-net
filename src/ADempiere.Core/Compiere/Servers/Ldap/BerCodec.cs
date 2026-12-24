using System.Text;

namespace Compiere.Servers.Ldap;

/// <summary>
/// Minimal BER decoder for the LDAP requests the LDAP worker handles (bind, search, unbind).
/// </summary>
/// <remarks>
/// <para><b>Substitution:</b> Java uses the JDK-internal <c>com.sun.jndi.ldap.BerDecoder</c>. .NET has no public equivalent, so the port
/// carries this decoder with the same method names/semantics the ported <see cref="LdapMessage"/> calls (parseSeq, parseInt, parseString,
/// parseEnumeration, parseBoolean, peekByte, parseStringWithTag).</para>
/// </remarks>
internal sealed class BerDecoder
{
    private readonly byte[] m_buffer;
    private readonly int m_end;
    private int m_pos;

    /// <summary>Creates the decoder over a buffer range (Java <c>BerDecoder(byte[], int, int)</c>).</summary>
    /// <param name="buffer">the buffer.</param>
    /// <param name="offset">the start offset.</param>
    /// <param name="length">the length.</param>
    public BerDecoder(byte[] buffer, int offset, int length)
    {
        m_buffer = buffer;
        m_pos = offset;
        m_end = offset + length;
    }

    private int ReadLength()
    {
        if (m_pos >= m_end)
        {
            throw new InvalidOperationException("BER data ended (length)");
        }

        var first = m_buffer[m_pos++];
        if ((first & 0x80) == 0)
        {
            return first;
        }

        var count = first & 0x7F;
        var length = 0;
        for (var i = 0; i < count; i++)
        {
            if (m_pos >= m_end)
            {
                throw new InvalidOperationException("BER data ended (long length)");
            }

            length = (length << 8) | m_buffer[m_pos++];
        }

        return length;
    }

    /// <summary>Reads a TLV header (Java <c>parseSeq(int[])</c>).</summary>
    /// <param name="tag">optional array whose first element receives the tag.</param>
    /// <returns>the tag.</returns>
    public int ParseSeq(int[]? tag)
    {
        if (m_pos >= m_end)
        {
            throw new InvalidOperationException("BER data ended (tag)");
        }

        var value = m_buffer[m_pos++];
        if (tag is { Length: > 0 })
        {
            tag[0] = value;
        }

        _ = ReadLength();
        return value;
    }

    /// <summary>Reads an INTEGER (Java <c>parseInt()</c>).</summary>
    /// <returns>the integer.</returns>
    public int ParseInt()
    {
        _ = m_buffer[m_pos++];
        var length = ReadLength();
        var value = 0;
        for (var i = 0; i < length; i++)
        {
            value = (value << 8) | m_buffer[m_pos++];
        }

        return value;
    }

    /// <summary>Reads an ENUMERATED (Java <c>parseEnumeration()</c>).</summary>
    /// <returns>the value.</returns>
    public int ParseEnumeration() => ParseInt();

    /// <summary>Reads a BOOLEAN (Java <c>parseBoolean()</c>).</summary>
    /// <returns>the value.</returns>
    public bool ParseBoolean()
    {
        _ = m_buffer[m_pos++];
        var length = ReadLength();
        var value = false;
        for (var i = 0; i < length; i++)
        {
            value = m_buffer[m_pos++] != 0;
        }

        return value;
    }

    /// <summary>Reads an OCTET STRING (Java <c>parseString(boolean)</c>).</summary>
    /// <param name="decodeUtf8">whether the bytes are UTF-8 (Java's truthy flag).</param>
    /// <returns>the string.</returns>
    public string ParseString(bool decodeUtf8)
    {
        _ = m_buffer[m_pos++];
        var length = ReadLength();
        var text = decodeUtf8
            ? Encoding.UTF8.GetString(m_buffer, m_pos, length)
            : Encoding.ASCII.GetString(m_buffer, m_pos, length);
        m_pos += length;
        return text;
    }

    /// <summary>Reads a tagged OCTET STRING (Java <c>parseStringWithTag(int, boolean, int[])</c>).</summary>
    /// <param name="tag">the expected tag.</param>
    /// <param name="decodeUtf8">whether the bytes are UTF-8.</param>
    /// <param name="returnedTag">optional tag output.</param>
    /// <returns>the string.</returns>
    public string ParseStringWithTag(int tag, bool decodeUtf8, int[]? returnedTag)
    {
        var actual = m_buffer[m_pos++];
        if (returnedTag is { Length: > 0 })
        {
            returnedTag[0] = actual;
        }

        var length = ReadLength();
        var text = decodeUtf8
            ? Encoding.UTF8.GetString(m_buffer, m_pos, length)
            : Encoding.ASCII.GetString(m_buffer, m_pos, length);
        m_pos += length;
        return text;
    }

    /// <summary>The next tag byte without consuming it (Java <c>peekByte()</c>).</summary>
    /// <returns>the byte.</returns>
    public int PeekByte() => m_buffer[m_pos];
}

/// <summary>
/// Minimal BER encoder for the LDAP responses (LDAPResult / SearchResultEntry sequences).
/// </summary>
/// <remarks>
/// <para><b>Substitution:</b> Java uses the JDK-internal <c>com.sun.jndi.ldap.BerEncoder</c> (beginSeq, encodeInt, encodeString, endSeq,
/// getTrimmedBuf); the port implements those calls over a stack of sequence frames (the length of a sequence is written when it is closed).</para>
/// </remarks>
internal sealed class BerEncoder
{
    private sealed class Frame
    {
        public byte Tag;
        public readonly MemoryStream Content = new();
    }

    private readonly List<Frame> m_frames = [];
    private readonly MemoryStream m_root = new();

    private MemoryStream Current => m_frames.Count == 0 ? m_root : m_frames[^1].Content;

    /// <summary>Opens a constructed sequence (Java <c>beginSeq(int)</c>).</summary>
    /// <param name="tag">the tag (48 = SEQUENCE, 96 = BIND_RESPONSE, ...).</param>
    public void BeginSeq(int tag) => m_frames.Add(new Frame { Tag = (byte)tag });

    /// <summary>Closes the innermost sequence and writes its TLV into its parent (Java <c>endSeq()</c>).</summary>
    public void EndSeq()
    {
        if (m_frames.Count == 0)
        {
            throw new InvalidOperationException("No open BER sequence");
        }

        var frame = m_frames[^1];
        m_frames.RemoveAt(m_frames.Count - 1);
        WriteTlv(Current, frame.Tag, frame.Content.ToArray());
    }

    /// <summary>Writes an INTEGER (Java <c>encodeInt(int)</c>).</summary>
    /// <param name="value">the value.</param>
    public void EncodeInt(int value) => EncodeInt(value, 0x02);

    /// <summary>Writes an INTEGER/ENUMERATED with an explicit tag (Java <c>encodeInt(int, int)</c>).</summary>
    /// <param name="value">the value.</param>
    /// <param name="tag">the tag (0x0A = ENUMERATED).</param>
    public void EncodeInt(int value, int tag)
    {
        var bytes = IntegerBytes(value);
        WriteTlv(Current, (byte)tag, bytes);
    }

    /// <summary>Writes an OCTET STRING (Java <c>encodeString(String, boolean)</c>).</summary>
    /// <param name="value">the string.</param>
    /// <param name="useUtf8">whether to encode as UTF-8.</param>
    public void EncodeString(string value, bool useUtf8)
    {
        var bytes = useUtf8 ? Encoding.UTF8.GetBytes(value) : Encoding.ASCII.GetBytes(value);
        WriteTlv(Current, 0x04, bytes);
    }

    /// <summary>The encoded bytes (Java <c>getTrimmedBuf()</c>).</summary>
    /// <returns>the bytes.</returns>
    public byte[] GetTrimmedBuf() => m_root.ToArray();

    private static byte[] IntegerBytes(int value)
    {
        if (value == 0)
        {
            return [0];
        }

        var list = new List<byte>();
        var negative = value < 0;
        var remaining = (uint)(negative ? ~(long)value + 1 : value);
        while (remaining > 0)
        {
            list.Insert(0, (byte)(remaining & 0xFF));
            remaining >>= 8;
        }

        if (!negative && (list[0] & 0x80) != 0)
        {
            list.Insert(0, 0);
        }

        return [.. list];
    }

    private static void WriteTlv(MemoryStream target, byte tag, byte[] content)
    {
        target.WriteByte(tag);
        if (content.Length < 0x80)
        {
            target.WriteByte((byte)content.Length);
        }
        else
        {
            var lengthBytes = new List<byte>();
            var remaining = content.Length;
            while (remaining > 0)
            {
                lengthBytes.Insert(0, (byte)(remaining & 0xFF));
                remaining >>= 8;
            }

            target.WriteByte((byte)(0x80 | lengthBytes.Count));
            foreach (var b in lengthBytes)
            {
                target.WriteByte(b);
            }
        }

        target.Write(content, 0, content.Length);
    }
}

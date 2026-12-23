using System.Text;
using Compiere.Util;

namespace Compiere.Impexp;

/// <summary>
/// Convert OFX 1XX (SGML) into valid XML.
/// Port of <c>org.compiere.impexp.OFX1ToXML</c> (249 Java lines).
/// </summary>
/// <remarks>
/// SGML based OFX 1 compliant data is read from the reader passed to <see cref="Init"/>; the XML compliant output can
/// be read from the instance.
/// <para>The Java class is an <c>InputStream</c> that converts in a background thread
/// (<c>new Thread(this).start()</c>) and writes the result into a <c>PipedWriter</c>/<c>PipedReader</c> pair, which is
/// then consumed through an <c>InputStreamReader</c>. Neither a pipe nor a thread is needed here, so
/// <see cref="Init"/> runs <see cref="Run"/> synchronously, collects the output in a <see cref="StringBuilder"/> and
/// exposes it through a <see cref="StringReader"/>. This is observationally equivalent: the only consumer
/// (<c>OFXBankStatementHandler</c>) reads the converted stream after construction, and Java's reader would simply block
/// until the converter thread had produced everything.</para>
/// <para>Type and API substitutions:</para>
/// <list type="bullet">
/// <item><c>InputStream</c>/<c>BufferedReader</c> → <see cref="Stream"/>/<see cref="TextReader"/>;
/// <c>PipedReader</c>/<c>PipedWriter</c> → an in-memory <see cref="StringReader"/>/<see cref="StringBuilder"/>;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</item>
/// <item>Java's <c>read(char[], int, int)</c> is not an <c>InputStream</c> method (it is dead as an override); consumers
/// of a real <c>InputStream</c> went through <c>InputStream.read(byte[], int, int)</c>, which casts every converted
/// character to a byte and therefore truncates non-ASCII output. The port derives from <see cref="TextReader"/> and
/// keeps the characters intact, which is the intent of the Java code (Java's byte-truncation path is a defect, not a
/// feature).</item>
/// <item><c>IOException</c> stays <see cref="IOException"/> for the two PARSE ERROR cases of <see cref="Run"/>; the
/// Java <c>throws IOException</c> declarations on <c>init</c>/<c>read</c> have no C# counterpart, and <c>br.close()</c>
/// becomes <see cref="TextReader.Close"/>.</item>
/// <item>The Java default charset decoding of <c>new InputStreamReader(is)</c> becomes UTF-8
/// (<see cref="StreamReader(Stream)"/>).</item>
/// </list>
/// </remarks>
public sealed class OFX1ToXML : TextReader
{
    /// <summary>Logger (Java's <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(OFX1ToXML));

    /// <summary>Converted XML produced so far (Java's pipe writer).</summary>
    private readonly StringBuilder m_output = new();

    /// <summary>Reader over the converted XML (Java's <c>PipedReader m_reader</c>).</summary>
    private TextReader? m_reader;

    /// <summary>Temp String (Java's <c>m_ofx</c>).</summary>
    private string m_ofx = "";

    /// <summary>
    /// Initializes a new instance of the <see cref="OFX1ToXML"/> class.
    /// </summary>
    /// <param name="stream">Input stream (Java's <c>InputStream is</c>; "<c>is</c>" is a C# keyword).</param>
    public OFX1ToXML(Stream stream)
        : this(new StreamReader(stream))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OFX1ToXML"/> class.
    /// </summary>
    /// <param name="br">Input reader (Java's <c>BufferedReader br</c>).</param>
    public OFX1ToXML(TextReader br)
        => Init(br);

    /// <summary>
    /// Method init.
    /// </summary>
    /// <param name="br">Input reader (Java's <c>BufferedReader br</c>).</param>
    /// <remarks>
    /// Java's <c>line.indexOf('&lt;')</c> throws <c>NullPointerException</c> when the header is not terminated by a tag
    /// line, so the <c>!</c> below is deliberate (Java NPEs there as well). A missing line in Java's header
    /// concatenation becomes the literal <c>"null"</c>; the port appends nothing, which cannot change the marker
    /// searches that follow.
    /// </remarks>
    public void Init(TextReader br)
    {
        var line = br.ReadLine();

        Write("<?xml version=\"1.0\"?>\n");
        Write("<?OFX ");
        while (line!.IndexOf('<') != 0)
        {
            if (line!.Length > 0)
            {
                Write(line!.Replace(":", "=\"") + "\" ");
            }

            line = br.ReadLine();
        }

        Write("?>\n");

        while (line is not null)
        {
            m_ofx += line + "\n";
            line = br.ReadLine();
        }

        br.Close();

        //	Java: new Thread(this).start(); the conversion is synchronous here, see the class remarks.
        Run();

        m_reader = new StringReader(m_output.ToString());
    }	//	Init

    /// <summary>
    /// Method run: converts <see cref="m_ofx"/> tag by tag.
    /// </summary>
    public void Run()
    {
        bool addCloseTag;
        int tag2Start;
        int tagStart;
        int tagEnd;
        string tag;
        var line = "";

        try
        {
            while (m_ofx != "")
            {
                addCloseTag = false;
                tagStart = m_ofx.IndexOf('<');
                if (tagStart == -1)
                {
                    break;
                }

                tagEnd = m_ofx.IndexOf('>');
                if (tagEnd <= tagStart + 1)
                {
                    throw new IOException("PARSE ERROR: Invalid tag");
                }

                tag = m_ofx.Substring(tagStart + 1, tagEnd - tagStart - 1);
                if (tag.IndexOf(' ') != -1)
                {
                    throw new IOException("PARSE ERROR: Invalid tag");
                }

                if (!tag.StartsWith("/", StringComparison.Ordinal))
                {
                    addCloseTag = m_ofx.IndexOf("</" + tag + ">", StringComparison.Ordinal) == -1;
                }

                tag2Start = m_ofx.IndexOf('<', tagEnd);
                if (m_ofx.IndexOf('\n', tagEnd) < tag2Start)
                {
                    tag2Start = m_ofx.IndexOf('\n', tagEnd);
                }

                if (tag2Start == -1)
                {
                    tag2Start = m_ofx.Length;
                }

                var data = m_ofx.Substring(tagEnd + 1, tag2Start - tagEnd - 1);
                line = m_ofx.Substring(0, tagEnd + 1) + XmlEncodeTextAsPCDATA(data);

                m_ofx = m_ofx.Substring(tag2Start);
                if (addCloseTag)
                {
                    line += "</" + tag + ">";
                }

                Write(line);
            }

            Write(m_ofx);

            //	Java: m_writer.close(); the converted text is complete at this point.
        }
        catch (IOException e)
        {
            Log.Log(LogLevel.Severe, "Ofx1To2Convertor: IO Exception", e);
        }
    }	//	Run

    /// <summary>
    /// Encodes a string for XML PCDATA (Java <c>xmlEncodeTextAsPCDATA</c>).
    /// </summary>
    /// <param name="text">Text.</param>
    /// <returns>Encoded string, or <see langword="null"/> for a <see langword="null"/> input.</returns>
    public static string? XmlEncodeTextAsPCDATA(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var n = new StringBuilder(text.Length * 2);
        foreach (var c in text)
        {
            switch (c)
            {
                case '&':
                    n.Append("&amp;");
                    break;
                case '<':
                    n.Append("&lt;");
                    break;
                case '>':
                    n.Append("&gt;");
                    break;
                case '"':
                    n.Append("&quot;");
                    break;
                case '\'':
                    n.Append("&apos;");
                    break;
                default:
                {
                    n.Append(c);
                    break;
                }
            }
        }

        return n.ToString();
    }	//	XmlEncodeTextAsPCDATA

    /// <inheritdoc />
    public override int Peek() => m_reader!.Peek();

    /// <inheritdoc />
    public override int Read() => m_reader!.Read();

    /// <inheritdoc />
    public override int Read(char[] cbuf, int off, int len) => m_reader!.Read(cbuf, off, len);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_reader?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Method write (Java <c>write(String)</c> to the pipe).
    /// </summary>
    /// <param name="str">String.</param>
    private void Write(string str) => m_output.Append(str);	//	Write
}

using System.Globalization;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Web File Upload utility.
/// Port of <c>org.compiere.util.FileUpload</c> (294 Java lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the <c>multipart/form-data</c> body parsing.
/// <para>
/// Substitutions for the absent servlet API (the <c>WebUtil</c> precedent: the request is reduced to the members the
/// code actually reads):
/// <list type="bullet">
/// <item><c>javax.servlet.http.HttpServletRequest</c> → explicit parameters: <c>getContentLength()</c> →
/// <see cref="int"/>, <c>getContentType()</c> → <see cref="string"/>?, <c>getInputStream()</c> →
/// <see cref="Stream"/>. The class only reads those three values and never mutates the request, so no request type is
/// invented.</item>
/// <item><c>javax.servlet.ServletException</c> → no counterpart (C# has no checked exceptions; the Java declaration is
/// dropped). <c>java.io.IOException</c> → <see cref="IOException"/>, caught by the constructor's catch-all exactly as
/// Java's <c>catch (Exception)</c>.</item>
/// <item><c>java.io.DataInputStream</c> → <see cref="Stream"/>: <c>read(byte[],int,int)</c> →
/// <see cref="Stream.Read(byte[],int,int)"/>. Java's read pattern (the full <c>formDataLength</c> is passed as the
/// length on every iteration) is kept unchanged.</item>
/// <item><c>new String(data, "ISO-8859-1")</c> → <see cref="Encoding.Latin1"/>. That mapping is one byte per character,
/// so Java's <c>length() != data.length</c> test can never fire; the port keeps the check where Java keeps it.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>. <c>String.trim()</c> removes every character &lt;= U+0020;
/// the port's <see cref="string.Trim()"/> removes Unicode whitespace, which yields the same result for the ASCII
/// multipart delimiters this method trims.</item>
/// <item>The Java <c>protected CLogger log</c> instance field becomes the port's conventional private static logger
/// (<c>CLogger.GetCLogger(typeof(FileUpload))</c>); it is only a logger, so this does not change behaviour.</item>
/// </list>
/// </para>
/// <para>
/// Omitted member:
/// <list type="bullet">
/// <item><c>createForm(String action)</c>: it builds <c>org.adempiere.legacy.apache.ecs.xhtml.form</c>/<c>label</c>/
/// <c>input</c> elements and returns the ECS <c>form</c>. That HTML library is absent from the port and deliberately not
/// invented (the same omission <c>WebUtil</c> documents for its page/element builders), so there is no faithful return
/// value and no ported caller that could consume a string instead. Its content is fully described here so nothing is
/// lost: <c>form(action, METHOD_POST, ENC_UPLOAD)</c> (= <c>method="post" enctype="multipart/form-data"</c>) containing
/// <c>label("File").setFor("file")</c>, then <c>input(TYPE_FILE, "file", "  Browse")</c> with <c>size=40</c>,
/// <c>id="Browse"</c> and <c>class="filebtn"</c>, then <c>input(TYPE_SUBMIT, "upload", "  Upload")</c> with
/// <c>id="Upload"</c> and <c>class="submitbtn"</c>. The hidden <c>R_Request_ID</c> shown in the class comment is added by
/// the caller's JSP, not by this method.</item>
/// </list>
/// </para>
/// </remarks>
public class FileUpload
{
    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(FileUpload));

    /// <summary>File Name.</summary>
    private string? m_fileName = null;

    /// <summary>File Data.</summary>
    private byte[]? m_data = null;

    /// <summary>Error Message.</summary>
    private string? m_error = null;

    /// <summary>Request Info as Data String.</summary>
    private string? m_requestDataString = null;

    /// <summary>
    /// Upload File from request.
    /// </summary>
    /// <param name="formDataLength">Request content length (Java: <c>request.getContentLength()</c>).</param>
    /// <param name="contentType">Request content type (Java: <c>request.getContentType()</c>).</param>
    /// <param name="inputStream">Request body (Java: <c>request.getInputStream()</c>).</param>
    public FileUpload(int formDataLength, string? contentType, Stream inputStream)
    {
        try
        {
            m_error = Upload(formDataLength, contentType, inputStream);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "FileUpload", e);
            m_error = e.Message;
            if (m_error is null || m_error.Length == 0)
            {
                m_error = e.ToString();
            }
        }
    }	//	FileUpload

    /// <summary>
    /// Get the uploaded data.
    /// </summary>
    /// <returns>The data, or <see langword="null"/> when the upload failed.</returns>
    public byte[]? GetData()
    {
        return m_data;
    }	//	getData

    /// <summary>
    /// Get the actual file name (without path).
    /// </summary>
    /// <returns>The file name, or <see langword="null"/> when the upload failed.</returns>
    public string? GetFileName()
    {
        if (m_fileName is not null)		//	eliminate path
        {
            var index = Math.Max(m_fileName.LastIndexOf('/'), m_fileName.LastIndexOf('\\'));
            if (index > 0)
            {
                return m_fileName[(index + 1)..];
            }
        }

        return m_fileName;
    }	//	getFileName

    /// <summary>
    /// Get the error message.
    /// </summary>
    /// <returns>The error message or <see langword="null"/>.</returns>
    public string? GetError()
    {
        return m_error;
    }	//	getError

    /// <summary>
    /// Upload File.
    /// </summary>
    /// <param name="formDataLength">Request content length (Java: <c>request.getContentLength()</c>).</param>
    /// <param name="contentType">Request content type (Java: <c>request.getContentType()</c>).</param>
    /// <param name="inputStream">Request body (Java: <c>request.getInputStream()</c>).</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    private string? Upload(int formDataLength, string? contentType, Stream inputStream)
    {
        const int MAX_KB = 250;		//	Max Upload Size in kB
        //
        //	Java dereferences contentType (a NullPointerException) and takes the last '=' as the boundary marker.
        var content = contentType!;
        var index = content.LastIndexOf('=');
        var boundary = content[(index + 1)..];
        log.Fine(formDataLength + " - " + boundary);
        var sizeKB = formDataLength / 1024;
        if (sizeKB > MAX_KB)					//	250k
        {
            log.Warning("File too large " + sizeKB);
            return "File too large = " + sizeKB
                + "kB - Allowed = " + MAX_KB + "kB";
        }

        var data = new byte[formDataLength];
        var totalBytesRead = 0;
        while (totalBytesRead < formDataLength)
        {
            var bytesRead = inputStream.Read(data, totalBytesRead, formDataLength);
            totalBytesRead += bytesRead;
        }

        //	Convert to String for easy manipulation
        m_requestDataString = Encoding.Latin1.GetString(data);
        if (m_requestDataString.Length != data.Length)
        {
            return "Internal conversion Error";
        }

        //	File Name:
        //	Content-Disposition: form-data; name="file"; filename="C:\Documents and Settings\jjanke\My Documents\desktop.ini"
        index = m_requestDataString.IndexOf("filename=\"", StringComparison.Ordinal);
        m_fileName = m_requestDataString[(index + 10)..];
        index = m_fileName.IndexOf('"');
        if (index < 1)
        {
            return "No File Name";
        }

        m_fileName = m_fileName[..index];
        log.Fine("upload - " + m_fileName);

        //	Content:
        //	Content-Disposition: form-data; name="file"; filename="C:\Documents and Settings\jjanke\My Documents\desktop.ini"
        //	Content-Type: application/octet-stream
        //
        //	[DeleteOnCopy]
        //	Owner=jjanke
        //	Personalized=5
        //	PersonalizedName=My Documents
        //
        //	-----------------------------7d433475038e
        var posStart = m_requestDataString.IndexOf("filename=\"", StringComparison.Ordinal);
        posStart = m_requestDataString.IndexOf('\n', posStart) + 1;	//	end of Context-Disposition
        posStart = m_requestDataString.IndexOf('\n', posStart) + 1;	//	end of Content-Type
        posStart = m_requestDataString.IndexOf('\n', posStart) + 1;	//	end of empty line
        var posEnd = m_requestDataString.IndexOf(boundary, posStart, StringComparison.Ordinal) - 4;
        var length = posEnd - posStart;
        //
        log.Fine("uploadFile - Start=" + posStart + ", End=" + posEnd + ", Length=" + length);

        //	Final copy
        m_data = new byte[length];
        for (var i = 0; i < length; i++)
        {
            m_data[i] = data[posStart + i];
        }

        return null;
    }	//	uploadFile

    /// <summary>
    /// Get MultiPart Form Parameter.
    /// <para>Assumes a single line (no cr).</para>
    /// </summary>
    /// <param name="parameterName">Name of parameter.</param>
    /// <returns>Parameter or <see langword="null"/> if not found.</returns>
    public string? GetParameter(string? parameterName)
    {
        if (m_requestDataString is null)
        {
            return null;
        }

        string? retValue = null;
        var search = "name=\"" + parameterName + "\"";
        var index = m_requestDataString.IndexOf(search, StringComparison.Ordinal);
        if (index > 0)
        {
            retValue = m_requestDataString[index..];
            retValue = retValue[(retValue.IndexOf('\n') + 1)..];	//	eol
            retValue = retValue[(retValue.IndexOf('\n') + 1)..];	//	empty line
            retValue = retValue[..retValue.IndexOf('\n')];	//	cr
            retValue = retValue.Trim();
        }
        else
        {
            log.Warning("getParameter Not found - " + parameterName);
            return null;
        }

        log.Fine("getParameter = " + parameterName + "=" + retValue);
        return retValue;
    }	//	getMultiPartParameter

    /// <summary>
    /// Get Multi Part Parameter As Int.
    /// </summary>
    /// <param name="parameterName">Name.</param>
    /// <returns>Result or 0.</returns>
    public int GetParameterAsInt(string? parameterName)
    {
        var result = GetParameter(parameterName);
        try
        {
            if (result is not null && result.Length > 0)
            {
                return int.Parse(result, CultureInfo.InvariantCulture);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "getParameterAsInt - " + parameterName + "=" + result, e);
        }

        return 0;
    }	//	getParameterAsInt

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("FileUpload[");
        if (m_fileName is not null)
        {
            sb.Append(m_fileName);
        }

        if (m_error is not null)
        {
            sb.Append(";Error=").Append(m_error);
        }

        if (m_data is not null)
        {
            sb.Append(";Length=").Append(m_data.Length);
        }

        sb.Append(']');
        return sb.ToString();
    } //	toString
}	//	FileUpload

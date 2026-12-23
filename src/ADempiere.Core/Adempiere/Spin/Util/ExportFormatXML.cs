using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// XML exporter for the dynamic report export: serialises the report print data as an XML file.
/// Port of <c>org.spin.util.ExportFormatXML</c> (107 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// generated base class <c>AbstractExportFormat</c> → the ported <see cref="AbstractExportFormat"/>.</item>
/// <item><b>Writer → stream</b>: Java's <c>getPrintData().createXML(new StreamResult(writer))</c> takes a DOM
/// <c>StreamResult</c> over a <c>Writer</c>. The ported <see cref="PrintData.CreateXML(Stream)"/> takes a stream
/// instead, so this class opens a <see cref="FileStream"/> and writes through it; the observable file content is the
/// same XML document. The XML is written by the ported <see cref="PrintData"/> implementation, which encodes UTF-8
/// through <see cref="System.Xml.XmlWriter"/> (it may emit a UTF-8 BOM where Java's <c>OutputStreamWriter</c> does not
/// — a pre-existing <see cref="PrintData"/>-port detail, not introduced here).</item>
/// <item><b>convertFile override</b>: Java overrides <c>convertFile(File)</c> only to force the UTF-8 charset
/// (adempiere issue 2701). The port's <see cref="PrintData.CreateXML(Stream)"/> fixes the encoding itself, so the
/// override has no separate counterpart; <see cref="OpenXmlFile"/> performs only the original file opening and the
/// <c>FileNotFoundException</c> logging. .NET reports a missing directory as <see cref="DirectoryNotFoundException"/>
/// where Java's <c>FileOutputStream</c> reports <see cref="FileNotFoundException"/>, hence the two-type filter.</item>
/// <item><c>return false</c> paths are kept: a null writer, a null report engine/context and any exception all make
/// <see cref="CreateXML(Stream)"/> answer <see langword="false"/>.</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>/<see cref="CLogger.Log(LogLevel,string)"/>;
/// <c>Msg.getMsg(Env.getCtx(), …)</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/> over
/// <see cref="Env.GetCtx"/>.</item>
/// </list>
/// </remarks>
public class ExportFormatXML : AbstractExportFormat
{
    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportFormatXML));

    /// <summary>
    /// Creates the XML exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ExportFormatXML(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "xml";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FileXML");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        return CreateXML(OpenXmlFile(file));
    }

    /// <summary>
    /// Opens the target file for the XML writer (Java's overridden <c>convertFile</c>; see the type remarks).
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns>The writable stream, or <see langword="null"/> when the file cannot be created.</returns>
    private static FileStream? OpenXmlFile(FileInfo file)
    {
        try
        {
            return new FileStream(file.FullName, FileMode.Create, FileAccess.Write);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            log.Log(LogLevel.Severe, e.Message);
        }

        //	Validate null
        return null;
    }

    /// <summary>
    /// Writes the report print data as XML to a stream.
    /// </summary>
    /// <param name="result">Stream to write to.</param>
    /// <returns><see langword="true"/> when the XML was written.</returns>
    public bool CreateXML(Stream? result)
    {
        if (result is null)
        {
            return false;
        }

        try
        {
            var printData = GetPrintData();
            if (printData is null || !printData.CreateXML(result))
            {
                return false;
            }

            result.Flush();
            result.Close();
            return true;
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "(w)", e);
        }

        return false;
    } //	createXML
} //	AbstractBatchImport

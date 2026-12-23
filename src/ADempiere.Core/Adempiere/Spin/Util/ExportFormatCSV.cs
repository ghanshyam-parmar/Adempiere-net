using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// CSV exporter of the dynamic report export (comma separated, no header-language translation unless one is given).
/// Port of <c>org.spin.util.ExportFormatCSV</c> (111 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>java.io.Writer</c> → <see cref="TextWriter"/>.</item>
/// <item>The base class <c>AbstractExportFormat</c> → the ported <see cref="AbstractExportFormat"/>, whose
/// <c>convertFile(File)</c> returns a <see cref="StreamWriter"/> (hence the <see cref="TextWriter"/> overloads below).</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>log.log(Level.SEVERE, "(w)", e)</c>
/// → <see cref="CLogger.Log(LogLevel,string,Exception)"/>.</item>
/// <item><c>Msg.getMsg(Env.getCtx(), "FileCSV")</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>.</item>
/// <item>The overload chain (<c>createCSV(File,…)</c> → <c>createCSV(Writer,…)</c> →
/// <c>createCSV(Writer,…,printHeader)</c>) is preserved one-to-one; the writer is closed after writing exactly as in
/// Java, including the swallowed close failure.</item>
/// </list>
/// </remarks>
public class ExportFormatCSV : AbstractExportFormat
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportFormatCSV));

    /// <summary>
    /// Creates the CSV exporter.
    /// </summary>
    /// <param name="ctx">Context (Java accepts <see langword="null"/>).</param>
    /// <param name="reportEngine">Report engine (Java accepts <see langword="null"/>).</param>
    public ExportFormatCSV(IDictionary<string, object?>? ctx, ReportEngine? reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "csv";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FileCSV");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        return CreateCSV(file, ',', null);
    }

    /// <summary>
    /// Create CSV File.
    /// </summary>
    /// <param name="file">File.</param>
    /// <param name="delimiter">Delimiter, e.g. comma, tab.</param>
    /// <param name="language">Translation language.</param>
    /// <returns><see langword="true"/> if success.</returns>
    public bool CreateCSV(FileInfo file, char delimiter, Language? language)
    {
        var buffer = ConvertFile(file);
        if (buffer is null)
        {
            return false;
        }

        //	
        return CreateCSV(buffer, delimiter, language);
    } //	createCSV

    /// <summary>
    /// Write CSV to writer.
    /// </summary>
    /// <param name="writer">Writer.</param>
    /// <param name="delimiter">Delimiter, e.g. comma, tab.</param>
    /// <param name="language">Translation language.</param>
    /// <returns><see langword="true"/> if success.</returns>
    public bool CreateCSV(TextWriter writer, char delimiter, Language? language)
        => CreateCSV(writer, delimiter, language, true);

    /// <summary>
    /// Write CSV to writer.
    /// </summary>
    /// <param name="writer">Writer.</param>
    /// <param name="delimiter">Delimiter, e.g. comma, tab.</param>
    /// <param name="language">Translation language.</param>
    /// <param name="printHeader">Include column headers.</param>
    /// <returns><see langword="true"/> if success.</returns>
    public bool CreateCSV(TextWriter writer, char delimiter, Language? language, bool printHeader)
    {
        var retValue = CreateDelimitedFile(writer, delimiter, language, printHeader);
        try
        {
            writer.Close();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "(w)", e);
        }

        return retValue;
    } //	createCSV
}

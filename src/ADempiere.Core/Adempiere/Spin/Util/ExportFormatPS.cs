using Compiere.Print;
using Compiere.Print.Ps;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// PostScript export format for the dynamic report export: renders a <see cref="ReportEngine"/> layout into a
/// PostScript file.
/// Port of <c>org.spin.util.ExportFormatPS</c> (122 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>Msg.getMsg(ctx, "FilePS")</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string)"/>;
/// <c>log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Log(Compiere.Util.LogLevel,string,Exception?)"/>.</para>
/// <para><b>Documented substitution — the PostScript service.</b> Java obtained PostScript through
/// <c>StreamPrintServiceFactory.lookupStreamPrintServiceFactories(DocFlavor.SERVICE_FORMATTED.PAGEABLE,
/// "application/postscript")</c> and printed the layout through that service. .NET has no stream print service, so the
/// port writes PostScript with its own <see cref="PostScriptWriter"/> over the same layout pages
/// (<c>layout.getPageable(false)</c> → <see cref="ReportEngine.GetLayout"/> + <see cref="PostScriptWriter.WriteTo"/>).
/// The <c>createPS(OutputStream)</c> overload keeps its output-stream contract; the <c>FileOutputStream</c>
/// close-on-exit path is the <c>using</c> in the file overload.</para>
/// <para><b>Upstream quirk preserved</b>: Java's <c>createPS(OutputStream)</c> logs failures but <b>always returns
/// <c>false</c></b> — even after a successful print job — so <see cref="ExportToFile"/> reports failure while the file is
/// written. The port keeps that behaviour (documented, not "fixed") because callers may rely on it; the file itself is
/// written successfully.</para>
/// </remarks>
public class ExportFormatPS : AbstractExportFormat
{
    /// <summary>Logger (Java static <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ExportFormatPS));

    /// <summary>Creates a PostScript export for a report engine.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="reportEngine">report engine.</param>
    public ExportFormatPS(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "ps";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FilePS");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null || GetCtx() is null)
        {
            return false;
        }

        return CreatePS(file);
    }

    /// <summary>
    /// Creates the PostScript file (Java <c>createPS(File)</c>).
    /// </summary>
    /// <param name="file">target file.</param>
    /// <returns>Java's value: always <see langword="false"/> (see the type remarks).</returns>
    public bool CreatePS(FileInfo file)
    {
        try
        {
            using var stream = new FileStream(file.FullName, FileMode.Create, FileAccess.Write, FileShare.None);
            return CreatePS(stream);
        }
        catch (FileNotFoundException exception)
        {
            Log.Log(LogLevel.Severe, "(f) - " + exception, exception);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "(f)", exception);
        }

        return false;
    }

    /// <summary>
    /// Writes PostScript to a stream (Java <c>createPS(OutputStream)</c>).
    /// </summary>
    /// <param name="stream">target stream (not disposed).</param>
    /// <returns>Java's value: always <see langword="false"/> (see the type remarks).</returns>
    public bool CreatePS(Stream stream)
    {
        try
        {
            var reportEngine = GetReportEngine();
            if (reportEngine is null)
            {
                Log.Log(LogLevel.Severe, "(fos) - No StreamPrintService");
                return false;
            }

            //	Java: getReportEngine().showView(); sps.createPrintJob().print(getLayoutEngine().getPageable(false), …)
            PostScriptWriter.WriteTo(reportEngine.GetLayout(), stream);
            stream.Flush();
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, "(fos)", exception);
        }

        //	Upstream quirk: Java returns false unconditionally here (see the type remarks).
        return false;
    }
}

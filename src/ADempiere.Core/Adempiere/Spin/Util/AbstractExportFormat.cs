using Compiere.Model;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Base class of the dynamic report exporters.
/// Port of <c>org.spin.util.AbstractExportFormat</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>java.io.Writer</c> → <see cref="TextWriter"/>; <c>java.io.BufferedWriter</c> →
/// <see cref="StreamWriter"/>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>Ini.getCharset()</c> is not ported by the current <c>Ini</c> slice. Java falls back to
/// <c>Charset.defaultCharset()</c> when the <c>Charset</c> property is not set; the port's
/// <see cref="ConvertFile"/> writes UTF-8 without a BOM (a <see cref="StreamWriter"/> with the default
/// <see cref="System.Text.Encoding.UTF8"/> instance would emit a BOM, which Java's
/// <c>OutputStreamWriter</c> never does).</item>
/// <item><b>Absent model method</b>: <c>MPrintFormatItem.isDisplayed(PrintData)</c> is documented as a gap by the
/// ported <c>MPrintFormatItem</c>. The Java body (empty display logic ⇒ visible, otherwise
/// <c>Evaluator.evaluateLogic</c> over the print-data nodes) is reproduced verbatim by
/// <see cref="IsDisplayed"/> plus the private <see cref="PrintDataEvaluatee"/> bridge, so the filter behaves
/// exactly as in Java.</item>
/// <item><c>MPrintFormat.get (ctx, id, createNew)</c> is not ported as a static factory. The two call sites used
/// here ask for a fresh instance, which is the <c>MPrintFormat(ctx, id, trxName)</c> constructor in the port.</item>
/// <item><c>getLayoutEngine()</c> is omitted: <c>LayoutEngine</c> itself is ported, but the ported
/// <c>ReportEngine</c> (Print2) does not expose <c>getLayout()</c> — its remarks document the whole layout/printing
/// layer as a gap — so the getter could only ever answer <see langword="null"/>. Re-add it when
/// <c>ReportEngine.getLayout()</c> is ported.</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>/<see cref="CLogger.Log(LogLevel,string)"/>.</item>
/// <item><c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified to obey the port's
/// naming rule); <c>Character.isLetterOrDigit</c> → <see cref="char.IsLetterOrDigit(char)"/>;
/// <c>Env.NL</c> → <see cref="Env.NL"/>.</item>
/// <item>Null-forgiving at annotation boundaries only: <c>MQuery.AddRestriction</c> declares its column/operator
/// parameters non-nullable (JDBC-free port), and <c>ReportEngine</c>'s constructor declares <c>PrintInfo</c>
/// non-nullable. Java passes the same values (possibly null) straight through; the operator keeps the behaviour while
/// silencing CS8604.</item>
/// </list>
/// </remarks>
public abstract class AbstractExportFormat
{
    /// <summary>Report engine.</summary>
    private ReportEngine? reportEngine;

    /// <summary>Context.</summary>
    private IDictionary<string, object?>? ctx;

    /// <summary>Message.</summary>
    private string? message;

    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(AbstractExportFormat));

    /// <summary>Supported action: export to file.</summary>
    public const string EXPORT_FILE = "EF";

    /// <summary>Supported action: send the file.</summary>
    public const string SEND_FILE = "SE";

    /// <summary>
    /// Set report engine.
    /// </summary>
    /// <param name="reportEngine">Report engine.</param>
    public void SetReportEngine(ReportEngine? reportEngine)
    {
        this.reportEngine = reportEngine;
    }

    /// <summary>
    /// Set context.
    /// </summary>
    /// <param name="ctx">Context.</param>
    public void SetCtx(IDictionary<string, object?>? ctx)
    {
        this.ctx = ctx;
    }

    /// <summary>
    /// Get report engine.
    /// </summary>
    /// <returns>The report engine, or <see langword="null"/>.</returns>
    public ReportEngine? GetReportEngine() => reportEngine;

    /// <summary>
    /// Get context.
    /// </summary>
    /// <returns>The context, or <see langword="null"/>.</returns>
    public IDictionary<string, object?>? GetCtx() => ctx;

    /// <summary>
    /// Get print info.
    /// </summary>
    /// <returns>The print info, or <see langword="null"/> when no report engine is set.</returns>
    public PrintInfo? GetPrintInfo()
    {
        if (reportEngine is null)
        {
            return null;
        }

        //	
        return reportEngine.GetPrintInfo();
    }   //	getPrintInfo

    /// <summary>
    /// Get print format.
    /// </summary>
    /// <returns>The print format, or <see langword="null"/> when no report engine is set.</returns>
    public MPrintFormat? GetPrintFormat()
    {
        if (reportEngine is null)
        {
            return null;
        }

        //	
        return reportEngine.GetPrintFormat();
    }

    /// <summary>
    /// Get print data.
    /// </summary>
    /// <returns>The print data, or <see langword="null"/> when no report engine is set.</returns>
    public PrintData? GetPrintData()
    {
        if (reportEngine is null)
        {
            return null;
        }

        //	
        return reportEngine.GetPrintData();
    }

    /// <summary>
    /// Get process info.
    /// </summary>
    /// <returns>The process info, or <see langword="null"/>.</returns>
    public ProcessInfo? GetProcessInfo()
    {
        if (reportEngine is null)
        {
            return null;
        }

        //	
        return reportEngine.GetProcessInfo();
    }

    /// <summary>
    /// Get language.
    /// </summary>
    /// <returns>The report language.</returns>
    public Language GetLanguage()
    {
        if (reportEngine is null)
        {
            //	Java dereferences the (nullable) context here; the null-forgiving operator keeps that behaviour.
            return Env.GetLanguage(GetCtx()!);
        }

        //	
        return reportEngine.GetPrintFormat().GetLanguage();
    }

    /// <summary>
    /// Get the supported extension.
    /// </summary>
    /// <returns>The file extension, without a dot.</returns>
    public abstract string GetExtension();

    /// <summary>
    /// Get the supported extension description.
    /// </summary>
    /// <returns>The exporter name.</returns>
    public abstract string GetName();

    /// <summary>
    /// Export to file.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns><see langword="true"/> when the file was written.</returns>
    public virtual bool ExportToFile(FileInfo file)
    {
        //	
        return false;
    }

    /// <summary>
    /// Send the file to a custom service.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns><see langword="true"/> when the file was sent.</returns>
    public virtual bool SendTo(FileInfo file)
    {
        return false;
    }

    /// <summary>
    /// Get the supported action.
    /// </summary>
    /// <returns>The action code.</returns>
    public virtual string GetAction() => EXPORT_FILE;

    /// <summary>
    /// Generic export entry point.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns><see langword="true"/> when the action succeeded.</returns>
    public bool ExportTo(FileInfo file)
    {
        //	Have it Action?
        if (global::Compiere.Util.Util.IsEmpty(GetAction()))
        {
            return false;
        }

        //	Supported Actions
        if (GetAction() == EXPORT_FILE)
        {
            return ExportToFile(file);
        }
        else if (GetAction() == SEND_FILE)
        {
            return SendTo(file);
        }

        //	Default
        return false;
    }

    /// <summary>
    /// Write delimited file to writer.
    /// </summary>
    /// <param name="writer">Writer.</param>
    /// <param name="delimiter">Delimiter, e.g. comma or tab.</param>
    /// <param name="language">Translation language.</param>
    /// <param name="printHeader">Whether a row with the column names is included.</param>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool CreateDelimitedFile(TextWriter writer, char delimiter, Language? language, bool printHeader)
        => CreateDelimitedFile(writer, delimiter, language, printHeader, null);

    /// <summary>
    /// Write delimited file to writer.
    /// </summary>
    /// <param name="writer">Writer.</param>
    /// <param name="delimiter">Delimiter, e.g. comma or tab.</param>
    /// <param name="language">Translation language.</param>
    /// <param name="printHeader">Whether a row with the column names is included.</param>
    /// <param name="engine">Report engine to read from, or <see langword="null"/> to use this exporter's.</param>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool CreateDelimitedFile(TextWriter writer, char delimiter, Language? language, bool printHeader,
        ReportEngine? engine)
    {
        if (delimiter == 0)
        {
            delimiter = '\t';
        }

        try
        {
            var startAt = printHeader ? -1 : 0;
            //	Java dereferences both values unconditionally below.
            var printData = (engine is not null ? engine.GetPrintData() : GetPrintData())!;
            var printFormat = (engine is not null ? engine.GetPrintFormat() : GetPrintFormat())!;
            language ??= GetLanguage();
            //	for all rows (-1 = header row)
            for (var row = startAt; row < printData.GetRowCount(); row++)
            {
                var sb = new System.Text.StringBuilder();
                if (row != -1)
                {
                    printData.SetRowIndex(row);
                }

                //	for all columns
                var first = true; //	first column to print
                for (var col = 0; col < printFormat.GetItemCount(); col++)
                {
                    var item = printFormat.GetItem(col);
                    if (item.IsPrinted == "Y")
                    {
                        //	column delimiter (comma or tab)
                        if (first)
                        {
                            first = false;
                        }
                        else
                        {
                            sb.Append(delimiter);
                        }

                        //	header row
                        if (row == -1)
                        {
                            CreateCsvValue(sb, delimiter, printFormat.GetItem(col).GetPrintName(language));
                        }
                        else
                        {
                            var obj = printData.GetNode((int?)item.AD_Column_ID);
                            if (!IsDisplayed(item, printData))
                            {
                                obj = null;
                            }

                            var data = "";
                            if (obj is null)
                            {
                                //	Nothing to add.
                            }
                            else if (obj is PrintDataElement pde)
                            {
                                if (item.IsTypePrintFormat())
                                {
                                    writer.Write(sb.ToString());
                                    sb = new System.Text.StringBuilder();
                                    writer.Write(Env.NL);
                                    var format = new MPrintFormat(GetCtx()!, item.AD_PrintFormatChild_ID, null);
                                    format.SetLanguage(language);
                                    var adColumnId = item.AD_Column_ID;
                                    log.Info(format + " - Item=" + item.Name + " (" + adColumnId + ")");
                                    //
                                    var recordString = pde.GetValueKey();
                                    var recordId = 0;
                                    try
                                    {
                                        recordId = int.Parse(recordString);
                                    }
                                    catch (Exception e)
                                    {
                                        log.Log(LogLevel.Severe, "Invalid Record Key - " + recordString
                                                                 + " (" + e.Message
                                                                 + ") - AD_Column_ID=" + adColumnId + " - " + item);
                                    }

                                    var query = new MQuery(format.AD_Table_ID);
                                    query.AddRestriction(item.GetColumnName()!, MQuery.EQUAL, recordId);
                                    format.SetTranslationViewQuery(query);
                                    log.Fine(query.ToString());
                                    //
                                    var pf = new MPrintFormat(GetCtx()!, item.AD_PrintFormatChild_ID, null);
                                    var childReport = new ReportEngine(GetCtx()!, pf, query, GetPrintInfo()!);

                                    CreateDelimitedFile(writer, delimiter, language, printHeader, childReport);
                                }
                                else if (pde.IsPKey())
                                {
                                    data = pde.GetValueAsString();
                                }
                                else
                                {
                                    data = pde.GetValueDisplay(language); //	formatted
                                }
                            }
                            else
                            {
                                log.Log(LogLevel.Severe, "Element not PrintData(Element) " + obj.GetType());
                            }

                            CreateCsvValue(sb, delimiter, data);
                        }
                    } //	printed
                } //	for all columns

                writer.Write(sb.ToString());
                writer.Write(Env.NL);
            } //	for all rows

            //
            writer.Flush();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "(w)", e);
        }

        return true;
    } //	createDelimitedFile

    /// <summary>
    /// Add content to a CSV string, encapsulating/masking it in quotes when required.
    /// </summary>
    /// <param name="sb">Builder to add to.</param>
    /// <param name="delimiter">Delimiter.</param>
    /// <param name="content">Column value.</param>
    private static void CreateCsvValue(System.Text.StringBuilder sb, char delimiter, string? content)
    {
        //	nothing to add
        if (content is null || content.Length == 0)
        {
            return;
        }

        //	don't quote tab-delimited file
        if (delimiter == '\t')
        {
            sb.Append(content);
            return;
        }

        //
        var needMask = false;
        var buff = new System.Text.StringBuilder();
        foreach (var c in content)
        {
            if (c == '"')
            {
                needMask = true;
                buff.Append(c); //	repeat twice
            } //	mask if any control character
            else if (!needMask && (c == delimiter || !char.IsLetterOrDigit(c)))
            {
                needMask = true;
            }

            buff.Append(c);
        }

        //	Optionally mask value
        if (needMask)
        {
            sb.Append('"').Append(buff).Append('"');
        }
        else
        {
            sb.Append(buff);
        }
    } //	addCSVColumnValue

    /// <summary>
    /// Convert a file into a buffered text writer.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <returns>The writer, or <see langword="null"/> when the file cannot be created.</returns>
    public StreamWriter? ConvertFile(FileInfo file)
    {
        StreamWriter? fileWriter = null;
        try
        {
            fileWriter = new StreamWriter(
                new FileStream(file.FullName, FileMode.Create, FileAccess.Write),
                new System.Text.UTF8Encoding(false));
        }
        catch (FileNotFoundException e)
        {
            log.Log(LogLevel.Severe, e.Message);
        }

        //	Validate null
        if (fileWriter is null)
        {
            return null;
        }

        return fileWriter;
    }

    /// <summary>
    /// The message.
    /// </summary>
    /// <returns>The message, or <see langword="null"/>.</returns>
    public string? GetMessage() => message;

    /// <summary>
    /// Sets the message.
    /// </summary>
    /// <param name="message">The message to set.</param>
    public void SetMessage(string? message)
    {
        this.message = message;
    }

    /// <summary>
    /// Java's <c>MPrintFormatItem.isDisplayed(PrintData)</c> (absent from the ported model).
    /// </summary>
    /// <param name="item">Print format item.</param>
    /// <param name="printData">Print data.</param>
    /// <returns>Whether the item is visible for the current row.</returns>
    private static bool IsDisplayed(MPrintFormatItem item, PrintData printData)
    {
        if (global::Compiere.Util.Util.IsEmpty(item.DisplayLogic))
        {
            return true;
        }

        return Evaluator.EvaluateLogic(new PrintDataEvaluatee(printData), item.DisplayLogic);
    }

    /// <summary>
    /// Bridge from <see cref="Evaluator"/> to the print-data nodes (Java's anonymous <c>Evaluatee</c> in
    /// <c>MPrintFormatItem.isDisplayed</c>).
    /// </summary>
    private sealed class PrintDataEvaluatee(PrintData printData) : Evaluatee
    {
        /// <inheritdoc />
        public string? Get_ValueAsString(string? variableName)
        {
            var obj = printData.GetNode(variableName);
            if (obj is null || obj is not PrintDataElement)
            {
                return "";
            }

            var data = (PrintDataElement)obj;
            if (data.IsNull())
            {
                return "";
            }

            return data.GetValueAsString();
        }
    }
} //	AbstractBatchImport

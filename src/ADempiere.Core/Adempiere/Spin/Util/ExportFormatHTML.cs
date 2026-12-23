using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// HTML exporter for the dynamic report export.
/// Port of <c>org.spin.util.ExportFormatHTML</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>ECS removed</b>: <c>org.adempiere.legacy.apache.ecs</c> (the bundled Apache ECS fork) is not ported. The
/// HTML is therefore written as plain strings through a <see cref="System.Text.StringBuilder"/>, in exactly the order
/// in which Java builds the ECS elements: the document prefix, the <c>&lt;table&gt;</c> start tag (style from the print
/// font), the header row (<c>th</c> cells), the data rows (<c>tr</c>/<c>td</c> cells, <c>style</c> for fixed width and
/// single-line cells, <c>&amp;nbsp;</c> for empty values, <c>Util.MaskHtml</c> content), then Java's literal closing
/// fragment (<c>"\t\t&lt;/table&gt;"</c>, <c>"\t&lt;/body&gt;"</c>, <c>"&lt;/html&gt;"</c>). Attribute/escape
/// details cannot be byte-identical to ECS: ECS keeps attributes in a hash table (no defined order) and serialises
/// documents with its own preamble, while the port emits <c>&lt;html&gt;&lt;head&gt;&lt;/head&gt;&lt;body&gt;</c> as
/// the document prefix and keeps the attributes in the order the Java code sets them (<c>style</c> then
/// <c>class</c>). The elements that are actually emitted and their nesting are identical.</item>
/// <item><b>IHTMLExtension absent</b>: <c>org.compiere.print.IHTMLExtension</c> is not ported, so the
/// <c>extension</c> argument, its CSS class prefix (<c>getClassPrefix</c>, used for the <c>-table</c>,
/// <c>-odd</c>, <c>-functionrow</c>, <c>-lastgrouprow</c>, <c>-number</c>, <c>-date</c>, <c>-text</c>,
/// <c>-href</c> classes), the style/script head links, and the row/cell extension hooks
/// (<c>extendRowElement</c>, <c>extendIDColumn</c>, <c>getComponentId</c>, and the zoom <c>onclick</c> handler that
/// drives them) are omitted. Consequently the CSS class prefix is always <see langword="null"/>, which is Java's own
/// "no extension" path, and the report links are written as plain masked values — exactly Java's
/// <c>else { td.addElement(Util.maskHTML(value)); }</c> branch. Java's <c>hasAction</c> list (only consulted by the
/// extension hook) therefore has no ported purpose and is omitted as well.</item>
/// <item><c>java.awt.Font</c> absent: Java casts <c>printFormat.getAD_PrintFont()</c> to <c>MPrintFont</c> and reads
/// <c>Font.getName()</c>. The ported <c>MPrintFont.GetFont()</c> returns a <see cref="FontSpec"/> whose
/// <c>GetName()</c> is the font family, and the generic family mapping
/// (<c>sansserif→sans-serif</c>, <c>monospaced→monospace</c>, <c>dialog→cursive</c>,
/// <c>dialoginput→fantasy</c>) is applied unchanged.</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>java.io.Writer</c> → <see cref="TextWriter"/>;
/// <c>PrintWriter</c> → the writer itself (the port keeps the same <c>write</c>/<c>flush</c>/<c>close</c> calls);
/// <c>MPrintFormat.getAD_PrintFont_ID()</c> → the generated <c>AD_PrintFont_ID</c> property.</item>
/// <item><c>MPrintFormatItem.isDisplayed(PrintData)</c> is missing from the ported model; the Java body is reproduced
/// verbatim by <see cref="IsDisplayed"/> and <see cref="PrintDataEvaluatee"/> (same helper as
/// <see cref="AbstractExportFormat"/>).</item>
/// <item><c>return false</c>: Java's private <c>createHTML(Writer, …)</c> always answers <see langword="false"/>, even
/// after a successful write. Preserved, because <see cref="ExportToFile(FileInfo)"/> returns that value.</item>
/// <item><c>import java.util.ArrayList</c> is only used by the omitted <c>hasAction</c> list; <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>.</item>
/// </list>
/// </remarks>
public class ExportFormatHTML : AbstractExportFormat
{
    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportFormatHTML));

    /// <summary>
    /// Creates the HTML exporter.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportEngine">Report engine.</param>
    public ExportFormatHTML(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        SetCtx(ctx);
        SetReportEngine(reportEngine);
    }

    /// <inheritdoc />
    public override string GetExtension() => "html";

    /// <inheritdoc />
    public override string GetName() => Msg.GetMsg(Env.GetCtx(), "FileHTML");

    /// <inheritdoc />
    public override bool ExportToFile(FileInfo file)
    {
        if (GetReportEngine() is null
            || GetCtx() is null)
        {
            return false;
        }

        //	
        return CreateHTML(file, false);
    }

    /// <summary>
    /// Create an HTML file.
    /// </summary>
    /// <param name="file">Target file.</param>
    /// <param name="onlyTable">When <see langword="false"/>, create a complete HTML document.</param>
    /// <returns><see langword="false"/> (Java's own return value).</returns>
    /// <remarks>Java's third parameter (<c>IHTMLExtension extension</c>) is omitted; see the type remarks.</remarks>
    public bool CreateHTML(FileInfo file, bool onlyTable)
    {
        var buffer = ConvertFile(file);
        if (buffer is null)
        {
            return false;
        }

        //	
        return CreateHTML(buffer, onlyTable);
    } //	createHTML

    /// <summary>
    /// Write HTML to a writer.
    /// </summary>
    /// <param name="writer">Writer.</param>
    /// <param name="onlyTable">When <see langword="false"/>, write a complete HTML document.</param>
    /// <returns><see langword="false"/> (Java's own return value).</returns>
    private bool CreateHTML(TextWriter writer, bool onlyTable)
    {
        try
        {
            var printFormat = GetPrintFormat()!;
            var printData = GetPrintData()!;

            //	<table> start tag (Java's "table table = new table();" plus the style/class setters).
            var tableStyle = "";
            if (printFormat.AD_PrintFont_ID != 0)
            {
                var font = MPrintFont.Get(printFormat.AD_PrintFont_ID);
                var ff = font.GetFont();
                var generic = ff.GetName();
                if (generic.Equals("sansserif", StringComparison.OrdinalIgnoreCase))
                {
                    generic = "sans-serif";
                }

                if (generic.Equals("monospaced", StringComparison.OrdinalIgnoreCase))
                {
                    generic = "monospace";
                }

                if (generic.Equals("dialog", StringComparison.OrdinalIgnoreCase))
                {
                    generic = "cursive";
                }

                if (generic.Equals("dialoginput", StringComparison.OrdinalIgnoreCase))
                {
                    generic = "fantasy";
                }

                tableStyle = "font-family:" + generic;
            }

            var document = new System.Text.StringBuilder();
            if (!onlyTable)
            {
                document.Append("<html><head></head><body>");
            }

            document.Append("<table");
            if (tableStyle.Length > 0)
            {
                document.Append(" style=\"").Append(tableStyle).Append('"');
            }

            document.Append('>');
            writer.Write(document.ToString());
            //
            //	for all rows (-1 = header row)
            for (var row = -1; row < printData.GetRowCount(); row++)
            {
                if (row != -1)
                {
                    printData.SetRowIndex(row);
                    //	Java's IHTMLExtension.extendRowElement(tr, printData) call is omitted with the interface; the
                    //	<tr> CSS class it feeds (-odd/-functionrow/-lastgrouprow) is extension-driven as well.
                }

                //	Java always calls tr.setClass(cssclass); without an IHTMLExtension the class prefix is null, so
                //	the attribute stays empty.
                var tr = new System.Text.StringBuilder("<tr class=\"\">");
                //	for all columns
                for (var col = 0; col < printFormat.GetItemCount(); col++)
                {
                    var item = printFormat.GetItem(col);
                    if (item.IsPrinted == "Y")
                    {
                        //	header row
                        if (row == -1)
                        {
                            tr.Append("<th>");
                            tr.Append(global::Compiere.Util.Util.MaskHtml(
                                item.GetPrintName(Env.GetLanguage(GetCtx()!))));
                            tr.Append("</th>");
                        }
                        else
                        {
                            tr.Append("<td");
                            var style = "";
                            if (item.IsFixedWidth == "Y" && item.MaxWidth > 0)
                            {
                                // convert to pixels assuming 96dpi
                                var pxs = item.MaxWidth * 96;
                                pxs = pxs / 72;
                                style = "min-width:" + pxs + ";max-width:" + pxs + "; overflow: hidden";
                            }

                            if (item.IsHeightOneLine == "Y")
                            {
                                if (style.Length > 0)
                                {
                                    style += ";";
                                }

                                style += "white-space: nowrap;";
                            }

                            tr.Append(" style=\"").Append(style).Append("\">");
                            var obj = printData.GetNode((int?)item.AD_Column_ID);
                            if (!IsDisplayed(item, printData))
                            {
                                obj = null;
                            }

                            if (obj is null)
                            {
                                tr.Append("&nbsp;");
                            }
                            else if (obj is PrintDataElement pde)
                            {
                                var value = pde.GetValueDisplay(Env.GetLanguage(GetCtx()!)); //	formatted
                                //	Java's link/cell-extension branch needs IHTMLExtension; its else path is kept.
                                tr.Append(global::Compiere.Util.Util.MaskHtml(value));
                            }
                            else if (obj is PrintData)
                            {
                                //	ignore contained Data
                            }
                            else if (obj is string)
                            {
                                //	ignore contained Data
                            }
                            else
                            {
                                log.Log(LogLevel.Severe, "Element not PrintData(Element) " + obj.GetType());
                            }

                            tr.Append("</td>");
                        }
                    } //	printed
                } //	for all columns

                tr.Append("</tr>");
                writer.Write(tr.ToString());
            } //	for all rows

            writer.Write('\n');
            writer.Write("\t\t</table>");
            writer.Write('\n');
            if (!onlyTable)
            {
                writer.Write("\t</body>");
                writer.Write('\n');
                writer.Write("</html>");
                writer.Write('\n');
            }

            writer.Flush();
            writer.Close();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "(w)", e);
        }

        return false;
    } //	createHTML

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

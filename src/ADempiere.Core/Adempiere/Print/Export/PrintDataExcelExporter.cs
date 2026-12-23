using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Impexp;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Print.Export;

/// <summary>
/// Exports a <see cref="PrintData"/> to Excel.
/// Port of <c>org.adempiere.print.export.PrintDataExcelExporter</c> (206 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.print.export</c> → C# namespace <see cref="Adempiere.Print.Export"/>.</para>
/// <para><b>Binary XLS/XLSX gap (deliberate, no Apache POI)</b>: the Java class extends
/// <c>org.adempiere.impexp.AbstractExcelExporter</c>, whose export loop fills an Apache POI workbook
/// (<c>SXSSFWorkbook</c> for XLSX, <c>HSSFWorkbook</c> for XLS) and writes it as a binary stream. No POI dependency
/// exists in this port and none is invented here; the ported base class re-targets the same rows/columns to delimited
/// text (<c>CSV</c>/<c>TSV</c>) or an HTML table (<c>TextExportFormat</c>, documented in the ported
/// <see cref="AbstractExcelExporter"/> and used by the ported <c>SmjXlsReport</c>). Every member this subclass
/// implements - column/row counts, printed-column filter, header names, format patterns, display types, cell values,
/// page breaks, function rows and the current-row cursor - is ported unchanged; only the workbook writer behind them is
/// text. The cell formatting that Java delegated to Excel cell styles is applied while writing by the ported base
/// (date columns via <c>DisplayType.getDateFormat</c> / the column pattern, numeric columns via
/// <c>DisplayType.getNumberFormat</c>, Yes/No via <c>Msg.getMsg</c>).</para>
/// <para><b>Documented omissions</b>:</para>
/// <list type="bullet">
/// <item>Java's <c>formatPage(Sheet)</c> override is omitted: the ported
/// <see cref="AbstractExcelExporter"/> has no POI sheet and therefore no <c>formatPage</c> hook. In Java it reads
/// <c>MPrintPaper.get(m_printFormat.getAD_PrintPaper_ID())</c> and sets the POI print setup: paper size mapped from the
/// seven <c>MediaSizeName</c> comparisons (NA_LETTER, NA_LEGAL, EXECUTIVE, ISO_A4, ISO_A5, NA_NUMBER_10_ENVELOPE,
/// MONARCH_ENVELOPE) to the <c>PrintSetup</c>/<c>HSSFPrintSetup</c> paper-size constants, landscape/portrait from
/// <c>paper.isLandscape()</c>, and the four sheet margins divided by 72. Print setup, page orientation and margins are
/// POI worksheet concepts with no text counterpart. The ported <c>MPrintPaper.GetMediaSize()</c> also cannot support the
/// comparisons as written: <c>Compiere.Util.MediaSize</c> exposes no <c>getMediaSizeName()</c> and only the ISO A4 and
/// NA Letter instances exist (documented in <see cref="MPrintPaper"/> and <see cref="MediaSize"/>), so the Java values
/// cannot be reproduced even as a mapping table.</item>
/// <item><c>super()</c> in the first constructor is omitted: the ported base has no constructor body (Java's
/// <c>AbstractExcelExporter()</c> only initialises fields with their defaults).</item>
/// <item>The second Java constructor <c>PrintDataExcelExporter(PrintData, MPrintFormat, boolean isXLSX)</c> and the
/// inherited <c>isXLSX</c> field are omitted: in Java the flag only selects POI's streaming XLSX workbook
/// (<c>SXSSFWorkbook</c>) instead of the XLS workbook (<c>HSSFWorkbook</c>), and the ported base has no binary workbook
/// and no <c>isXLSX</c> field, so the flag has nothing to select. The text output format is chosen by the caller through
/// <see cref="AbstractExcelExporter.Export(System.IO.FileInfo?,Language?,TextExportFormat)"/>, not by this subclass
/// (exactly as the ported <c>AbstractExcelExporter</c> and <c>SmjXlsReport</c> document).</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>item.isDisplayed(m_printData)</c> is not declared by the ported <see cref="MPrintFormatItem"/> (its remarks
/// document the gap), so the Java body is ported in <see cref="IsDisplayed(MPrintFormatItem,PrintData)"/>: an empty
/// <c>DisplayLogic</c> means displayed, otherwise the ported <see cref="Evaluator.EvaluateLogic(Evaluatee,string?)"/> is
/// run over the print-data element values, with the anonymous Java <c>Evaluatee</c> ported as the private nested
/// <see cref="PrintDataEvaluatee"/>.</item>
/// <item><c>item.getFormatPattern()</c> → the generated <see cref="X_AD_PrintFormatItem.FormatPattern"/> property of the
/// ported item row (the model adds no helper for it). <c>item.isPrinted()</c> → <c>IsPrinted == "Y"</c>;
/// <c>item.getAD_Column_ID()</c> → <see cref="X_AD_PrintFormatItem.AD_Column_ID"/>.</item>
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>: the <c>instanceof java.util.Date</c> branch returns the
/// value's instant as a timestamp in Java, which is the same <see cref="DateTime"/> value in the port. The <c>else</c>
/// cast <c>(Timestamp)pde.getValue()</c> can only see <see langword="null"/> after a failed date check (a non-date
/// value would raise <c>ClassCastException</c> in Java); the port returns <see langword="null"/> for that branch and does
/// not reproduce the impossible cast.</item>
/// <item><c>((Number)o).doubleValue()</c> → <see cref="Convert.ToDouble(object,IFormatProvider)"/> over the CLR numeric
/// types (<see cref="sbyte"/>, <see cref="byte"/>, <see cref="short"/>, <see cref="ushort"/>, <see cref="int"/>,
/// <see cref="uint"/>, <see cref="long"/>, <see cref="ulong"/>, <see cref="float"/>, <see cref="double"/>,
/// <see cref="decimal"/>), which are the .NET counterparts of Java's <c>Number</c> subclasses.</item>
/// <item><c>getLanguage()</c> → the protected <see cref="AbstractExcelExporter.GetLanguage"/>.</item>
/// </list>
/// </remarks>
public class PrintDataExcelExporter : AbstractExcelExporter
{
    /// <summary>Print data.</summary>
    private PrintData m_printData;

    /// <summary>Print format.</summary>
    private MPrintFormat m_printFormat;

    /// <summary>
    /// Creates the exporter.
    /// </summary>
    /// <param name="printData">Print data.</param>
    /// <param name="printFormat">Print format.</param>
    public PrintDataExcelExporter(PrintData printData, MPrintFormat printFormat)
    {
        //	Java calls super(); the ported base has no constructor body (see the type remarks).
        m_printData = printData;
        m_printFormat = printFormat;
    }

    /// <inheritdoc />
    public override int GetColumnCount()
    {
        return m_printFormat.GetItemCount();
    }

    /// <summary>
    /// Returns the print-data element of a cell, or <see langword="null"/> when the cell is not displayed or has no
    /// column.
    /// </summary>
    /// <param name="row">Row index.</param>
    /// <param name="col">Column index.</param>
    /// <returns>The print-data element, or <see langword="null"/>.</returns>
    private PrintDataElement? GetPDE(int row, int col)
    {
        if (m_printData.GetRowIndex() != row)
        {
            m_printData.SetRowIndex(row);
        }

        //
        var item = m_printFormat.GetItem(col);
        var adColumnId = item.AD_Column_ID;
        object? obj = null;
        if (!IsDisplayed(item, m_printData))
        {
            return null;
        }

        if (adColumnId > 0)
        {
            //	Java passes an Integer, i.e. the column-id overload; the explicit cast disambiguates it from the port's
            //	GetNode(int index) overload.
            obj = m_printData.GetNode((int?)adColumnId);
        }

        if (obj is not null && obj is PrintDataElement)
        {
            return (PrintDataElement)obj;
        }

        return null;
    }

    /// <inheritdoc />
    public override int GetDisplayType(int row, int col)
    {
        var pde = GetPDE(row, col);
        if (pde is not null)
        {
            return pde.GetDisplayType();
        }

        return -1;
        //
    }

    /// <inheritdoc />
    public override object? GetValueAt(int row, int col)
    {
        var pde = GetPDE(row, col);
        object? value = null;
        //	Java: if (pde == null) ; else if ... — the empty branch becomes the outer null check below.
        if (pde is not null)
        {
            if (pde.IsDate())
            {
                var o = pde.GetValue();
                if (o is DateTime date)
                {
                    //	Java: new Timestamp(((java.util.Date)o).getTime()) — the instant is unchanged.
                    value = date;
                }
                else
                {
                    //	Java: (Timestamp)pde.getValue() — only a null value can reach this branch after isDate().
                    value = null;
                }
            }
            else if (pde.IsNumeric())
            {
                var o = pde.GetValue();
                if (o is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal)
                {
                    value = Convert.ToDouble(o, CultureInfo.InvariantCulture);
                }
            }
            else if (pde.IsYesNo())
            {
                value = pde.GetValue();
            }
            else if (pde.IsPKey())
            {
                value = pde.GetValueAsString();
            }
            else
            {
                value = pde.GetValueDisplay(GetLanguage());
            }
        }

        //
        return value;
    }

    /// <inheritdoc />
    public override string? GetHeaderName(int col)
    {
        return m_printFormat.GetItem(col).GetPrintName(GetLanguage());
    }

    /// <inheritdoc />
    public override string? GetFormatPattern(int col)
    {
        //	Java: getItem(col).getFormatPattern() — the ported model has no helper, the generated column is used.
        return m_printFormat.GetItem(col).FormatPattern;
    }

    /// <inheritdoc />
    public override int GetRowCount()
    {
        return m_printData.GetRowCount();
    }

    /// <inheritdoc />
    public override bool IsColumnPrinted(int col)
    {
        var item = m_printFormat.GetItem(col);
        return item.IsPrinted == "Y";
    }

    /// <inheritdoc />
    public override bool IsPageBreak(int row, int col)
    {
        var pde = GetPDE(row, col);
        return pde is not null && pde.IsPageBreak();
    }

    /// <inheritdoc />
    protected override void SetCurrentRow(int row)
    {
        m_printData.SetRowIndex(row);
    }

    /// <inheritdoc />
    public override bool IsFunctionRow()
    {
        return m_printData.IsFunctionRow();
    }

    /// <summary>
    /// Returns whether the print-format item is displayed for the current print data.
    /// </summary>
    /// <param name="item">Print-format item.</param>
    /// <param name="printData">Print data.</param>
    /// <returns><see langword="true"/> when the item has no display logic or the logic evaluates to true.</returns>
    /// <remarks>
    /// Port of <c>MPrintFormatItem.isDisplayed(PrintData)</c>, which the ported <see cref="MPrintFormatItem"/> does not
    /// declare (see its remarks).
    /// </remarks>
    private static bool IsDisplayed(MPrintFormatItem item, PrintData printData)
    {
        if (global::Compiere.Util.Util.IsEmpty(item.DisplayLogic))
        {
            return true;
        }

        var display = Evaluator.EvaluateLogic(new PrintDataEvaluatee(printData), item.DisplayLogic);

        return display;
    }

    /// <summary>
    /// Returns the value of a variable from the print data, as Java's anonymous <c>Evaluatee</c> does.
    /// </summary>
    private sealed class PrintDataEvaluatee : Evaluatee
    {
        /// <summary>Print data.</summary>
        private readonly PrintData m_printData;

        /// <summary>
        /// Creates the evaluatee.
        /// </summary>
        /// <param name="printData">Print data.</param>
        public PrintDataEvaluatee(PrintData printData)
        {
            m_printData = printData;
        }

        /// <inheritdoc />
        public string? Get_ValueAsString(string? variableName)
        {
            var obj = m_printData.GetNode(variableName);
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
}

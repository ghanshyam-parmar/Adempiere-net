using Compiere.Model;
using Compiere.Print;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Print.Layout;

/// <summary>
/// Table print element.
/// Maintains a logical cross-page table, which is "broken up" when printing.
/// <code>
/// The table is 3 pages wide, 2 pages high
///     +-----+-----+-----+
///     | 1.1 | 1.2 | 1.3 |
///     +-----+-----+-----+
///     | 2.1 | 2.2 | 2.3 |
///     +-----+-----+-----+
/// Printed
///     +-----+-----+-----+
///     |  1  |  2  |  3  |
///     +-----+-----+-----+
///     |  4  |  5  |  6  |
///     +-----+-----+-----+
/// </code>
/// Port of <c>org.compiere.print.layout.TableElement</c> (part 1 of 2; the paint/print half is in
/// <c>TableElement.PartB.cs</c>).
/// </summary>
/// <remarks>
/// Substitutions (every layout computation below - column widths, row heights, page distribution, hit testing - is the
/// exact Java arithmetic and float/int narrowing; only the AWT types and the metric source differ):
/// <list type="bullet">
/// <item><c>java.awt.Font</c> â†’ <see cref="FontSpec"/>; <c>java.awt.Color</c> â†’ <see cref="Rgb"/>;
/// <c>java.awt.BasicStroke</c> â†’ <see cref="StrokeSpec"/>; <c>java.awt.Graphics2D</c> â†’ <see cref="PrintSurface"/>;
/// <c>java.awt.Image</c> â†’ <see cref="PrintImage"/>.</item>
/// <item><c>java.awt.Rectangle</c> (firstPage/nextPages) â†’ <see cref="RectangleSpec"/> (immutable, only read here);
/// <c>java.awt.Dimension</c> â†’ <see cref="DimensionSpec"/> and <see cref="Dimension2DImpl.AddBelow(DimensionSpec)"/>;
/// <c>java.awt.geom.Point2D</c> drill-down parameters â†’ <see cref="PointSpec"/>.</item>
/// <item>The Java <c>HashMap&lt;Point,...&gt;</c> row/column override maps use a <c>(int X, int Y)</c> value tuple as key:
/// Java's <c>new Point(row, col)</c>/<c>new Point(ALL, ALL)</c> becomes <c>(row, col)</c>/<c>(ALL, ALL)</c>, with the
/// same value equality and hash semantics. The drill-down map is <c>Dictionary&lt;(int, int), NamePair&gt;</c>.</item>
/// <item><c>java.text.AttributedString</c>/<c>AttributedCharacterIterator</c>/<c>java.awt.font.FontRenderContext</c>/
/// <c>TextLayout</c>/<c>LineBreakMeasurer</c> â†’ <see cref="PrintTextMetrics"/> plus the nested
/// <see cref="LineLayout"/> and the private <see cref="NextLayout(string, ref int, float, FontSpec)"/> word-wrap helper.
/// <c>nextLayout(maxWidth)</c> maps to the next word-wrapped line that fits; <c>getAdvance()/getAscent()/getDescent()/
/// getLeading()</c> map to the <see cref="TextMetrics"/> members; <c>layout.draw(g2D, x, y)</c> maps to
/// <see cref="PrintSurface.DrawString(string, float, float)"/> with the font/paint set beforehand (the attributed run
/// carried those attributes). <c>getJustifiedLayout()</c> returns the same measured line (no justification in the metric
/// model) and <c>isLeftToRight()</c> is always <see langword="true"/>.</item>
/// <item><c>new Font(null)</c> (the Java default font) â†’ <see cref="FontSpec.Default"/>; <c>Color.black</c>/<c>white</c>
/// â†’ <see cref="Rgb.Black"/>/<see cref="Rgb.White"/> (value types, so the Java "null map entry â†’ default" fallback is
/// folded into the lookup default).</item>
/// <item><c>LayoutEngine.IMAGE_TRUE</c>/<c>IMAGE_FALSE</c> are always <see langword="null"/> in this port (no
/// <c>true10.gif</c>/<c>false10.gif</c> resources, no image pipeline): the boolean cell is drawn as a 10x10 box with an
/// <c>X</c> when checked (see <see cref="DrawCheckBox"/>), and the two constructor <c>waitForLoad</c> calls are omitted
/// (they would only log a warning and return false).</item>
/// <item><c>java.util.ArrayList&lt;Float&gt;</c> column widths â†’ <c>List&lt;float&gt;</c>; Java's defensive
/// "boxed Float is null" branch for a below-column is translated to the equivalent "no width recorded yet" check
/// (<c>m_columnWidths.Count &lt;= col</c>).</item>
/// <item><c>java.util.logging.Level</c>/<c>isLoggable</c> â†’ <see cref="LogLevel"/> and
/// <see cref="CLogMgt.IsEnabled(LogLevel)"/>; <c>Properties ctx</c> â†’ <c>IDictionary&lt;string,object?&gt;</c>.</item>
/// <item>Page-index accessors are Java <c>protected</c> (package + subclass); C# <c>protected internal</c> keeps both
/// the subclass and the <see cref="LayoutEngine"/> (same assembly) call sites working.</item>
/// <item>Java's <c>Serializable</c>/<c>serialVersionUID</c> are omitted: .NET 8 disables <c>BinaryFormatter</c>, so the
/// print layout is not serialized (same substitution as <c>SerializableMatrixImpl</c>).</item>
/// <item>Java narrows inside compound assignments (<c>int += float</c>); C# reports that as CS0266, so every such
/// assignment is written as the equivalent explicit cast <c>x = (int)(x + floatValue)</c> - the truncation is identical.</item>
/// </list>
/// Assumed peer members (documented; see the report): <c>BarcodeElement.Draw(PrintSurface, int, int)</c>,
/// <c>BarcodeElement.IsAllowOverflow()</c>, <c>BarcodeElement.GetScaleFactor()</c>; <c>HTMLRenderer.Get/GetWidth/
/// GetHeight/GetHeightOneLine/SetAllocation(int,int)/Paint(PrintSurface, RectangleSpec)</c>.
/// </remarks>
public partial class TableElement : PrintElement
{
    /// <summary>
    /// Constructor. Created in <c>LayoutEngine</c>.
    /// The row/col maps are organized as follows - key (row, col):
    /// <list type="bullet">
    /// <item>row - data if 0..m - if <see cref="ALL"/> for the entire column</item>
    /// <item>column - data if 0..n - if <see cref="ALL"/> for the entire row</item>
    /// </list>
    /// i.e. (<see cref="ALL"/>, <see cref="ALL"/>) is the default for the table.
    /// </summary>
    /// <param name="columnHeader">The column headers (key = column name).</param>
    /// <param name="columnMaxWidth">The column max widths - 0 = no restrictions - negative = suppress if null.</param>
    /// <param name="columnMaxHeight">The row max height for a column - 0 = no restrictions; -1 = one row only.</param>
    /// <param name="columnJustification">The field justification for each column.</param>
    /// <param name="fixedWidth">The fixed width flags.</param>
    /// <param name="functionRows">The list of function rows.</param>
    /// <param name="multiLineHeader">Whether the header is not truncated at the max width.</param>
    /// <param name="data">The 2D data to be printed [row][col].</param>
    /// <param name="pk">The primary keys.</param>
    /// <param name="pkColumnName">The primary key column name.</param>
    /// <param name="pageNoStart">The page number of the starting page.</param>
    /// <param name="firstPage">The bounds on the first page.</param>
    /// <param name="nextPages">The bounds on the following pages.</param>
    /// <param name="repeatedColumns">Repeat the first x columns on - X axis follow pages.</param>
    /// <param name="additionalLines">Map of old column to below printed column.</param>
    /// <param name="rowColFont">Map keyed by (row, col) with the font override.</param>
    /// <param name="rowColColor">Map keyed by (row, col) with the foreground colour override.</param>
    /// <param name="rowColBackground">Map keyed by (row, col) with the background colour override.</param>
    /// <param name="tFormat">The table format.</param>
    /// <param name="pageBreak">The list of rows with a page break.</param>
    /// <param name="colSuppressRepeats">Whether repeated values are suppressed per column.</param>
    /// <param name="rowColReportLine">Map keyed by (row, col) with the report line.</param>
    /// <param name="finReportSumRows">The financial report summary rows.</param>
    /// <param name="blankRows">The financial report blank rows.</param>
    public TableElement(ValueNamePair[] columnHeader,
        int[] columnMaxWidth, int[] columnMaxHeight, string?[] columnJustification,
        bool[] fixedWidth, List<int> functionRows, bool multiLineHeader,
        SerializableMatrix<object?> data, KeyNamePair?[] pk, string? pkColumnName,
        int pageNoStart, RectangleSpec firstPage, RectangleSpec nextPages, int repeatedColumns,
        Dictionary<int, int> additionalLines,
        Dictionary<(int X, int Y), FontSpec> rowColFont, Dictionary<(int X, int Y), Rgb> rowColColor,
        Dictionary<(int X, int Y), Rgb> rowColBackground,
        MPrintTableFormat tFormat, List<int> pageBreak, bool?[] colSuppressRepeats,
        Dictionary<(int X, int Y), MReportLine> rowColReportLine, List<int> finReportSumRows,
        List<int> blankRows)
    {
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Cols=" + columnHeader.Length + ", Rows=" + data.GetRowCount());
        }

        m_colSuppressRepeats = colSuppressRepeats;
        m_columnHeader = columnHeader;
        m_columnMaxWidth = columnMaxWidth;
        m_columnMaxHeight = columnMaxHeight;
        m_columnJustification = columnJustification;
        m_functionRows = functionRows;
        m_finReportSumRows = finReportSumRows;
        m_blankRows = blankRows;
        m_fixedWidth = fixedWidth;
        //
        m_multiLineHeader = multiLineHeader;
        m_data = data;
        m_pk = pk;
        m_pkColumnName = pkColumnName;
        //
        m_pageNoStart = pageNoStart;
        m_firstPage = firstPage;
        m_nextPages = nextPages;
        m_repeatedColumns = repeatedColumns;
        m_additionalLines = additionalLines;
        //	Used Fonts, Colors
        var pAll = (ALL, ALL);
        m_rowColFont = rowColFont;
        m_baseFont = rowColFont.TryGetValue(pAll, out var baseFont) ? baseFont : FontSpec.Default;
        m_rowColColor = rowColColor;
        m_baseColor = rowColColor.TryGetValue(pAll, out var baseColor) ? baseColor : Rgb.Black;
        m_rowColBackground = rowColBackground;
        m_baseBackground = rowColBackground.TryGetValue(pAll, out var baseBackground) ? baseBackground : Rgb.White;
        m_tFormat = tFormat;
        m_rowColReportLine = rowColReportLine;

        //	Page Break - not two after each other
        m_pageBreak = pageBreak;
        for (int i = 0; i < m_pageBreak.Count; i++)
        {
            int row = m_pageBreak[i];
            while (i + 1 < m_pageBreak.Count)
            {
                int nextRow = m_pageBreak[i + 1];
                if (row + 1 == nextRow)
                {
                    if (CLogMgt.IsEnabled(LogLevel.Fine))
                    {
                        log.Fine("- removing PageBreak row=" + row);
                    }

                    m_pageBreak.RemoveAt(i);
                    row = nextRow;
                }
                else
                {
                    break;
                }
            }
        }

        //	Load Image
        //	waitForLoad(LayoutEngine.IMAGE_TRUE); and waitForLoad(LayoutEngine.IMAGE_FALSE); are omitted: both images are
        //	always null in this port (see the class remarks).
    }

    /// <summary>Column headers (Java <c>m_columnHeader</c>).</summary>
    private ValueNamePair[] m_columnHeader;

    /// <summary>Max column widths (Java <c>m_columnMaxWidth</c>).</summary>
    private int[] m_columnMaxWidth;

    /// <summary>Max row height per column (Java <c>m_columnMaxHeight</c>).</summary>
    private int[] m_columnMaxHeight;

    /// <summary>Field justification for the column (Java <c>m_columnJustification</c>).</summary>
    private string?[] m_columnJustification;

    /// <summary>True if the column has a fixed length (Java <c>m_fixedWidth</c>).</summary>
    private bool[] m_fixedWidth;

    /// <summary>Create multiple header lines if required (Java <c>m_multiLineHeader</c>).</summary>
    private bool m_multiLineHeader;

    /// <summary>List of function rows (Java <c>m_functionRows</c>).</summary>
    private List<int> m_functionRows;

    /// <summary>List of financial report summary rows (Java <c>m_finReportSumRows</c>).</summary>
    private List<int> m_finReportSumRows;

    /// <summary>List of financial report blank rows (Java <c>m_blankRows</c>).</summary>
    private List<int> m_blankRows;

    /// <summary>The data (Java <c>m_data</c>).</summary>
    private SerializableMatrix<object?> m_data;

    /// <summary>Primary keys (Java <c>m_pk</c>; entries may be null for function rows).</summary>
    private KeyNamePair?[] m_pk;

    /// <summary>Primary key column name (Java <c>m_pkColumnName</c>).</summary>
    private string? m_pkColumnName;

    /// <summary>Starting page number (Java <c>m_pageNoStart</c>).</summary>
    private int m_pageNoStart;

    /// <summary>Bounds of the first page (Java <c>m_firstPage</c>).</summary>
    private RectangleSpec m_firstPage;

    /// <summary>Bounds of the next pages (Java <c>m_nextPages</c>).</summary>
    private RectangleSpec m_nextPages;

    /// <summary>Column suppress-repeats flags (Java <c>m_colSuppressRepeats</c>).</summary>
    private bool?[] m_colSuppressRepeats;

    /// <summary>Repeat the first x columns on - X axis follow pages (Java <c>m_repeatedColumns</c>).</summary>
    private int m_repeatedColumns;

    /// <summary>Base font for the table (Java <c>m_baseFont</c>).</summary>
    private FontSpec m_baseFont;

    /// <summary>Map keyed by (row, col) with the font override (Java <c>m_rowColFont</c>).</summary>
    private Dictionary<(int X, int Y), FontSpec> m_rowColFont;

    /// <summary>Base foreground colour for the table (Java <c>m_baseColor</c>).</summary>
    private Rgb m_baseColor;

    /// <summary>Map keyed by (row, col) with the foreground colour override (Java <c>m_rowColColor</c>).</summary>
    private Dictionary<(int X, int Y), Rgb> m_rowColColor;

    /// <summary>Base background colour for the table (Java <c>m_baseBackground</c>).</summary>
    private Rgb m_baseBackground;

    /// <summary>Map keyed by (row, col) with the background colour override (Java <c>m_rowColBackground</c>).</summary>
    private Dictionary<(int X, int Y), Rgb> m_rowColBackground;

    /// <summary>Format of the table (Java <c>m_tFormat</c>).</summary>
    private MPrintTableFormat m_tFormat;

    /// <summary>Page break rows (Java <c>m_pageBreak</c>).</summary>
    private List<int> m_pageBreak;

    /// <summary>Width of columns (Java <c>m_columnWidths</c>).</summary>
    private readonly List<float> m_columnWidths = [];

    /// <summary>Height of rows (Java <c>m_rowHeights</c>).</summary>
    private readonly List<float> m_rowHeights = [];

    /// <summary>Height of the header (Java <c>m_headerHeight</c>).</summary>
    private int m_headerHeight;

    /// <summary>First data row number per page (Java <c>m_firstRowOnPage</c>).</summary>
    private readonly List<int> m_firstRowOnPage = [];

    /// <summary>First column number per -&gt; page (Java <c>m_firstColumnOnPage</c>).</summary>
    private readonly List<int> m_firstColumnOnPage = [];

    /// <summary>Height of the page (Java <c>m_pageHeight</c>).</summary>
    private readonly List<float> m_pageHeight = [];

    /// <summary>Key (row, col) - Value <see cref="NamePair"/> (Java <c>m_rowColDrillDown</c>).</summary>
    private readonly Dictionary<(int X, int Y), NamePair> m_rowColDrillDown = [];

    /// <summary>Map keyed by (row, col) with the report line (Java <c>m_rowColReportLine</c>).</summary>
    private Dictionary<(int X, int Y), MReportLine> m_rowColReportLine;

    /// <summary>Key: original column - Value: below column (Java <c>m_additionalLines</c>).</summary>
    private Dictionary<int, int> m_additionalLines;

    /// <summary>Header row indicator.</summary>
    public const int HEADER_ROW = -2;

    /// <summary>All rows/columns indicator.</summary>
    public const int ALL = -1;

    /// <summary>Horizontal - gap between text and line.</summary>
    private const int H_GAP = 2;

    /// <summary>Vertical | gap between text and line.</summary>
    private const int V_GAP = 2;

    /// <summary>Debug print paint.</summary>
    private static readonly bool DEBUG_PRINT = false;

    /// <summary>
    /// Lays out and calculates the size, setting <see cref="PrintElement.p_width"/> and
    /// <see cref="PrintElement.p_height"/>.
    /// </summary>
    /// <returns><see langword="true"/> if calculated.</returns>
    protected override bool CalculateSize()
    {
        if (p_sizeCalculated)
        {
            return true;
        }

        p_width = 0;
        m_printRows = new SerializableMatrixImpl<List<object?>>("TableElementPrintRows");
        //	Max Column Width = 50% of available width (used if maxWidth not set)
        float dynMxColumnWidth = m_firstPage.Width / (float)2;

        //	Width calculation
        int rows = m_data.GetRowCount();
        int cols = m_columnHeader.Length;
        //	Data Sizes and Header Sizes
        var dataSizes = new SerializableMatrixImpl<Dimension2DImpl?>("TableElementDimensions");
        Dimension2DImpl?[] headerSizes = new Dimension2DImpl?[cols];

        //	data columns - rows
        for (int dataCol = 0; dataCol < cols; dataCol++)
        {
            int col = dataCol;
            //	Print below existing column
            if (m_additionalLines.TryGetValue(dataCol, out var belowColumn))
            {
                col = belowColumn;
                if (CLogMgt.IsEnabled(LogLevel.Finest))
                {
                    log.Finest("DataColumn=" + dataCol + ", BelowColumn=" + col);
                }
            }

            float colWidth = 0;
            for (int row = 0; row < rows; row++)
            {
                m_data.SetRowIndex(row);
                // define if all the row is null
                bool isNullRow = true;
                foreach (object? element in m_data.GetRowData()!)
                {
                    if (element is not null)
                    {
                        isNullRow = false;
                        break;
                    }
                }

                //
                if (dataSizes.GetRowCount() <= row)
                {
                    dataSizes.AddRow([]);
                }
                else
                {
                    dataSizes.SetRowIndex(row);
                }

                List<Dimension2DImpl?> dimensions = dataSizes.GetRowData()!;
                if (dimensions.Count <= dataCol)
                {
                    dimensions.Add(null);
                }

                object? dataItem = m_data.GetRowData()![dataCol];
                if (dataItem is null)
                {
                    //ensure fixed column width respected even when data is null
                    if (m_columnMaxWidth[dataCol] >= 0 // the data column is not suppress null
                        && m_fixedWidth[col] // the print column (below column) has fixed width
                        && !isNullRow)
                    {
                        dataItem = " ";
                    }
                    else
                    {
                        dimensions[dataCol] = new Dimension2DImpl();
                        continue;
                    }
                }

                string dataString = dataItem.ToString()!;
                if (dataString.Length == 0)
                {
                    dimensions[dataCol] = new Dimension2DImpl();
                    continue;
                }

                FontSpec font = GetFont(row, dataCol);

                //	Print below existing column = (col != dataCol)
                AddPrintLines(row, col, dataItem);
                dimensions[dataCol] = new Dimension2DImpl();

                if (dataItem is bool)
                {
                    dimensions[col]!.AddBelow(LayoutEngine.IMAGE_SIZE);
                    continue;
                }

                if (dataItem is ImageElement imageItem)
                {
                    dimensions[col]!.AddBelow((int)imageItem.GetWidth(), (int)imageItem.GetHeight());
                    // Adjust the column width - teo_sarca, [ 1673620 ]
                    float width = (float)Math.Ceiling(dimensions[col]!.GetWidth());
                    if (colWidth < width)
                    {
                        colWidth = width;
                    }

                    continue;
                }

                if (dataItem is BarcodeElement barcodeItem)
                {
                    dimensions[col]!.AddBelow((int)barcodeItem.GetWidth(), (int)barcodeItem.GetHeight());
                    // Check if the overflow is allowed - teo_sarca, [ 1673590 ]
                    if (!barcodeItem.IsAllowOverflow())
                    {
                        float width = (float)Math.Ceiling(dimensions[col]!.GetWidth());
                        if (colWidth < width)
                        {
                            colWidth = width;
                        }
                    }

                    continue;
                }

                if (dataItem is BoxElement boxItem)
                {
                    dimensions[col]!.AddBelow((int)boxItem.GetWidth(), (int)boxItem.GetHeight());
                    float width = (float)Math.Ceiling(dimensions[col]!.GetWidth());
                    if (colWidth < width)
                    {
                        colWidth = width;
                    }

                    continue;
                }

                //	No Width Limitations
                if (m_columnMaxWidth[col] == 0 || m_columnMaxWidth[col] == -1)
                {
                    //	if (HTMLElement.isHTML(string))
                    //		log.finest( "HTML (no) r=" + row + ",c=" + dataCol);
                    TextMetrics layout = PrintTextMetrics.Measure(dataString, font);
                    float width = layout.Advance + 2; //	buffer
                    float height = layout.Ascent + layout.Descent + layout.Leading;
                    if (width > dynMxColumnWidth)
                    {
                        m_columnMaxWidth[col] = (int)Math.Ceiling(dynMxColumnWidth);
                    }
                    else if (colWidth < width)
                    {
                        colWidth = width;
                    }

                    if (dimensions[col] is null)
                    {
                        dimensions[col] = new Dimension2DImpl();
                        log.Log(LogLevel.Warning, "No Size for r=" + row + ",c=" + col);
                    }

                    dimensions[col]!.AddBelow(width, height);
                }

                //	Width limitations
                if (m_columnMaxWidth[col] != 0 && m_columnMaxWidth[col] != -1)
                {
                    float height = 0;
                    //
                    if (HTMLElement.IsHTML(dataString))
                    {
                        //	log.finest( "HTML (limit) r=" + row + ",c=" + dataCol);
                        HTMLRenderer renderer = HTMLRenderer.Get(dataString);
                        colWidth = renderer.GetWidth();
                        if (m_columnMaxHeight[col] == -1) //	one line only
                        {
                            height = renderer.GetHeightOneLine();
                        }
                        else
                        {
                            height = renderer.GetHeight();
                        }

                        renderer.SetAllocation((int)colWidth, (int)height);
                        //	log.finest( "calculateSize HTML - " + renderer.getAllocation());
                        m_data.GetRowData()![dataCol] = renderer;
                    }
                    else
                    {
                        string[] lines = SplitOnNewline(dataString);
                        for (int lineNo = 0; lineNo < lines.Length; lineNo++)
                        {
                            string str = lines[lineNo];
                            if (str.Length == 0)
                            {
                                str = " ";
                            }

                            int position = 0;
                            while (position < str.Length)
                            {
                                LineLayout layout = NextLayout(str, ref position,
                                    Math.Abs(m_columnMaxWidth[col]), font);
                                float width = layout.GetAdvance();
                                if (colWidth < width)
                                {
                                    colWidth = width;
                                }

                                float lineHeight = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                                if (m_columnMaxHeight[col] == -1) //	one line only
                                {
                                    height = lineHeight;
                                    break;
                                }

                                if (m_columnMaxHeight[col] == 0
                                    || (height + lineHeight) <= m_columnMaxHeight[col])
                                {
                                    height += lineHeight;
                                }
                            }
                        } //	for all lines
                    }

                    if (m_fixedWidth[col])
                    {
                        colWidth = Math.Abs(m_columnMaxWidth[col]);
                    }

                    dimensions[col]!.AddBelow(colWidth, height);
                }

                dimensions[col]!.RoundUp();
                if (dataItem is NamePair namePair)
                {
                    m_rowColDrillDown[(row, col)] = namePair;
                }

                //
                if (CLogMgt.IsEnabled(LogLevel.Finest))
                {
                    log.Finest("Col=" + col + ", row=" + row
                               + " => " + dimensions[col] + " - ColWidth=" + colWidth);
                }
            } //	for all data rows

            //	Column Width for Header
            string stringHeader = "";
            if (m_columnHeader[dataCol] is not null)
            {
                stringHeader = m_columnHeader[dataCol].ToString()!;
            }

            //	Print below existing column
            if (col != dataCol)
            {
                headerSizes[dataCol] = new Dimension2DImpl();
            }
            else if ((colWidth == 0 && m_columnMaxWidth[dataCol] < 0) //	suppress Null
                     || stringHeader.Length == 0)
            {
                headerSizes[dataCol] = new Dimension2DImpl();
            }
            else
            {
                FontSpec font = GetFont(HEADER_ROW, dataCol);
                if (!font.IsBold)
                {
                    font = new FontSpec(font.GetName(), FontSpec.BOLD, font.Size);
                }

                //	No Width Limitations
                if (m_columnMaxWidth[dataCol] == 0 || m_columnMaxWidth[dataCol] == -1 || !m_multiLineHeader)
                {
                    TextMetrics layout = PrintTextMetrics.Measure(stringHeader, font);
                    float width = layout.Advance + 3; //	buffer
                    float height = layout.Ascent + layout.Descent + layout.Leading;
                    if (width > dynMxColumnWidth)
                    {
                        m_columnMaxWidth[dataCol] = (int)Math.Ceiling(dynMxColumnWidth);
                    }
                    else if (colWidth < width)
                    {
                        colWidth = width;
                    }

                    headerSizes[dataCol] = new Dimension2DImpl(width, height);
                }

                //	Width limitations
                if (m_columnMaxWidth[dataCol] != 0 && m_columnMaxWidth[dataCol] != -1)
                {
                    float height = 0;
                    //
                    string[] lines = SplitOnNewline(stringHeader);
                    for (int lineNo = 0; lineNo < lines.Length; lineNo++)
                    {
                        int position = 0;
                        colWidth = Math.Abs(m_columnMaxWidth[dataCol]);
                        while (position < lines[lineNo].Length)
                        {
                            LineLayout layout = NextLayout(lines[lineNo], ref position, colWidth, font);
                            float lineHeight = layout.GetAscent() + layout.GetDescent() + layout.GetLeading();
                            if (!m_multiLineHeader) //	one line only
                            {
                                height = lineHeight;
                                break;
                            }

                            /*if (m_columnMaxHeight[dataCol] == 0
                                || (height + lineHeight) <= m_columnMaxHeight[dataCol])*/
                            height += lineHeight;
                        }
                    } //	for all header lines

                    headerSizes[dataCol] = new Dimension2DImpl(colWidth, height);
                }
            } //	headerSize

            headerSizes[dataCol]!.RoundUp();
            colWidth = (float)Math.Ceiling(colWidth);
            //	System.out.println("Col=" + dataCol + " => " + headerSizes[dataCol]);

            //	Round Column Width
            if (dataCol == 0)
            {
                colWidth += (float)m_tFormat.GetVLineStroke();
            }

            if (colWidth != 0)
            {
                colWidth += (2 * H_GAP) + (float)m_tFormat.GetVLineStroke();
            }

            //	Print below existing column
            if (col != dataCol)
            {
                m_columnWidths.Add((float)0.0); //	for the data column
                if (m_columnWidths.Count <= col)
                {
                    log.Log(LogLevel.Severe, "Column " + dataCol + " below " + col + " - no value for orig width");
                }
                else
                {
                    float origWidth = m_columnWidths[col];
                    if (origWidth >= colWidth)
                    {
                        if (CLogMgt.IsEnabled(LogLevel.Finest))
                        {
                            log.Finest("Same Width - Col=" + col
                                       + " - OrigWidth=" + origWidth + " - Width=" + colWidth
                                       + " - Total=" + p_width);
                        }
                    }
                    else
                    {
                        m_columnWidths[col] = colWidth;
                        p_width += colWidth - origWidth;
                        if (CLogMgt.IsEnabled(LogLevel.Finest))
                        {
                            log.Finest("New Width - Col=" + col
                                       + " - OrigWidth=" + origWidth + " - Width=" + colWidth
                                       + " - Total=" + p_width);
                        }
                    }
                }
            }
            //	Add new Column
            else
            {
                m_columnWidths.Add(colWidth);
                p_width += colWidth;
                if (CLogMgt.IsEnabled(LogLevel.Finest))
                {
                    log.Finest("Width - Col=" + dataCol + " - Width=" + colWidth + " - Total=" + p_width);
                }
            }
        } //	for all columns

        //	Height	**********
        p_height = 0;
        for (int row = 0; row < rows; row++)
        {
            float rowHeight = 0f;
            float over = 0f;
            float under = 0f;
            dataSizes.SetRowIndex(row);
            List<Dimension2DImpl?> dimensions = dataSizes.GetRowData()!;
            for (int col = 0; col < cols; col++)
            {
                if (dimensions[col]!.height > rowHeight) //	max
                {
                    rowHeight = (float)dimensions[col]!.height;
                }

                MReportLine? reportLine = GetReportLine(row, col);
                if (reportLine is not null)
                {
                    if (reportLine.GetOverline() > over)
                    {
                        over = reportLine.GetOverline();
                    }

                    if (reportLine.GetUnderline() > under)
                    {
                        under = reportLine.GetUnderline();
                    }
                }
            } //	for all columns

            over = over == 2
                ? (over * (float)m_tFormat.GetLineStroke()) + V_GAP
                : over * (float)m_tFormat.GetLineStroke();
            under = under == 2
                ? (under * (float)m_tFormat.GetLineStroke()) + V_GAP
                : under * (float)m_tFormat.GetLineStroke();
            rowHeight += over + under;
            rowHeight += (float)m_tFormat.GetLineStroke() + (2 * V_GAP);
            m_rowHeights.Add(rowHeight);
            p_height += rowHeight;
        } //	for all rows

        //	HeaderRow
        m_headerHeight = 0;
        for (int col = 0; col < cols; col++)
        {
            if (headerSizes[col]!.height > m_headerHeight)
            {
                m_headerHeight = (int)headerSizes[col]!.height;
            }
        } //	for all columns

        m_headerHeight += (int)((4 * (float)m_tFormat.GetLineStroke()) + (2 * V_GAP)); //	Thick lines
        p_height += m_headerHeight;

        //	Last row Lines
        p_height += (float)m_tFormat.GetLineStroke(); //	last fat line

        //	Page Layout	*******************************************************

        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("FirstPage=" + m_firstPage + ", NextPages=" + m_nextPages);
        }

        //	One Page on Y | Axis
        if (m_firstPage.Height >= p_height && m_pageBreak.Count == 0)
        {
            if (CLogMgt.IsEnabled(LogLevel.Finest))
            {
                log.Finest("Page Y=1 - PageHeight=" + m_firstPage.Height + " - TableHeight=" + p_height);
            }

            m_firstRowOnPage.Add(0); //	Y
            m_pageHeight.Add(p_height); //	Y index only
        }
        //	multiple pages on Y | Axis
        else
        {
            float availableHeight = 0f;
            float usedHeight = 0f;
            bool firstPage = true;
            int addlRows = 0;
            //	for all rows
            for (int dataRow = 0; dataRow < m_rowHeights.Count; dataRow++)
            {
                float rowHeight = m_rowHeights[dataRow];
                //	Y page break before
                bool pageBreak = IsPageBreak(dataRow);

                //adjust for lastrow
                if (dataRow + 1 == m_rowHeights.Count)
                {
                    availableHeight -= (float)m_tFormat.GetLineStroke();
                }

                if (!pageBreak && availableHeight < rowHeight)
                {
                    if (availableHeight > 40 && rowHeight > 40)
                    {
                        if (CLogMgt.IsEnabled(LogLevel.Finest))
                        {
                            log.Finest("- Split (leave on current) Row=" + dataRow
                                       + " - Available=" + availableHeight + ", RowHeight=" + rowHeight);
                        }

                        //	if (splitRow (dataRow))
                        //		addlRows += 1;
                    }

                    //	else
                    pageBreak = true;
                }

                if (pageBreak)
                {
                    availableHeight = firstPage ? m_firstPage.Height : m_nextPages.Height;
                    m_firstRowOnPage.Add(dataRow + addlRows); //	Y
                    if (!firstPage)
                    {
                        m_pageHeight.Add(usedHeight); //	Y index only
                        if (CLogMgt.IsEnabled(LogLevel.Finest))
                        {
                            log.Finest("Page Y=" + m_pageHeight.Count + " - PageHeight=" + usedHeight);
                        }
                    }

                    if (CLogMgt.IsEnabled(LogLevel.Finest))
                    {
                        log.Finest("Page Y=" + m_firstRowOnPage.Count
                                   + " - Row=" + dataRow + " - force=" + IsPageBreak(dataRow));
                    }

                    firstPage = false;
                    //
                    availableHeight -= m_headerHeight;
                    usedHeight += m_headerHeight;
                }

                availableHeight -= rowHeight;
                usedHeight += rowHeight;
                if (availableHeight < 0)
                {
                    if (CLogMgt.IsEnabled(LogLevel.Finest))
                    {
                        log.Finest("- Split (move to next) Row=" + dataRow
                                   + " - Available=" + availableHeight + ", RowHeight=" + rowHeight);
                    }
                }

                if (CLogMgt.IsEnabled(LogLevel.Finest))
                {
                    log.Finest("Page Y=" + m_pageHeight.Count
                               + ", Row=" + dataRow + ",AddlRows=" + addlRows + ", Height=" + rowHeight
                               + " - Available=" + availableHeight + ", Used=" + usedHeight);
                }
            } //	for all rows

            m_pageHeight.Add(usedHeight); //	Y index only
            if (CLogMgt.IsEnabled(LogLevel.Finest))
            {
                log.Finest("Page Y=" + m_pageHeight.Count + " - PageHeight=" + usedHeight);
            }
        } //	multiple Y | pages

        //	One page on - X Axis
        if (m_firstPage.Width >= p_width)
        {
            if (CLogMgt.IsEnabled(LogLevel.Finest))
            {
                log.Finest("Page X=1 - PageWidth=" + m_firstPage.Width + " - TableWidth=" + p_width);
            }

            m_firstColumnOnPage.Add(0); //	X
            //
            DistributeColumns(m_firstPage.Width - (int)p_width, 0, m_columnWidths.Count);
        }
        //	multiple pages on - X Axis
        else
        {
            int availableWidth = 0;
            int lastStart = 0;
            for (int col = 0; col < m_columnWidths.Count; col++)
            {
                int columnWidth = (int)m_columnWidths[col];
                //	X page preak
                if (availableWidth < columnWidth)
                {
                    if (col != 0)
                    {
                        DistributeColumns(availableWidth, lastStart, col);
                    }

                    //
                    m_firstColumnOnPage.Add(col); //	X
                    if (CLogMgt.IsEnabled(LogLevel.Finest))
                    {
                        log.Finest("Page X=" + m_firstColumnOnPage.Count + " - Col=" + col);
                    }

                    lastStart = col;
                    availableWidth = m_firstPage.Width; //	Width is the same on all pages
                    //
                    for (int repCol = 0; repCol < m_repeatedColumns && col > repCol; repCol++)
                    {
                        float repColumnWidth = m_columnWidths[repCol];
                        //	leave 50% of space available for non repeated columns
                        if (availableWidth < m_firstPage.Width * 0.5)
                        {
                            break;
                        }

                        availableWidth = (int)(availableWidth - repColumnWidth);
                    }
                } //	pageBreak

                availableWidth -= columnWidth;
            } //	for acc columns
        } //	multiple - X pages

        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Pages=" + GetPageCount()
                     + " X=" + m_firstColumnOnPage.Count + "/Y=" + m_firstRowOnPage.Count
                     + " - Width=" + p_width + ", Height=" + p_height);
        }

        return true;
    }

    /// <summary>Distributes columns to fill the page.</summary>
    /// <param name="availableWidth">The width to distribute.</param>
    /// <param name="fromCol">The start column.</param>
    /// <param name="toCol">The end column (not included).</param>
    private void DistributeColumns(int availableWidth, int fromCol, int toCol)
    {
        if (CLogMgt.IsEnabled(LogLevel.Finest))
        {
            log.Finest("Available=" + availableWidth + ", Columns " + fromCol + "->" + toCol);
        }

        int start = fromCol;
        if (fromCol == 0 && m_repeatedColumns > 0)
        {
            start = m_repeatedColumns;
        }

        //	calculate total Width
        int totalWidth = availableWidth;
        for (int col = start; col < toCol; col++)
        {
            totalWidth += (int)m_columnWidths[col];
        }

        int remainingWidth = availableWidth;
        //	distribute proportionally (does not increase zero width columns)
        for (int x = 0; remainingWidth > 0 && x < 5; x++) //	max 4 iterations
        {
            if (CLogMgt.IsEnabled(LogLevel.Finest))
            {
                log.Finest("TotalWidth=" + totalWidth + ", Remaining=" + remainingWidth);
            }

            for (int col = start; col < toCol && remainingWidth != 0; col++)
            {
                int columnWidth = (int)m_columnWidths[col];
                if (columnWidth != 0 && !m_fixedWidth[col])
                {
                    int additionalPart = columnWidth * availableWidth / totalWidth;
                    if (remainingWidth < additionalPart)
                    {
                        m_columnWidths[col] = columnWidth + remainingWidth;
                        remainingWidth = 0;
                    }
                    else
                    {
                        m_columnWidths[col] = columnWidth + additionalPart;
                        remainingWidth -= additionalPart;
                    }

                    if (CLogMgt.IsEnabled(LogLevel.Finest))
                    {
                        log.Finest("  col=" + col + " - From " + columnWidth + " to " + m_columnWidths[col]);
                    }
                }
            }
        }

        //	add remainder to last non 0 width column
        for (int c = toCol - 1; remainingWidth != 0 && c >= 0; c--)
        {
            int columnWidth = (int)m_columnWidths[c];
            if (columnWidth > 0)
            {
                m_columnWidths[c] = columnWidth + remainingWidth;
                if (CLogMgt.IsEnabled(LogLevel.Finest))
                {
                    log.Finest("Final col=" + c + " - From " + columnWidth + " to " + m_columnWidths[c]);
                }

                remainingWidth = 0;
            }
        }
    }

    /// <summary>Checks for a page break.</summary>
    /// <param name="row">The current row.</param>
    /// <returns><see langword="true"/> if the row should be on a new page.</returns>
    private bool IsPageBreak(int row)
    {
        for (int i = 0; i < m_pageBreak.Count; i++)
        {
            int rr = m_pageBreak[i];
            if (rr + 1 == row)
            {
                return true;
            }

            if (rr > row)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>For multi-page tables, sets the height to the height of the last page.</summary>
    public void SetHeightToLastPage()
    {
        int lastLayoutPage = GetPageCount() + m_pageNoStart - 1;
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("PageCount - Table=" + GetPageCount()
                     + "(Start=" + m_pageNoStart
                     + ") Layout=" + lastLayoutPage
                     + " - Old Height=" + p_height);
        }

        p_height = GetHeight(lastLayoutPage);
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("New Height=" + p_height);
        }
    }

    /// <summary>
    /// Gets the font, based on the point (row, col).
    /// <code>
    /// From general to specific:
    ///     (-1,-1) =&gt; for entire table
    ///     (-1, c) =&gt; for entire column c
    ///     (r, -1) =&gt; for entire row r (overwrites column)
    ///     (r, c)  =&gt; for specific cell (highest priority)
    ///   Header is row -2
    ///     (-2,-1) =&gt; for all header columns
    ///     (-2, c) =&gt; for header column c
    /// </code>
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <returns>The font for the row/col.</returns>
    private FontSpec GetFont(int row, int col)
    {
        //	First specific position
        if (m_rowColFont.TryGetValue((row, col), out var font))
        {
            return font;
        }

        //	Row Next
        if (m_rowColFont.TryGetValue((row, ALL), out font))
        {
            return font;
        }

        //	Column then
        if (m_rowColFont.TryGetValue((ALL, col), out font))
        {
            return font;
        }

        //	default
        return m_baseFont;
    }

    /// <summary>Gets the foreground colour.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <returns>The colour for the row/col.</returns>
    private Rgb GetColor(int row, int col)
    {
        if (m_blankRows.Contains(row))
        {
            return GetBackground(row, col);
        }

        //	First specific position
        if (m_rowColColor.TryGetValue((row, col), out var color))
        {
            return color;
        }

        //	Row Next
        if (m_rowColColor.TryGetValue((row, ALL), out color))
        {
            return color;
        }

        //	Column then
        if (m_rowColColor.TryGetValue((ALL, col), out color))
        {
            return color;
        }

        //	default
        return m_baseColor;
    }

    /// <summary>Gets the background colour.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <returns>The colour for the row/col.</returns>
    private Rgb GetBackground(int row, int col)
    {
        //	First specific position
        if (m_rowColBackground.TryGetValue((row, col), out var color))
        {
            return color;
        }

        //	Row Next
        if (m_rowColBackground.TryGetValue((row, ALL), out color))
        {
            return color;
        }

        //	Column then
        if (m_rowColBackground.TryGetValue((ALL, col), out color))
        {
            return color;
        }

        //	default
        return m_baseBackground;
    }

    /// <summary>Gets the report line.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The column.</param>
    /// <returns>The report line for the row/col, or <see langword="null"/>.</returns>
    private MReportLine? GetReportLine(int row, int col)
    {
        //	First specific position
        return m_rowColReportLine.TryGetValue((row, col), out var rLine) ? rLine : null;
    }

    /// <summary>Gets the calculated height on the page.</summary>
    /// <param name="pageNo">The layout page number.</param>
    /// <returns>The height.</returns>
    public override float GetHeight(int pageNo)
    {
        int pageIndex = GetPageIndex(pageNo);
        int pageYindex = GetPageYIndex(pageIndex);
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Page=" + pageNo + " - PageIndex=" + pageIndex + ", PageYindex=" + pageYindex);
        }

        float pageHeight = m_pageHeight[pageYindex];
        float pageHeightPrevious = 0f;
        if (pageYindex > 0)
        {
            pageHeightPrevious = m_pageHeight[pageYindex - 1];
        }

        float retValue = pageHeight - pageHeightPrevious;
        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Page=" + pageNo + " - PageIndex=" + pageIndex + ", PageYindex=" + pageYindex
                     + ", Height=" + retValue);
        }

        return retValue;
    }

    /// <summary>Gets the calculated width on the page.</summary>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The width.</returns>
    public float GetWidth(int pageNo)
    {
        int pageIndex = GetPageIndex(pageNo);
        if (pageIndex == 0)
        {
            return m_firstPage.Width;
        }

        return m_nextPages.Width;
    }

    /// <summary>Gets the number of "real" pages.</summary>
    /// <returns>The page count.</returns>
    public override int GetPageCount()
    {
        return m_firstRowOnPage.Count * m_firstColumnOnPage.Count;
    }

    /// <summary>Gets the zero-based page index within the layout.</summary>
    /// <param name="pageNo">The real page number.</param>
    /// <returns>The page index.</returns>
    protected internal int GetPageIndex(int pageNo)
    {
        int index = pageNo - m_pageNoStart;
        if (index < 0)
        {
            log.Log(LogLevel.Severe, "index=" + index, new Exception());
        }

        return index;
    }

    /*private int getPageNo (int pageIndex)
    {
        return pageIndex + m_pageNoStart;
    }	//	getPageNo*/

    /// <summary>
    /// Gets the X page index (zero-based; the page number is the "real" page number).
    /// </summary>
    /// <param name="pageIndex">The zero-based page index.</param>
    /// <returns>The page index on the X axis.</returns>
    protected internal int GetPageXIndex(int pageIndex)
    {
        int noXpages = m_firstColumnOnPage.Count;
        int x = pageIndex % noXpages;
        return x;
    }

    /// <summary>Gets the X page count.</summary>
    /// <returns>The X page count.</returns>
    protected internal int GetPageXCount()
    {
        return m_firstColumnOnPage.Count;
    }

    /// <summary>
    /// Gets the Y page index (zero-based; the page number is the "real" page number).
    /// </summary>
    /// <param name="pageIndex">The zero-based page index.</param>
    /// <returns>The page index on the Y axis.</returns>
    protected internal int GetPageYIndex(int pageIndex)
    {
        int noXpages = m_firstColumnOnPage.Count;
        int y = (pageIndex - (pageIndex % noXpages)) / noXpages;
        return y;
    }

    /// <summary>Gets the Y page count.</summary>
    /// <returns>The Y page count.</returns>
    protected internal int GetPageYCount()
    {
        return m_firstRowOnPage.Count;
    }

    /// <summary>
    /// Splits the text at every newline, as <c>Pattern.compile("\n", Pattern.MULTILINE).split(text)</c> does
    /// (<c>RegexOptions.Multiline</c> is irrelevant for a literal newline); Java drops trailing empty strings, .NET does
    /// not, so they are trimmed here.
    /// </summary>
    /// <param name="text">The text to split.</param>
    /// <returns>The split elements.</returns>
    private static string[] SplitOnNewline(string text)
    {
        string[] parts = text.Split('\n');
        int length = parts.Length;
        while (length > 0 && parts[length - 1].Length == 0)
        {
            length--;
        }

        return length == parts.Length ? parts : parts[..length];
    }

    /// <summary>
    /// The next word-wrapped line. Metric substitute for <c>LineBreakMeasurer.nextLayout(maxWidth)</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The current position; advanced past the returned line.</param>
    /// <param name="maxWidth">The maximum advance width of the line.</param>
    /// <param name="font">The font.</param>
    /// <returns>The measured line.</returns>
    private static LineLayout NextLayout(string text, ref int position, float maxWidth, FontSpec font)
    {
        int start = position;
        int breakAt = -1;
        int i = start;
        while (i < text.Length)
        {
            char c = text[i];
            if (c == '\n')
            {
                i++;
                break;
            }

            if (char.IsWhiteSpace(c))
            {
                breakAt = i + 1;
            }

            i++;
            if (i - start > 1 && PrintTextMetrics.Measure(text[start..i], font).Advance > maxWidth)
            {
                if (breakAt > start)
                {
                    i = breakAt;
                }

                break;
            }
        }

        if (i <= start)
        {
            i = Math.Min(start + 1, text.Length);
        }

        position = i;
        return new LineLayout(text[start..i], font);
    }

    /// <summary>
    /// Draws the boolean cell. Substitute for the Java <c>g2D.drawImage(IMAGE_TRUE/IMAGE_FALSE, x, y, this)</c> call:
    /// the port has no true/false raster glyphs, so a 10x10 box is outlined and an <c>X</c> is drawn when checked.
    /// </summary>
    /// <param name="surface">The device surface.</param>
    /// <param name="x">The x position.</param>
    /// <param name="y">The y position.</param>
    /// <param name="check">The cell value.</param>
    private static void DrawCheckBox(PrintSurface surface, int x, int y, bool check)
    {
        surface.DrawRect(x, y, LayoutEngine.IMAGE_SIZE.Width, LayoutEngine.IMAGE_SIZE.Height);
        if (check)
        {
            surface.DrawString("X", x + 1, y + LayoutEngine.IMAGE_SIZE.Height - 2);
        }
    }

    /// <summary>
    /// The measured text run that stands in for <c>java.awt.font.TextLayout</c>: the line text plus its
    /// <see cref="TextMetrics"/>. Nested here so that no shared AWT type is invented.
    /// </summary>
    private sealed class LineLayout
    {
        private readonly string text;
        private readonly TextMetrics metrics;

        /// <summary>Measures a line.</summary>
        /// <param name="text">The line text.</param>
        /// <param name="font">The font.</param>
        public LineLayout(string text, FontSpec font)
        {
            this.text = text;
            metrics = PrintTextMetrics.Measure(text, font);
        }

        /// <summary>The advance width (Java <c>TextLayout.getAdvance()</c>).</summary>
        /// <returns>The advance width.</returns>
        public float GetAdvance() => metrics.Advance;

        /// <summary>The ascent (Java <c>TextLayout.getAscent()</c>).</summary>
        /// <returns>The ascent.</returns>
        public float GetAscent() => metrics.Ascent;

        /// <summary>The descent (Java <c>TextLayout.getDescent()</c>).</summary>
        /// <returns>The descent.</returns>
        public float GetDescent() => metrics.Descent;

        /// <summary>The leading (Java <c>TextLayout.getLeading()</c>).</summary>
        /// <returns>The leading.</returns>
        public float GetLeading() => metrics.Leading;

        /// <summary>Draws the line (Java <c>TextLayout.draw(g2D, x, y)</c>).</summary>
        /// <param name="surface">The device surface.</param>
        /// <param name="x">The x position.</param>
        /// <param name="y">The baseline y.</param>
        public void Draw(PrintSurface surface, float x, float y) => surface.DrawString(text, x, y);

        /// <summary>
        /// The justified layout. The metric substitute cannot justify: the same measured line is returned and the
        /// caller disables fast drawing.
        /// </summary>
        /// <param name="justificationWidth">The justification width (unused).</param>
        /// <returns>This layout.</returns>
        public LineLayout GetJustifiedLayout(float justificationWidth) => this;

        /// <summary>Whether the layout is left-to-right (always <see langword="true"/> in the metric model).</summary>
        /// <returns><see langword="true"/>.</returns>
        public bool IsLeftToRight() => true;
    }
}

/// <summary>
/// Table print element, part 2: drill-down, hit testing and the paint/print half.
/// Port of <c>org.compiere.print.layout.TableElement</c> (see <c>TableElement.cs</c> for the class contract,
/// constructor, size calculation and page distribution).
/// </summary>
/// <remarks>
/// Same substitutions as <see cref="TableElement"/>; in addition:
/// <list type="bullet">
/// <item><c>Graphics2D.translate</c>/<c>translate(-x, -y)</c> around the HTML renderer â†’
/// <see cref="PrintSurface.Translate(float, float)"/>; <c>drawImage(img, AffineTransform, observer)</c> with
/// <c>translate + scale</c> â†’ <see cref="PrintSurface.DrawImage(PrintImage?, float, float, float)"/>.</item>
/// <item>The barbecue barcode branch is documented-omitted: <c>net.sourceforge.barbecue.Barcode</c>,
/// <c>BufferedImage</c> and the <c>AffineTransform</c> re-scaling have no .NET counterpart in this port, so the
/// <see cref="BarcodeElement"/> paints itself at the cell origin (assumed member
/// <c>BarcodeElement.Draw(PrintSurface, int, int)</c>, like <see cref="BoxElement.Draw(PrintSurface, int, int)"/>).</item>
/// <item>The viewer link attributes (<c>TextAttribute.FOREGROUND</c> = LINK_COLOR, <c>TextAttribute.UNDERLINE</c>) become
/// <see cref="PrintSurface.SetColor(Rgb)"/>/<see cref="PrintSurface.SetPaint(Rgb)"/> = <see cref="PrintElement.LINK_COLOR"/>
/// before the draw; the underline itself has no metric counterpart.</item>
/// </list>
/// </remarks>
public partial class TableElement
{
    /// <summary>Print data (Java <c>m_printRows</c>).</summary>
    private SerializableMatrix<List<object?>> m_printRows = new SerializableMatrixImpl<List<object?>>("PrintRows");

    /// <summary>
    /// Gets the drill-down value.
    /// </summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The query when found, otherwise <see langword="null"/>.</returns>
    public override MQuery? GetDrillDown(PointSpec relativePoint, int pageNo)
    {
        if (m_rowColDrillDown.Count == 0)
        {
            return null;
        }

        if (!GetBounds(pageNo).Contains(relativePoint))
        {
            return null;
        }

        int row = GetRow((int)relativePoint.Y, pageNo);
        if (row == -1)
        {
            return null;
        }

        int col = GetCol((int)relativePoint.X, pageNo);
        if (col == -1)
        {
            return null;
        }

        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Row=" + row + ", Col=" + col + ", PageNo=" + pageNo);
        }

        //
        NamePair? pp = m_rowColDrillDown.TryGetValue((row, col), out var drillDown) ? drillDown : null;
        if (pp is null)
        {
            return null;
        }

        string? columnName = MQuery.GetZoomColumnName(m_columnHeader[col].GetID());
        string? tableName = MQuery.GetZoomTableName(columnName);
        object? code = pp.GetID();
        if (pp is KeyNamePair keyNamePair)
        {
            code = keyNamePair.Key;
        }

        //
        var query = new MQuery(tableName);
        query.AddRestriction(columnName!, MQuery.EQUAL, code, null, pp.ToString());
        return query;
    }

    /// <summary>
    /// Gets the drill-across value.
    /// </summary>
    /// <param name="relativePoint">The relative point.</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The query when found, otherwise <see langword="null"/>.</returns>
    public override MQuery? GetDrillAcross(PointSpec relativePoint, int pageNo)
    {
        if (!GetBounds(pageNo).Contains(relativePoint))
        {
            return null;
        }

        int row = GetRow((int)relativePoint.Y, pageNo);
        if (row == -1)
        {
            return null;
        }

        if (CLogMgt.IsEnabled(LogLevel.Fine))
        {
            log.Fine("Row=" + row + ", PageNo=" + pageNo);
        }

        //
        if (m_pk[row] is null) //	FunctionRows
        {
            return null;
        }

        return MQuery.GetEqualQuery(m_pkColumnName!, m_pk[row]!.Key);
    }

    /// <summary>
    /// Gets the relative bounds of the element (the entire page, not just the used portion).
    /// </summary>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The bounds relative to the page.</returns>
    public RectangleSpec GetBounds(int pageNo)
    {
        int pageIndex = GetPageIndex(pageNo);
        int pageYindex = GetPageYIndex(pageIndex);
        if (pageYindex == 0)
        {
            return m_firstPage;
        }

        return m_nextPages;
    }

    /// <summary>Gets the row for a y position.</summary>
    /// <param name="yPos">The y position (page relative).</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The row index or <c>-1</c>.</returns>
    private int GetRow(int yPos, int pageNo)
    {
        int pageIndex = GetPageIndex(pageNo);
        int pageYindex = GetPageYIndex(pageIndex);
        //
        int curY = (pageYindex == 0 ? m_firstPage.Y : m_nextPages.Y) + m_headerHeight;
        if (yPos < curY)
        {
            return -1; //	above
        }

        //
        int firstRow = m_firstRowOnPage[pageYindex];
        int nextPageRow = m_data.GetRowCount(); //	no of rows
        if (pageYindex + 1 < m_firstRowOnPage.Count)
        {
            nextPageRow = m_firstRowOnPage[pageYindex + 1];
        }

        //
        for (int row = firstRow; row < nextPageRow; row++)
        {
            int rowHeight = (int)m_rowHeights[row]; //	includes 2*Gaps+Line
            if (yPos >= curY && yPos < curY + rowHeight)
            {
                return row;
            }

            curY += rowHeight;
        }

        //	below
        return -1;
    }

    /// <summary>Gets the column for an x position.</summary>
    /// <param name="xPos">The x position (page relative).</param>
    /// <param name="pageNo">The page number.</param>
    /// <returns>The column index or <c>-1</c>.</returns>
    private int GetCol(int xPos, int pageNo)
    {
        int pageIndex = GetPageIndex(pageNo);
        int pageXindex = GetPageXIndex(pageIndex);
        //
        int curX = pageXindex == 0 ? m_firstPage.X : m_nextPages.X;
        if (xPos < curX)
        {
            return -1; //	too left
        }

        int firstColumn = m_firstColumnOnPage[pageXindex];
        int nextPageColumn = m_columnHeader.Length; // no of cols
        if (pageXindex + 1 < m_firstColumnOnPage.Count)
        {
            nextPageColumn = m_firstColumnOnPage[pageXindex + 1];
        }

        //	fixed columns
        int regularColumnStart = firstColumn;
        for (int col = 0; col < m_repeatedColumns; col++)
        {
            int colWidth = (int)m_columnWidths[col]; //	includes 2*Gaps+Line
            if (xPos >= curX && xPos < curX + colWidth)
            {
                return col;
            }

            curX += colWidth;
            if (regularColumnStart == col)
            {
                regularColumnStart++;
            }
        }

        //	regular columns
        for (int col = regularColumnStart; col < nextPageColumn; col++)
        {
            int colWidth = (int)m_columnWidths[col]; //	includes 2*Gaps+Line
            if (xPos >= curX && xPos < curX + colWidth)
            {
                return col;
            }

            curX += colWidth;
        } //	for all columns

        //	too right
        return -1;
    }

    /// <summary>
    /// Paints/prints the table page.
    /// </summary>
    /// <param name="surface">The device surface (Java <c>Graphics2D</c>).</param>
    /// <param name="pageNo">The page number for multi-page support (<c>0</c> = header/footer).</param>
    /// <param name="pageStart">The top-left location of the page.</param>
    /// <param name="ctx">The context.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    public override void Paint(PrintSurface surface, int pageNo, PointSpec pageStart,
        IDictionary<string, object?> ctx, bool isView)
    {
        int pageIndex = GetPageIndex(pageNo);
        int pageXindex = GetPageXIndex(pageIndex);
        int pageYindex = GetPageYIndex(pageIndex);
        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Config))
        {
            log.Config("Page=" + pageNo + " [x=" + pageXindex + ", y=" + pageYindex + "]");
        }

        //
        int firstColumn = m_firstColumnOnPage[pageXindex];
        int nextPageColumn = m_columnHeader.Length; // no of cols
        if (pageXindex + 1 < m_firstColumnOnPage.Count)
        {
            nextPageColumn = m_firstColumnOnPage[pageXindex + 1];
        }

        //
        if (pageYindex >= m_firstRowOnPage.Count)
        {
            pageYindex = m_firstRowOnPage.Count - 1;
        }

        int firstRow = m_firstRowOnPage[pageYindex];
        int nextPageRow = m_data.GetRowCount(); //	no of rows
        if (pageYindex + 1 < m_firstRowOnPage.Count)
        {
            nextPageRow = m_firstRowOnPage[pageYindex + 1];
        }

        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Finest))
        {
            log.Finest("Col=" + firstColumn + "-" + (nextPageColumn - 1)
                       + ", Row=" + firstRow + "-" + (nextPageRow - 1));
        }

        //	Top Left
        int startX = (int)pageStart.X;
        int startY = (int)pageStart.Y;
        //	Table Start
        startX += pageIndex == 0 ? m_firstPage.X : m_nextPages.X;
        startY += pageIndex == 0 ? m_firstPage.Y : m_nextPages.Y;
        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Finest))
        {
            log.Finest("PageStart=" + pageStart + ", StartTable x=" + startX + ", y=" + startY);
        }

        //	paint first fixed columns
        bool firstColumnPrint = true;
        int regularColumnStart = firstColumn;
        for (int col = 0; col < m_repeatedColumns && col < m_columnWidths.Count; col++)
        {
            int colWidth = (int)m_columnWidths[col]; //	includes 2*Gaps+Line
            if (colWidth != 0)
            {
                PrintColumn(surface, col, startX, startY, firstColumnPrint, firstRow, nextPageRow, isView);
                startX += colWidth;
                firstColumnPrint = false;
            }

            if (regularColumnStart == col)
            {
                regularColumnStart++;
            }
        }

        //	paint columns
        for (int col = regularColumnStart; col < nextPageColumn; col++)
        {
            int colWidth = (int)m_columnWidths[col]; //	includes 2*Gaps+Line
            if (colWidth != 0)
            {
                PrintColumn(surface, col, startX, startY, firstColumnPrint, firstRow, nextPageRow, isView);
                startX += colWidth;
                firstColumnPrint = false;
            }
        } //	for all columns
    }

    /// <summary>Prints a non-zero-width column.</summary>
    /// <param name="surface">The device surface.</param>
    /// <param name="col">The column index.</param>
    /// <param name="origX">The start x.</param>
    /// <param name="origY">The start y.</param>
    /// <param name="leftVline">Whether to print the left vertical line (for the first column).</param>
    /// <param name="firstRow">The first row index.</param>
    /// <param name="nextPageRow">The row index of the next page.</param>
    /// <param name="isView">Whether this is the online view (ids are links).</param>
    private void PrintColumn(PrintSurface surface, int col,
        int origX, int origY, bool leftVline,
        int firstRow, int nextPageRow, bool isView)
    {
        int curX = origX;
        int curY = origY; //	start from top
        //
        float colWidth = m_columnWidths[col]; //	includes 2*Gaps+Line
        float netWidth = colWidth - (2 * H_GAP) - (float)m_tFormat.GetVLineStroke();
        if (leftVline)
        {
            netWidth -= (float)m_tFormat.GetVLineStroke();
        }

        float rowHeight = m_headerHeight;
        float netHeight = rowHeight - (4 * (float)m_tFormat.GetLineStroke()) + (2 * V_GAP);

        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Finer))
        {
            log.Finer("#" + col + " - x=" + curX + ", y=" + curY
                      + ", width=" + colWidth + "/" + netWidth + ", HeaderHeight=" + rowHeight + "/" + netHeight);
        }

        string? alignment = m_columnJustification[col];

        //	paint header	***************************************************
        if (leftVline) //	draw left | line
        {
            surface.SetPaint(m_tFormat.GetVLine_Color());
            surface.SetStroke(m_tFormat.GetVLine_Stroke());
            if ("Y".Equals(m_tFormat.IsPaintBoundaryLines)) //	 -> | (left)
            {
                surface.DrawLine(origX, (int)(origY + (float)m_tFormat.GetLineStroke()),
                    origX, (int)(origY + rowHeight - (4 * (float)m_tFormat.GetLineStroke())));
            }

            curX = (int)(curX + (float)m_tFormat.GetVLineStroke());
        }

        //	X - start line
        if ("Y".Equals(m_tFormat.IsPaintHeaderLines))
        {
            surface.SetPaint(m_tFormat.GetHeaderLine_Color());
            surface.SetStroke(m_tFormat.GetHeader_Stroke());
            surface.DrawLine(origX, origY, //	 -> - (top)
                (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), origY);
        }

        curY = (int)(curY + (2 * (float)m_tFormat.GetLineStroke())); //	thick
        //	Background
        Rgb bg = GetBackground(HEADER_ROW, col);
        if (bg != Rgb.White)
        {
            surface.SetPaint(bg);
            surface.FillRect(curX,
                (int)(curY - (float)m_tFormat.GetLineStroke()),
                (int)(colWidth - (float)m_tFormat.GetVLineStroke()),
                (int)(rowHeight - (4 * (float)m_tFormat.GetLineStroke())));
        }

        int tempCurY = curY;
        curX += H_GAP; //	upper left gap
        curY += V_GAP;
        //	Header
        float usedHeight = 0;

        // Calculate column header height - teo_sarca [ 1673429 ]
        string headerString = m_columnHeader[col].ToString()!;
        if (headerString.Length == 0)
        {
            headerString = " ";
        }

        //if (m_columnHeader[col].toString().length() > 0)
        {
            //
            bool fastDraw = LayoutEngine.s_FASTDRAW;
            if (fastDraw && !isView && !global::Compiere.Util.Util.Is8Bit(headerString))
            {
                fastDraw = false;
            }

            int position = 0;
            while (position < headerString.Length) //	print header
            {
                LineLayout layout = NextLayout(headerString, ref position, netWidth + 2, GetFont(HEADER_ROW, col));
                if (headerString.Length != position)
                {
                    fastDraw = false;
                }

                //float lineHeight = layout.getAscent() + layout.getDescent() + layout.getLeading();

                if (MPrintFormatItem.FIELDALIGNMENTTYPE_Block.Equals(alignment))
                {
                    layout = layout.GetJustifiedLayout(netWidth + 2);
                    fastDraw = false;
                }

                curY = (int)(curY + layout.GetAscent());
                float penX = curX;
                bool isLeftToRight = layout.IsLeftToRight();
                if (MPrintFormatItem.FIELDALIGNMENTTYPE_Center.Equals(alignment))
                {
                    penX += (netWidth - layout.GetAdvance()) / 2;
                }
                else if ((MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight.Equals(alignment) && isLeftToRight)
                         || (MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft.Equals(alignment) && !isLeftToRight))
                {
                    penX += netWidth - layout.GetAdvance();
                }

                //
                if (fastDraw)
                { //	Bug - set Font/Color explicitly
                    surface.SetFont(GetFont(HEADER_ROW, col));
                    surface.SetColor(GetColor(HEADER_ROW, col));
                    surface.DrawString(headerString, penX, curY);
                }
                else
                {
                    surface.SetFont(GetFont(HEADER_ROW, col));
                    surface.SetPaint(GetColor(HEADER_ROW, col));
                    layout.Draw(surface, penX, curY); //	-> text
                }

                curY = (int)(curY + layout.GetDescent() + layout.GetLeading());
                usedHeight += layout.GetAscent() + layout.GetDescent();

                if (!m_multiLineHeader) //	one line only
                {
                    break;
                }
            }
        }

        curX = (int)(curX + netWidth + H_GAP);
        curY = tempCurY + (int)(rowHeight - (4 * (float)m_tFormat.GetLineStroke()));
        //	Y end line
        surface.SetPaint(m_tFormat.GetVLine_Color());
        surface.SetStroke(m_tFormat.GetVLine_Stroke());
        if ("Y".Equals(m_tFormat.IsPaintVLines)) //	 -> | (right)
        {
            surface.DrawLine(curX, (int)(origY + (float)m_tFormat.GetLineStroke()),
                curX, (int)(origY + rowHeight - (4 * (float)m_tFormat.GetLineStroke())));
        }

        curX = (int)(curX + (float)m_tFormat.GetVLineStroke());
        //	X end line
        if ("Y".Equals(m_tFormat.IsPaintHeaderLines))
        {
            surface.SetPaint(m_tFormat.GetHeaderLine_Color());
            surface.SetStroke(m_tFormat.GetHeader_Stroke());
            surface.DrawLine(origX, curY, //	 -> - (button)
                (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
        }

        curY = (int)(curY + (2 * (float)m_tFormat.GetLineStroke())); //	thick

        //	paint Data		***************************************************
        for (int row = firstRow; row < nextPageRow; row++)
        {
            rowHeight = (int)m_rowHeights[row]; //	includes 2*Gaps+Line
            netHeight = rowHeight - (2 * V_GAP) - (float)m_tFormat.GetLineStroke();
            int rowYstart = curY;

            curX = origX;
            if (leftVline) //	draw left | line
            {
                surface.SetPaint(m_tFormat.GetVLine_Color());
                surface.SetStroke(m_tFormat.GetVLine_Stroke());
                if ("Y".Equals(m_tFormat.IsPaintBoundaryLines))
                {
                    surface.DrawLine(curX, rowYstart, //	 -> | (left)
                        curX, (int)(rowYstart + rowHeight - (float)m_tFormat.GetLineStroke()));
                }

                curX = (int)(curX + (float)m_tFormat.GetVLineStroke());
            }

            //	Background
            bg = GetBackground(row, col);
            if (bg != Rgb.White)
            {
                surface.SetPaint(bg);
                surface.FillRect(curX, curY,
                    (int)(colWidth - (float)m_tFormat.GetVLineStroke()),
                    (int)(rowHeight - (float)m_tFormat.GetLineStroke()));
            }

            // over line
            MReportLine? rLine = GetReportLine(row, col);
            if (rLine is not null)
            {
                if (rLine.GetOverline() > 0)
                {
                    surface.SetPaint(m_tFormat.GetHeaderLine_Color());
                    surface.SetStroke(rLine.GetOverlineStroke(m_tFormat.GetVLineStroke()));
                    surface.DrawLine(curX, curY, //	 -> - (top)
                        (int)(curX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                    curY = (int)(curY + (float)m_tFormat.GetVLineStroke());
                }

                if (rLine.GetOverline() > 1)
                {
                    curY += V_GAP;
                    surface.SetPaint(m_tFormat.GetHeaderLine_Color());
                    surface.SetStroke(rLine.GetOverlineStroke(m_tFormat.GetVLineStroke()));
                    surface.DrawLine(curX, (int)(curY + (float)m_tFormat.GetVLineStroke()),
                        (int)(curX + colWidth - (float)m_tFormat.GetVLineStroke()),
                        (int)(curY + (float)m_tFormat.GetVLineStroke()));
                    curY = (int)(curY + (float)m_tFormat.GetVLineStroke());
                }
            }

            curX += H_GAP; //	upper left gap
            curY += V_GAP;

            //	actual data
            object?[] printItems = GetPrintItems(row, col);

            float penY = curY;

            // suppress repeated values
            bool suppress = false;
            if (m_colSuppressRepeats[col] == true && row > 0 && row != firstRow)
            {
                object?[] lastItems = [];
                lastItems = GetPrintItems(row - 1, col);
                if (lastItems.SequenceEqual(printItems))
                {
                    suppress = true;
                }
            }

            if (!suppress)
            {
                for (int index = 0; index < printItems.Length; index++)
                {
                    if (printItems[index] is null)
                    {
                        //	nothing to print
                    }
                    else if (printItems[index] is ImageElement imageElement)
                    {
                        PrintImage? imageToDraw = imageElement.GetImage();
                        if (imageToDraw is not null) // teo_sarca [ 1674706 ]
                        {
                            // Draw image using the scale factor - teo_sarca, [ 1673548 ] Image is not scaled in a report table cell
                            double scale = imageElement.GetScaleFactor();
                            if (scale != 1.0)
                            {
                                //	Java builds an AffineTransform (translate then scale); the metric surface folds it
                                //	into origin + uniform scale.
                                surface.DrawImage(imageToDraw, curX, penY, (float)scale);
                            }
                            else
                            {
                                surface.DrawImage(imageToDraw, curX, (int)penY);
                            }
                        }
                    }
                    else if (printItems[index] is BarcodeElement barcodeElement)
                    {
                        //	Substitution for the barbecue branch: there is no Barcode/BufferedImage raster layer in this
                        //	port, so the element draws itself at the cell origin (it applies its own scale factor).
                        barcodeElement.Draw(surface, curX, (int)penY);
                    }
                    else if (printItems[index] is BoxElement box)
                    {
                        box.Draw(surface, curX, (int)penY);
                    }
                    else if (printItems[index] is bool booleanValue)
                    {
                        int penX = curX + (int)((netWidth - LayoutEngine.IMAGE_SIZE.Width) / 2); //	center
                        //	Java draws IMAGE_TRUE/IMAGE_FALSE here; both are always null in this port, so the same
                        //	10x10 box glyph is drawn (see DrawCheckBox).
                        DrawCheckBox(surface, penX, (int)penY, booleanValue);
                        penY += LayoutEngine.IMAGE_SIZE.Height;
                    }
                    else if (printItems[index] is HTMLRenderer renderer)
                    {
                        RectangleSpec allocation = new((int)colWidth, (int)netHeight);
                        //	log.finest( "printColumn HTML - " + allocation);
                        surface.Translate(curX, penY);
                        renderer.Paint(surface, allocation);
                        surface.Translate(-curX, -penY);
                        penY += allocation.Height;
                    }
                    else
                    {
                        string str = printItems[index]!.ToString()!;
                        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Fine))
                        {
                            log.Fine("row=" + row + ",col=" + col + " - " + str
                                     + " 8Bit=" + global::Compiere.Util.Util.Is8Bit(str));
                        }

                        if (str.Length > 0)
                        {
                            usedHeight = 0;
                            string[] lines = SplitOnNewline(str);
                            for (int lineNo = 0; lineNo < lines.Length; lineNo++)
                            {
                                string aStr = lines[lineNo];
                                if (aStr.Length == 0)
                                {
                                    aStr = " ";
                                }

                                FontSpec font = GetFont(row, col);
                                bool isLink = isView && printItems[index] is NamePair;
                                bool fastDraw = LayoutEngine.s_FASTDRAW;
                                if (fastDraw && !isView && !global::Compiere.Util.Util.Is8Bit(lines[lineNo]))
                                {
                                    fastDraw = false;
                                }

                                int position = 0;
                                while (position < aStr.Length) //	print element
                                {
                                    LineLayout layout = NextLayout(aStr, ref position, netWidth + 2, font);
                                    if (aStr.Length != position)
                                    {
                                        fastDraw = false;
                                    }

                                    float lineHeight = layout.GetAscent() + layout.GetDescent()
                                                       + layout.GetLeading();
                                    if ((m_columnMaxHeight[col] <= 0
                                         || (usedHeight + lineHeight) <= m_columnMaxHeight[col])
                                        && (usedHeight + lineHeight) <= netHeight)
                                    {
                                        if (MPrintFormatItem.FIELDALIGNMENTTYPE_Block.Equals(alignment)
                                            && position < aStr.Length)
                                        {
                                            layout = layout.GetJustifiedLayout(netWidth + 2);
                                            fastDraw = false;
                                        }

                                        penY += layout.GetAscent();
                                        float penX = curX;
                                        bool isLeftToRight = layout.IsLeftToRight();
                                        if (MPrintFormatItem.FIELDALIGNMENTTYPE_Center.Equals(alignment))
                                        {
                                            penX += (netWidth - layout.GetAdvance()) / 2;
                                        }
                                        else if ((MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight.Equals(
                                                      alignment) && isLeftToRight)
                                                 || (MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft.Equals(
                                                         alignment) && !isLeftToRight))
                                        {
                                            penX += netWidth - layout.GetAdvance();
                                        }

                                        //
                                        if (fastDraw)
                                        { //	Bug - set Font/Color explicitly
                                            surface.SetFont(GetFont(row, col));
                                            if (isLink) //	ID
                                            {
                                                surface.SetColor(LINK_COLOR);
                                                //	TextAttribute.UNDERLINE
                                            }
                                            else
                                            {
                                                surface.SetColor(GetColor(row, col));
                                            }

                                            surface.DrawString(aStr, penX, penY);
                                        }
                                        else
                                        {
                                            surface.SetFont(GetFont(row, col));
                                            surface.SetPaint(isLink ? LINK_COLOR : GetColor(row, col));
                                            layout.Draw(surface, penX, penY); //	-> text
                                        }

                                        if (DEBUG_PRINT && CLogMgt.IsEnabled(LogLevel.Fine))
                                        {
                                            log.Fine("row=" + row + ",col=" + col + " - " + str
                                                     + " - x=" + penX + ",y=" + penY);
                                        }

                                        penY += layout.GetDescent() + layout.GetLeading();
                                        usedHeight += lineHeight;
                                        //
                                        if (m_columnMaxHeight[col] == -1) //	FirstLineOnly
                                        {
                                            break;
                                        }
                                    }
                                } //	print element
                            } //	for all lines
                        } //	length > 0
                    } //	non boolean
                } //	for all print items
            } // not suppressed

            curY = (int)(rowYstart + netHeight + (2 * V_GAP));
            curX = (int)(curX + netWidth + H_GAP);
            //	Y end line
            surface.SetPaint(m_tFormat.GetVLine_Color());
            surface.SetStroke(m_tFormat.GetVLine_Stroke());
            if ("Y".Equals(m_tFormat.IsPaintVLines))
            {
                surface.DrawLine(curX, rowYstart, //	 -> | (right)
                    curX, (int)(rowYstart + rowHeight - (float)m_tFormat.GetLineStroke()));
            }

            curX = (int)(curX + (float)m_tFormat.GetVLineStroke());

            //  X end line
            if (rLine is not null && rLine.GetUnderline() > 0)
            {
                if (rLine.GetUnderline() > 1)
                {
                    curY = (int)(curY - (V_GAP + (float)m_tFormat.GetVLineStroke()));
                    surface.SetPaint(m_tFormat.GetHeaderLine_Color());
                    surface.SetStroke(rLine.GetUnderlineStroke(m_tFormat.GetVLineStroke()));
                    surface.DrawLine(origX, curY, //	 -> - (bottom)
                        (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                    curY = (int)(curY + (float)m_tFormat.GetVLineStroke()); //jobrian
                    curY += V_GAP;
                }

                if (rLine.GetUnderline() > 0)
                {
                    surface.SetPaint(m_tFormat.GetHeaderLine_Color());
                    surface.SetStroke(rLine.GetUnderlineStroke(m_tFormat.GetVLineStroke()));
                    surface.DrawLine(origX, curY, //	 -> - (bottom)
                        (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                    //	curY += m_tFormat.getVLineStroke().floatValue();  //jobrian
                }
            }

            //placeholder to substitute comment above - jobrian
            //but this has another side effect - this overlaps with the footer
            //turned OFF for the time being as this place is quite hard to track
            //curY += m_tFormat.getVLineStroke().floatValue();

            if (row == m_data.GetRowCount() - 1) //  last Line
            {
                /**
                 * Bug fix - Bottom line was always displayed whether or not header lines was set to be visible
                 * @author ashley
                 */
                if ("Y".Equals(m_tFormat.IsPaintHeaderLines))
                {
                    surface.SetPaint(m_tFormat.GetHeaderLine_Color());
                    surface.SetStroke(m_tFormat.GetHeader_Stroke());
                    surface.DrawLine(origX, curY, //   -> - (last line)
                        (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                    curY = (int)(curY + (2 * (float)m_tFormat.GetLineStroke())); //  thick
                }
                else
                {
                    curY = (int)(curY + (float)m_tFormat.GetLineStroke());
                }
            }
            else
            {
                //  next line is a function column -> underline this
                bool nextIsFunction = m_functionRows.Contains(row + 1);
                if (nextIsFunction && m_functionRows.Contains(row))
                {
                    nextIsFunction = false; //  this is a function line too
                }

                if (nextIsFunction
                    || (m_finReportSumRows.Contains(row + 1) && GetReportLine(row + 1, col) is not null))
                {
                    surface.SetPaint(m_tFormat.GetFunctFG_Color());
                    surface.SetStroke(m_tFormat.GetHLine_Stroke());
                    surface.DrawLine(origX, curY, //   -> - (bottom)
                        (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                }
                else if ("Y".Equals(m_tFormat.IsPaintHLines))
                {
                    surface.SetPaint(m_tFormat.GetHLine_Color());
                    surface.SetStroke(m_tFormat.GetHLine_Stroke());
                    surface.DrawLine(origX, curY, //   -> - (bottom)
                        (int)(origX + colWidth - (float)m_tFormat.GetVLineStroke()), curY);
                }

                curY = (int)(curY + (float)m_tFormat.GetLineStroke());
            }
        } // for all rows
    }

    /// <summary>Adds additional lines to a row/col.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The col.</param>
    /// <param name="data">The data.</param>
    private void AddPrintLines(int row, int col, object? data)
    {
        while (m_printRows.GetRowCount() <= row)
        {
            m_printRows.AddRow(null!);
        }

        m_printRows.SetRowIndex(row);
        List<List<object?>>? columns = m_printRows.GetRowData();
        if (columns is null)
        {
            columns = new List<List<object?>>(m_columnHeader.Length);
        }

        while (columns.Count <= col)
        {
            columns.Add(null!);
        }

        //
        List<object?>? coordinate = columns[col];
        if (coordinate is null)
        {
            coordinate = [];
        }

        coordinate.Add(data);
        //
        columns[col] = coordinate;
        m_printRows.SetRowData(columns);
        if (CLogMgt.IsEnabled(LogLevel.Finest))
        {
            log.Finest("row=" + row + ", col=" + col
                       + " - Rows=" + m_printRows.GetRowCount() + ", Cols=" + columns.Count
                       + " - " + data);
        }
    }

    /*private void insertRow (int currentRow)
    {
    }	//	inserRow*/

    /// <summary>Gets the print data including additional lines.</summary>
    /// <param name="row">The row.</param>
    /// <param name="col">The col.</param>
    /// <returns>A non-null array of print objects (may be empty).</returns>
    private object?[] GetPrintItems(int row, int col)
    {
        List<List<object?>>? columns = null;
        if (m_printRows.GetRowCount() > row)
        {
            m_printRows.SetRowIndex(row);
            columns = m_printRows.GetRowData();
        }

        if (columns is null)
        {
            return [];
        }

        List<object?>? coordinate = null;
        if (columns.Count > col)
        {
            coordinate = columns[col];
        }

        if (coordinate is null)
        {
            return [];
        }

        //
        return coordinate.ToArray();
    }
}

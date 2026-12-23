using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Print.Layout;

/// <summary>
/// Adempiere Print Engine.
/// All coordinates are relative to the Page.
/// The Language setting is maintained in the format.
/// Port of <c>org.compiere.print.layout.LayoutEngine</c> (2,117 Java lines).
/// </summary>
/// <remarks>
/// Java implements <c>java.awt.print.Pageable</c>, <c>java.awt.print.Printable</c> and <c>javax.print.Doc</c>. None of
/// those interfaces exists in this port, so the class declares none, but the members that carry real behaviour are
/// kept with Java-faithful names.
/// <para>Type substitutions (defined once by the element classes in this same namespace, see
/// <see cref="PrintElement"/> and <see cref="Dimension2DImpl"/>):</para>
/// <list type="bullet">
/// <item><c>java.awt.Point2D.Double</c>/<c>java.awt.Point</c> → <see cref="PointSpec"/>;
/// <c>java.awt.Rectangle</c> → <see cref="RectangleSpec"/>; <c>java.awt.Dimension</c> → <see cref="DimensionSpec"/>;
/// <c>java.awt.Image</c> → <see cref="PrintImage"/>; <c>java.awt.Graphics2D</c> → <see cref="PrintSurface"/>;
/// <c>java.awt.Color</c>/<c>java.awt.Paint</c> → <see cref="Rgb"/>; <c>java.awt.Font</c> → <see cref="FontSpec"/>;
/// <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object.</item>
/// <item>The <c>java.awt.print</c>/<c>javax.print</c> device layer is not ported: <c>PageFormat</c>, <c>PrinterJob</c>,
/// <c>DocFlavor</c>, <c>DocAttributeSet</c>, <c>Printable</c>, <c>Pageable</c>, <c>Doc</c>, <c>Reader</c>,
/// <c>InputStream</c> and <c>IOException</c> have no counterpart. Consequently the Java members
/// <c>pageSetupDialog(PrinterJob)</c>, <c>setPageFormat(PageFormat)</c>, <c>getPageFormat()</c>,
/// <c>getPageFormat(int)</c>, <c>getPrintable(int)</c>, <c>getDocFlavor()</c>, <c>getPrintData()</c>,
/// <c>getAttributes()</c>, <c>getReaderForText()</c> and <c>getStreamForBytes()</c> are omitted (they are pure device
/// plumbing; the Java bodies either return <c>null</c>/<c>this</c> or delegate to the AWT print job). The one real
/// member of the trio, <c>print(Graphics, PageFormat, int)</c>, is provided as
/// <see cref="Print(PrintSurface, int)"/> — the <c>PageFormat</c> argument is documented as ignored by the Java method
/// itself, and the <c>PrinterException</c> clause/return contract is kept through
/// <see cref="NO_SUCH_PAGE"/>/<see cref="PAGE_EXISTS"/>.</item>
/// <item><c>java.awt.Toolkit.getImage(...)</c> in the static initialiser is not portable: the <c>true10.gif</c>/
/// <c>false10.gif</c> class resources are not part of the port. <see cref="IMAGE_TRUE"/>/<see cref="IMAGE_FALSE"/>
/// are therefore exposed as <see cref="PrintImage"/> handles that stay <see langword="null"/> (documented gap; the
/// element classes render the Y/N state as text/metrics instead of a glyph). <see cref="IMAGE_SIZE"/> keeps the Java
/// <c>new Dimension(10, 10)</c> metric.</item>
/// <item><c>Env.setContext(Properties, String, String)</c> and <c>Env.getHeader(Properties, int)</c> are not ported in
/// <see cref="Env"/>; <see cref="SetContext"/> and <see cref="GetHeader"/> reproduce their exact bodies locally
/// (<c>GetHeader</c> without the <c>[CConnection]</c> suffix, because <c>CConnection</c> is not ported).</item>
/// <item><c>ArchiveEngine.isValid(this)</c> in <see cref="GetPageable"/> is omitted: the port's
/// <see cref="ArchiveEngine"/> documents <c>isValid</c> as unported (it needs <c>ITextDocument</c>). The page-count
/// half of the condition is kept.</item>
/// <item>The page background image block of <see cref="Layout"/> is omitted: it needs
/// <c>MPrintTableFormat.getImage()</c>/<c>getImageWaterMark()</c>, which the port's
/// <see cref="MPrintTableFormat"/> documents as omitted (AWT image build from an attachment/BLOB). Pages are therefore
/// given a <see langword="null"/> background, exactly what Java passes when <c>getImage()</c> yields nothing.</item>
/// <item><c>MPrintFormatItem.isDisplayed(PrintData)</c> is documented as unported in <see cref="MPrintFormatItem"/>.
/// <see cref="IsDisplayed"/> reproduces the Java body (DisplayLogic through <see cref="Evaluator"/>) locally, so the
/// display-logic behaviour is preserved.</item>
/// <item><c>Adempiere.ADEMPIERE_R</c> (<c>org.compiere.Adempiere</c> is not ported) →
/// <see cref="ADEMPIERE_R"/> with the Java value. <c>MPrintFormatItem.BARCODETYPE_QuickResponseCode</c> is not emitted
/// by the port's generator → <see cref="BARCODETYPE_QuickResponseCode"/> with the Java value <c>"QRC"</c>.
/// <c>MPrintTableFormat.isMultiLineHeader()</c> → the generated <c>IsMultiLineHeader</c> property.</item>
/// </list>
/// <para>Two access contracts with the element classes are assumed and documented here: <see cref="TableElement"/>
/// exposes <c>GetPageIndex/GetPageXIndex/GetPageXCount/GetPageYIndex/GetPageYCount</c> at least as
/// <c>internal</c> (Java has them <c>protected</c>, which is package-visible there), and <see cref="HeaderFooter"/>
/// exposes <c>Paint(PrintSurface, RectangleSpec, bool isView)</c>. Java's element methods <c>setLocation(Point2D)</c>,
/// <c>layout(float,float,boolean,String)</c> etc. are called through their ported PascalCase names.</para>
/// </remarks>
public partial class LayoutEngine
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(LayoutEngine));

    /// <summary>Existing Layout (Java <c>m_hasLayout</c>).</summary>
    private bool m_hasLayout;

    /// <summary>The Format (Java <c>m_format</c>).</summary>
    private MPrintFormat? m_format;

    /// <summary>Print Context (Java <c>m_printCtx</c>).</summary>
    private IDictionary<string, object?>? m_printCtx;

    /// <summary>The Data (Java <c>m_data</c>).</summary>
    private PrintData? m_data;

    /// <summary>The Query / parameter (Java <c>m_query</c>).</summary>
    private MQuery? m_query;

    /// <summary>Default Color (Java <c>m_printColor</c>).</summary>
    private MPrintColor? m_printColor;

    /// <summary>Default Font (Java <c>m_printFont</c>).</summary>
    private MPrintFont? m_printFont;

    /// <summary>Printed Column Count (Java <c>m_columnCount</c>).</summary>
    private int m_columnCount = -1;

    /// <summary>Transaction name (Java <c>m_TrxName</c>).</summary>
    private string? m_TrxName;

    /// <summary>PrintInfo (Java <c>m_PrintInfo</c>).</summary>
    private PrintInfo? m_PrintInfo;

    /// <summary>Paper - default: standard portrait (Java <c>m_paper</c>).</summary>
    private CPaper? m_paper;

    /// <summary>Header Area Height (1/4") (Java <c>m_headerHeight</c>).</summary>
    private int m_headerHeight = 18;        //	1/4" => 72/4

    /// <summary>Footer Area Height (1/4") (Java <c>m_footerHeight</c>).</summary>
    private int m_footerHeight = 18;

    /// <summary>Current Page Number (Java <c>m_pageNo</c>).</summary>
    private int m_pageNo;

    /// <summary>Current Page (Java <c>m_currPage</c>).</summary>
    private Page? m_currPage;

    /// <summary>Pages (Java <c>m_pages</c>).</summary>
    private readonly List<Page> m_pages = [];

    /// <summary>Header&amp;Footer for all pages (Java <c>m_headerFooter</c>).</summary>
    private HeaderFooter? m_headerFooter;

    /// <summary>Header Coordinates (Java <c>m_header</c>; <c>new Rectangle()</c> is <c>default</c>).</summary>
    private RectangleSpec m_header;

    /// <summary>Content Coordinates (Java <c>m_content</c>).</summary>
    private RectangleSpec m_content;

    /// <summary>Footer Coordinates (Java <c>m_footer</c>).</summary>
    private RectangleSpec m_footer;

    /// <summary>Temporary NL Position (Java <c>m_tempNLPositon</c>; the Java typo is preserved).</summary>
    private int m_tempNLPositon;

    /// <summary>Header Area (Java <c>AREA_HEADER</c>).</summary>
    public const int AREA_HEADER = 0;

    /// <summary>Content Area (Java <c>AREA_CONTENT</c>).</summary>
    public const int AREA_CONTENT = 1;

    /// <summary>Footer Area (Java <c>AREA_FOOTER</c>).</summary>
    public const int AREA_FOOTER = 2;

    /// <summary>Area Pointer (Java <c>m_area</c>).</summary>
    private int m_area = AREA_CONTENT;

    /// <summary>Current Position in 1/72 inch (Java <c>m_position</c>).</summary>
    private readonly PointSpec[] m_position = [new PointSpec(0, 0), new PointSpec(0, 0), new PointSpec(0, 0)];

    /// <summary>Max Height Since New Line (Java <c>m_maxHeightSinceNewLine</c>).</summary>
    private float[] m_maxHeightSinceNewLine = [0f, 0f, 0f];

    /// <summary>Primary Table Element for Page XY Info (Java <c>m_tableElement</c>).</summary>
    private TableElement? m_tableElement;

    /// <summary>Last Height by area (Java <c>m_lastHeight</c>).</summary>
    private readonly float[] m_lastHeight = [0f, 0f, 0f];

    /// <summary>Last Width by area (Java <c>m_lastWidth</c>).</summary>
    private readonly float[] m_lastWidth = [0f, 0f, 0f];

    /// <summary>
    /// Draw using attributed String vs. Text Layout where possible (Java <c>s_FASTDRAW</c>).
    /// The port keeps the flag because the element classes read it to select their text measurement path.
    /// </summary>
    public static bool s_FASTDRAW = true;

    /// <summary>Print Copy - print interface (Java <c>m_isCopy</c>).</summary>
    private bool m_isCopy;

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int windowNo = -1;

    /// <summary>
    /// True Image (Java <c>IMAGE_TRUE</c>).
    /// Documented gap: the Java GIF class resource cannot be loaded in this port, so the handle stays
    /// <see langword="null"/> (see the class remarks).
    /// </summary>
    public static PrintImage? IMAGE_TRUE = null;

    /// <summary>
    /// False Image (Java <c>IMAGE_FALSE</c>).
    /// Documented gap: the Java GIF class resource cannot be loaded in this port, so the handle stays
    /// <see langword="null"/> (see the class remarks).
    /// </summary>
    public static PrintImage? IMAGE_FALSE = null;

    /// <summary>Image Size (Java <c>new Dimension(10,10)</c>).</summary>
    public static DimensionSpec IMAGE_SIZE = new(10, 10);

    /// <summary>The per-column "suppress repeats" flags of the last layout (Java <c>colSuppressRepeats</c>).</summary>
    public bool?[]? colSuppressRepeats;

    /// <summary>
    /// The Java value of <c>org.compiere.Adempiere.ADEMPIERE_R</c>; the Java class itself is not ported.
    /// </summary>
    private const string ADEMPIERE_R = "Powered by ADempiere ERP\u00AE";

    /// <summary>
    /// The Java value of <c>MPrintFormatItem.BARCODETYPE_QuickResponseCode</c>; the port's generated
    /// <see cref="MPrintFormatItem"/> does not emit reference-list constants.
    /// </summary>
    private const string BARCODETYPE_QuickResponseCode = "QRC";

    /// <summary>The Java value of <c>java.awt.print.Printable.PAGE_EXISTS</c>.</summary>
    public const int PAGE_EXISTS = 0;

    /// <summary>The Java value of <c>java.awt.print.Printable.NO_SUCH_PAGE</c>.</summary>
    public const int NO_SUCH_PAGE = 1;

    /*************************************************************************/

    /// <summary>
    /// Detail Constructor.
    /// </summary>
    /// <param name="format">Print Format.</param>
    /// <param name="data">Print Data.</param>
    /// <param name="query">query for parameter info.</param>
    /// <param name="info">print info.</param>
    public LayoutEngine(MPrintFormat format, PrintData? data, MQuery? query, PrintInfo info)
        : this(format, data, query, info, null)
    {
    }   //	LayoutEngine

    /// <summary>
    /// Detail Constructor.
    /// </summary>
    /// <param name="format">Print Format.</param>
    /// <param name="data">Print Data.</param>
    /// <param name="query">query for parameter info.</param>
    /// <param name="info">print info.</param>
    /// <param name="trxName">transaction name.</param>
    public LayoutEngine(MPrintFormat format, PrintData? data, MQuery? query, PrintInfo info, string? trxName)
    {
        m_TrxName = trxName;
        Log.Info(format + " - " + data + " - " + query);
        //	s_FASTDRAW = MClient.get(format.getCtx()).isUseBetaFunctions();
        //
        SetPrintFormat(format, false);
        SetPrintData(data, query, false);
        SetPrintInfo(info);
        Layout();
    }   //	LayoutEngine

    /**************************************************************************
     * 	Set Print Format.
     *  Optionally re-calculate layout.
     *  @param doLayout if layout exists, redo it
     * 	@param format print Format
     * 	@param doLayout whether to re-calculate the layout
     *************************************************************************/

    /// <summary>
    /// Set Print Format.
    /// Optionally re-calculate layout.
    /// </summary>
    /// <param name="format">print Format.</param>
    /// <param name="doLayout">if layout exists, redo it.</param>
    public void SetPrintFormat(MPrintFormat format, bool doLayout)
    {
        m_format = format;
        //	Initial & Default Settings
        var printCtx = new Dictionary<string, object?>(format.GetCtx());
        m_printCtx = printCtx;

        //	Set Paper
        var tempHasLayout = m_hasLayout;
        m_hasLayout = false;    //	do not start re-calculation
        var mPaper = MPrintPaper.Get(format.AD_PrintPaper_ID);
        if ("Y".Equals(format.IsStandardHeaderFooter))
        {
            SetPaper(mPaper.GetCPaper());
        }
        else
        {
            SetPaper(mPaper.GetCPaper(), format.HeaderMargin, format.FooterMargin);
        }

        m_hasLayout = tempHasLayout;
        //
        m_printColor = MPrintColor.Get(printCtx, format.AD_PrintColor_ID);
        m_printFont = MPrintFont.Get(format.AD_PrintFont_ID);

        //	Print Context
        SetContext(printCtx, Page.CONTEXT_REPORTNAME,
            format.Get_Translation(MPrintFormat.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx())));
        SetContext(printCtx, Page.CONTEXT_HEADER, GetHeader(printCtx, 0));
        SetContext(printCtx, Env.LANGUAGE, format.GetLanguage().GetAD_Language());

        if (m_hasLayout && doLayout)
        {
            Layout();           //	re-calculate
        }
    }   //	setPrintFormat

    /// <summary>
    /// Set PrintData.
    /// Optionally re-calculate layout.
    /// </summary>
    /// <param name="data">data.</param>
    /// <param name="query">query for parameter.</param>
    /// <param name="doLayout">if layout exists, redo it.</param>
    public void SetPrintData(PrintData? data, MQuery? query, bool doLayout)
    {
        m_data = data;
        m_query = query;
        if (m_hasLayout && doLayout)
        {
            Layout();           //	re-calculate
        }
    }   //	setPrintData

    /// <summary>
    /// Set PrintData with a transaction name.
    /// Optionally re-calculate layout.
    /// </summary>
    /// <param name="data">data.</param>
    /// <param name="query">query for parameter.</param>
    /// <param name="doLayout">if layout exists, redo it.</param>
    /// <param name="trxName">transaction name.</param>
    public void SetPrintData(PrintData? data, MQuery? query, bool doLayout, string? trxName)
    {
        m_data = data;
        m_query = query;
        m_TrxName = trxName;
        if (m_hasLayout && doLayout)
        {
            Layout();           //	re-calculate
        }
    }   //	setPrintData

    /**************************************************************************
     * 	Set Paper
     *************************************************************************/

    /// <summary>
    /// Set Paper.
    /// </summary>
    /// <param name="paper">Paper.</param>
    public void SetPaper(CPaper paper) => SetPaper(paper, m_headerHeight, m_footerHeight);   //	setPaper

    /// <summary>
    /// Set Paper.
    /// Optionally re-calculate layout.
    /// </summary>
    /// <param name="paper">Paper.</param>
    /// <param name="headerHeight">header height.</param>
    /// <param name="footerHeight">footer height.</param>
    public void SetPaper(CPaper paper, int headerHeight, int footerHeight)
    {
        if (paper is null)
        {
            return;
        }

        //
        var paperChange = headerHeight != m_headerHeight || footerHeight != m_footerHeight;
        if (!paperChange)
        {
            paperChange = !paper.Equals(m_paper);
        }

        //
        Log.Fine(paper + " - Header=" + headerHeight + ", Footer=" + footerHeight);
        m_paper = paper;
        m_headerHeight = headerHeight;
        m_footerHeight = footerHeight;
        CalculatePageSize();
        //
        if (m_hasLayout && paperChange)
        {
            Layout();           //	re-calculate
        }
    }   //	setPaper

    /// <summary>
    /// Calculate Page size based on Paper and header/footerHeight.
    /// <code>
    /// Paper: 8.5x11.0" Portrait x=32.0,y=32.0 w=548.0,h=728.0
    /// +------------------------ Paper   612x792
    /// |    non-imageable space          32x32
    /// |  +--------------------- Header = printable area start
    /// |  | headerHeight=32      =>  [x=32,y=32,width=548,height=32]
    /// |  +--------------------- Content
    /// |  |                      =>  [x=32,y=64,width=548,height=664]
    /// |  |
    /// |  |
    /// |  +--------------------- Footer
    /// |  | footerHeight=32      =>  [x=32,y=728,width=548,height=32]
    /// |  +--------------------- Footer end = printable area end
    /// |   non-imageable space
    /// +------------------------
    /// </code>
    /// </summary>
    private void CalculatePageSize()
    {
        //	Java dereferences the paper here (NullPointerException when no paper was set); the engine always sets one
        //	in its constructors before this runs.
        var paper = m_paper!;
        var x = (int)paper.GetImageableX(true);
        var w = (int)paper.GetImageableWidth(true);
        //
        var y = (int)paper.GetImageableY(true);
        var h = (int)paper.GetImageableHeight(true);

        var height = m_headerHeight;
        m_header = new RectangleSpec(x, y, w, height);
        //
        y += height;
        height = h - m_headerHeight - m_footerHeight;
        m_content = new RectangleSpec(x, y, w, height);
        //
        y += height;
        height = m_footerHeight;
        m_footer = new RectangleSpec(x, y, w, height);

        Log.Fine("Paper=" + paper + ",HeaderHeight=" + m_headerHeight + ",FooterHeight=" + m_footerHeight
                 + " => Header=" + m_header + ",Contents=" + m_content + ",Footer=" + m_footer);
    }   //	calculatePageSize

    /// <summary>
    /// Set Paper.
    /// </summary>
    /// <returns>Paper.</returns>
    public CPaper? GetPaper() => m_paper;   //	getPaper

    /**************************************************************************
     * 	Create Layout
     *************************************************************************/

    /// <summary>
    /// Create Layout.
    /// </summary>
    private void Layout()
    {
        var format = m_format!;
        //	Header/Footer
        m_headerFooter = new HeaderFooter(m_printCtx!);
        if (!"Y".Equals(format.IsForm) && "Y".Equals(format.IsStandardHeaderFooter))
        {
            CreateStandardHeaderFooter();
        }

        //
        m_pageNo = 0;
        m_pages.Clear();
        m_tableElement = null;
        NewPage(true, false);   //	initialize
        //
        if ("Y".Equals(format.IsForm))
        {
            LayoutForm(false);
        }
        else
        {
            if (!"Y".Equals(format.IsStandardHeaderFooter))
            {
                LayoutForm(true);
            }

            //	Parameter
            PrintElement? element;
            if ("Y".Equals(format.IsPrintParameters))
            {
                element = LayoutParameter();

                if (element is not null)
                {
                    m_currPage!.AddElement(element);
                    element.SetLocation(m_position[AREA_CONTENT]);
                    m_position[AREA_CONTENT].Y += element.GetHeight() + 5;  //	GAP
                }

                // Process Instance Log (if any):
                element = LayoutPInstanceLogs();
                if (element is not null)
                {
                    m_currPage!.AddElement(element);
                    element.SetLocation(m_position[AREA_CONTENT]);
                    m_position[AREA_CONTENT].Y += element.GetHeight() + 5;  //	GAP
                }
            }

            //	Table
            if (m_data is not null)
            {
                element = LayoutTable(format, m_data, 0);
                element.SetLocation(new PointSpec(m_content.X, m_content.Y));
                for (var p = 1; p <= element.GetPageCount(); p++)
                {
                    if (p != 1)
                    {
                        NewPage(true, false);
                    }

                    m_currPage!.AddElement(element);
                }
            }
        }

        //
        var pageInfo = m_pages.Count.ToString(CultureInfo.InvariantCulture) + GetPageInfo(m_pages.Count);
        SetContext(m_printCtx, Page.CONTEXT_PAGECOUNT, pageInfo);
        var now = DateTime.Now;
        SetContext(m_printCtx, Page.CONTEXT_DATE,
            DisplayType.GetDateFormat(DisplayType.Date, format.GetLanguage()).Format(now));
        SetContext(m_printCtx, Page.CONTEXT_TIME,
            DisplayType.GetDateFormat(DisplayType.DateTime, format.GetLanguage()).Format(now));

        //
        //	Java resolves the page background image from MPrintTableFormat.getImage()/getImageWaterMark() here.
        //	Both are documented-omitted in the port's MPrintTableFormat (AWT image build), so the background stays
        //	null, which is also what Java passes when the table format yields no image.

        //	Update Page Info
        var pages = m_pages.Count;
        for (var i = 0; i < pages; i++)
        {
            var page = m_pages[i];
            var pageNo = page.GetPageNo();
            pageInfo = pageNo.ToString(CultureInfo.InvariantCulture) + GetPageInfo(pageNo);
            page.SetPageInfo(pageInfo);
            page.SetPageCount(pages);
            page.SetBackgroundImage(null);
        }

        m_hasLayout = true;
    }   //	layout

    /***************************************************************************
     * 	Get PrintLayout (Report) Context
     *************************************************************************/

    /// <summary>
    /// Get PrintLayout (Report) Context.
    /// </summary>
    /// <returns>context (Java returns the field, <see langword="null"/> before <see cref="SetPrintFormat"/>).</returns>
    public IDictionary<string, object?>? GetCtx() => m_printCtx;   //	getCtx

    /// <summary>
    /// Get the number of printed Columns.
    /// </summary>
    /// <returns>no of printed columns.</returns>
    public int GetColumnCount() => m_columnCount;   //	getColumnCount

    /// <summary>
    /// Set the current Print Area.
    /// </summary>
    /// <param name="area">see AREA_* constants.</param>
    protected void SetArea(int area)
    {
        if (m_area == area)
        {
            return;
        }

        if (area < 0 || area > 2)
        {
            //	Java throws ArrayIndexOutOfBoundsException for an invalid area.
            throw new ArgumentOutOfRangeException(nameof(area), area, "Area");
        }

        m_area = area;
    }   //	setArea

    /// <summary>
    /// Get the current Print Area.
    /// </summary>
    /// <returns>area see AREA_* constants.</returns>
    public int GetArea() => m_area;   //	getArea

    /// <summary>
    /// Return bounds of current Area.
    /// </summary>
    /// <returns>rectangle with bounds.</returns>
    public RectangleSpec GetAreaBounds()
    {
        var part = m_content;
        if (m_area == AREA_HEADER)
        {
            part = m_header;
        }
        else if (m_area == AREA_FOOTER)
        {
            part = m_footer;
        }

        //
        return part;
    }   //	getAreaBounds

    /**************************************************************************
     * 	Create New Page, set position to top content
     *************************************************************************/

    /// <summary>
    /// Create New Page, set position to top content.
    /// </summary>
    /// <param name="force">if false will check if nothing printed so far.</param>
    /// <param name="preserveXPos">preserve X Position of content area.</param>
    /// <returns>new page no.</returns>
    protected int NewPage(bool force, bool preserveXPos)
    {
        //	We are on a new page
        if (!force
            && m_position[AREA_CONTENT].GetX() == m_content.X
            && m_position[AREA_CONTENT].GetY() == m_content.Y)
        {
            Log.Fine("skipped");
            return m_pageNo;
        }

        m_pageNo++;
        m_currPage = new Page(m_printCtx!, m_pageNo);
        m_pages.Add(m_currPage);
        //
        m_position[AREA_HEADER].SetLocation(m_header.X, m_header.Y);
        if (preserveXPos)
        {
            m_position[AREA_CONTENT].SetLocation(m_position[AREA_CONTENT].X, m_content.Y);
        }
        else
        {
            m_position[AREA_CONTENT].SetLocation(m_content.X, m_content.Y);
        }

        m_position[AREA_FOOTER].SetLocation(m_footer.X, m_footer.Y);
        m_maxHeightSinceNewLine = [0f, 0f, 0f];
        Log.Finer("Page=" + m_pageNo);
        return m_pageNo;
    }   //	newPage

    /// <summary>
    /// Move to New Line (may cause new page).
    /// </summary>
    protected void NewLine()
    {
        var part = m_content;
        if (m_area == AREA_HEADER)
        {
            part = m_header;
        }
        else if (m_area == AREA_FOOTER)
        {
            part = m_footer;
        }

        //	Temporary NL Position
        var xPos = part.X;
        if (m_tempNLPositon != 0)
        {
            xPos = m_tempNLPositon;
        }

        if (IsYspaceFor(m_maxHeightSinceNewLine[m_area]))
        {
            m_position[m_area].SetLocation(xPos, m_position[m_area].Y + m_maxHeightSinceNewLine[m_area]);
            Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                       + m_position[m_area].Y);
        }
        else if (m_area == AREA_CONTENT)
        {
            Log.Finest("Not enough Y space "
                       + m_lastHeight[m_area] + " - remaining " + GetYspace() + " - Area=" + m_area);
            NewPage(true, false);
            Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                       + m_position[m_area].Y);
        }
        else    //	footer/header
        {
            m_position[m_area].SetLocation(part.X, m_position[m_area].Y + m_maxHeightSinceNewLine[m_area]);
            Log.Log(LogLevel.Severe, "Outside of Area(" + m_area + "): " + m_position[m_area]);
        }

        m_maxHeightSinceNewLine[m_area] = 0f;
    }   //	newLine

    /// <summary>
    /// Get current Page Number (not zero based).
    /// </summary>
    /// <returns>Page No.</returns>
    public int GetPageNo() => m_pageNo;   //	getPageNo

    /// <summary>
    /// Get Page No.
    /// </summary>
    /// <param name="pageNo">page number (NOT zero based).</param>
    /// <returns>Page, or <see langword="null"/> when the page does not exist.</returns>
    public Page? GetPage(int pageNo)
    {
        if (pageNo <= 0 || pageNo > m_pages.Count)
        {
            Log.Log(LogLevel.Severe, "No page #" + pageNo);
            return null;
        }

        var retValue = m_pages[pageNo - 1];
        return retValue;
    }   //	getPage

    /// <summary>
    /// Get Pages.
    /// </summary>
    /// <returns>Pages in ArrayList.</returns>
    public List<Page> GetPages() => m_pages;   //	getPages

    /// <summary>
    /// Get Header &amp; Footer info.
    /// </summary>
    /// <returns>Header&amp;Footer.</returns>
    public HeaderFooter? GetHeaderFooter() => m_headerFooter;   //	getPages

    /// <summary>
    /// Set Current page to Page No.
    /// </summary>
    /// <param name="pageNo">page number (NOT zero based).</param>
    protected void SetPage(int pageNo)
    {
        if (pageNo <= 0 || pageNo > m_pages.Count)
        {
            Log.Log(LogLevel.Severe, "No page #" + pageNo);
            return;
        }

        var retValue = m_pages[pageNo - 1];
        m_currPage = retValue;
    }   //	setPage

    /// <summary>
    /// Get Page Info for Multi-Page tables.
    /// </summary>
    /// <param name="pageNo">page.</param>
    /// <returns>info e.g. (1,1).</returns>
    public string GetPageInfo(int pageNo)
    {
        if (m_tableElement is null || m_tableElement.GetPageXCount() == 1)
        {
            return "";
        }

        var pi = m_tableElement.GetPageIndex(pageNo);
        var sb = new StringBuilder("(");
        sb.Append(m_tableElement.GetPageYIndex(pi) + 1).Append(',')
            .Append(m_tableElement.GetPageXIndex(pi) + 1).Append(')');
        return sb.ToString();
    }   //	getPageInfo

    /// <summary>
    /// Get Max Page Info for Multi-Page tables.
    /// </summary>
    /// <returns>info e.g. (3,2).</returns>
    public string GetPageInfoMax()
    {
        if (m_tableElement is null || m_tableElement.GetPageXCount() == 1)
        {
            return "";
        }

        var sb = new StringBuilder("(");
        sb.Append(m_tableElement.GetPageYCount()).Append(',')
            .Append(m_tableElement.GetPageXCount()).Append(')');
        return sb.ToString();
    }   //	getPageInfoMax

    /// <summary>
    /// Get Format Model.
    /// </summary>
    /// <returns>model.</returns>
    public MPrintFormat? GetFormat() => m_format;   //	getFormat

    /// <summary>
    /// Get Print Interface (Pageable, Printable, Doc).
    /// </summary>
    /// <param name="isCopy">true if it is a document copy.</param>
    /// <returns>this if nothing to print.</returns>
    public LayoutEngine? GetPageable(bool isCopy)
    {
        SetCopy(isCopy);
        if (GetNumberOfPages() == 0)
            //	|| !ArchiveEngine.isValid(this)  -- unported, see the class remarks
        {
            Log.Warning("Nothing to print - " + ToString());
            return null;
        }

        return this;
    }   //	getPageable

    /**************************************************************************
     * 	Set Position on current page (no check)
     *************************************************************************/

    /// <summary>
    /// Set Position on current page (no check).
    /// </summary>
    /// <param name="p">point relative in area.</param>
    protected void SetRelativePosition(PointSpec? p)
    {
        if (p is null)
        {
            return;
        }

        var part = m_content;
        if (m_area == AREA_HEADER)
        {
            part = m_header;
        }
        else if (m_area == AREA_FOOTER)
        {
            part = m_footer;
        }

        m_position[m_area].SetLocation(part.X + p.X, part.Y + p.Y);
        Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                   + m_position[m_area].Y);
    }   //	setPosition

    /// <summary>
    /// Set Position on current page (no check).
    /// </summary>
    /// <param name="x">x position in 1/72 inch.</param>
    /// <param name="y">y position in 1/72 inch.</param>
    protected void SetRelativePosition(float x, float y) => SetRelativePosition(new PointSpec(x, y));   //	setPosition

    /// <summary>
    /// Get the current position on current page.
    /// </summary>
    /// <returns>current position.</returns>
    public PointSpec GetPosition() => m_position[m_area];   //	getPosition

    /// <summary>
    /// Set X Position on current page.
    /// </summary>
    /// <param name="x">x position in 1/72 inch.</param>
    protected void SetX(float x)
    {
        m_position[m_area].X = x;
        Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                   + m_position[m_area].Y);
    }   //	setX

    /// <summary>
    /// Add to X Position on current page.
    /// </summary>
    /// <param name="xOffset">add offset to x position in 1/72 inch.</param>
    protected void AddX(float xOffset)
    {
        if (xOffset == 0f)
        {
            return;
        }

        m_position[m_area].X += xOffset;
        Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                   + m_position[m_area].Y);
    }   //	addX

    /// <summary>
    /// Get X Position on current page.
    /// </summary>
    /// <returns>x position in 1/72 inch.</returns>
    public float GetX() => (float)m_position[m_area].X;   //	getX

    /// <summary>
    /// Set Y Position on current page.
    /// </summary>
    /// <param name="y">y position in 1/72 inch.</param>
    protected void SetY(int y)
    {
        m_position[m_area].Y = y;
        Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                   + m_position[m_area].Y);
    }   //	setY

    /// <summary>
    /// Add to Y Position - may cause New Page.
    /// </summary>
    /// <param name="yOffset">add offset to y position in 1/72 inch.</param>
    protected void AddY(int yOffset)
    {
        if (yOffset == 0f)
        {
            return;
        }

        if (IsYspaceFor(yOffset))
        {
            m_position[m_area].Y += yOffset;
            Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                       + m_position[m_area].Y);
        }
        else if (m_area == AREA_CONTENT)
        {
            Log.Finest("Not enough Y space "
                       + m_lastHeight[m_area] + " - remaining " + GetYspace() + " - Area=" + m_area);
            NewPage(true, true);
            Log.Finest("Page=" + m_pageNo + " [" + m_area + "] " + m_position[m_area].X + "/"
                       + m_position[m_area].Y);
        }
        else
        {
            m_position[m_area].Y += yOffset;
            Log.Log(LogLevel.Severe, "Outside of Area: " + m_position[m_area]);
        }
    }   //	addY

    /// <summary>
    /// Get Y Position on current page.
    /// </summary>
    /// <returns>y position in 1/72 inch.</returns>
    public float GetY() => (float)m_position[m_area].Y;   //	getY

    /**************************************************************************
     * 	Return remaining X dimension space _ on current page in Area
     *************************************************************************/

    /// <summary>
    /// Return remaining X dimension space on current page in Area.
    /// </summary>
    /// <returns>space in 1/72 inch remaining in line.</returns>
    public float GetXspace()
    {
        var part = m_content;
        if (m_area == AREA_HEADER)
        {
            part = m_header;
        }
        else if (m_area == AREA_FOOTER)
        {
            part = m_footer;
        }

        //
        return (float)(part.X + part.Width - m_position[m_area].X);
    }   //	getXspace

    /// <summary>
    /// Remaining Space is OK for Width in Area.
    /// </summary>
    /// <param name="width">width.</param>
    /// <returns>true if width fits in area.</returns>
    public bool IsXspaceFor(float width) => (GetXspace() - width) >= 0f;   //	isXspaceFor

    /// <summary>
    /// Return remaining Y dimension space on current page in Area.
    /// </summary>
    /// <returns>space in 1/72 inch remaining on page.</returns>
    public float GetYspace()
    {
        var part = m_content;
        if (m_area == AREA_HEADER)
        {
            part = m_header;
        }
        else if (m_area == AREA_FOOTER)
        {
            part = m_footer;
        }

        //
        return (float)(part.Y + part.Height - m_position[m_area].Y);
    }   //	getYspace

    /// <summary>
    /// Remaining Space is OK for Height in Area.
    /// </summary>
    /// <param name="height">height.</param>
    /// <returns>true if height fits in area.</returns>
    public bool IsYspaceFor(float height) => (GetYspace() - height) >= 0f;   //	isYspaceFor

    /**************************************************************************
     *	Create Standard Header/Footer
     * <code>
     *  title           C        Page x of x
     *  Copyright      who         date&amp;time
     * </code>
     *************************************************************************/

    /// <summary>
    /// Create Standard Header/Footer.
    /// </summary>
    private void CreateStandardHeaderFooter()
    {
        var headerFooter = m_headerFooter!;
        var ci = MClientInfo.Get(Env.GetCtx());
        //	Java's generated getLogoReport_ID() reads the column as an int; the port's generated model types the
        //	Image column as byte[], so the id is read through the column index instead.
        var logoReportId = ci.Get_ValueAsInt(ci.GetColumnIndex(X_AD_ClientInfo.COLUMNNAME_LogoReport_ID));
        PrintElement element;
        if (logoReportId > 0)
        {
            element = new ImageElement(logoReportId, false);
            element.Layout(48, 15, false, MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft);
            element.SetLocation(new PointSpec(m_header.X, m_header.Y));
            headerFooter.AddElement(element);
        }

        //
        var tf = GetTableFormat();
        var font = tf.GetPageHeader_Font();
        var color = tf.GetPageHeaderFG_Color();
        //
        element = new StringElement("@*ReportName@", font, color, null, true);
        element.Layout(m_header.Width, 0, true, MPrintFormatItem.FIELDALIGNMENTTYPE_Center);
        element.SetLocation(new PointSpec(m_header.X, m_header.Y));
        headerFooter.AddElement(element);
        //
        element = new StringElement("@Page@ @*Page@ @of@ @*PageCount@", font, color, null, true);
        element.Layout(m_header.Width, 0, true, MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight);
        element.SetLocation(new PointSpec(m_header.X, m_header.Y));
        headerFooter.AddElement(element);

        //	Footer
        font = tf.GetPageFooter_Font();
        color = tf.GetPageFooterFG_Color();
        //
        element = new StringElement(ADEMPIERE_R, font, color, null, true);
        //	You can use the following to customize reports for your product name:
        //	element = new StringElement(Adempiere.NAME, font, color, null, true);
        element.Layout(m_footer.Width, 0, true, MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft);
        var ft = new PointSpec(m_footer.X, m_footer.Y);
        ft.Y += m_footer.Height - element.GetHeight() - 2;  //	2pt above min
        element.SetLocation(ft);
        headerFooter.AddElement(element);
        //
        element = new StringElement("@*Header@", font, color, null, true);
        element.Layout(m_footer.Width, 0, true, MPrintFormatItem.FIELDALIGNMENTTYPE_Center);
        element.SetLocation(ft);
        headerFooter.AddElement(element);
        //
        element = new StringElement("@*CurrentDateTime@", font, color, null, true);
        element.Layout(m_footer.Width, 0, true, MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight);
        element.SetLocation(ft);
        headerFooter.AddElement(element);
    }   //	createStandardHeaderFooter

    /// <summary>
    /// The format's table format.
    /// </summary>
    /// <returns>the table format.</returns>
    /// <remarks>
    /// Java's <c>MPrintFormat.getTableFormat()</c> has no null return in practice (the class would throw on the next
    /// line); the port's cache lookup is annotated nullable, so the null-forgiving operator keeps the Java contract
    /// that the caller may dereference the result.
    /// </remarks>
    private MPrintTableFormat GetTableFormat() => m_format!.GetTableFormat()!;

    /**************************************************************************
     * 	Helper reproductions of the unported Env methods
     *************************************************************************/

    /// <summary>
    /// Set a context value (Java <c>Env.setContext(Properties, String, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="context">context key.</param>
    /// <param name="value">context value; empty removes the key, exactly as Java does.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(context);
        }
        else
        {
            ctx[context] = value;
        }
    }   //	setContext

    /// <summary>
    /// Get the header info (Java <c>Env.getHeader(Properties, int)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <returns>header info.</returns>
    /// <remarks>
    /// The Java body ends with <c>" [" + CConnection.get().toString() + "]"</c>; <c>CConnection</c> is not ported, so
    /// the connection suffix is omitted. Everything else (window, user, role, client, organization) is identical.
    /// </remarks>
    private static string GetHeader(IDictionary<string, object?> ctx, int windowNo)
    {
        var sb = new StringBuilder();
        if (windowNo > 0)
        {
            sb.Append(Env.GetContext(ctx, windowNo, "WindowName", false)).Append("  ");
            var documentNo = Env.GetContext(ctx, windowNo, "DocumentNo", false);
            var value = Env.GetContext(ctx, windowNo, "Value", false);
            var name = Env.GetContext(ctx, windowNo, "Name", false);
            if (!"".Equals(documentNo))
            {
                sb.Append(documentNo).Append("  ");
            }

            if (!"".Equals(value))
            {
                sb.Append(value).Append("  ");
            }

            if (!"".Equals(name))
            {
                sb.Append(name).Append("  ");
            }
        }

        sb.Append(Env.GetContext(ctx, "#AD_User_Name")).Append(" (")
            .Append(Env.GetContext(ctx, "#AD_Role_Name")).Append(") @ ")
            .Append(Env.GetContext(ctx, "#AD_Client_Name")).Append('.')
            .Append(Env.GetContext(ctx, "#AD_Org_Name"));

        return sb.ToString();
    }   //	getHeader

    /**************************************************************************
     * 	Print interface
     *************************************************************************/

    /// <summary>
    /// Get number of pages (Pageable Interface).
    /// </summary>
    /// <returns>number of pages.</returns>
    public int GetNumberOfPages() => m_pages.Count;   //	getNumberOfPages

    /// <summary>
    /// Print a page (Printable Interface).
    /// </summary>
    /// <param name="graphics">graphics surface.</param>
    /// <param name="pageIndex">page index.</param>
    /// <returns>PageExists/NoSuchPage.</returns>
    /// <remarks>
    /// Substitution for <c>print(Graphics, PageFormat, int)</c>: the <c>PageFormat</c> argument is ignored by the Java
    /// body ("page format (ignored)"), so it is dropped here, and the <c>PrinterException</c> clause has no counterpart
    /// because the port's surface cannot throw it.
    /// </remarks>
    public int Print(PrintSurface graphics, int pageIndex)
    {
        if (!HavePage(pageIndex))
        {
            return NO_SUCH_PAGE;
        }

        //
        var paper = m_paper!;
        var r = new RectangleSpec(0, 0, (int)paper.GetWidth(true), (int)paper.GetHeight(true));
        var page = GetPage(pageIndex + 1);
        if (page is null)
        {
            return NO_SUCH_PAGE;
        }

        //
        //	log.fine("#" + m_id, "PageIndex=" + pageIndex + ", Copy=" + m_isCopy);
        page.Paint(graphics, r, false, m_isCopy);   //	sets context
        //	Java calls getHeaderFooter().paint(Graphics2D, Rectangle, boolean); the port's HeaderFooter takes the
        //	PrintSurface/RectangleSpec substitutes (see the class remarks).
        GetHeaderFooter()!.Paint(graphics, r, false);
        //
        return PAGE_EXISTS;
    }   //	print

    /// <summary>
    /// Do we have the page.
    /// </summary>
    /// <param name="pageIndex">page index.</param>
    /// <returns>true if page exists.</returns>
    private bool HavePage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= GetNumberOfPages())
        {
            return false;
        }

        return true;
    }   //	havePage

    /// <summary>
    /// Print Copy.
    /// </summary>
    /// <returns>true if copy.</returns>
    public bool IsCopy() => m_isCopy;   //	isCopy

    /// <summary>
    /// Set Copy.
    /// </summary>
    /// <param name="isCopy">if true document is a copy.</param>
    public void SetCopy(bool isCopy) => m_isCopy = isCopy;   //	setCopy

    /// <summary>
    /// Set the print info.
    /// </summary>
    /// <param name="info">print info.</param>
    public void SetPrintInfo(PrintInfo info) => m_PrintInfo = info;

    /// <summary>
    /// Get the print info.
    /// </summary>
    /// <returns>PrintInfo.</returns>
    public PrintInfo? GetPrintInfo() => m_PrintInfo;

    /// <summary>
    /// Sets the window number used for included formats.
    /// </summary>
    /// <param name="windowNo">window number.</param>
    public void SetWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>
    /// Get the "suppress repeats" flags of a format's printed items (Java <c>getColSuppressRepeats</c>).
    /// </summary>
    /// <param name="format">print format.</param>
    /// <returns>the per-column flags.</returns>
    public static bool?[] GetColSuppressRepeats(MPrintFormat format)
    {
        var list = new List<bool?>();
        for (var c = 0; c < format.GetItemCount(); c++)
        {
            var item = format.GetItem(c);
            if ("Y".Equals(item.IsPrinted))
            {
                list.Add("Y".Equals(item.IsSuppressRepeats));
            }
        }

        return list.ToArray();
    }
}   //	LayoutEngine

/// <summary>
/// Adempiere Print Engine — element layout half.
/// Port of <c>org.compiere.print.layout.LayoutEngine</c>: <c>layoutForm</c>, <c>includeFormat</c>, the
/// <c>create*Element</c> factories, <c>layoutTable</c>, <c>layoutParameter</c> and <c>layoutPInstanceLogs</c>.
/// </summary>
/// <remarks>
/// See <see cref="LayoutEngine"/> for the class-wide substitutions. The Java <c>HTMLElement.isHTML(String)</c>/
/// <c>new HTMLElement(String)</c> branch of <see cref="CreateFieldElement"/> is preserved against the ported
/// <see cref="HTMLElement"/> (rich-text content is laid out by <see cref="HTMLRenderer"/>).
/// <para><c>MPrintFormatItem.isDisplayed(PrintData)</c> is documented as unported in <see cref="MPrintFormatItem"/>;
/// <see cref="IsDisplayed"/> reproduces the Java body (DisplayLogic evaluated over the print data) locally.</para>
/// </remarks>
public partial class LayoutEngine
{
    /// <summary>
    /// Layout Form.
    /// For every Row, loop through the Format and calculate element size and position.
    /// </summary>
    /// <param name="headerFooterOnly">if true only the header/footer items of the first row are laid out.</param>
    private void LayoutForm(bool headerFooterOnly)
    {
        //	log.info("layoutForm");
        m_columnCount = 0;
        var data = m_data;
        if (data is null)
        {
            return;
        }

        var format = m_format!;
        //	for every row
        for (var row = 0; row < data.GetRowCount(); row++)
        {
            Log.Info("Row=" + row);
            data.SetRowIndex(row);
            var somethingPrinted = true;    //	prevent NL of nothing printed and supress null
            //	for every item
            for (var i = 0; i < format.GetItemCount(); i++)
            {
                if (headerFooterOnly && row > 0)
                {
                    break;
                }

                var item = format.GetItem(i);
                //	log.fine("layoutForm - Row=" + row + " - #" + i + " - " + item);
                if (!"Y".Equals(item.IsPrinted))
                {
                    continue;
                }

                //	log.fine("layoutForm - Row=" + row + " - #" + i + " - " + item);
                m_columnCount++;
                //	Read Header/Footer just once
                if (row > 0 && (item.IsHeader() || item.IsFooter()))
                {
                    continue;
                }

                //	Position
                if (item.IsHeader())            //	Area
                {
                    SetArea(AREA_HEADER);
                }
                else if (item.IsFooter())
                {
                    SetArea(AREA_FOOTER);
                }
                else if (!headerFooterOnly)
                {
                    SetArea(AREA_CONTENT);
                }
                else
                {
                    continue;
                }

                //
                if ("Y".Equals(item.IsSetNLPosition) && "Y".Equals(item.IsRelativePosition))
                {
                    m_tempNLPositon = 0;
                }

                //	New Page/Line
                if ("Y".Equals(item.IsNextLine) && somethingPrinted)     //	new line
                {
                    NewLine();
                    somethingPrinted = false;
                }
                else
                {
                    AddX(m_lastWidth[m_area]);
                }

                if ("Y".Equals(item.IsNextPage))            //	item.isPageBreak()			//	new page
                {
                    NewPage(false, false);
                }

                //	Relative Position space
                if ("Y".Equals(item.IsRelativePosition))
                {
                    AddX(item.XSpace);
                    AddY(item.YSpace);
                }
                else    //	Absolute relative position
                {
                    SetRelativePosition(item.XPosition, item.YPosition);
                }

                //	Temporary NL Position when absolute positioned
                if ("Y".Equals(item.IsSetNLPosition) && !"Y".Equals(item.IsRelativePosition))
                {
                    m_tempNLPositon = (int)GetPosition().GetX();
                }

                //	line alignment
                var alignment = item.FieldAlignmentType;
                var maxWidth = item.MaxWidth;
                var lineAligned = false;
                if ("Y".Equals(item.IsRelativePosition))
                {
                    if (item.IsLineAlignLeading())
                    {
                        alignment = MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft;
                        maxWidth = GetAreaBounds().Width;
                        lineAligned = true;
                    }
                    else if (item.IsLineAlignCenter())
                    {
                        alignment = MPrintFormatItem.FIELDALIGNMENTTYPE_Center;
                        maxWidth = GetAreaBounds().Width;
                        lineAligned = true;
                    }
                    else if (item.IsLineAlignTrailing())
                    {
                        alignment = MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight;
                        maxWidth = GetAreaBounds().Width;
                        lineAligned = true;
                    }
                }

                //	Type
                PrintElement? element = null;
                if (!IsDisplayed(item, data))
                {
                    ;
                }
                else if (item.IsTypePrintFormat())      //** included PrintFormat
                {
                    element = IncludeFormat(item, data);
                }
                else if (item.IsBarcode())
                {
                    element = CreateBarcodeElement(item, data);
                    if (element is not null)
                    {
                        element.Layout(maxWidth, item.MaxHeight, false, alignment);
                    }
                }
                else if (item.IsTypeImage())        //**	Image
                {
                    if ("Y".Equals(item.IsImageField))
                    {
                        element = CreateImageElement(item, data);
                    }
                    else if ("Y".Equals(item.ImageIsAttached))
                    {
                        element = ImageElement.Get(item.GetID());
                    }
                    else
                    {
                        element = ImageElement.Get(item.ImageURL);
                    }

                    if (element is not null)
                    {
                        element.Layout(maxWidth, item.MaxHeight, false, alignment);
                    }
                }
                else if (item.IsTypeField())        //**	Field
                {
                    if (maxWidth == 0 && item.IsFieldAlignBlock())
                    {
                        maxWidth = GetAreaBounds().Width;
                    }

                    element = CreateFieldElement(item, maxWidth, alignment, "Y".Equals(format.IsForm));
                }
                else if (item.IsTypeBox())          //**	Line/Box
                {
                    if ("Y".Equals(format.IsForm))
                    {
                        element = CreateBoxElement(item);
                    }

                    // Auto detect width - teo_sarca, BF [ 1825876 ]
                    if (element is not null && maxWidth == 0)
                    {
                        maxWidth = GetAreaBounds().Width;
                        element.SetMaxWidth(maxWidth);
                    }
                }
                else    //	(item.isTypeText())		//**	Text
                {
                    if (maxWidth == 0 && item.IsFieldAlignBlock())
                    {
                        maxWidth = GetAreaBounds().Width;
                    }

                    element = CreateStringElement(item.GetPrintName(format.GetLanguage()),
                        item.AD_PrintColor_ID, item.AD_PrintFont_ID,
                        maxWidth, item.MaxHeight, "Y".Equals(item.IsHeightOneLine), alignment, true);
                }

                //	Printed - set last width/height
                if (element is not null)
                {
                    somethingPrinted = true;
                    if (!lineAligned)
                    {
                        m_lastWidth[m_area] = element.GetWidth();
                    }

                    m_lastHeight[m_area] = element.GetHeight();
                }
                else
                {
                    somethingPrinted = false;
                    m_lastWidth[m_area] = 0f;
                    m_lastHeight[m_area] = 0f;
                    // Carlos Ruiz - globalqss - 20060826
                    // Fix problem when the element is not printed but X Space was previously added
                    if ("Y".Equals(item.IsRelativePosition))
                    {
                        AddX(-item.XSpace);
                        AddY(-item.YSpace);
                    }

                    // end globalqss
                }

                //	Does it fit?
                if ("Y".Equals(item.IsRelativePosition) && !lineAligned)
                {
                    if (!IsXspaceFor(m_lastWidth[m_area]))
                    {
                        Log.Finest("Not enough X space for "
                                   + m_lastWidth[m_area] + " - remaining " + GetXspace() + " - Area=" + m_area);
                        NewLine();
                    }

                    if (m_area == AREA_CONTENT && !IsYspaceFor(m_lastHeight[m_area]))
                    {
                        Log.Finest("Not enough Y space "
                                   + m_lastHeight[m_area] + " - remaining " + GetYspace() + " - Area=" + m_area);
                        NewPage(true, true);
                    }
                }

                //	We know Position and Size
                if (element is not null)
                {
                    element.SetLocation(m_position[m_area]);
                }

                //	Add to Area
                if (m_area == AREA_CONTENT)
                {
                    m_currPage!.AddElement(element);
                }
                else
                {
                    m_headerFooter!.AddElement(element);
                }

                //
                if (m_lastHeight[m_area] > m_maxHeightSinceNewLine[m_area])
                {
                    m_maxHeightSinceNewLine[m_area] = m_lastHeight[m_area];
                }

                // Reset maxHeightSinceNewLine if we have an absolute position - teo_sarca BF [ 1807917 ]
                if (!"Y".Equals(item.IsRelativePosition))
                {
                    m_maxHeightSinceNewLine[m_area] = m_lastHeight[m_area];
                }
            }   //	for every item
        }   //	for every row
    }   //	layoutForm

    /// <summary>
    /// Include Table Format.
    /// </summary>
    /// <param name="item">print format item.</param>
    /// <param name="data">print data.</param>
    /// <returns>Print Element, or <see langword="null"/> when the child format/data cannot be resolved.</returns>
    private PrintElement? IncludeFormat(MPrintFormatItem item, PrintData data)
    {
        NewLine();
        PrintElement? element;
        //
        var formatChild = MPrintFormat.Get(GetCtx()!, item.AD_PrintFormatChild_ID, false);
        var formatParent = m_format;
        if (formatParent is not null)
        {
            var language = formatParent.GetLanguage();
            if (language is not null && formatChild is not null)
            {
                formatChild.SetLanguage(language);
                if (formatParent.IsTranslationView())
                {
                    formatChild.SetTranslationLanguage(language);
                }
            }
        }

        if (formatChild is null)
        {
            //	Java dereferences formatChild unconditionally (NullPointerException); the port reports the missing
            //	child format and stops, which is the documented NPE substitute.
            Log.Log(LogLevel.Severe, "No child format - AD_PrintFormatChild_ID=" + item.AD_PrintFormatChild_ID
                                     + " - " + item);
            return null;
        }

        var adColumnId = item.AD_Column_ID;
        Log.Info(formatChild + " - Item=" + item.Name + " (" + adColumnId + ")");
        //
        var obj = data.GetNode((int?)adColumnId);
        //	Object obj = data.getNode(item.getColumnName());	//	slower
        if (obj is null)
        {
            data.DumpHeader();
            data.DumpCurrentRow();
            Log.Log(LogLevel.Severe, "No Node - AD_Column_ID="
                                     + adColumnId + " - " + item + " - " + data);
            return null;
        }

        var dataElement = (PrintDataElement)obj;
        var query = new MQuery(formatChild.AD_Table_ID);
        if (DisplayType.IsID(dataElement.GetDisplayType()))
        {
            var recordString = dataElement.GetValueKey();
            try
            {
                if (string.IsNullOrEmpty(recordString))
                {
                    data.DumpHeader();
                    data.DumpCurrentRow();
                    Log.Log(LogLevel.Severe, "No Record Key - " + dataElement
                                             + " - AD_Column_ID=" + adColumnId + " - " + item);
                    return null;
                }

                var recordId = int.Parse(recordString, CultureInfo.InvariantCulture);
                query.AddRestriction(item.GetColumnName()!, MQuery.EQUAL, recordId);
            }
            catch (Exception e)
            {
                data.DumpCurrentRow();
                Log.Log(LogLevel.Severe, "Invalid Record Key - " + recordString
                                         + " (" + e.Message
                                         + ") - AD_Column_ID=" + adColumnId + " - " + item);
                return null;
            }
        }

        if (DisplayType.IsText(dataElement.GetDisplayType()))
        {
            string? key;
            if (dataElement.IsPKey())
            {
                key = dataElement.GetValueKey();
            }
            else
            {
                key = (string?)dataElement.GetValue();
            }

            query.AddRestriction(item.GetColumnName()!, MQuery.EQUAL, key);
        }

        formatChild.SetTranslationViewQuery(query);
        query.SetWindowNo(windowNo);
        Log.Fine(query.ToString());
        //
        var de = new DataEngine(formatChild.GetLanguage(), m_TrxName);
        var includedData = de.GetPrintData(data.GetCtx(), formatChild, query);
        if (includedData is null)
        {
            return null;
        }

        data.AddNode(includedData);

        Log.Fine(includedData.ToString());
        //
        element = LayoutTable(formatChild, includedData, item.XSpace);
        //	handle multi page tables
        if (element.GetPageCount() > 1)
        {
            var loc = m_position[m_area];
            element.SetLocation(loc);
            for (var p = 1; p < element.GetPageCount(); p++)    //	don't add last one
            {
                m_currPage!.AddElement(element);
                NewPage(true, false);
            }

            m_position[m_area] = loc;
            ((TableElement)element).SetHeightToLastPage();
        }

        m_lastWidth[m_area] = element.GetWidth();
        m_lastHeight[m_area] = element.GetHeight();

        if (!IsXspaceFor(m_lastWidth[m_area]))
        {
            Log.Finest("Not enough X space for "
                       + m_lastWidth[m_area] + " - remaining " + GetXspace() + " - Area=" + m_area);
            NewLine();
        }

        if (m_area == AREA_CONTENT && !IsYspaceFor(m_lastHeight[m_area]))
        {
            Log.Finest("Not enough Y space "
                       + m_lastHeight[m_area] + " - remaining " + GetYspace() + " - Area=" + m_area);
            NewPage(true, false);
        }

        //
        return element;
    }   //	includeFormat

    /// <summary>
    /// Create String Element.
    /// </summary>
    /// <param name="content">string to be printed.</param>
    /// <param name="adPrintColorId">color.</param>
    /// <param name="adPrintFontId">font.</param>
    /// <param name="maxWidth">max width.</param>
    /// <param name="maxHeight">max height.</param>
    /// <param name="isHeightOneLine">only one line.</param>
    /// <param name="fieldAlignmentType">alignment type (MPrintFormatItem.FIELD_ALIGN_*).</param>
    /// <param name="isTranslated">if true and content contains @variable@, it is dynamically translated during print.</param>
    /// <returns>Print Element.</returns>
    private PrintElement? CreateStringElement(string? content, int adPrintColorId, int adPrintFontId,
        int maxWidth, int maxHeight, bool isHeightOneLine, string? fieldAlignmentType, bool isTranslated)
    {
        if (string.IsNullOrEmpty(content))
        {
            return null;
        }

        //	Color / Font
        var color = GetColor(); //	default
        if (adPrintColorId != 0 && m_printColor!.GetID() != adPrintColorId)
        {
            var c = MPrintColor.Get(GetCtx()!, adPrintColorId);
            //	Java only overwrites the default when c.getColor() is non-null; the port's MPrintColor.getColor()
            //	always yields a colour (black fallback), so the assignment is unconditional.
            color = c.GetColor();
        }

        var font = m_printFont!.GetFont();      //	default
        if (adPrintFontId != 0 && m_printFont.GetID() != adPrintFontId)
        {
            font = MPrintFont.Get(adPrintFontId).GetFont();
        }

        PrintElement e = new StringElement(content!, font, color, null, isTranslated);
        e.Layout(maxWidth, maxHeight, isHeightOneLine, fieldAlignmentType);
        return e;
    }   //	createStringElement

    /// <summary>
    /// Create Field Element.
    /// </summary>
    /// <param name="item">Format Item.</param>
    /// <param name="maxWidth">max width.</param>
    /// <param name="fieldAlignmentType">alignment type (MPrintFormatItem.FIELD_ALIGN_*).</param>
    /// <param name="isForm">true if document.</param>
    /// <returns>Print Element or null if nothing to print.</returns>
    private PrintElement? CreateFieldElement(MPrintFormatItem item, int maxWidth,
        string? fieldAlignmentType, bool isForm)
    {
        //	Get Data
        var obj = m_data!.GetNode((int?)item.AD_Column_ID);
        if (obj is null)
        {
            return null;
        }

        if (obj is not PrintDataElement)
        {
            Log.Log(LogLevel.Severe, "Element not PrintDataElement " + obj.GetType());
            return null;
        }

        //	Convert DataElement to String
        var data = (PrintDataElement)obj;
        var language = m_format!.GetLanguage();
        if (data.IsNull() && "Y".Equals(item.IsSuppressNull))
        {
            return null;
        }

        var stringContent = data.GetValueDisplay(language);
        if (string.IsNullOrEmpty(stringContent) && "Y".Equals(item.IsSuppressNull))
        {
            return null;
        }

        //	non-string
        object? content = stringContent;
        if (data.GetValue() is bool)
        {
            content = data.GetValue();
        }

        //	Convert AmtInWords Content to alpha
        if ("AmtInWords".Equals(item.GetColumnName()))
        {
            Log.Fine("AmtInWords: " + stringContent);
            stringContent = Msg.GetAmtInWords(language, stringContent) ?? stringContent;
            content = stringContent;
        }

        //	Label
        var label = item.GetPrintName(language);
        var labelSuffix = item.GetPrintNameSuffix(language);

        //	ID Type
        NamePair? id = null;
        if (data.IsID())
        {   //	Record_ID/ColumnName
            var value = data.GetValue();
            if (value is KeyNamePair keyNamePair)
            {
                id = new KeyNamePair(keyNamePair.Key, item.GetColumnName());
            }
            else if (value is ValueNamePair valueNamePair)
            {
                id = new ValueNamePair(valueNamePair.Value, item.GetColumnName());
            }
        }
        else if (MPrintFormatItem.FIELDALIGNMENTTYPE_Default.Equals(fieldAlignmentType))
        {
            if (data.IsNumeric())
            {
                fieldAlignmentType = MPrintFormatItem.FIELDALIGNMENTTYPE_TrailingRight;
            }
            else
            {
                fieldAlignmentType = MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft;
            }
        }

        //	Get Color/ Font
        var color = GetColor(); //	default
        if (id is not null && !isForm)
        {
            ;   //	link color/underline handeled in PrintElement classes
        }
        else if (item.AD_PrintColor_ID != 0 && m_printColor!.GetID() != item.AD_PrintColor_ID)
        {
            var c = MPrintColor.Get(GetCtx()!, item.AD_PrintColor_ID);
            color = c.GetColor();
        }

        var font = m_printFont!.GetFont();      //	default
        if (item.AD_PrintFont_ID != 0 && m_printFont.GetID() != item.AD_PrintFont_ID)
        {
            font = MPrintFont.Get(item.AD_PrintFont_ID).GetFont();
        }

        //	Create String, HTML or Location
        PrintElement e;
        if (data.GetDisplayType() == DisplayType.Location)
        {
            e = new LocationElement(m_printCtx!, ((KeyNamePair)id!).Key, font, color,
                "Y".Equals(item.IsHeightOneLine), label, labelSuffix, language.GetAD_Language());
            e.Layout(maxWidth, item.MaxHeight, "Y".Equals(item.IsHeightOneLine), fieldAlignmentType);
        }
        else
        {
            if (HTMLElement.IsHTML(stringContent))
            {
                e = new HTMLElement(stringContent);
            }
            else
            {
                e = new StringElement(content, font, color, isForm ? null : id, label, labelSuffix);
            }

            e.Layout(maxWidth, item.MaxHeight, "Y".Equals(item.IsHeightOneLine), fieldAlignmentType);
        }

        return e;
    }   //	createFieldElement

    /// <summary>
    /// Create Box/Line Element.
    /// </summary>
    /// <param name="item">item.</param>
    /// <returns>box element.</returns>
    private PrintElement CreateBoxElement(MPrintFormatItem item)
    {
        var color = GetColor(); //	default
        if (item.AD_PrintColor_ID != 0
            && m_printColor!.GetID() != item.AD_PrintColor_ID)
        {
            var c = MPrintColor.Get(GetCtx()!, item.AD_PrintColor_ID);
            color = c.GetColor();
        }

        return new BoxElement(item, color);
    }   //	createBoxElement

    /// <summary>
    /// Create Image Element from item.
    /// </summary>
    /// <param name="item">item.</param>
    /// <param name="printData">print data.</param>
    /// <returns>image element.</returns>
    private PrintElement? CreateImageElement(MPrintFormatItem item, PrintData printData)
    {
        var obj = printData.GetNode((int?)item.AD_Column_ID);
        if (obj is null)
        {
            return null;
        }

        if (obj is not PrintDataElement)
        {
            Log.Log(LogLevel.Severe, "Element not PrintDataElement " + obj.GetType());
            return null;
        }

        var data = (PrintDataElement)obj;
        if (data.IsNull() && "Y".Equals(item.IsSuppressNull))
        {
            return null;
        }

        var url = data.GetValueDisplay(m_format!.GetLanguage());
        if (string.IsNullOrEmpty(url))
        {
            //	Java returns null in both branches (with and without suppress-null); "should create an empty area".
            return null;
        }

        ImageElement? element;
        if (data.GetDisplayType() == DisplayType.Image)
        {
            element = ImageElement.Get(data, url);
        }
        else
        {
            element = ImageElement.Get(url);
        }

        return element;
    }   //	createImageElement

    /// <summary>
    /// Create Barcode Element.
    /// </summary>
    /// <param name="item">item.</param>
    /// <param name="printData">print data.</param>
    /// <returns>barcode element.</returns>
    private PrintElement? CreateBarcodeElement(MPrintFormatItem item, PrintData printData)
    {
        //	Get Data
        var obj = printData.GetNode((int?)item.AD_Column_ID);
        if (obj is null)
        {
            return null;
        }

        if (obj is not PrintDataElement)
        {
            Log.Log(LogLevel.Severe, "Element not PrintDataElement " + obj.GetType());
            return null;
        }

        //	Convert DataElement to String
        var data = (PrintDataElement)obj;
        if (data.IsNull() && "Y".Equals(item.IsSuppressNull))
        {
            return null;
        }

        var stringContent = data.GetValueDisplay(m_format!.GetLanguage());
        if (string.IsNullOrEmpty(stringContent) && "Y".Equals(item.IsSuppressNull))
        {
            return null;
        }

        // Add Support for QR Code
        if (item.BarcodeType is not null && BARCODETYPE_QuickResponseCode.Equals(item.BarcodeType))
        {
            return new QRCodeElement(stringContent, item);
        }

        var element = new BarcodeElement(stringContent, item);
        if (element.IsValid())
        {
            return element;
        }

        return null;
    }   //	createBarcodeElement

    /// <summary>
    /// Get default Color.
    /// </summary>
    /// <returns>color.</returns>
    public Rgb GetColor()
    {
        if (m_printColor is null)
        {
            return Rgb.Black;
        }

        return m_printColor.GetColor();
    }   //	getColor

    /**************************************************************************
     * 	Layout Table.
     *	Convert PrintData into TableElement
     *************************************************************************/

    /// <summary>
    /// Layout Table.
    /// Convert PrintData into TableElement.
    /// </summary>
    /// <param name="format">format to use.</param>
    /// <param name="printData">data to use.</param>
    /// <param name="xOffset">X Axis - offset (start of table) i.e. indentation.</param>
    /// <returns>TableElement.</returns>
    private PrintElement LayoutTable(MPrintFormat format, PrintData printData, int xOffset)
    {
        Log.Info(format.Name + " - " + printData.GetName());
        var tf = format.GetTableFormat()!;
        //	Initial Values
        var rowColFont = new Dictionary<(int X, int Y), FontSpec>();
        var printFont = MPrintFont.Get(format.AD_PrintFont_ID);
        rowColFont[(TableElement.ALL, TableElement.ALL)] = printFont.GetFont();
        tf.SetStandard_Font(printFont.GetFont());
        rowColFont[(TableElement.HEADER_ROW, TableElement.ALL)] = tf.GetHeader_Font();
        //
        var rowColColor = new Dictionary<(int X, int Y), Rgb>();
        var printColor = MPrintColor.Get(GetCtx()!, format.AD_PrintColor_ID);
        rowColColor[(TableElement.ALL, TableElement.ALL)] = printColor.GetColor();
        rowColColor[(TableElement.HEADER_ROW, TableElement.ALL)] = tf.GetHeaderFG_Color();
        //
        var rowColBackground = new Dictionary<(int X, int Y), Rgb>();
        rowColBackground[(TableElement.HEADER_ROW, TableElement.ALL)] = tf.GetHeaderBG_Color();

        var rowColReportLine = new Dictionary<(int X, int Y), MReportLine>();

        //	Sizes
        var multiLineHeader = "Y".Equals(tf.IsMultiLineHeader);
        var pageNoStart = m_pageNo;
        const int repeatedColumns = 1;
        var firstPage = new RectangleSpec(m_content);
        firstPage = firstPage with { X = firstPage.X + xOffset, Width = firstPage.Width - xOffset };
        var yOffset = (int)m_position[AREA_CONTENT].Y - m_content.Y;
        firstPage = firstPage with { Y = firstPage.Y + yOffset, Height = firstPage.Height - yOffset };
        var nextPages = new RectangleSpec(m_content);
        nextPages = nextPages with { X = nextPages.X + xOffset, Width = nextPages.Width - xOffset };
        //	Column count
        var columnCount = 0;
        for (var c = 0; c < format.GetItemCount(); c++)
        {
            if ("Y".Equals(format.GetItem(c).IsPrinted) && format.GetItem(c).IsContent())
            {
                columnCount++;
            }
        }
        //	System.out.println("Cols=" + cols);

        //	Header & Column Setup
        var columnHeader = new ValueNamePair[columnCount];
        var columnMaxWidth = new int[columnCount];
        var columnMaxHeight = new int[columnCount];
        var fixedWidth = new bool[columnCount];
        var colSuppressRepeats = new bool?[columnCount];
        var columnJustification = new string?[columnCount];
        var additionalLines = new Dictionary<int, int>();
        var colPositions = new Dictionary<string, int>();
        var col = 0;
        for (var c = 0; c < format.GetItemCount(); c++)
        {
            var item = format.GetItem(c);
            if (!"Y".Equals(item.IsPrinted) || !item.IsContent())
            {
                continue;
            }

            if ("Y".Equals(item.IsNextLine) && item.BelowColumn != 0)
            {
                additionalLines[col] = item.BelowColumn - 1;
                if (!"Y".Equals(item.IsSuppressNull))
                {
                    item.IsSuppressNull = "Y";  //	display size will be set to 0 in TableElement
                    item.SaveEx();
                }
            }

            columnHeader[col] = new ValueNamePair(item.GetColumnName(), item.GetPrintName(format.GetLanguage()));
            //	Java keys the map with the un-translated getPrintName(); the port's generated model exposes that as
            //	the PrintName property.
            colPositions[item.PrintName ?? ""] = col;
            columnMaxWidth[col] = item.MaxWidth;
            fixedWidth[col] = columnMaxWidth[col] != 0 && "Y".Equals(item.IsFixedWidth);
            colSuppressRepeats[col] = "Y".Equals(item.IsSuppressRepeats);
            if ("Y".Equals(item.IsSuppressNull))
            {
                if (columnMaxWidth[col] == 0)
                {
                    columnMaxWidth[col] = -1;       //	indication suppress if Null
                }
                else
                {
                    columnMaxWidth[col] *= -1;
                }
            }

            columnMaxHeight[col] = item.MaxHeight;
            if ("Y".Equals(item.IsHeightOneLine))
            {
                columnMaxHeight[col] = -1;
            }

            columnJustification[col] = item.FieldAlignmentType;
            if (columnJustification[col] is null
                || columnJustification[col] == MPrintFormatItem.FIELDALIGNMENTTYPE_Default)
            {
                columnJustification[col] = MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft; //	when generated sets correct alignment
            }

            //	Column Fonts
            if (item.AD_PrintFont_ID != 0 && item.AD_PrintFont_ID != format.AD_PrintFont_ID)
            {
                var font = MPrintFont.Get(item.AD_PrintFont_ID);
                rowColFont[(TableElement.ALL, col)] = font.GetFont();
            }

            if (item.AD_PrintColor_ID != 0 && item.AD_PrintColor_ID != format.AD_PrintColor_ID)
            {
                var color = MPrintColor.Get(GetCtx()!, item.AD_PrintColor_ID);
                rowColColor[(TableElement.ALL, col)] = color.GetColor();
            }

            //
            col++;
        }

        //	The Data
        var rows = printData.GetRowCount();
        SerializableMatrix<object?> elements = new SerializableMatrixImpl<object?>(m_PrintInfo!.GetName());
        var pk = new KeyNamePair?[rows];
        string? pkColumnName = null;
        var functionRows = new List<int>();
        var finReportSumRows = new List<int>();
        var pageBreak = new List<int>();
        var blankRows = new List<int>();

        var lastLevelNo = 0;

        //	for all rows
        for (var row = 0; row < rows; row++)
        {
            var levelNo = 0;
            var columns = new List<object?>();
            printData.SetRowIndex(row);
            if (printData.IsFunctionRow())
            {
                functionRows.Add(row);
                rowColFont[(row, TableElement.ALL)] = tf.GetFunct_Font();
                rowColColor[(row, TableElement.ALL)] = tf.GetFunctFG_Color();
                rowColBackground[(row, TableElement.ALL)] = tf.GetFunctBG_Color();
                if (printData.IsPageBreak())
                {
                    pageBreak.Add(row);
                    Log.Finer("PageBreak row=" + row);
                }
            }
            //	Summary/Line Levels for Financial Reports
            else
            {
                levelNo = printData.GetLineLevelNo();
                if (levelNo < 0)
                {
                    levelNo = -levelNo;
                }

                if (levelNo < lastLevelNo)
                {
                    finReportSumRows.Add(row);
                }

                if (levelNo != 0)
                {
                    if (levelNo < 0)
                    {
                        levelNo = -levelNo;
                    }

                    var baseFont = printFont.GetFont();
                    if (levelNo == 1)
                    {
                        rowColFont[(row, TableElement.ALL)] =
                            new FontSpec(baseFont.GetName(), FontSpec.ITALIC, baseFont.Size - levelNo);
                    }
                    else if (levelNo == 2)
                    {
                        rowColFont[(row, TableElement.ALL)] =
                            new FontSpec(baseFont.GetName(), FontSpec.PLAIN, baseFont.Size - levelNo);
                    }
                }

                lastLevelNo = levelNo;
            }

            var rLine = printData.GetMReportLine();

            if (rLine is not null && "B".Equals(rLine.LineType))
            {
                blankRows.Add(row);
            }

            //	for all columns
            col = 0;
            for (var c = 0; c < format.GetItemCount(); c++)
            {
                object? columnElement = null;
                var item = format.GetItem(c);

                object? dataElement = null;
                if ("Y".Equals(item.IsPrinted) && item.IsContent())  //	Text Columns
                {
                    if (rLine is not null && levelNo == 0
                        && (item.GetColumnName()?.StartsWith("Col_", StringComparison.Ordinal) ?? false))
                    {
                        rowColReportLine[(row, colPositions[item.PrintName ?? ""])] = rLine;
                    }

                    if (!IsDisplayed(item, printData))
                    {
                        ;
                    }
                    else if (item.IsTypeImage())
                    {
                        if ("Y".Equals(item.IsImageField))
                        {
                            object? obj = null;
                            if (item.AD_Column_ID > 0) // teo_sarca, [ 1673542 ]
                            {
                                obj = printData.GetNode((int?)item.AD_Column_ID);
                            }

                            if (obj is null)
                            {
                                ;
                            }
                            else if (obj is PrintDataElement pde)
                            {
                                // Get the PrintDataElement string value - teo_sarca [ 1673505 ]
                                var o = pde.GetValue();
                                string? value;
                                if (o is null)
                                {
                                    value = "";
                                }
                                else if (o is KeyNamePair keyNamePair)
                                {
                                    value = keyNamePair.Name;
                                }
                                else
                                {
                                    value = o.ToString();
                                }

                                columnElement = ImageElement.Get(value);
                            }
                        }
                        else if ("Y".Equals(item.ImageIsAttached))
                        {
                            columnElement = ImageElement.Get(item.GetID());
                        }
                        else
                        {
                            columnElement = ImageElement.Get(item.ImageURL);
                        }

                        if (columnElement is not null)
                        {
                            ((PrintElement)columnElement).Layout(item.MaxWidth, item.MaxHeight, false,
                                item.FieldAlignmentType);
                        }
                    }
                    else if (item.IsBarcode())
                    {
                        object? obj = null;
                        if (item.AD_Column_ID > 0) // teo_sarca, [ 1673542 ]
                        {
                            obj = printData.GetNode((int?)item.AD_Column_ID);
                        }

                        if (obj is null)
                        {
                            ;
                        }
                        else if (obj is PrintDataElement pde)
                        {
                            // Get the PrintDataElement string value - teo_sarca [ 1673505 ]
                            string? value = null;
                            var o = pde.GetValue();
                            if (o is null)
                            {
                                value = "";
                            }

                            if (o is KeyNamePair keyNamePair)
                            {
                                value = keyNamePair.GetID();
                            }
                            else
                            {
                                //	Java dereferences the null value here (NullPointerException); the null-forgiving
                                //	operator keeps that exact contract.
                                value = o!.ToString();
                            }

                            var element = new BarcodeElement(value, item);

                            if (element.IsValid())
                            {
                                columnElement = element;
                            }
                        }

                        if (columnElement is not null)
                        {
                            ((BarcodeElement)columnElement).Layout(item.MaxWidth, item.MaxHeight, false,
                                item.FieldAlignmentType);
                        }
                    }
                    else if (item.IsTypeText())
                    {
                        columnElement = item.GetPrintName(format.GetLanguage());
                    }
                    else if (item.IsTypeField())
                    {
                        object? obj = null;
                        if (item.AD_Column_ID > 0) // teo_sarca, [ 1673542 ]
                        {
                            obj = printData.GetNode((int?)item.AD_Column_ID);
                        }

                        if (obj is null)
                        {
                            ;
                        }
                        else if (obj is PrintDataElement pde)
                        {
                            if (pde.IsID() || pde.IsYesNo())
                            {
                                dataElement = pde.GetValue();
                            }
                            else if (levelNo > 0
                                     && (item.GetColumnName()?.StartsWith("Name", StringComparison.Ordinal) ?? false))
                            {
                                if (levelNo == 2)
                                {
                                    dataElement = "        " + pde.GetValueDisplay(format.GetLanguage());
                                }
                                else
                                {
                                    dataElement = "    " + pde.GetValueDisplay(format.GetLanguage());
                                }
                            }
                            else
                            {
                                dataElement = pde.GetValueDisplay(format.GetLanguage());
                            }
                        }
                        else if (obj is string)
                        {
                            // do nothing
                        }
                        else
                        {
                            Log.Log(LogLevel.Severe, "Element not PrintDataElement " + obj.GetType());
                        }

                        columnElement = dataElement;
                    }
                    else if (item.IsTypePrintFormat())
                    {
                        m_currPage!.AddElement(IncludeFormat(item, printData));
                    }
                    else if (item.IsTypeBox())
                    {
                        columnElement = CreateBoxElement(item);
                        if (columnElement is not null)
                        {
                            ((BoxElement)columnElement).Layout(item.MaxWidth, item.MaxHeight, false,
                                item.FieldAlignmentType);
                        }
                    }
                    else    // item.isTypeBox() or isTypePrintFormat()
                    {
                        Log.Warning("Unsupported: " + (item.IsTypeBox() ? "Box" : "PrintFormat") + " in Table: " + item);
                    }

                    columns.Add(columnElement);
                }   //	printed
            }   //	for all columns

            elements.AddRow(columns);

            var pdePk = printData.GetPKey();
            if (pdePk is not null)  //	for FunctionRows
            {
                //	Java casts to KeyNamePair (ClassCastException for any other value type).
                pk[row] = (KeyNamePair?)pdePk.GetValue()!;
                pkColumnName ??= pdePk.GetColumnName();
            }

            //	else
            //		System.out.println("No PK " + printData);
        }   //	for all rows

        //
        var table = new TableElement(columnHeader,
            columnMaxWidth, columnMaxHeight, columnJustification,
            fixedWidth, functionRows, multiLineHeader,
            elements, pk, pkColumnName,
            pageNoStart, firstPage, nextPages, repeatedColumns, additionalLines,
            rowColFont, rowColColor, rowColBackground,
            tf, pageBreak, colSuppressRepeats, rowColReportLine, finReportSumRows, blankRows);
        table.Layout(0, 0, false, MPrintFormatItem.FIELDALIGNMENTTYPE_LeadingLeft);
        m_tableElement ??= table;

        if (ReferenceEquals(format, m_format))
        {
            this.colSuppressRepeats = colSuppressRepeats;
        }

        return table;
    }   //	layoutTable

    /// <summary>
    /// Layout Parameter based on MQuery.
    /// </summary>
    /// <returns>PrintElement.</returns>
    private PrintElement? LayoutParameter()
    {
        if (m_query is null || !m_query.IsActive())
        {
            return null;
        }

        //
        var pe = new ParameterElement(m_query, m_printCtx!, GetTableFormat());
        pe.Layout(0, 0, false, null);
        return pe;
    }   //	layoutParameter

    /// <summary>
    /// Layout Process Instance Logs (if any).
    /// </summary>
    /// <returns>PrintElement.</returns>
    private PrintElement? LayoutPInstanceLogs()
    {
        if (m_query is null || !m_query.IsActive() || m_query.GetAD_PInstance_ID() <= 0)
        {
            return null;
        }

        //
        var e = new PInstanceLogElement(m_printCtx!, m_query, GetTableFormat());
        if (e.GetEffectiveRowCount() <= 0)
        {
            return null;
        }

        e.Layout(0, 0, false, null);
        return e;
    }   //	layoutPInstanceLogs

    /// <summary>
    /// Whether a format item is displayed for the current print data.
    /// </summary>
    /// <param name="item">print format item.</param>
    /// <param name="data">print data.</param>
    /// <returns><see langword="true"/> when there is no display logic or it evaluates true.</returns>
    /// <remarks>
    /// Reproduction of the Java <c>MPrintFormatItem.isDisplayed(PrintData)</c>, which the port's
    /// <see cref="MPrintFormatItem"/> documents as unported. The logic is unchanged: an empty DisplayLogic shows the
    /// item, otherwise <see cref="Evaluator.EvaluateLogic"/> is run against the print data's column values.
    /// </remarks>
    private static bool IsDisplayed(MPrintFormatItem item, PrintData data)
    {
        var displayLogic = item.DisplayLogic;
        if (global::Compiere.Util.Util.IsEmpty(displayLogic))
        {
            return true;
        }

        return Evaluator.EvaluateLogic(new PrintDataEvaluatee(data), displayLogic);
    }   //	isDisplayed

    /// <summary>
    /// Value source for display-logic evaluation over print data (the Java anonymous <c>Evaluatee</c>).
    /// </summary>
    private sealed class PrintDataEvaluatee : Evaluatee
    {
        private readonly PrintData m_data;

        /// <summary>Creates the evaluator for print data.</summary>
        /// <param name="data">print data.</param>
        public PrintDataEvaluatee(PrintData data) => m_data = data;

        /// <inheritdoc />
        public string? Get_ValueAsString(string? variableName)
        {
            var obj = m_data.GetNode(variableName);
            if (obj is not PrintDataElement dataElement)
            {
                return "";
            }

            if (dataElement.IsNull())
            {
                return "";
            }

            return dataElement.GetValueAsString();
        }
    }
}   //	LayoutEngine (part B)

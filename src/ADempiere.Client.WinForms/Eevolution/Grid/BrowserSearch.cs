using Adempiere.Controller;
using Adempiere.Model;
using Adempiere.Spin.Util;
using Compiere.Model.Core;
using Compiere.Util;

namespace Eevolution.Grid;

/// <summary>
/// Controller of the Smart Browser search (criteria) view: loads the browse model, resolves its criteria fields and hands them
/// to the view's field creation. Port of <c>org.eevolution.grid.BrowserSearch</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="SmallViewController"/> and only implements <c>loadData</c>; the abstract view
/// members (<c>createEditor</c>, <c>initComponents</c>, <c>setComponentVisibility</c>, <c>formatEditor</c>) are supplied by the
/// Swing view <c>VBrowserSearch</c> / <c>VInOutInvoiceGen</c>. The port keeps that: the class is abstract and implements
/// <see cref="SmallViewController.LoadData"/> with the same model calls.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ASPUtil.getBrowse(id)</c> returns the generated <see cref="X_AD_Browse"/> in the port and
/// <c>getBrowseCriteriaFields(id)</c> returns the generated <see cref="X_AD_Browse_Field"/> rows; Java works with
/// <see cref="MBrowse"/>/<see cref="MBrowseField"/>, so each field row is re-loaded as <see cref="MBrowseField"/> by id — the
/// same conversion (and the same reasoning) as the ported <c>Browser.ToBrowseField</c>.</item>
/// <item><c>createField(field, windowNo)</c> → <see cref="SmallViewController.CreateField(MBrowseField,int)"/>; <c>getWindowNo</c>
/// → <see cref="GetWindowNo"/>.</item>
/// <item><c>List</c> → <see cref="List{T}"/>; the Java constructor's commented-out <c>init()</c>/<c>dispose()</c> block stays a
/// comment.</item>
/// <item><c>serialVersionUID</c>: the Java class declares none (a controller), so none is ported.</item>
/// </list>
/// </remarks>
public abstract class BrowserSearch : SmallViewController
{
    /// <summary>For one column (Java <c>COLUMNS_1</c>).</summary>
    public const int COLUMNS_1 = 1;

    /// <summary>For two columns (Java <c>COLUMNS_2</c>).</summary>
    public const int COLUMNS_2 = 2;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(BrowserSearch));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>Browse id (Java <c>m_AD_Browse_ID</c>).</summary>
    private readonly int m_AD_Browse_ID;

    /// <summary>Number of columns of the criteria grid (Java <c>m_Columns</c>).</summary>
    private int m_Columns;

    /// <summary>
    /// Creates the controller with the number of columns (Java <c>BrowserSearch(int, int, int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="p_AD_Browse_ID">the browse id.</param>
    /// <param name="columns">the number of columns (see <see cref="COLUMNS_1"/>/<see cref="COLUMNS_2"/>).</param>
    public BrowserSearch(int WindowNo, int p_AD_Browse_ID, int columns)
    {
        //	Get parameters
        m_WindowNo = WindowNo;
        m_AD_Browse_ID = p_AD_Browse_ID;
        m_Columns = columns;
        //	Java: init()/dispose() are commented out there as well.
    }

    /// <summary>
    /// Creates the controller with one column (Java <c>BrowserSearch(int, int)</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="p_AD_Browse_ID">the browse id.</param>
    public BrowserSearch(int WindowNo, int p_AD_Browse_ID)
        : this(WindowNo, p_AD_Browse_ID, COLUMNS_1)
    {
    }

    /// <summary>The number of columns (Java <c>getColumns</c>).</summary>
    /// <returns>the number of columns.</returns>
    public int GetColumns() => m_Columns;

    /// <summary>Sets the number of columns (Java <c>setColumns</c>).</summary>
    /// <param name="columns">the number of columns.</param>
    public void SetColumns(int columns) => m_Columns = columns;

    /// <summary>
    /// Reads the criteria fields of the browse and creates them in the view (Java <c>loadData</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the fields were created.</returns>
    public override bool LoadData()
    {
        s_log.Config("");

        //	Create Fields
        var aspUtil = ASPUtil.GetInstance();
        var browse = aspUtil.GetBrowse(m_AD_Browse_ID);
        //	Valid null
        if (browse is null)
        {
            return false;
        }

        //
        var fields = aspUtil.GetBrowseCriteriaFields(m_AD_Browse_ID);
        if (fields is null || fields.Count == 0)
        {
            return false;
        }

        //	Add fields
        foreach (var row in fields)
        {
            var field = row as MBrowseField ?? new MBrowseField(row.GetCtx(), row.AD_Browse_Field_ID, row.Get_TrxName());
            CreateField(field, m_WindowNo);
        }

        //
        return true;
    }

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_WindowNo;
}

using System.Globalization;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Auto-completion of city names on a location field: the popup lists the cities of the window context's country/region
/// and selecting one writes the region back into the tab context. Port of
/// <c>org.compiere.grid.ed.CityAutoCompleter</c> (by Cristina Ghita, www.arhipac.ro).
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="AutoCompleter"/> helper (the abstract auto-completion state machine); this port
/// extends the same class and keeps every field, method and the special <see cref="ITEM_More"/> placeholder row.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextComponent</c> → the ported <see cref="CTextField"/> — the concrete field type the ported
/// <see cref="AutoCompleter"/> constructor fixes (see its remarks).</item>
/// <item><c>JList.setVisibleRowCount</c> → <see cref="SetVisibleRowCount"/>: the ported <see cref="AutoCompleter"/> declares
/// its own row-count sizing as a private member (it computes the popup height from the item height and rebuilds it every
/// time the popup is shown), so the constructor's initial call is implemented locally here: it sizes the list box and is the
/// documented local stand-in for the missing member. The visible height is recomputed by the base class when the popup
/// opens, which is the same effect.</item>
/// <item><c>listBox.setListData(Object[])</c> → <see cref="SetListData"/>: a WinForms <see cref="ListBox"/> exposes
/// <see cref="ListBox.ObjectCollection"/> instead of a list model, so the array is copied into <see cref="ListBox.Items"/>
/// (the same replacement the ported <see cref="AutoCompleter"/> documents for its list).</item>
/// <item><c>DB.prepareStatement</c>/<c>DB.setParameters</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with the positional parameter list, <see cref="SqlStatement.ExecuteReader"/>, and the JDBC-semantics accessors of
/// <see cref="JdbcRead"/> (0-based ordinals; Java's 1-based <c>getInt(1)</c> becomes ordinal 0). Java's
/// <c>finally { DB.close(rs, pstmt); }</c> collapses into the <c>using</c> declarations.</item>
/// <item><c>java.sql.SQLException</c> → <see cref="Exception"/> (ADO.NET has no JDBC exception type); Java's
/// <c>throw new DBException(e, sql)</c> is kept with the ported <see cref="DBException"/>.</item>
/// <item><c>ArrayList&lt;CityVO&gt;</c> → <see cref="List{T}"/> of <see cref="CityVO"/>; <c>ArrayList&lt;Object&gt;</c>
/// parameters → <see cref="List{T}"/> of <see cref="object"/>?; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>String.compareTo</c> → <see cref="string.CompareOrdinal(string?,string?)"/>; <c>String.toUpperCase</c> →
/// <see cref="string.ToUpperInvariant"/>, <c>startsWith</c>/<c>equalsIgnoreCase</c> →
/// <see cref="string.StartsWith(string, StringComparison)"/>/<see cref="string.Equals(string?,string?,StringComparison)"/>
/// with <see cref="StringComparison.Ordinal"/> (the ordinal semantics of the Java methods), exactly as the ported
/// <see cref="AutoCompleter.StartsWithIgnoreCase"/> does.</item>
/// <item><c>java.awt.Color</c> → <see cref="Color"/>; <c>textBox.setBackground(Color)</c> →
/// <see cref="Control.BackColor"/>.</item>
/// <item><c>MouseEvent</c> → <see cref="MouseEventArgs"/>; the five <c>MouseListener</c> methods stay public, as in Java
/// (the base class declares them abstract in the port).</item>
/// <item><c>MSysConfig.getIntValue("LOCATION_MAX_CITY_ROWS", 7)</c> →
/// <see cref="MSysConfig.GetIntValue(string,int)"/> with the same default.</item>
/// <item><c>Env.TAB_INFO</c> and <c>Env.getContextAsInt(ctx, windowNo, TAB_INFO, context)</c> are ported and used directly,
/// so the reads use <see cref="Env.GetContextAsInt(IDictionary{string,object?}?,int,int,string?)"/> (the tab is
/// <c>Env.TAB_INFO</c>, so Java's BF [ 2017987 ] rule applies and there is <b>no</b> window/global fallback).
/// <c>Env.setContext(ctx, windowNo, tabNo, context, value)</c> is ported too
/// (<see cref="Env.SetContext(IDictionary{string,object?},int,int,string?,string?)"/>), so the context writes are the real
/// ported calls.</item>
/// </list>
/// <para><b>Absent dependencies — documented gaps, not faked.</b> <c>Env.getAD_Client_ID</c>, the context helpers,
/// <see cref="DB"/>, <see cref="MSysConfig"/>, <see cref="Compiere.Util.Util"/> and the <see cref="CityVO"/> value object
/// are all ported; the only local re-implementation named above is the initial visible-row count.</para>
/// </remarks>
public class CityAutoCompleter : AutoCompleter
{
    /// <summary>
    /// The placeholder that stands for "there are more rows than shown" (Java <c>ITEM_More</c>). In the list it displays
    /// <c>"..."</c>; accepting it clears the selection.
    /// </summary>
    public static readonly CityVO ITEM_More = new(-1, "...", -1, "");

    /// <summary>Maximum number of city rows read/shown (Java <c>m_maxRows</c>, from <c>LOCATION_MAX_CITY_ROWS</c>).</summary>
    private readonly int m_maxRows = MSysConfig.GetIntValue("LOCATION_MAX_CITY_ROWS", 7);

    /// <summary>The selected city, or <see langword="null"/> when the text does not match one (Java <c>m_city</c>).</summary>
    private CityVO? m_city;

    /// <summary>The window number whose context is read and written (Java <c>m_windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>All cities read from the database (Java <c>list</c>).</summary>
    private readonly List<CityVO> list = new();

    /// <summary>The subset currently displayed (Java <c>listShow</c>).</summary>
    private readonly List<CityVO> listShow = new();

    /// <summary>
    /// Creates the completer for a location field (Java <c>CityAutoCompleter(JTextComponent comp, int windowNo)</c>).
    /// </summary>
    /// <param name="comp">the field the completion is installed on.</param>
    /// <param name="windowNo">the window number whose tab context holds/lends <c>C_Country_ID</c> and
    /// <c>C_Region_ID</c>.</param>
    public CityAutoCompleter(CTextField comp, int windowNo)
        : base(comp)
    {
        m_windowNo = windowNo;
        SetVisibleRowCount(m_maxRows);
        SetCity(null);
    }

    /// <summary>
    /// Applies the accepted list item: an item (or the "more" placeholder) sets the city, writes the region into the tab
    /// context and re-displays the city name (Java <c>acceptedListItem</c>).
    /// </summary>
    /// <param name="selected">the accepted item.</param>
    protected override void AcceptedListItem(object? selected)
    {
        if (selected is null || ReferenceEquals(selected, ITEM_More))
        {
            SetCity(null);
            return;
        }

        var item = (CityVO)selected;
        SetCity(item);
        Env.SetContext(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Region_ID",
            item.C_Region_ID.ToString(CultureInfo.InvariantCulture));
        textBox.Text = item.CityName ?? string.Empty;
    }

    /// <summary>
    /// Rebuilds the displayed list from the text (Java <c>updateListData</c>): only the cities that start with the typed
    /// text are shown, the "more" placeholder is appended when the list is truncated, and the popup is suppressed when
    /// there is nothing new to show.
    /// </summary>
    /// <returns>whether the popup should be shown.</returns>
    protected override bool UpdateListData()
    {
        var search = textBox.Text;
        if (m_city is not null && string.CompareOrdinal(m_city.CityName, search) != 0)
        {
            SetCity(null);
        }

        listShow.Clear();
        var truncated = false;
        search = search.ToUpperInvariant();
        var i = 0;
        foreach (var vo in list)
        {
            if ((vo.CityName ?? string.Empty).ToUpperInvariant().StartsWith(search, StringComparison.Ordinal))
            {
                if (i > 0 && i == m_maxRows + 1)
                {
                    listShow.Add(ITEM_More);
                    truncated = true;
                    break;
                }

                listShow.Add(vo);
                i++;
            }
        }

        SetListData(listShow);

        //	If there is no city on the list return false, to not show the popup.
        if (listShow.Count == 0)
        {
            return false;
        }

        var city = listShow[0];
        if (string.Equals(city.CityName, search, StringComparison.OrdinalIgnoreCase))
        {
            m_city = city;
            return true;
        }

        //	If the list has only one item, but that item is not equals with m_city
        //	return false to not show any popup.
        if (!truncated && listShow.Count == 1 && m_city is not null && listShow[0].Equals(m_city))
        {
            log.Finest("nothing to do 1");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reads the cities of the client, country and region into the list (Java <c>fillList</c>).
    /// </summary>
    /// <exception cref="DBException">when the query fails — Java's <c>throw new DBException(e, sql)</c>.</exception>
    public void FillList()
    {
        //	Carlos Ruiz - globalqss - improve to avoid going to the database on every keystroke.
        list.Clear();
        listShow.Clear();
        var parameters = new List<object?> { GetAD_Client_ID() };
        var sql = new System.Text.StringBuilder(
            "SELECT cy.C_City_ID, cy.Name, cy.C_Region_ID, r.Name"
            + " FROM C_City cy"
            + " LEFT OUTER JOIN C_Region r ON (r.C_Region_ID=cy.C_Region_ID)"
            + " WHERE cy.AD_Client_ID IN (0,?)");
        if (GetC_Region_ID() > 0)
        {
            _ = sql.Append(" AND cy.C_Region_ID=?");
            parameters.Add(GetC_Region_ID());
        }

        if (GetC_Country_ID() > 0)
        {
            _ = sql.Append(" AND cy.C_Country_ID=?");
            parameters.Add(GetC_Country_ID());
        }

        _ = sql.Append(" ORDER BY cy.Name, r.Name");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var rs = pstmt.ExecuteReader();
            var i = 0;
            while (rs.Read())
            {
                var vo = new CityVO(
                    JdbcRead.GetInt(rs, 0),
                    JdbcRead.GetString(rs, 1),
                    JdbcRead.GetInt(rs, 2),
                    JdbcRead.GetString(rs, 3));
                list.Add(vo);
                if (i <= m_maxRows)
                {
                    listShow.Add(vo);
                }
                else if (i == m_maxRows + 1 && i > 0)
                {
                    listShow.Add(ITEM_More);
                }

                i++;
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql.ToString(), parameters);
        }

        SetListData(listShow);
    }

    /// <summary>
    /// Sets the selected city and colours the field: a light blue field while the text does not match a city, white once it
    /// does (Java <c>setCity</c>).
    /// </summary>
    /// <param name="vo">the city, or <see langword="null"/>.</param>
    private void SetCity(CityVO? vo)
    {
        m_city = vo;
        log.Finest("C_City_ID=" + m_city);
        textBox.BackColor = m_city is null ? Color.FromArgb(230, 230, 255) : Color.White;
    }

    /// <summary>The id of the selected city, or -1 (Java <c>getC_City_ID</c>).</summary>
    /// <returns>the <c>C_City_ID</c>.</returns>
    public int GetC_City_ID() => m_city?.C_City_ID ?? -1;

    /// <summary>The login client id (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the <c>AD_Client_ID</c>.</returns>
    public int GetAD_Client_ID() => Env.GetAD_Client_ID(Env.GetCtx());

    /// <summary>The country of the window's tab context (Java <c>getC_Country_ID</c>).</summary>
    /// <returns>the <c>C_Country_ID</c>, or 0.</returns>
    public int GetC_Country_ID() => Env.GetContextAsInt(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Country_ID");

    /// <summary>The region of the window's tab context (Java <c>getC_Region_ID</c>).</summary>
    /// <returns>the <c>C_Region_ID</c>, or 0.</returns>
    public int GetC_Region_ID() => Env.GetContextAsInt(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Region_ID");

    /// <summary>The selected city, or <see langword="null"/> (Java <c>getCity</c>).</summary>
    /// <returns>the city.</returns>
    public CityVO? GetCity() => m_city;

    /// <summary>Nothing to do (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public override void MouseEntered(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mouseExited</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public override void MouseExited(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mousePressed</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public override void MousePressed(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public override void MouseReleased(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>
    /// Applies the clicked list item: the "more" placeholder (or no selection) clears the city, a city writes the region
    /// into the tab context and re-displays its name (Java <c>mouseClicked</c>).
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public override void MouseClicked(MouseEventArgs e)
    {
        if (e is null || ReferenceEquals(listBox.SelectedItem, ITEM_More))
        {
            SetCity(null);
            return;
        }

        if (listBox.SelectedItem is not CityVO item)
        {
            SetCity(null);
            return;
        }

        SetCity(item);
        Env.SetContext(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Region_ID",
            item.C_Region_ID.ToString(CultureInfo.InvariantCulture));
        textBox.Text = item.CityName ?? string.Empty;
    }

    /// <summary>
    /// Sizes the popup's list to a number of rows (Java <c>listBox.setVisibleRowCount(rows)</c>). The ported
    /// <see cref="AutoCompleter"/> keeps that sizing private and recomputes it whenever the popup opens, so this local
    /// implementation only sets the initial height (see the class remarks).
    /// </summary>
    /// <param name="rows">the number of rows.</param>
    private void SetVisibleRowCount(int rows)
    {
        var itemHeight = Math.Max(1, listBox.ItemHeight > 0 ? listBox.ItemHeight : listBox.Font.Height + 4);
        listBox.IntegralHeight = false;
        listBox.Height = Math.Max(itemHeight, itemHeight * Math.Max(0, rows));
    }

    /// <summary>
    /// Replaces the list's data with the given items (Java <c>listBox.setListData(Object[])</c>).
    /// </summary>
    /// <param name="items">the items.</param>
    private void SetListData(IReadOnlyList<CityVO> items)
    {
        listBox.BeginUpdate();
        try
        {
            listBox.Items.Clear();
            foreach (var item in items)
            {
                _ = listBox.Items.Add(item);
            }
        }
        finally
        {
            listBox.EndUpdate();
        }
    }

}

using Adempiere.Exceptions;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Util;
using org.zkoss.zk.ui.@event;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WAutoCompleterCity</c> (Java 222 lines): the city auto-completer for the
/// location dialog. It loads the cities of the client (optional region/country from the window's TAB_INFO context) from
/// C_City with their region names (LOCATION_MAX_CITY_ROWS, default 7 rows plus an "..." more entry), keeps the visible
/// suggestion list, and on typing refreshes the suggestions: the current city is cleared when the text no longer
/// matches; cities whose name starts with the upper-cased text are collected (the "..." entry marks truncation); an
/// exact (case-insensitive) match becomes the current city without a popup; a single suggestion equal to the current
/// city does not show a popup either; otherwise the dictionary/description arrays are set to the city/region names
/// (after clearing the combo items). On select (onEvent) the selected suggestion is stored as the city and its region
/// id is written to the TAB_INFO C_Region_ID context; the "..." entry clears the city. getC_City_ID returns the
/// selected id (-1 when none); getAD_Client_ID/getC_Country_ID/getC_Region_ID read the context.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CityVO</c> is the ported <see cref="CityVO"/> (moved from the Client project to Core so the Server can use
/// it; same <c>Compiere.Grid.Ed</c> namespace).</item>
/// <item><c>org.zkoss.zul.Timer</c> (the 500 ms popup delay) is not ported: <see cref="showPopupDelayed"/> records the
/// popup request in <see cref="PopupRequested"/> (port-only) and <see cref="PopupDelayMillis"/> keeps the Java value;
/// the ZK popup timing is left to the UI layer. <c>InputEvent</c> is not ported either: <see cref="onChanging"/>
/// reads the typed text from a string, the event's data (<see cref="ZkEvent.getData"/>) or the component text.</item>
/// <item><c>this.addEventListener(Events.ON_SELECT, this)</c> uses the ported AutoComplete listener registry; the event
/// dispatch is not ported and <see cref="onEvent"/> is the public entry.</item>
/// <item><c>PreparedStatement/ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// with a positional parameter list and <see cref="System.Data.Common.DbDataReader"/> (0-based ordinals,
/// <c>IsDBNull</c> checks); <c>SQLException</c> → <see cref="DBException"/> with the SQL text;
/// <c>DB.close</c> → the <c>using</c> scopes; <c>MSysConfig.getIntValue</c> →
/// <see cref="MSysConfig.GetIntValue(string, int)"/>.</item>
/// <item>The Java debug <c>System.out.println</c> calls in <see cref="onEvent"/> are not reproduced (the state changes
/// and the selected-index handling are).</item>
/// </list>
/// </remarks>
public class WAutoCompleterCity : org.adempiere.webui.component.AutoComplete
{
    /// <summary>Popup delay in milliseconds (Java <c>PopupDelayMillis</c>).</summary>
    public const int PopupDelayMillis = 500;

    /// <summary>The "more" entry (Java <c>ITEM_More = new CityVO(-1, "...", -1, "")</c>).</summary>
    public static readonly CityVO ITEM_More = new(-1, "...", -1, "");

    /// <summary>Whether the delayed popup was requested (port-only substitute for the ZK Timer start).</summary>
    public bool PopupRequested { get; private set; }

    /// <summary>The selected city (Java <c>m_city</c>).</summary>
    private CityVO? m_city;

    /// <summary>All loaded cities (Java <c>m_cities</c>).</summary>
    private readonly List<CityVO> m_cities = [];

    /// <summary>The visible suggestions (Java <c>m_citiesShow</c>).</summary>
    private readonly List<CityVO> m_citiesShow = [];

    /// <summary>The maximum rows (Java <c>m_maxRows = MSysConfig.getIntValue("LOCATION_MAX_CITY_ROWS", 7)</c>).</summary>
    private readonly int m_maxRows = MSysConfig.GetIntValue("LOCATION_MAX_CITY_ROWS", 7);

    /// <summary>The window number (Java <c>m_windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The window number (compatibility property).</summary>
    public int windowNo => m_windowNo;

    /// <summary>Java ctor <c>WAutoCompleterCity(int m_windowNo)</c>.</summary>
    public WAutoCompleterCity(int m_windowNo)
    {
        this.m_windowNo = m_windowNo;
        this.addEventListener(Events.ON_SELECT, this);
    }

    /// <summary>Java <c>showPopupDelayed()</c>: starts the non-repeating popup timer (the ZK Timer is represented by the
    /// <see cref="PopupRequested"/> flag).</summary>
    private void showPopupDelayed()
    {
        PopupRequested = true;
    }

    /// <summary>Java <c>onChanging(InputEvent evt)</c>: requests the delayed popup, refreshes the city list for the typed
    /// value and calls the base handler.</summary>
    public override void onChanging(object? evt)
    {
        showPopupDelayed();
        string? value = evt switch
        {
            string s => s,
            ZkEvent zkEvent => zkEvent.getData()?.ToString(),
            _ => getText(),
        };
        refreshData(value ?? "");
        base.onChanging(evt);
    }

    /// <summary>Java <c>refreshData(String val)</c>: refreshes the visible city suggestions and the combo
    /// dictionary/description arrays from the typed text.</summary>
    public void refreshData(string? val)
    {
        string search = val ?? "";
        if (m_city != null && string.CompareOrdinal(m_city.CityName, search) != 0)
        {
            setCity(null);
        }

        m_citiesShow.Clear();
        this.removeAllItems();
        this.setDict(null!);
        this.setDescription(null!);
        bool truncated = false;
        search = search.ToUpper();
        int i = 0;
        foreach (CityVO vo in m_cities)
        {
            if ((vo.CityName ?? "").ToUpper().StartsWith(search, StringComparison.Ordinal))
            {
                if (i > 0 && i == m_maxRows + 1)
                {
                    m_citiesShow.Add(ITEM_More);
                    truncated = true;
                    break;
                }

                m_citiesShow.Add(vo);
                i++;
            }
        }

        //	if there is no city on the list return false, to not show the popup
        if (m_citiesShow.Count == 0)
        {
            return;
        }
        else
        {
            CityVO city = m_citiesShow[0];
            if (string.Equals(city.CityName, search, StringComparison.OrdinalIgnoreCase))
            {
                m_city = city;
                return;
            }
        }

        //	if the list has only one item, but that item is not equals with m_city
        //	return false to not show any popup
        if (!truncated && m_citiesShow.Count == 1
            && m_city != null && m_citiesShow[0].Equals(m_city))
        {
            return;
        }

        string?[] cityValues = new string?[m_citiesShow.Count];
        string?[] cityDesc = new string?[m_citiesShow.Count];
        i = 0;
        foreach (CityVO vo in m_citiesShow)
        {
            cityValues[i] = vo.CityName;
            cityDesc[i] = vo.RegionName;
            i++;
        }

        //
        this.removeAllItems();
        this.setDict(cityValues);
        this.setDescription(cityDesc);
    }

    /// <summary>Java <c>fillList()</c>: loads the client's cities (optionally filtered by the context region/country),
    /// builds the visible list (max rows + "...") and refreshes it.</summary>
    public void fillList()
    {
        //	Carlos Ruiz - globalqss - improve to avoid going to the database on every keystroke
        m_cities.Clear();
        m_citiesShow.Clear();
        var parameters = new List<object?>();
        var sql = new System.Text.StringBuilder(
            "SELECT cy.C_City_ID, cy.Name, cy.C_Region_ID, r.Name"
            + " FROM C_City cy"
            + " LEFT OUTER JOIN C_Region r ON (r.C_Region_ID=cy.C_Region_ID)"
            + " WHERE cy.AD_Client_ID IN (0,?)");
        parameters.Add(getAD_Client_ID());
        if (getC_Region_ID() > 0)
        {
            sql.Append(" AND cy.C_Region_ID=?");
            parameters.Add(getC_Region_ID());
        }

        if (getC_Country_ID() > 0)
        {
            sql.Append(" AND cy.C_Country_ID=?");
            parameters.Add(getC_Country_ID());
        }

        sql.Append(" ORDER BY cy.Name, r.Name");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var rs = pstmt.ExecuteReader();
            int i = 0;
            while (rs.Read())
            {
                var vo = new CityVO(
                    rs.IsDBNull(0) ? 0 : rs.GetInt32(0),
                    rs.IsDBNull(1) ? null : rs.GetString(1),
                    rs.IsDBNull(2) ? 0 : rs.GetInt32(2),
                    rs.IsDBNull(3) ? null : rs.GetString(3));
                m_cities.Add(vo);
                if (i <= m_maxRows)
                {
                    m_citiesShow.Add(vo);
                }
                else if (i == m_maxRows + 1 && i > 0)
                {
                    m_citiesShow.Add(ITEM_More);
                }

                i++;
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql.ToString(), parameters);
        }

        refreshData("");
    }

    /// <summary>Java <c>setCity(CityVO vo)</c>.</summary>
    private void setCity(CityVO? vo)
    {
        m_city = vo;
    }

    /// <summary>Java <c>getC_City_ID()</c>: the selected city id, or -1.</summary>
    public int getC_City_ID()
    {
        return m_city != null ? m_city.C_City_ID : -1;
    }

    /// <summary>Java <c>getAD_Client_ID()</c>.</summary>
    public int getAD_Client_ID()
    {
        return Env.GetAD_Client_ID(Env.GetCtx());
    }

    /// <summary>Java <c>getC_Country_ID()</c>: the window TAB_INFO context value.</summary>
    public int getC_Country_ID()
    {
        return Env.GetContextAsInt(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Country_ID");
    }

    /// <summary>Java <c>getC_Region_ID()</c>: the window TAB_INFO context value.</summary>
    public int getC_Region_ID()
    {
        return Env.GetContextAsInt(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Region_ID");
    }

    /// <summary>Java <c>onEvent(Event event)</c>: the onSelect handling - the selected suggestion becomes the city and
    /// its region id is stored in the TAB_INFO context; the "..." entry clears the city.</summary>
    public void onEvent(object? eventArg)
    {
        int index = this.getSelectedIndex();
        if (index >= 0 && index < m_citiesShow.Count)
        {
            CityVO city = m_citiesShow[index];

            if (eventArg == null || city.Equals(ITEM_More))
            {
                setCity(null);
                return;
            }

            setCity(city);
            Env.SetContext(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "C_Region_ID", city.C_Region_ID.ToString());
            this.setText(city.CityName);
        }
    }
}

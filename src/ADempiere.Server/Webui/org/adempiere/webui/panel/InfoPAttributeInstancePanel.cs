using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>InfoPAttributeInstancePanel</c> (Java 418 lines): the product attribute-set-instance info window. It lists
/// the attribute-set instances available for a product (and optionally a business partner / warehouse / locator) from
/// the <c>M_AttributeSetInstance asi</c> / <c>M_AttributeSet st</c> / <c>M_Storage s</c> / <c>M_Locator l</c> /
/// <c>M_Product p</c> joins, with shelf-life/quantity columns, a "Show All" switch and an OK/Cancel confirm panel.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="Borderlayout"/>,
/// <see cref="North"/>/<see cref="Center"/>/<see cref="South"/>, <see cref="Checkbox"/>, <see cref="WListbox"/>,
/// <see cref="ConfirmPanel"/>); ZK's <c>Div</c> is substituted by a <see cref="Panel"/> with
/// <c>setAlign("right")</c>; the <c>zk_component_ID</c> attributes are test hooks and omitted.</item>
/// <item>SQL parameters are bound through <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string)"/> and
/// the reader is a <see cref="System.Data.Common.DbDataReader"/> (Java's 1-based ordinals become 0-based).</item>
/// <item>ZK event dispatch is explicit: <see cref="onEvent"/> accepts a <see cref="ZkEvent"/>, the target component, or
/// the confirm-button id string.</item>
/// </list>
/// </remarks>
public class InfoPAttributeInstancePanel : Window, WTableModelListener
{
    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>showAll</c>.</summary>
    private readonly Checkbox showAll = new();

    /// <summary>Java <c>m_table</c>.</summary>
    private readonly WListbox m_table = new();

    /// <summary>Java <c>m_M_Warehouse_ID</c>.</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Java <c>m_M_Locator_ID</c>.</summary>
    private int locatorId;

    /// <summary>Java <c>m_M_Product_ID</c>.</summary>
    private int m_M_Product_ID;

    /// <summary>Java <c>m_M_AttributeSetInstance_ID</c> (default -1).</summary>
    private int instanceId = -1;

    /// <summary>Java <c>m_M_AttributeSetInstanceName</c>.</summary>
    private string? instanceName;

    /// <summary>Java <c>m_sql</c>.</summary>
    private string? m_sql;

    /// <summary>Java <c>m_wasCancelled</c>.</summary>
    private bool cancelled;

    /// <summary>Java <c>m_window</c> (the parent window).</summary>
    private object? m_window;

    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InfoPAttributeInstancePanel));

    /// <summary>Java <c>InfoPAttributeInstancePanel(Window parent, String title, int M_Warehouse_ID, int M_Locator_ID,
    /// int M_Product_ID, int C_BPartner_ID)</c>.</summary>
    public InfoPAttributeInstancePanel(object? parent, string? title, int M_Warehouse_ID, int M_Locator_ID,
        int M_Product_ID, int C_BPartner_ID)
    {
        setTitle(Msg.GetMsg(Env.GetCtx(), "PAttributeInstance") + ": " + title);
        init(M_Warehouse_ID, M_Locator_ID, M_Product_ID, C_BPartner_ID, parent);
        AEnv.showCenterWindow(parent, this);
    }

    /// <summary>Compatibility constructor (the previous stub's 2-arg signature): no warehouse/locator/product
    /// restrictions; the caller can still inspect the getters after an event.</summary>
    public InfoPAttributeInstancePanel(object? parent, string? title)
        : this(parent, title, 0, 0, 0, 0)
    {
    }

    /// <summary>Java <c>init(M_Warehouse_ID, M_Locator_ID, M_Product_ID, C_BPartner_ID, Window)</c>.</summary>
    private void init(int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID, object? window)
    {
        log.Info("M_Warehouse_ID=" + M_Warehouse_ID
            + ", M_Locator_ID=" + M_Locator_ID
            + ", M_Product_ID=" + M_Product_ID);
        m_M_Warehouse_ID = M_Warehouse_ID;
        locatorId = M_Locator_ID;
        m_M_Product_ID = M_Product_ID;
        m_window = window;
        try
        {
            jbInit();
            dynInit(C_BPartner_ID);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }
    }

    /// <summary>Java <c>jbInit()</c>: the border layout with the "Show All" checkbox in the north, the result table in
    /// the centre and the confirm panel in the south.</summary>
    private void jbInit()
    {
        showAll.setText(Msg.GetMsg(Env.GetCtx(), "ShowAll"));
        showAll.addActionListener(this);

        var borderlayout = new Borderlayout();

        setAttribute(Window.MODE_MODAL, true);
        setBorder("normal");
        setClosable(true);
        setContentStyle("overflow: auto");
        setSizable(true);
        setMaximizable(true);

        //  As a modal window, the panel can't extend past the parent
        setWidth("100%");
        setHeight("100%");
        setMaximized(true);

        borderlayout.setWidth("100%");
        borderlayout.setHeight("100%");
        borderlayout.setStyle("border: none; position: relative");
        appendChild(borderlayout);

        var north = new North();
        borderlayout.appendChild(north);
        var div = new Panel();
        div.setAlign("right");
        div.appendChild(showAll);
        north.appendChild(div);

        var center = new Center();
        center.setAutoscroll(true);
        center.setFlex(true);
        borderlayout.appendChild(center);
        center.appendChild(m_table);

        var south = new South();
        borderlayout.appendChild(south);
        south.appendChild(confirmPanel);

        //  ConfirmPanel
        confirmPanel.addActionListener(this);
    }

    /// <summary>Java <c>s_layout</c>: the result columns (ASI id, description, lot, serial, guarantee date, locator
    /// key/name pair, quantities, shelf-life/good-for-days).</summary>
    private static readonly ColumnInfo[] s_layout =
    [
        new(" ", "asi.M_AttributeSetInstance_ID", typeof(Compiere.Util.IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "asi.Description", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Lot"), "asi.Lot", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "SerNo"), "asi.SerNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GuaranteeDate"), "asi.GuaranteeDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "M_Locator_ID"), "l.Value", typeof(KeyNamePair), "s.M_Locator_ID"),
        new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "s.QtyOnHand", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "s.QtyReserved", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "s.QtyOrdered", typeof(double)),
        //  See RV_Storage
        new(Msg.Translate(Env.GetCtx(), "GoodForDays"),
            "(daysbetween(asi.GuaranteeDate, SYSDATE))-p.GuaranteeDaysMin", typeof(int), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "ShelfLifeDays"),
            "daysbetween(asi.GuaranteeDate, SYSDATE)", typeof(int)),
        new(Msg.Translate(Env.GetCtx(), "ShelfLifeRemainingPct"),
            "CASE WHEN p.GuaranteeDays > 0 THEN TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100) ELSE 0 END",
            typeof(int)),
    ];

    /// <summary>Java <c>s_sqlFrom</c>.</summary>
    private static readonly string s_sqlFrom = "M_AttributeSetInstance asi"
        + " INNER JOIN M_AttributeSet st ON (st.M_AttributeSet_ID=asi.M_AttributeSet_ID )"
        + " LEFT OUTER JOIN M_Storage s ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID)"
        + " LEFT OUTER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
        + " LEFT OUTER JOIN M_Product p ON (s.M_Product_ID=p.M_Product_ID) ";

    /// <summary>Java <c>s_sqlWhereWithoutWarehouse</c>.</summary>
    private static readonly string s_sqlWhereWithoutWarehouse = " p.M_Product_ID=?";

    /// <summary>Java <c>s_sqlWhereSameWarehouse</c>.</summary>
    private static readonly string s_sqlWhereSameWarehouse = " AND (l.M_Warehouse_ID=? OR 0=?)";

    /// <summary>Java <c>s_sqlNonZero</c>.</summary>
    private static readonly string s_sqlNonZero = " AND (s.QtyOnHand<>0 OR s.QtyReserved<>0 OR s.QtyOrdered<>0)";

    /// <summary>Java <c>s_sqlMinLife</c> (static, appended by <c>dynInit</c> from the business partner shelf-life).</summary>
    private static string s_sqlMinLife = "";

    /// <summary>Java <c>dynInit(int C_BPartner_ID)</c>: reads the business partner shelf-life thresholds, prepares the
    /// table/SQL, registers the model listener and refreshes.</summary>
    private void dynInit(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);
        if (C_BPartner_ID != 0)
        {
            var ShelfLifeMinPct = 0;
            var ShelfLifeMinDays = 0;
            var sql = "SELECT bp.ShelfLifeMinPct, bpp.ShelfLifeMinPct, bpp.ShelfLifeMinDays "
                + "FROM C_BPartner bp "
                + "LEFT OUTER JOIN C_BPartner_Product bpp"
                + " ON (bp.C_BPartner_ID=bpp.C_BPartner_ID AND bpp.M_Product_ID=?) "
                + "WHERE bp.C_BPartner_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [m_M_Product_ID, C_BPartner_ID], null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    ShelfLifeMinPct = (int)JdbcRead.GetInt(rs, 0);       //  BP
                    var pct = (int)JdbcRead.GetInt(rs, 1);               //  BP_P
                    if (pct > 0)    //  overwrite
                    {
                        ShelfLifeMinDays = pct;
                    }

                    ShelfLifeMinDays = (int)JdbcRead.GetInt(rs, 2);
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            }

            if (ShelfLifeMinPct > 0)
            {
                s_sqlMinLife = " AND COALESCE(TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100),0)>=" + ShelfLifeMinPct;
                log.Config("PAttributeInstance.dynInit - ShelfLifeMinPct=" + ShelfLifeMinPct);
            }

            if (ShelfLifeMinDays > 0)
            {
                s_sqlMinLife += " AND COALESCE((daysbetween(asi.GuaranteeDate, SYSDATE)),0)>=" + ShelfLifeMinDays;
                log.Config("PAttributeInstance.dynInit - ShelfLifeMinDays=" + ShelfLifeMinDays);
            }
        }   //  BPartner != 0

        m_sql = m_table.prepareTable(s_layout, s_sqlFrom, s_sqlWhereWithoutWarehouse, false, "asi")
            + " ORDER BY asi.GuaranteeDate, s.QtyOnHand";   //  oldest, smallest first
        //
        m_table.setMultiSelection(false);
        if (m_table.getModel() is ListModelTable<object?> model)
        {
            model.addTableModelListener(this);
        }

        //
        refresh();
    }

    /// <summary>Java <c>refresh()</c>: runs the prepared SQL (adding the same-warehouse/non-zero/shelf-life filters
    /// unless "Show All" is checked), loads the table and updates the OK button state.</summary>
    private void refresh()
    {
        var sql = m_sql ?? "";
        var pos = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (!showAll.isSelected())
        {
            sql = sql[..pos] + s_sqlWhereSameWarehouse + s_sqlNonZero;
            if (s_sqlMinLife.Length > 0)
            {
                sql += s_sqlMinLife;
            }

            sql += sql[pos..];
        }

        //
        log.Finest(sql);
        try
        {
            using var pstmt = showAll.isSelected()
                ? DB.PrepareStatement(sql, [m_M_Product_ID], null)
                : DB.PrepareStatement(sql, [m_M_Product_ID, m_M_Warehouse_ID, m_M_Warehouse_ID], null);
            using var rs = pstmt.ExecuteReader();
            m_table.loadTable(rs);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        enableButtons();
    }

    /// <summary>Java <c>onEvent(Event e)</c>: OK disposes (not cancelled), Cancel disposes and records the cancelled
    /// state with -1/null, Show All refreshes the query.</summary>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        if (ReferenceEquals(target, showAll))
        {
            refresh();
            return;
        }

        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == ConfirmPanel.A_OK)
        {
            dispose();
            cancelled = false;
        }
        else if (id == ConfirmPanel.A_CANCEL)
        {
            dispose();
            instanceId = -1;
            instanceName = null;
            cancelled = true;
        }
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: re-evaluates the selected instance.</summary>
    public void tableChanged(WTableModelEvent e)
    {
        enableButtons();
    }

    /// <summary>Java <c>enableButtons()</c>: reads the selected row (id, name, locator from column 5) into the result
    /// fields and enables the OK button when a row is selected.</summary>
    private void enableButtons()
    {
        instanceId = -1;
        instanceName = null;
        locatorId = 0;
        var row = m_table.getSelectedRow();
        var enabled = row != -1;
        if (enabled)
        {
            var ID = m_table.getSelectedRowKey();
            if (ID is not null)
            {
                instanceId = ID.Value;
                instanceName = m_table.getValueAt(row, 1) as string;
                //
                var oo = m_table.getValueAt(row, 5);
                if (oo is KeyNamePair pp)
                {
                    locatorId = pp.Key;
                }
            }
        }

        confirmPanel.getOKButton()?.setEnabled(enabled);
        log.Fine("M_AttributeSetInstance_ID=" + instanceId
            + " - " + instanceName
            + "; M_Locator_ID=" + locatorId);
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>: the selected instance id or -1.</summary>
    public int getM_AttributeSetInstance_ID() => instanceId;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>: the selected instance name.</summary>
    public string? getM_AttributeSetInstanceName() => instanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>: the locator of the selected row or 0.</summary>
    public int getM_Locator_ID() => locatorId;

    /// <summary>Java <c>wasCancelled()</c>.</summary>
    public bool wasCancelled() => cancelled;

    /// <summary>Java <c>M_AttributeSetInstance_ID</c> property alias (previous stub surface).</summary>
    public int M_AttributeSetInstance_ID => instanceId;

    /// <summary>Java <c>M_Locator_ID</c> property alias (previous stub surface).</summary>
    public int M_Locator_ID => locatorId;

    /// <summary>Java <c>m_M_AttributeSetInstanceName</c> property alias (previous stub surface).</summary>
    public string? m_M_AttributeSetInstanceName => instanceName;

    /// <summary>Whether the window was cancelled (stub-property alias).</summary>
    public bool Cancelled => cancelled;
}

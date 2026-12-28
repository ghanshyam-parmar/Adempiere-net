using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.component;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WPAttributeInstance</c> (Java 369 lines): displays the product attribute
/// instances on stock (<c>M_Storage</c> joined with locator, product and attribute-set instance) with their lot/serial/
/// guarantee data, locator, quantities and shelf-life calculations, and returns the selected instance (id, name and
/// locator) on OK.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ported <see cref="WListbox"/> has no ZK ZUL layout, so the border layout regions are built with the ported
/// <see cref="Borderlayout"/>/<see cref="North"/>/<see cref="Center"/>/<see cref="South"/> and the ShowAll checkbox lives
/// in the north panel's end-packed Hbox.</item>
/// <item><c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>PreparedStatement.setInt</c> → the
/// positional parameters passed to <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>.
/// </item>
/// <item>Java's <c>mouseClicked(MouseEvent)</c> method is commented out in Java; the existing port stub member is kept
/// as an empty method (the Java source documents double-click support as a TODO).</item>
/// </list>
/// </remarks>
public class WPAttributeInstance : Component.Window
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -4052029122256207113L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WPAttributeInstance));

    /// <summary>The main border layout (Java <c>mainLayout</c>).</summary>
    private readonly Borderlayout mainLayout = new();

    /// <summary>Java <c>northPanel</c>.</summary>
    private readonly Panel northPanel = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>showAll</c>.</summary>
    private readonly Checkbox showAll = new();

    /// <summary>Java <c>m_table</c>.</summary>
    private readonly WListbox m_table = new();

    /// <summary>Java <c>m_M_Warehouse_ID</c>.</summary>
    private int m_M_Warehouse_ID;

    /// <summary>Java <c>m_M_Locator_ID</c>.</summary>
    private int m_M_Locator_ID;

    /// <summary>Java <c>m_M_Product_ID</c>.</summary>
    private int m_M_Product_ID;

    /// <summary>Java <c>m_M_AttributeSetInstance_ID</c> (default -1).</summary>
    private int m_M_AttributeSetInstance_ID = -1;

    /// <summary>Java <c>m_M_AttributeSetInstanceName</c>.</summary>
    private string? m_M_AttributeSetInstanceName;

    /// <summary>Java <c>m_sql</c>.</summary>
    private string m_sql = string.Empty;

    /// <summary>Java <c>m_sqlNonZero</c>.</summary>
    private const string m_sqlNonZero = " AND (s.QtyOnHand<>0 OR s.QtyReserved<>0 OR s.QtyOrdered<>0)";

    /// <summary>Java <c>m_sqlMinLife</c>.</summary>
    private string m_sqlMinLife = string.Empty;

    /// <summary>Table column layout info (Java <c>s_layout</c>).</summary>
    private static readonly ColumnInfo[] s_layout =
    [
        new(" ", "s.M_AttributeSetInstance_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Description"), "asi.Description", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Lot"), "asi.Lot", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "SerNo"), "asi.SerNo", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "GuaranteeDate"), "asi.GuaranteeDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "M_Locator_ID"), "l.Value", typeof(string), "s.M_Locator_ID"),
        new(Msg.Translate(Env.GetCtx(), "QtyOnHand"), "s.QtyOnHand", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "QtyReserved"), "s.QtyReserved", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "QtyOrdered"), "s.QtyOrdered", typeof(double)),
        //  See RV_Storage.
        new(Msg.Translate(Env.GetCtx(), "GoodForDays"), "(daysbetween(asi.GuaranteeDate, SYSDATE))-p.GuaranteeDaysMin", typeof(int), true, true, null),
        new(Msg.Translate(Env.GetCtx(), "ShelfLifeDays"), "daysbetween(asi.GuaranteeDate, SYSDATE)", typeof(int)),
        new(Msg.Translate(Env.GetCtx(), "ShelfLifeRemainingPct"), "CASE WHEN p.GuaranteeDays > 0 THEN TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100) ELSE 0 END", typeof(int)),
    ];

    /// <summary>From clause (Java <c>s_sqlFrom</c>).</summary>
    private const string s_sqlFrom = "M_Storage s"
        + " INNER JOIN M_Locator l ON (s.M_Locator_ID=l.M_Locator_ID)"
        + " INNER JOIN M_Product p ON (s.M_Product_ID=p.M_Product_ID)"
        + " LEFT OUTER JOIN M_AttributeSetInstance asi ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID)";

    /// <summary>Where clause (Java <c>s_sqlWhere</c>).</summary>
    private const string s_sqlWhere = "s.M_Product_ID=? AND l.M_Warehouse_ID=?";

    /// <summary>Where clause without warehouse (Java <c>s_sqlWhereWithoutWarehouse</c>).</summary>
    private const string s_sqlWhereWithoutWarehouse = " s.M_Product_ID=?";

    /// <summary>M_AttributeSetInstance_ID (Java getM_AttributeSetInstance_ID).</summary>
    public int M_AttributeSetInstance_ID => m_M_AttributeSetInstance_ID;

    /// <summary>The attribute set instance name.</summary>
    public string? m_AttributeSetInstanceName => m_M_AttributeSetInstanceName;

    /// <summary>M_Locator_ID (Java getM_Locator_ID).</summary>
    public int M_Locator_ID => m_M_Locator_ID;

    /// <summary>Java ctor <c>WPAttributeInstance(String title, int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID,
    /// int C_BPartner_ID)</c>.</summary>
    public WPAttributeInstance(string? title, int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID)
    {
        Title = Msg.GetMsg(Env.GetCtx(), "PAttributeInstance") + title;
        setAttribute("modal", true);
        setBorder("normal");
        setWidth("500px");
        setHeight("550px");

        init(M_Warehouse_ID, M_Locator_ID, M_Product_ID, C_BPartner_ID);
        org.adempiere.webui.apps.AEnv.showCenterScreen(this);
    }  //  PAttributeInstance

    /// <summary>The one-argument port constructor kept for the former stub callers (all ids 0).</summary>
    public WPAttributeInstance(string? title)
        : this(title, 0, 0, 0, 0)
    {
    }

    /// <summary>Java <c>init(int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID)</c>.</summary>
    private void init(int M_Warehouse_ID, int M_Locator_ID, int M_Product_ID, int C_BPartner_ID)
    {
        log.Info("M_Warehouse_ID=" + M_Warehouse_ID
            + ", M_Locator_ID=" + M_Locator_ID
            + ", M_Product_ID=" + M_Product_ID);
        m_M_Warehouse_ID = M_Warehouse_ID;
        m_M_Locator_ID = M_Locator_ID;
        m_M_Product_ID = M_Product_ID;
        try
        {
            initUI();
            dynInit(C_BPartner_ID);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }
    }  //  init

    /// <summary>Java <c>init()</c>: the ShowAll checkbox and the north/center/south border layout regions.</summary>
    private void initUI()
    {
        showAll.setLabel(Msg.GetMsg(Env.GetCtx(), "ShowAll"));

        appendChild(mainLayout);

        //  North.
        var box = new Hbox();
        box.setParent(northPanel);
        box.setPack("end");
        box.appendChild(showAll);
        showAll.addEventListener("onCheck", this);

        var north = new North();
        north.setParent(mainLayout);
        north.appendChild(northPanel);

        //  Center.
        var center = new Center();
        center.setParent(mainLayout);
        center.setFlex(true);
        center.appendChild(m_table);

        //  South.
        var south = new South();
        south.setParent(mainLayout);
        south.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);
    }  //  jbInit

    /// <summary>Java <c>dynInit(int C_BPartner_ID)</c>: shelf-life minima from the partner / partner-product data, the
    /// table SQL (with or without the warehouse), the select listener and the first refresh.</summary>
    private void dynInit(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);
        if (C_BPartner_ID != 0)
        {
            var ShelfLifeMinPct = 0;
            var ShelfLifeMinDays = 0;
            var sql = "SELECT bp.ShelfLifeMinPct, bpp.ShelfLifeMinPct, bpp.ShelfLifeMinDays "
                + "FROM C_BPartner bp "
                + " LEFT OUTER JOIN C_BPartner_Product bpp"
                + " ON (bp.C_BPartner_ID=bpp.C_BPartner_ID AND bpp.M_Product_ID=?) "
                + "WHERE bp.C_BPartner_ID=?";
            try
            {
                var parameters = new object?[] { m_M_Product_ID, C_BPartner_ID };
                using var pstmt = DB.PrepareStatement(sql, parameters);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    ShelfLifeMinPct = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);  //  BP
                    var pct = rs.IsDBNull(1) ? 0 : rs.GetInt32(1);          //  BP_P
                    if (pct > 0)  //  overwrite
                    {
                        ShelfLifeMinDays = pct;
                    }

                    ShelfLifeMinDays = rs.IsDBNull(2) ? 0 : rs.GetInt32(2);
                }
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, sql, e);
            }

            if (ShelfLifeMinPct > 0)
            {
                m_sqlMinLife = " AND COALESCE(TRUNC(((daysbetween(asi.GuaranteeDate, SYSDATE))/p.GuaranteeDays)*100),0)>=" + ShelfLifeMinPct;
                log.Config("PAttributeInstance.dynInit - ShelfLifeMinPct=" + ShelfLifeMinPct);
            }

            if (ShelfLifeMinDays > 0)
            {
                m_sqlMinLife += " AND COALESCE((daysbetween(asi.GuaranteeDate, SYSDATE)),0)>=" + ShelfLifeMinDays;
                log.Config("PAttributeInstance.dynInit - ShelfLifeMinDays=" + ShelfLifeMinDays);
            }
        }  //  BPartner != 0

        m_sql = m_table.prepareTable(s_layout, s_sqlFrom,
                m_M_Warehouse_ID == 0 ? s_sqlWhereWithoutWarehouse : s_sqlWhere, false, "s")
            + " ORDER BY asi.GuaranteeDate, s.QtyOnHand";  //  oldest, smallest first
        //
        m_table.addEventListener("onSelect", this);
        //
        refresh();
    }  //  dynInit

    /// <summary>Java <c>refresh()</c>: appends the non-zero / minimum-shelf-life filters when ShowAll is off, loads the
    /// table with the product/(warehouse) parameters and updates the buttons.</summary>
    private void refresh()
    {
        var sql = m_sql;
        var pos = m_sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (!showAll.isChecked())
        {
            sql = m_sql[..pos]
                + m_sqlNonZero;
            if (m_sqlMinLife.Length > 0)
            {
                sql += m_sqlMinLife;
            }

            sql += m_sql[pos..];
        }

        //
        log.Finest(sql);
        try
        {
            var parameters = m_M_Warehouse_ID != 0
                ? new object?[] { m_M_Product_ID, m_M_Warehouse_ID }
                : new object?[] { m_M_Product_ID };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            m_table.loadTable(rs);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        enableButtons();
    }  //  refresh

    /// <summary>Java <c>onEvent(Event e)</c>: OK detaches, Cancel detaches and clears the selection, ShowAll refreshes,
    /// a table select updates the buttons.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;

        var targetId = target switch
        {
            Button button => button.getId(),
            string text => text,
            _ => null,
        };

        if (targetId == "Ok")
        {
            detach();
        }
        else if (targetId == "Cancel")
        {
            detach();
            m_M_AttributeSetInstance_ID = -1;
            m_M_AttributeSetInstanceName = null;
        }
        else if (ReferenceEquals(target, showAll))
        {
            refresh();
        }
        else if (ReferenceEquals(target, m_table))
        {
            enableButtons();
        }
    }  //  actionPerformed

    /// <summary>Java <c>enableButtons()</c>: reads the selected row's attribute-set instance id/name and locator,
    /// enables OK when a row is selected.</summary>
    private void enableButtons()
    {
        m_M_AttributeSetInstance_ID = -1;
        m_M_AttributeSetInstanceName = null;
        m_M_Locator_ID = 0;
        var row = m_table.getSelectedRow();
        var enabled = row != -1;
        if (enabled)
        {
            var ID = m_table.getSelectedRowKey();
            if (ID is not null)
            {
                m_M_AttributeSetInstance_ID = ID.Value;
                m_M_AttributeSetInstanceName = m_table.getValueAt(row, 1) as string;
                //
                var oo = m_table.getValueAt(row, 5);
                if (oo is KeyNamePair pp)
                {
                    m_M_Locator_ID = pp.Key;
                }
            }
        }

        confirmPanel.getButton("Ok")?.setEnabled(enabled);
        log.Fine("M_AttributeSetInstance_ID=" + m_M_AttributeSetInstance_ID
            + " - " + m_M_AttributeSetInstanceName
            + "; M_Locator_ID=" + m_M_Locator_ID);
    }  //  enableButtons

    /// <summary>Java <c>mouseClicked(MouseEvent e)</c> - commented out in Java (double-click support TODO).</summary>
    public void mouseClicked(object? e)
    {
        _ = e;
    }

    /// <summary>Java <c>getM_AttributeSetInstance_ID()</c>: M_AttributeSetInstance_ID or -1.</summary>
    public int getM_AttributeSetInstance_ID() => m_M_AttributeSetInstance_ID;

    /// <summary>Java <c>getM_AttributeSetInstanceName()</c>.</summary>
    public string? getM_AttributeSetInstanceName() => m_M_AttributeSetInstanceName;

    /// <summary>Java <c>getM_Locator_ID()</c>: M_Locator_ID or 0.</summary>
    public int getM_Locator_ID() => m_M_Locator_ID;
}

using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.editor;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoAssetPanel</c> (Java 349 lines): the asset info window. It filters assets
/// by ID/value/name/business partner/product and shows the asset list (value, name, product, partner, user, service
/// date, guarantee date, version).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c> and <c>EventListener</c>; the port
/// declares the webui <see cref="org.adempiere.webui.@event.ValueChangeListener"/> (the base
/// <see cref="InfoPanel.valueChange"/>).</item>
/// <item><c>Info_Column</c>/<c>ColumnInfo</c> → the ported <see cref="ColumnInfo"/>; the interface constants
/// <c>I_A_Asset.Table_Name</c>/<c>I_C_BPartner.COLUMNNAME_C_BPartner_ID</c>/<c>I_M_Product.COLUMNNAME_M_Product_ID</c>
/// are the ported table/column name literals.</item>
/// </list>
/// </remarks>
public class InfoAssetPanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -3324796198694097770L;

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = "A_ASSET a"
        + " LEFT OUTER JOIN M_Product p ON (a.M_Product_ID=p.M_Product_ID)"
        + " LEFT OUTER JOIN C_BPartner bp ON (a.C_BPartner_ID=bp.C_BPartner_ID)"
        + " LEFT OUTER JOIN AD_User u ON (a.AD_User_ID=u.AD_User_ID)";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "a.A_Asset_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "Value"), "a.Value", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "Name"), "a.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "M_Product_ID"), "p.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "bp.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AD_User_ID"), "u.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssetServiceDate"), "a.AssetServiceDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "GuaranteeDate"), "a.GuaranteeDate", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "VersionNo"), "a.VersionNo", typeof(string)),
    ];

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>fieldValue</c>.</summary>
    public Component.Textbox fieldValue { get; set; } = new();

    /// <summary>Java <c>fieldName</c>.</summary>
    public Component.Textbox fieldName { get; set; } = new();

    /// <summary>Java <c>fBPartner_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fBPartner_ID { get; set; }

    /// <summary>Java <c>fProduct_ID</c> (WEditor; the concrete ported WSearchEditor).</summary>
    public WSearchEditor? fProduct_ID { get; set; }

    /// <summary>Java <c>labelValue</c>.</summary>
    private Component.Label labelValue = new();

    /// <summary>Java <c>labelName</c>.</summary>
    private Component.Label labelName = new();

    /// <summary>Java <c>InfoAssetPanel(int WindowNo, int record_id, String value, boolean multiSelection, String
    /// whereClause)</c>: opens in non-modal mode with saveResults=false.</summary>
    public InfoAssetPanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, false, whereClause)
    {
    }

    /// <summary>The three-argument port constructor used by <see cref="InfoPanel.showAsset"/>.</summary>
    public InfoAssetPanel(int windowNo, int recordId, string? value)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoAssetPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoAssetPanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection, bool saveResults,
        string? whereClause)
        : base(windowNo, modal, "a", "A_Asset_ID", multiSelection, saveResults, whereClause)
    {
        this.windowNo = windowNo;
        log.Info(value + ", ID=" + recordId + ", WHERE=" + whereClause);
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoAsset"));
        //
        var where = new System.Text.StringBuilder();
        where.Append("a.IsActive='Y'");
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(whereClause);
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause("a.Value");
        //
        statInit();
        initInfo(recordId, value, whereClause);

        //  Auto query.
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }
        //
        p_loadedOK = true;
    }  //  InfoAssetPanel

    /// <summary>Java <c>statInit()</c>: the value/name textboxes, labels, partner/product search editors and the two
    /// criteria rows.</summary>
    private void statInit()
    {
        fieldValue.setWidth("100%");
        fieldName.setWidth("100%");

        labelValue.setValue(Msg.GetMsg(Env.GetCtx(), "Value"));
        fieldValue.addEventListener("onChange", this);
        fieldValue.setAttribute("zk_component_ID", "Lookup_Criteria_fieldValue");

        labelName.setValue(Msg.GetMsg(Env.GetCtx(), "Name"));
        fieldName.addEventListener("onCancel", this);
        fieldName.setAttribute("zk_component_ID", "Lookup_Criteria_fieldName");
        //  From A_Asset.
        fBPartner_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID("A_Asset", "C_BPartner_ID"),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), "", false, false, true);
        fBPartner_ID.addValueChangeListener(this);
        fBPartner_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_fBPartner_ID");

        fProduct_ID = new WSearchEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID("A_Asset", "M_Product_ID"),
                DisplayType.Search),
            Msg.Translate(Env.GetCtx(), "M_Product_ID"), "", false, false, true);
        fProduct_ID.addValueChangeListener(this);
        fProduct_ID.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_fProduct_ID");

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(labelValue.rightAlign());
        row.appendChild(fieldValue);
        if (fBPartner_ID.getLabel() is { } bpartnerLabel)
        {
            row.appendChild(bpartnerLabel.rightAlign());
        }

        row.appendChild(fBPartner_ID.getComponent());

        row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(labelName.rightAlign());
        row.appendChild(fieldName);
        if (fProduct_ID.getLabel() is { } productLabel)
        {
            row.appendChild(productLabel.rightAlign());
        }

        row.appendChild(fProduct_ID.getComponent());

        p_criteriaGrid.appendChild(rows);
        setSizes();
    }

    /// <summary>Java <c>initInfo(int record_id, String value, String whereClause)</c>.</summary>
    private void initInfo(int recordId, string? value, string? whereClause)
    {
        _ = whereClause;
        //
        if (recordId != 0 && !string.IsNullOrEmpty(value))
        {
            log.Severe("Received both a record_id and a value: " + recordId + " - " + value);
        }

        //  Set Value and boolean criteria (if any).
        if (recordId != 0)
        {
            fieldID = recordId;
        }
        else
        {
            //  Use the value if any.
            if (!string.IsNullOrEmpty(value))
            {
                fieldValue.setText(value);
            }
            else
            {
                //  Try to find the context - A_Asset_ID.
                var aid = Env.GetContext(Env.GetCtx(), p_WindowNo, "A_Asset_ID");
                if (!string.IsNullOrEmpty(aid) && int.TryParse(aid, out var assetId))
                {
                    fieldID = assetId;
                }

                //  C_BPartner_ID.
                var bp = Env.GetContext(Env.GetCtx(), p_WindowNo, "C_BPartner_ID");
                if (!string.IsNullOrEmpty(bp) && int.TryParse(bp, out var bpartnerId))
                {
                    fBPartner_ID?.setValue(bpartnerId);
                }

                //  M_Product_ID.
                var pid = Env.GetContext(Env.GetCtx(), p_WindowNo, "M_Product_ID");
                if (!string.IsNullOrEmpty(pid) && int.TryParse(pid, out var productId))
                {
                    fProduct_ID?.setValue(productId);
                }
            }
        }
    }  //  initInfo

    /// <inheritdoc />
    public override string getSQLWhere()
    {
        var sql = new System.Text.StringBuilder();
        //  => ID
        if (isResetRecordID())
        {
            fieldID = 0;
        }

        if (fieldID != 0)
        {
            sql.Append(" AND a.A_Asset_ID = ?");
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            sql.Append(" AND UPPER(a.Value) LIKE ?");
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            sql.Append(" AND UPPER(a.Name) LIKE ?");
        }

        //  C_BPartner_ID
        if (fBPartner_ID?.getValue() is not null)
        {
            sql.Append(" AND a.C_BPartner_ID=").Append(fBPartner_ID.getValue());
        }

        //  M_Product_ID
        if (fProduct_ID?.getValue() is not null)
        {
            sql.Append(" AND a.M_Product_ID=").Append(fProduct_ID.getValue());
        }

        //
        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c>: binds the ID, value and name
    /// parameters (the partner and product ids are inlined in the WHERE clause, as in Java).</summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = forCount;
        if (pstmt is not SqlStatement statement)
        {
            return;
        }

        var values = new List<object?>();
        //  => ID
        if (fieldID != 0)
        {
            values.Add(fieldID);
            log.Fine("Record_ID: " + fieldID);
        }

        //  => Value
        if (isValidSQLText(fieldValue))
        {
            values.Add(getSQLText(fieldValue));
            log.Fine("Value: " + fieldValue.getText());
        }

        //  => Name
        if (isValidSQLText(fieldName))
        {
            values.Add(getSQLText(fieldName));
            log.Fine("Name: " + fieldName.getText());
        }

        if (values.Count > 0)
        {
            var command = statement.Command;
            command.CommandText = SqlParameterBinder.Bind(command, command.CommandText, values);
        }
    }  //  setParameters

    /// <summary>Java <c>saveSelectionDetail()</c>: publishes A_Asset_ID into the info tab context for callouts.
    /// </summary>
    public override void saveSelectionDetail()
    {
        var row = p_table.getSelectedRow();

        if (row == -1)
        {
            return;
        }

        //  Publish for Callout to read.
        var ID = getSelectedRowKey();
        Env.SetContext(Env.GetCtx(), p_WindowNo, Env.TAB_INFO, "A_Asset_ID", ID is null ? "0" : ID.ToString());
    }  //  saveSelectionDetail

    /// <summary>Java <c>zoom(int record_id)</c>: zooms to A_Asset for the record id (SO window of A_Asset).</summary>
    public void zoom(int recordId)
    {
        log.Info("InfoAsset.zoom");
        var assetId = recordId;

        var query = new MQuery("A_Asset");
        query.AddRestriction("A_Asset_ID", MQuery.EQUAL, assetId);
        query.SetRecordCount(1);

        var adWindowNo = getAD_Window_ID("A_Asset", true);
        AEnv.zoom(adWindowNo, query);
    }  //  zoom

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;
}

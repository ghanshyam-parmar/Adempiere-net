using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.editor;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoAssignmentPanel</c> (Java 391 lines): the resource-assignment info window.
/// It filters assignments by record id / resource type / resource / from-to dates and shows the assignment list
/// (resource type, resource, assign date from, quantity, UOM symbol, assign date to, confirmed flag).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java implements <c>org.adempiere.exceptions.ValueChangeListener</c> and <c>EventListener</c>; the port
/// declares the webui <see cref="org.adempiere.webui.@event.ValueChangeListener"/> (the base
/// <see cref="InfoPanel.valueChange"/>) and inherits the base <c>onEvent</c> (the Java class adds no own handler - the
/// new-assignment button and the editor change listeners go to the base panel).</item>
/// <item><c>Info_Column</c>/<c>ColumnInfo</c> → the ported <see cref="ColumnInfo"/>; <c>DB.TO_DATE(ts, false)</c> →
/// <see cref="DB.To_Date(DateTime, bool)"/> with dayOnly=false; the TableDir editors' components are the ported
/// <see cref="Component.Combobox"/> (<c>getComponent()</c>).</item>
/// </list>
/// </remarks>
public class InfoAssignmentPanel : InfoPanel, org.adempiere.webui.@event.ValueChangeListener
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -935642651768066799L;

    /// <summary>Java <c>fieldID</c>: the ID criterion.</summary>
    public int fieldID { get; set; }

    /// <summary>Java <c>fieldResourceType</c> (WEditor; the concrete ported WTableDirEditor).</summary>
    public WTableDirEditor? fieldResourceType { get; set; }

    /// <summary>Java <c>fieldResource</c> (WEditor; the concrete ported WTableDirEditor).</summary>
    public WTableDirEditor? fieldResource { get; set; }

    /// <summary>Java <c>bNew</c>.</summary>
    public Component.Button bNew { get; set; } = new();

    /// <summary>Java <c>fieldFrom</c>.</summary>
    public Component.Datebox fieldFrom { get; set; } = new();

    /// <summary>Java <c>fieldTo</c>.</summary>
    public Component.Datebox fieldTo { get; set; } = new();

    /// <summary>Java <c>labelFrom</c>.</summary>
    private Component.Label labelFrom = new(Msg.Translate(Env.GetCtx(), "DateFrom"));

    /// <summary>Java <c>labelTo</c>.</summary>
    private Component.Label labelTo = new(Msg.Translate(Env.GetCtx(), "DateTo"));

    /// <summary>From clause (Java <c>s_From</c>).</summary>
    private const string s_From = "S_ResourceAssignment ra, S_ResourceType rt, S_Resource r, C_UOM uom";

    /// <summary>Where clause (Java <c>s_Where</c>).</summary>
    private const string s_Where = "ra.IsActive='Y' AND ra.S_Resource_ID=r.S_Resource_ID "
        + "AND r.S_ResourceType_ID=rt.S_ResourceType_ID AND rt.C_UOM_ID=uom.C_UOM_ID";

    /// <summary>Order clause (Java <c>s_Order</c>).</summary>
    private const string s_Order = "rt.Name, r.Name";

    /// <summary>Array of column info (Java <c>s_Layout</c>).</summary>
    private static readonly ColumnInfo[] s_Layout =
    [
        new(" ", "ra.S_ResourceAssignment_ID", typeof(IDColumn)),
        new(Msg.Translate(Env.GetCtx(), "S_ResourceType_ID"), "rt.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "S_Resource_ID"), "r.Name", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssignDateFrom"), "ra.AssignDateFrom", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "Qty"), "ra.Qty", typeof(double)),
        new(Msg.Translate(Env.GetCtx(), "C_UOM_ID"), "uom.UOMSymbol", typeof(string)),
        new(Msg.Translate(Env.GetCtx(), "AssignDateTo"), "ra.AssignDateTo", typeof(DateTime)),
        new(Msg.Translate(Env.GetCtx(), "IsConfirmed"), "ra.IsConfirmed", typeof(bool)),
    ];

    /// <summary>Java deprecated ctor <c>InfoAssignmentPanel(int WindowNo, String value, boolean multiSelection,
    /// String whereClause)</c>.</summary>
    public InfoAssignmentPanel(int windowNo, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, 0, value, multiSelection, false, whereClause)
    {
    }

    /// <summary>Java <c>InfoAssignmentPanel(int WindowNo, int record_id, String value, boolean multiSelection,
    /// String whereClause)</c>.</summary>
    public InfoAssignmentPanel(int windowNo, int recordId, string? value, bool multiSelection, string? whereClause)
        : this(windowNo, true, recordId, value, multiSelection, false, whereClause)
    {
    }

    /// <summary>The one/two/three-argument port constructor used by <see cref="InfoPanel.showAssignment"/>.</summary>
    public InfoAssignmentPanel(int windowNo, int recordId = 0, string? value = null)
        : this(windowNo, true, recordId, value, false, false, "")
    {
    }

    /// <summary>Java <c>InfoAssignmentPanel(int WindowNo, boolean modal, int record_id, String value, boolean
    /// multiSelection, boolean saveResults, String whereClause)</c>.</summary>
    public InfoAssignmentPanel(int windowNo, bool modal, int recordId, string? value, bool multiSelection,
        bool saveResults, string? whereClause)
        : base(windowNo, modal, "ra", "S_ResourceAssignment_ID", multiSelection, saveResults, whereClause)
    {
        log.Info(value ?? string.Empty);
        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoAssignment"));
        //
        var where = new System.Text.StringBuilder(s_Where);
        if (!string.IsNullOrEmpty(whereClause))
        {
            where.Append(" AND ").Append(whereClause);
        }

        setWhereClause(where.ToString());
        setTableLayout(s_Layout);
        setFromClause(s_From);
        setOrderClause(s_Order);
        //
        statInit();
        initInfo(recordId, value, whereClause);

        //  Auto query.
        if (autoQuery() || recordId != 0 || (!string.IsNullOrEmpty(value) && value != "%"))
        {
            prepareAndExecuteQuery();
        }

        p_loadedOK = true;
    }  //  InfoAssignmentPanel

    /// <summary>Java <c>statInit()</c>: the ResourceType/Resource TableDir editors, the from/to date boxes, the New
    /// button and the two criteria rows.</summary>
    private void statInit()
    {
        fieldResourceType = new WTableDirEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID("S_ResourceType", "S_ResourceType_ID"),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "S_ResourceType_ID"), "", false, false, true);
        fieldResourceType.getComponent().addEventListener("onChange", this);
        fieldResourceType.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_S_ResourceType_ID");

        fieldResource = new WTableDirEditor(
            MLookupFactory.Get(Env.GetCtx(), p_WindowNo, 0,
                MColumn.GetColumn_ID("S_Resource", "S_Resource_ID"),
                DisplayType.TableDir),
            Msg.Translate(Env.GetCtx(), "S_Resource_ID"), "", false, false, true);
        fieldResource.getComponent().addEventListener("onChange", this);
        fieldResource.getComponent().setAttribute("zk_component_ID", "Lookup_Criteria_S_Resource_ID");

        bNew.setImage("/images/dark/New16.png");
        fieldFrom.setWidth("180px");
        fieldTo.setWidth("180px");

        fieldFrom.setAttribute("zk_component_ID", "Lookup_Criteria_fieldFrom");
        fieldFrom.addEventListener("onChange", this);
        fieldTo.setAttribute("zk_component_ID", "Lookup_Criteria_fieldTo");
        fieldTo.addEventListener("onChange", this);

        var dateFormat = DisplayType.GetDateFormat(DisplayType.Date, AEnv.getLanguage(Env.GetCtx()));
        fieldFrom.setFormat(dateFormat.ToPattern());
        fieldTo.setFormat(dateFormat.ToPattern());

        bNew.addEventListener("onClick", this);
        bNew.setAttribute("zk_component_ID", "Lookup_Criteria_bNew");

        var rows = new Component.Rows();

        var row = new Component.Row();
        rows.appendChild(row);
        if (fieldResourceType.getLabel() is { } resourceTypeLabel)
        {
            row.appendChild(resourceTypeLabel.rightAlign());
        }

        if (fieldResource.getLabel() is { } resourceLabel)
        {
            row.appendChild(resourceLabel.rightAlign());
        }

        row.appendChild(labelFrom.rightAlign());
        row.appendChild(labelTo.rightAlign());
        row.appendChild(new Component.Label());

        row = new Component.Row();
        rows.appendChild(row);
        row.appendChild(fieldResourceType.getComponent());
        row.appendChild(fieldResource.getComponent());
        var div = new Component.Div();
        div.setAlign("right");
        div.appendChild(fieldFrom);
        row.appendChild(div);
        div = new Component.Div();
        div.setAlign("right");
        div.appendChild(fieldTo);
        row.appendChild(div);
        row.appendChild(bNew);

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

        if (recordId != 0)  //  A record is defined.
        {
            fieldID = recordId;
        }
        else
        {
            if (!string.IsNullOrEmpty(value))
            {
                //  Nowhere to use the value in this info dialog.
            }
            else
            {
                //  Try to find the fieldID from the context.
                var sra = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_ResourceAssignment_ID");
                if (!string.IsNullOrEmpty(sra) && int.TryParse(sra, out var assignmentId))
                {
                    fieldID = assignmentId;
                }

                //  Find the criteria in the context.
                //  S_Resource_Type_ID.
                var srt = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_ResourceType_ID");
                if (!string.IsNullOrEmpty(srt) && int.TryParse(srt, out var resourceTypeId))
                {
                    fieldResourceType?.setValue(resourceTypeId);
                }

                //  S_Resource_ID.
                var sr = Env.GetContext(Env.GetCtx(), p_WindowNo, "S_Resource_ID");
                if (!string.IsNullOrEmpty(sr) && int.TryParse(sr, out var resourceId))
                {
                    fieldResource?.setValue(resourceId);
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
            sql.Append(" AND ra.S_ResourceAssignment_ID=").Append(fieldID);
        }

        //
        if (fieldResourceType?.getValue() is not null)
        {
            sql.Append(" AND rt.S_ResourceType_ID=").Append(fieldResourceType.getValue());
        }

        //
        if (fieldResource?.getValue() is not null)
        {
            sql.Append(" AND r.S_Resource_ID=").Append(fieldResource.getValue());
        }

        //
        var f = asDate(fieldFrom.getValue());
        if (f is not null)
        {
            sql.Append(" AND TRUNC(ra.AssignDateFrom, 'DD')>=").Append(DB.To_Date(f.Value, false));
        }

        //
        var t = asDate(fieldTo.getValue());
        if (t is not null)
        {
            sql.Append(" AND TRUNC(ra.AssignDateTo, 'DD')<=").Append(DB.To_Date(t.Value, false));
        }

        return sql.ToString();
    }  //  getSQLWhere

    /// <summary>Java <c>setParameters(PreparedStatement pstmt, boolean forCount)</c> - empty (all values are inlined).
    /// </summary>
    protected override void setParameters(object? pstmt, bool forCount)
    {
        _ = pstmt;
        _ = forCount;
    }

    /// <summary>Java <c>zoom()</c>: zooms to window 236 with a query on the selected assignment key.</summary>
    public override void zoom()
    {
        if (getSelectedRowKey() is { } selectedKey && selectedKey > 0)
        {
            var zoomQuery = new MQuery();  //  ColumnName might be changed in MTab.validateQuery.
            var column = getKeyColumn() ?? string.Empty;
            //  Strip off the table name, fully qualified name doesn't work when zooming into a detail tab.
            if (column.IndexOf('.') > 0)
            {
                column = column[(column.IndexOf('.') + 1)..];
            }

            zoomQuery.AddRestriction(column, MQuery.EQUAL, getSelectedRowKey());
            zoomQuery.SetRecordCount(1);
            zoomQuery.SetTableName(column[..^3]);

            AEnv.zoom(236, zoomQuery);
        }
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>saveSelectionDetail()</c> - empty (no context to save).</summary>
    public override void saveSelectionDetail()
    {
    }

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any tracked filter field changed since the last query.
    /// </summary>
    protected override bool hasOutstandingChanges()
        => (fieldResourceType?.hasChanged() ?? false)
           || (fieldResource?.hasChanged() ?? false)
           || fieldFrom.hasChanged()
           || fieldTo.hasChanged();

    /// <summary>Java <c>setFieldOldValues()</c>: copies the current value to the old value of every tracked field.
    /// </summary>
    protected override void setFieldOldValues()
    {
        fieldResourceType?.set_oldValue();
        fieldResource?.set_oldValue();
        fieldFrom.set_oldValue();
        fieldTo.set_oldValue();
    }

    /// <summary>Reads a <see cref="Component.Datebox"/> value as <see cref="DateTime"/>? (Java <c>Timestamp</c>).
    /// </summary>
    private static DateTime? asDate(object? value) => value switch
    {
        DateTime dateTime => dateTime,
        DateTimeOffset offset => offset.DateTime,
        null => null,
        _ => DateTime.TryParse(value.ToString(), System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var parsed) ? parsed : null,
    };
}

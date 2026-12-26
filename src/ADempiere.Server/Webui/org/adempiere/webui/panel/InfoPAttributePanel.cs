using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoPAttributePanel</c> (Java 816 lines): the product-attribute info window. It
/// selects the attributes of the product's attribute set (product attributes = M_AttributeInstance via the product's
/// attribute-set instance, instance attributes = M_AttributeInstance via the M_Storage rows) and builds the WHERE clause
/// fragment consumed by the InfoProduct window, plus the display string of the selected criteria.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="Borderlayout"/>,
/// <see cref="Center"/>/<see cref="South"/>, <see cref="Grid"/>/<see cref="Rows"/>/<see cref="Row"/>,
/// <see cref="Listbox"/>, <see cref="NumberBox"/>, <see cref="Textbox"/>, <see cref="Datebox"/>,
/// <see cref="ConfirmPanel"/>); the ZK <c>Div</c> used only for right alignment is substituted by a
/// <see cref="Panel"/> with <c>setAlign("right")</c>; CSS sizes/styles that have no ported widget property
/// (<c>Grid.setWidth</c>) are omitted.</item>
/// <item>Fields are stored as the editors' components, exactly as Java stores <c>Component</c> objects; the attribute id
/// is carried by the component <c>Id</c> (Java <c>getId()</c> -> <c>setId(String.valueOf(attribute_ID))</c>, and the
/// ported <see cref="Listbox"/>/<see cref="Textbox"/>/<see cref="NumberBox"/> expose <c>Id/getId/setId</c>).</item>
/// <item><c>Component.setAttribute("zk_component_ID", ...)</c> is a ZK test hook only and is omitted.</item>
/// <item>ZK event targets are dispatched by <see cref="onEvent"/> from a <see cref="ZkEvent"/> (or directly from the
/// button / id string); <c>ConfirmPanel.addActionListener(this)</c> registers the listener on its buttons.</item>
/// </list>
/// </remarks>
public class InfoPAttributePanel : Window
{
    /// <summary>Java <c>attributeSetId</c>: the attribute set selected on the InfoProduct window.</summary>
    private int attributeSetId;

    /// <summary>Java ctor <c>InfoPAttributePanel(Window parent)</c>: takes the attribute set from an InfoProductPanel
    /// parent, sets the title/border flags, builds the layout and the attribute rows and centres the window.</summary>
    public InfoPAttributePanel(object? parent)
    {
        if (parent is InfoProductPanel productPanel)
        {
            attributeSetId = productPanel.getM_AttributeSet_ID();
        }

        setTitle(Msg.GetMsg(Env.GetCtx(), "InfoPAttribute"));
        setBorder("normal");
        setMaximizable(true);
        setSizable(true);

        try
        {
            jbInit();
            dynInit();
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "InfoPAttribute", e);
        }

        AEnv.showCenterWindow(parent, this);
    }

    /// <summary>Java <c>query</c>: the resulting query fragment.</summary>
    private string? query = "";

    /// <summary>Java <c>display</c>: the string representation of the selected attributes.</summary>
    private string? display = "";

    /// <summary>Java <c>productEditors</c>: the product-attribute field components.</summary>
    private readonly List<object?> productEditors = [];

    /// <summary>Java <c>productEditorsTo</c>: the "to" components of the numeric product attributes (null otherwise).</summary>
    private readonly List<object?> productEditorsTo = [];

    /// <summary>Java <c>instanceEditors</c>: the instance-attribute field components.</summary>
    private readonly List<object?> instanceEditors = [];

    /// <summary>Java <c>instanceEditorsTo</c>: the "to" components of the numeric instance attributes (null otherwise).</summary>
    private readonly List<object?> instanceEditorsTo = [];

    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(InfoPAttributePanel));

    /// <summary>Java <c>rows</c>: the grid rows container.</summary>
    private Rows? rows;

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>serNoLabel</c>.</summary>
    private Label serNoLabel = new(Msg.Translate(Env.GetCtx(), "SerNo"));

    /// <summary>Java <c>serNoField</c>.</summary>
    private WStringEditor serNoField = new("SerNo", false, false, true, 10, 20, null, null);

    /// <summary>Java <c>lotLabel</c>.</summary>
    private Label lotLabel = new(Msg.Translate(Env.GetCtx(), "Lot"));

    /// <summary>Java <c>lotField</c>.</summary>
    private WStringEditor lotField = new("Lot", false, false, true, 10, 20, null, null);

    /// <summary>Java <c>guaranteeDateSelection</c>.</summary>
    private Listbox? guaranteeDateSelection;

    /// <summary>Java <c>guaranteeDateField</c>.</summary>
    private Datebox guaranteeDateField = new();

    /// <summary>Java <c>lotLabel2</c>.</summary>
    private Label lotLabel2 = new(Msg.Translate(Env.GetCtx(), "M_Lot_ID"));

    /// <summary>Java <c>lotSelection</c>.</summary>
    private Listbox? lotSelection;

    /// <summary>Java <c>jbInit()</c>: the border layout with the grid rows in the centre and the confirm panel in the
    /// south.</summary>
    private void jbInit()
    {
        setWidth("410px");
        setHeight("410px");

        var layout = new Borderlayout();
        var center = new Center();
        layout.appendChild(center);
        center.setFlex(true);
        center.setAutoscroll(true);
        center.setStyle("border: none");
        appendChild(layout);

        var south = new South();
        layout.appendChild(south);

        var grid = new Grid();
        grid.setStyle("margin:0; padding:0;");
        grid.makeNoStrip();
        grid.setOddRowSclass("even");
        center.appendChild(grid);

        rows = new Rows();
        grid.appendChild(rows);

        //  ConfirmPanel
        confirmPanel.addActionListener(this);
        south.appendChild(confirmPanel);
    }

    /// <summary>Java <c>dynInit()</c>: adds the attribute rows, then the fixed instance selection fields (serial, lot,
    /// lot selection, guarantee date) depending on the attribute set flags.</summary>
    private void dynInit()
    {
        addAttributes();

        var isGuarantee = true;
        var isSerial = true;
        var isLot = true;
        if (attributeSetId > 0)
        {
            var attributeSet = new MAttributeSet(Env.GetCtx(), attributeSetId, null);
            isGuarantee = attributeSet.IsGuaranteeDate == "Y";
            isSerial = attributeSet.IsSerNo == "Y";
            isLot = attributeSet.IsLot == "Y";
        }

        //
        var s = Msg.Translate(Env.GetCtx(), "GuaranteeDate");
        guaranteeDateSelection = new Listbox();
        guaranteeDateSelection.setRows(0);
        guaranteeDateSelection.setMultiple(false);
        guaranteeDateSelection.setMold("select");
        guaranteeDateSelection.setWidth("150px");
        guaranteeDateSelection.appendItem(s + " <", s + " <");
        guaranteeDateSelection.appendItem(s + " =", s + " =");
        guaranteeDateSelection.appendItem(s + " >", s + " >");
        initLotSelection();

        //  Fixed Instance Selection Fields
        if (isSerial)
        {
            var row = new Row();
            rows!.appendChild(row);
            var div = new Panel();
            div.setAlign("right");
            div.appendChild(serNoLabel);
            row.appendChild(div);
            row.appendChild(serNoField.getComponent());
            serNoField.getComponent()?.setWidth("150px");
        }

        if (isLot)
        {
            var row = new Row();
            rows!.appendChild(row);
            var div = new Panel();
            div.setAlign("right");
            div.appendChild(lotLabel);
            row.appendChild(div);
            row.appendChild(lotField.getComponent());
            lotField.getComponent()?.setWidth("150px");

            row = new Row();
            rows.appendChild(row);
            div = new Panel();
            div.setAlign("right");
            div.appendChild(lotLabel2);
            row.appendChild(div);
            row.appendChild(lotSelection);
        }

        if (isGuarantee)
        {
            var row = new Row();
            rows!.appendChild(row);
            var div = new Panel();
            div.setAlign("right");
            div.appendChild(guaranteeDateSelection);
            row.appendChild(div);
            row.appendChild(guaranteeDateField);
        }
    }

    /// <summary>Java <c>addAttributes()</c>: queries the active attributes (optionally limited to the attribute set),
    /// adds a group heading + separator for the product and instance attribute sections, one row per attribute
    /// (Listbox for list values, WNumberEditor for numbers, WStringEditor/Textbox otherwise) and the "-/to" row for
    /// numeric attributes.</summary>
    private int addAttributes()
    {
        var whereAttributeSet = attributeSetId > 0
            ? "AND M_Attribute_ID IN (SELECT M_Attribute_ID FROM M_AttributeUse WHERE M_AttributeSet_ID=" + attributeSetId + ")"
            : "";
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT M_Attribute_ID, Name, Description, AttributeValueType, IsInstanceAttribute "
            + "FROM M_Attribute "
            + "WHERE IsActive='Y' "
            + whereAttributeSet
            + " ORDER BY IsInstanceAttribute, Name",
            "M_Attribute", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var instanceLine = false;
        var productLine = false;
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var attribute_ID = Convert.ToInt32(rs.GetValue(0));
                var name = rs.IsDBNull(1) ? "" : rs.GetString(1);
                var description = rs.IsDBNull(2) ? "" : rs.GetString(2);
                var attributeValueType = rs.IsDBNull(3) ? "" : rs.GetString(3);
                var isInstanceAttribute = "Y".Equals(rs.IsDBNull(4) ? "" : rs.GetString(4), StringComparison.Ordinal);
                //  Add label for product attributes if there are any
                if (!productLine && !isInstanceAttribute)
                {
                    var row = new Row();
                    rows!.appendChild(row);
                    row.setSpans("2");
                    var group = new Label(Msg.Translate(Env.GetCtx(), "IsProductAttribute"));
                    row.appendChild(group);

                    row = new Row();
                    rows.appendChild(row);
                    row.setSpans("2");
                    var separator = new Separator();
                    separator.setBar(true);
                    row.appendChild(separator);

                    productLine = true;
                }

                //  Add label for Instance attributes
                if (!instanceLine && isInstanceAttribute)
                {
                    var row = new Row();
                    rows!.appendChild(row);
                    row.setSpans("2");
                    var group = new Label(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute"));
                    row.appendChild(group);

                    row = new Row();
                    rows.appendChild(row);
                    row.setSpans("2");
                    var separator = new Separator();
                    separator.setBar(true);
                    row.appendChild(separator);

                    instanceLine = true;
                }

                //
                var attributeRow = new Row();
                rows!.appendChild(attributeRow);

                var label = new Label(name);
                if (description.Length > 0)
                {
                    label.setTooltiptext(description);
                }

                var div = new Panel();
                div.setAlign("right");
                div.appendChild(label);
                attributeRow.appendChild(div);

                object? field;
                if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(attributeValueType))
                {
                    var listbox = new Listbox();
                    listbox.setRows(0);
                    listbox.setMultiple(false);
                    listbox.setMold("select");
                    listbox.setWidth("150px");
                    var knp = getAttributeList(attribute_ID);
                    for (var i = 0; i < knp.Length; i++)
                    {
                        listbox.appendItem(knp[i].Name, knp[i]);
                    }

                    field = listbox;
                }
                else if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributeValueType))
                {
                    var numberBox = new WNumberEditor(name, false, false, true, DisplayType.Number, name).getComponent();
                    numberBox?.setWidth("150px");
                    field = numberBox;
                }
                else
                {
                    var textbox = new WStringEditor(name, false, false, true, 10, 40, null, null).getComponent();
                    textbox?.setWidth("150px");
                    field = textbox;
                }

                attributeRow.appendChild(field);
                //
                setIdOf(field, attribute_ID.ToString());

                if (isInstanceAttribute)
                {
                    instanceEditors.Add(field);
                }
                else
                {
                    productEditors.Add(field);
                }

                //  To (numbers)
                object? fieldTo = null;
                if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributeValueType))
                {
                    fieldTo = new WNumberEditor(name, false, false, true, DisplayType.Number, name).getComponent();
                    if (fieldTo is NumberBox numberBoxTo)
                    {
                        numberBoxTo.setWidth("150px");
                    }

                    var toRow = new Row();
                    rows.appendChild(toRow);
                    var toDiv = new Panel();
                    toDiv.setAlign("right");
                    toDiv.appendChild(new Label("-"));
                    toRow.appendChild(toDiv);
                    toRow.appendChild(fieldTo);
                }

                if (isInstanceAttribute)
                {
                    instanceEditorsTo.Add(fieldTo);
                }
                else
                {
                    productEditorsTo.Add(fieldTo);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        //  print instance line if not printed
        if (!instanceLine)
        {
            var isGuarantee = true;
            var isSerial = true;
            var isLot = true;
            if (attributeSetId > 0)
            {
                var attributeSet = new MAttributeSet(Env.GetCtx(), attributeSetId, null);
                isGuarantee = attributeSet.IsGuaranteeDate == "Y";
                isSerial = attributeSet.IsSerNo == "Y";
                isLot = attributeSet.IsLot == "Y";
            }

            if (isGuarantee || isSerial || isLot)
            {
                var row = new Row();
                rows!.appendChild(row);
                row.setSpans("2");
                var group = new Label(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute"));
                row.appendChild(group);

                row = new Row();
                rows.appendChild(row);
                row.setSpans("2");
                var separator = new Separator();
                separator.setBar(true);
                row.appendChild(separator);

                instanceLine = true;
            }
        }

        _ = instanceLine;
        return 0;
    }

    /// <summary>Java <c>getAttributeList(int M_Attribute_ID)</c>: the key/name pairs of the attribute's values, with the
    /// empty (-1, "") entry first.</summary>
    private KeyNamePair[] getAttributeList(int M_Attribute_ID)
    {
        var list = new List<KeyNamePair> { new(-1, "") };

        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT M_AttributeValue_ID, Value, Name "
            + "FROM M_AttributeValue "
            + "WHERE M_Attribute_ID=? "
            + "ORDER BY 2",
            "M_AttributeValue", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [M_Attribute_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(Convert.ToInt32(rs.GetValue(0)), rs.IsDBNull(2) ? "" : rs.GetString(2)));
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        return list.ToArray();
    }

    /// <summary>Java <c>initLotSelection()</c>: the lot listbox filled with the lots of the attribute set (by
    /// <c>MLot.getByAttributeSetId</c>).</summary>
    private void initLotSelection()
    {
        lotSelection = new Listbox();
        lotSelection.setRows(0);
        lotSelection.setMultiple(false);
        lotSelection.setMold("select");
        lotSelection.setWidth("150px");
        var keyNamePairLotList = MLot.GetByAttributeSetId(Env.GetCtx(), attributeSetId, null)
            .Select(lot => new KeyNamePair(lot.M_Lot_ID, lot.Name))
            .ToList();
        foreach (var item in keyNamePairLotList)
        {
            lotSelection.appendItem(item.Name, item);
        }
    }

    /// <summary>Java <c>onEvent(Event e)</c>: OK builds the display and the query and disposes; Cancel clears both and
    /// disposes.</summary>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == ConfirmPanel.A_OK)
        {
            setDisplay();
            createQuery();
            dispose();
        }
        else if (id == ConfirmPanel.A_CANCEL)
        {
            query = null;
            display = null;
            dispose();
        }
    }

    /// <summary>Java <c>createQuery()</c>: builds the WHERE fragment from the instance attributes (serNo, lot, lot id,
    /// guarantee date, instance attribute editors) wrapped in an EXISTS over M_Storage/M_AttributeSetInstance, and the
    /// product attributes over M_AttributeSetInstance/M_AttributeInstance. Sets and returns <c>query</c>.</summary>
    private string? createQuery()
    {
        var sb = new System.Text.StringBuilder();

        //  Instance Attributes
        //  Serial No
        var s = serNoField.getComponent()?.getText();
        if (s is { Length: > 0 })
        {
            sb.Append(" AND asi.SerNo");
            if (s.IndexOf('%') == -1 && s.IndexOf('_') == 1)
            {
                sb.Append("=");
            }
            else
            {
                sb.Append(" LIKE ");
            }

            sb.Append(DB.To_String(s));
        }

        //  Lot Number
        s = lotField.getComponent()?.getText();
        if (s is { Length: > 0 })
        {
            sb.Append(" AND asi.Lot");
            if (s.IndexOf('%') == -1 && s.IndexOf('_') == 1)
            {
                sb.Append("=");
            }
            else
            {
                sb.Append(" LIKE ");
            }

            sb.Append(DB.To_String(s));
        }

        //  Lot ID
        var li = lotSelection?.getSelectedItem();
        if (li is not null && li.Value is not null && li.Value is KeyNamePair lotPair && lotPair.Key != -1)
        {
            sb.Append(" AND asi.M_Lot_ID=").Append(lotPair.Key);
        }

        //  Guarantee Date
        if (guaranteeDateField.getValue() is DateTime ts)
        {
            sb.Append(" AND TRUNC(asi.GuaranteeDate, 'DD')");
            var index = guaranteeDateSelection?.getSelectedIndex() ?? -1;  //  < = >
            if (index == 0)
            {
                sb.Append("<");
            }
            else if (index == 1)
            {
                sb.Append("=");
            }
            else
            {
                sb.Append(">");
            }

            sb.Append(DB.To_Date(ts, true));
        }

        //  Instance Editors
        for (var i = 0; i < instanceEditors.Count; i++)
        {
            var iAttr = new System.Text.StringBuilder();
            var component = instanceEditors[i];
            var componentTo = i < instanceEditorsTo.Count ? instanceEditorsTo[i] : null;
            var M_Attribute_ID = attributeIdOf(component);
            if (component is Listbox field)
            {
                li = field.getSelectedItem();
                if (li is not null && li.Value is KeyNamePair pp && pp.Key != -1)
                {
                    iAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND M_AttributeValue_ID=").Append(pp.Key);
                }
            }
            else if (component is NumberBox numberBox)
            {
                var value = numberBox.getValue();
                var valueTo = componentTo is NumberBox numberBoxTo ? numberBoxTo.getValue() : null;
                if (value is not null || valueTo is not null)
                {
                    iAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND ValueNumber");
                    if (value is not null && valueTo is null)
                    {
                        iAttr.Append("=").Append(value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else if (value is null && valueTo is not null)
                    {
                        iAttr.Append("<=").Append(valueTo.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else if (value is not null && valueTo is not null)
                    {
                        iAttr.Append(" BETWEEN ").Append(value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                            .Append(" AND ").Append(valueTo.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
            }
            else if (component is Textbox textbox)
            {
                var value = textbox.getText();
                if (value is { Length: > 0 })
                {
                    iAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND Value");
                    if (value.IndexOf('%') == -1 && value.IndexOf('_') == -1)
                    {
                        iAttr.Append("=");
                    }
                    else
                    {
                        iAttr.Append(" LIKE ");
                    }

                    iAttr.Append(DB.To_String(value));
                }
            }

            //  Add to where
            if (iAttr.Length > 0)
            {
                sb.Append(" AND asi.M_AttributeSetInstance_ID IN "
                    + "(SELECT M_AttributeSetInstance_ID FROM M_AttributeInstance "
                    + "WHERE ")
                    .Append(iAttr).Append(")");
            }
        }

        //  finish Instance Attributes
        if (sb.Length > 0)
        {
            sb.Insert(0, " AND EXISTS (SELECT * FROM M_Storage s"
                + " INNER JOIN M_AttributeSetInstance asi ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID) "
                + "WHERE s.M_Product_ID=p.M_Product_ID");
            sb.Append(")");
        }

        //  Product Attributes
        for (var i = 0; i < productEditors.Count; i++)
        {
            var pAttr = new System.Text.StringBuilder();
            var component = productEditors[i];
            var componentTo = i < productEditorsTo.Count ? productEditorsTo[i] : null;
            var M_Attribute_ID = attributeIdOf(component);
            if (component is Listbox field)
            {
                li = field.getSelectedItem();
                if (li is not null && li.Value is KeyNamePair pp && pp.Key != -1)
                {
                    pAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND M_AttributeValue_ID=").Append(pp.Key);
                }
            }
            else if (component is NumberBox numberBox)
            {
                var value = numberBox.getValue();
                var valueTo = componentTo is NumberBox numberBoxTo ? numberBoxTo.getValue() : null;
                if (value is not null || valueTo is not null)
                {
                    pAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND ValueNumber");
                    if (value is not null && valueTo is null)
                    {
                        pAttr.Append("=").Append(value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else if (value is null && valueTo is not null)
                    {
                        pAttr.Append("<=").Append(valueTo.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else if (value is not null && valueTo is not null)
                    {
                        pAttr.Append(" BETWEEN ").Append(value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                            .Append(" AND ").Append(valueTo.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
            }
            else if (component is Textbox textbox)
            {
                var value = textbox.getText();
                if (value is { Length: > 0 })
                {
                    pAttr.Append("M_Attribute_ID=").Append(M_Attribute_ID)
                        .Append(" AND Value");
                    if (value.IndexOf('%') == -1 && value.IndexOf('_') == -1)
                    {
                        pAttr.Append("=");
                    }
                    else
                    {
                        pAttr.Append(" LIKE ");
                    }

                    pAttr.Append(DB.To_String(value));
                }
            }

            //  Add to Where
            if (pAttr.Length > 0)
            {
                sb.Append(" AND p.M_AttributeSetInstance_ID IN "
                    + "(SELECT M_AttributeSetInstance_ID "
                    + "FROM M_AttributeInstance WHERE ")
                    .Append(pAttr).Append(")");
            }
        }

        //
        query = null;
        if (sb.Length > 0)
        {
            query = sb.ToString();
        }

        log.Config(query ?? "");
        return query;
    }

    /// <summary>Java <c>getWhereClause()</c>: the resulting query fragment (null when nothing was selected / after
    /// Cancel).</summary>
    public string? getWhereClause() => query;

    /// <summary>Java <c>getDisplay()</c>: the string representation of the attribute-set instance.</summary>
    public string? getDisplay() => display;

    /// <summary>Java <c>setDisplay()</c>: joins the selected serial/lot/lot-id/guarantee-date/product-attribute and
    /// instance-attribute values with "-", then collapses the resulting "--", leading and trailing "-".</summary>
    private void setDisplay()
    {
        var sb = new System.Text.StringBuilder();
        if (serNoField.getValue() is { } serNoValue && serNoValue.ToString() is { Length: > 0 } serNoText)
        {
            sb.Append(serNoText + "-");
        }

        if (lotField.getValue() is { } lotValue && lotValue.ToString() is { Length: > 0 } lotText)
        {
            sb.Append(lotText + "-");
        }

        if (lotSelection is not null
            && lotSelection.getSelectedItem()?.Value is { } lotItemValue
            && lotItemValue.ToString() is { Length: > 0 } lotSelectionText)
        {
            sb.Append(lotSelectionText + "-");
        }

        if (guaranteeDateField.getValue() is not null
            && guaranteeDateSelection?.getSelectedItem()?.Value is { } guaranteeMode)
        {
            sb.Append(guaranteeMode.ToString() + guaranteeDateField.getValue() + "-");
        }

        for (var i = 0; i < productEditors.Count; i++)
        {
            var component = productEditors[i];
            var componentTo = i < productEditorsTo.Count ? productEditorsTo[i] : null;
            if (component is Listbox field)
            {
                sb.Append(field.getSelectedItem()?.Value + "-");
            }
            else if (component is NumberBox numberBox)
            {
                if (numberBox.getValue() is not null)
                {
                    sb.Append(numberBox.getValue() + "-");
                }

                if (componentTo is NumberBox numberBoxTo && numberBoxTo.getValue() is not null)
                {
                    sb.Append(numberBoxTo.getValue() + "-");
                }
            }
            else if (component is Textbox textbox)
            {
                sb.Append(textbox.getValue() + "-");
            }
        }

        for (var i = 0; i < instanceEditors.Count; i++)
        {
            var component = instanceEditors[i];
            var componentTo = i < instanceEditorsTo.Count ? instanceEditorsTo[i] : null;
            if (component is Listbox field)
            {
                sb.Append(field.getSelectedItem()?.Value + "-");
            }
            else if (component is NumberBox numberBox)
            {
                if (numberBox.getValue() is not null)
                {
                    sb.Append(numberBox.getValue() + "-");
                }

                if (componentTo is NumberBox numberBoxTo && numberBoxTo.getValue() is not null)
                {
                    sb.Append(numberBoxTo.getValue() + "-");
                }
            }
            else if (component is Textbox textbox)
            {
                sb.Append(textbox.getValue() + "-");
            }
        }

        //  TODO - there is a more elegant way to do this.
        while (sb.ToString().Contains("--") && sb.Length > 1)
        {
            sb.Remove(sb.ToString().IndexOf("--", StringComparison.Ordinal), 1);
        }

        while (sb.ToString().StartsWith('-') && sb.Length > 1)
        {
            sb.Remove(0, 1);
        }

        while (sb.ToString().EndsWith('-') && sb.Length > 1)
        {
            sb.Remove(sb.Length - 1, 1);
        }

        display = sb.ToString();
    }

    /// <summary>Sets the Java component id on a field component (Java <c>field.setId(String.valueOf(attribute_ID))</c>).</summary>
    private static void setIdOf(object? component, string id)
    {
        switch (component)
        {
            case Listbox listbox:
                listbox.setId(id);
                break;
            case Textbox textbox:
                textbox.setId(id);
                break;
            case NumberBox numberBox:
                numberBox.setId(id);
                break;
        }
    }

    /// <summary>Reads the Java component id (the M_Attribute_ID) back from a field component.</summary>
    private static int attributeIdOf(object? component)
    {
        var id = component switch
        {
            Listbox listbox => listbox.getId(),
            Textbox textbox => textbox.getId(),
            NumberBox numberBox => numberBox.getId(),
            _ => null,
        };
        return int.TryParse(id, out var value) ? value : 0;
    }
}

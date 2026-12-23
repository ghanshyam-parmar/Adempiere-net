using System.Globalization;
using System.Text;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Search by product attribute: builds a WHERE clause (and a printable display) from the values of an attribute set's
/// attributes, plus serial number, lot, lot id and guarantee date. Port of
/// <c>org.compiere.apps.search.InfoPAttribute</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>CDialog</c> opened from <c>InfoProduct.cmd_InfoPAttribute</c>; when the parent is an
/// <see cref="InfoProduct"/> its selected attribute set limits the attributes that are offered. <see cref="GetWhereClause"/>
/// returns the <c>asi.</c> restriction the product info appends to its query and <see cref="GetDisplay"/> the text it shows.
/// </para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); the Java <c>JDialog</c> parent parameter
/// is typed <see cref="CDialog"/> so that the ported <see cref="InfoProduct"/> can pass itself, exactly as Java's
/// <c>parent instanceof InfoProduct</c> test expects.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="VComboBox"/>; <c>VString</c>/<c>VDate</c>/<c>VNumber</c> → the ported
/// editors of the same names; <c>JComponent</c>/<c>Component</c> → <see cref="Control"/> (the editor lists hold
/// <see cref="Control"/> and dispatch with pattern matching instead of Java's <c>instanceof</c>).</item>
/// <item><c>BorderLayout</c> has no WinForms value counterpart: the arrangement is expressed with
/// <see cref="Control.Dock"/> (CENTER → <see cref="DockStyle.Fill"/>, SOUTH → <see cref="DockStyle.Bottom"/>), as the port
/// does everywhere else.</item>
/// <item><c>new ALayout()</c> is installed on <c>centerPanel</c> through its constructor (<see cref="CPanel"/> takes the
/// engine), and <c>ALayoutConstraint(row, column)</c> positions are kept.</item>
/// <item><c>group.setBorder(new VLine(header))</c> → <see cref="CPanel.SetBorder(Border?)"/> with the ported
/// <see cref="VLine"/> border; <c>Box.createVerticalStrut(VLine.SPACE)</c> → an empty <see cref="Panel"/> of that height
/// (WinForms has no box strut).</item>
/// <item><c>setPreferredSize</c> on the centre panel → <see cref="Control.MinimumSize"/> (a WinForms preferred size is
/// read-only; the same substitution the ported <see cref="InfoInvoice"/> records).</item>
/// <item><c>JLabel.setToolTipText</c> → the ported <see cref="CLabel.ToolTipText"/>; <c>Component.setName</c> →
/// <see cref="Control.Name"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/>; <c>DB.close</c> becomes the
/// <c>using</c> scopes. <c>BigDecimal</c> → <see cref="decimal"/>, <c>Timestamp</c> → <see cref="DateTime"/>,
/// <c>DB.TO_STRING</c>/<c>DB.TO_DATE</c> → <see cref="DB.To_String(string?)"/>/<see cref="DB.To_Date(DateTime, bool)"/>.</item>
/// <item><c>MRole.getDefault().addAccessSQL(...)</c> → <see cref="MRole.AddAccessSQL"/> with the ported boolean
/// <see cref="MRole.SQL_NOTQUALIFIED"/>/<see cref="MRole.SQL_RO"/>; <c>Env.ZERO</c> is not declared by the ported
/// <see cref="Env"/>, so a decimal zero is written as <c>0m</c>.</item>
/// <item><c>AEnv.showCenterWindow(parent, this)</c> → <see cref="ShowCenterWindow"/>: the ported <see cref="AEnv"/> has no
/// owner-relative centring, so the window is positioned with the screen-centred member it does have (same substitution as
/// the ported <c>AChat</c>).</item>
/// <item><c>dispose()</c> → <see cref="Form.Dispose()"/> (the ported dialogs' mapping).</item>
/// </list>
/// <para><b>Port gaps:</b> none. Java's <c>setDisplay</c> "goddess" <c>while ("--" ...)</c> trimming loops are kept
/// verbatim, including the double-dash collapse.</para>
/// </remarks>
public class InfoPAttribute : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -4309055112258081495L;

    /// <summary>The attribute set selected on the <see cref="InfoProduct"/> window, or 0 (Java
    /// <c>p_M_AttributeSet_ID</c>).</summary>
    private readonly int p_M_AttributeSet_ID;

    /// <summary>Resulting query (Java <c>m_query</c>).</summary>
    private string? m_query = "";

    /// <summary>String representation (Java <c>m_display</c>).</summary>
    private string? m_display = "";

    /// <summary>Product-attribute editors (Java <c>m_productEditors</c>).</summary>
    private readonly List<Control> m_productEditors = new();

    /// <summary>Product-attribute "to" editors (Java <c>m_productEditorsTo</c>); a non-number attribute keeps
    /// <see langword="null"/> there, as Java did.</summary>
    private readonly List<Control?> m_productEditorsTo = new();

    /// <summary>Instance-attribute editors (Java <c>m_instanceEditors</c>).</summary>
    private readonly List<Control> m_instanceEditors = new();

    /// <summary>Instance-attribute "to" editors (Java <c>m_instanceEditorsTo</c>).</summary>
    private readonly List<Control?> m_instanceEditorsTo = new();

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(InfoPAttribute));

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The <see cref="ALayout"/> engine of the centre panel (Java: <c>centerPanel.setLayout(new ALayout())</c>).</summary>
    private readonly ALayout centerLayout = new();

    /// <summary>Centre panel that carries the attribute criteria (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel;

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The scroll pane around the criteria panel (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane scrollPane = new();

    /// <summary>Serial-number label (Java <c>serNoLabel</c>).</summary>
    private readonly CLabel serNoLabel = new(Msg.Translate(Env.GetCtx(), "SerNo"));

    /// <summary>Serial-number field (Java <c>serNoField</c>).</summary>
    private readonly VString serNoField = new("SerNo", false, false, true, 10, 20, null, null);

    /// <summary>Lot label (Java <c>lotLabel</c>).</summary>
    private readonly CLabel lotLabel = new(Msg.Translate(Env.GetCtx(), "Lot"));

    /// <summary>Lot field (Java <c>lotField</c>).</summary>
    private readonly VString lotField = new("Lot", false, false, true, 10, 20, null, null);

    /// <summary>Guarantee-date comparison selector (Java <c>guaranteeDateSelection</c>), created in
    /// <see cref="DynInit"/>.</summary>
    private VComboBox? guaranteeDateSelection;

    /// <summary>Guarantee-date editor (Java <c>guaranteeDateField</c>).</summary>
    private readonly VDate guaranteeDateField = new("GuaranteeDate", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "GuaranteeDate"));

    /// <summary>Lot-id label (Java <c>lotLabel2</c>).</summary>
    private readonly CLabel lotLabel2 = new(Msg.Translate(Env.GetCtx(), "M_Lot_ID"));

    /// <summary>Lot selector (Java <c>lotSelection</c>), created in <see cref="InitLotSelection"/>.</summary>
    private VComboBox? lotSelection;

    /// <summary>
    /// Constructor (Java <c>InfoPAttribute(JDialog)</c>): builds the dialog, its criteria and shows it.
    /// </summary>
    /// <param name="parent">the owning dialog, normally the <see cref="InfoProduct"/> window.</param>
    public InfoPAttribute(CDialog? parent)
        : base(parent, Msg.GetMsg(Env.GetCtx(), "InfoPAttribute"), true)
    {
        if (parent is InfoProduct product)
        {
            p_M_AttributeSet_ID = product.GetM_AttributeSet_ID();
        }

        centerPanel = new CPanel(centerLayout);
        try
        {
            JbInit();
            DynInit();
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "InfoPAttribute", e);
        }

        ShowCenterWindow(parent, this);
    }   //  InfoPAttribute

    /// <summary>Static init (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        mainPanel.Dock = DockStyle.Fill;
        Controls.Add(mainPanel);
        centerPanel.Dock = DockStyle.Fill;
        scrollPane.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(scrollPane);
        scrollPane.Controls.Add(centerPanel);
        //  ConfirmPanel
        confirmPanel.Dock = DockStyle.Bottom;
        mainPanel.Controls.Add(confirmPanel);
        confirmPanel.AddActionListener(ActionPerformed);
    }   //  jbInit

    /// <summary>Dynamic init of the centre panel (Java <c>dynInit</c>).</summary>
    private void DynInit()
    {
        var row = AddAttributes();

        var isGuarantee = true;
        var isSerial = true;
        var isLot = true;
        if (p_M_AttributeSet_ID > 0)
        {
            var attributeSet = new MAttributeSet(Env.GetCtx(), p_M_AttributeSet_ID, null);
            isGuarantee = string.Equals(attributeSet.IsGuaranteeDate, "Y", StringComparison.Ordinal);
            isSerial = string.Equals(attributeSet.IsSerNo, "Y", StringComparison.Ordinal);
            isLot = string.Equals(attributeSet.IsLot, "Y", StringComparison.Ordinal);
        }

        //
        var s = Msg.Translate(Env.GetCtx(), "GuaranteeDate");
        guaranteeDateSelection = new VComboBox(new object?[] { s + " <", s + " =", s + " >" });
        InitLotSelection();
        //  Fixed Instance Selection Fields
        if (isSerial)
        {
            AddRow(serNoLabel, new ALayoutConstraint(row++, 0));
            AddRow(serNoField, null);
        }

        if (isLot)
        {
            AddRow(lotLabel, new ALayoutConstraint(row++, 0));
            AddRow(lotField, null);
            AddRow(lotLabel2, new ALayoutConstraint(row++, 0));
            AddRow(lotSelection, null);
        }

        if (isGuarantee)
        {
            AddRow(guaranteeDateSelection, new ALayoutConstraint(row++, 0));
            AddRow(guaranteeDateField, null);
        }

        //
        //  Java: Dimension d = centerPanel.getPreferredSize(); d.width = 400; setPreferredSize(d) — a WinForms preferred
        //  size is read-only, so the same value drives MinimumSize (the substitution InfoInvoice documents).
        centerPanel.MinimumSize = new Size(400, centerPanel.MinimumSize.Height);
    }   //  dynInit

    /// <summary>
    /// Adds the attribute editors (Java <c>addAttributes</c>).
    /// </summary>
    /// <returns>the number of rows used.</returns>
    private int AddAttributes()
    {
        var row = 0;
        var whereAttributeSet = p_M_AttributeSet_ID > 0
            ? "AND M_Attribute_ID IN (SELECT M_Attribute_ID FROM M_AttributeUse WHERE M_AttributeSet_ID="
                + p_M_AttributeSet_ID + ")"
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
                var attributeId = JdbcRead.GetInt(rs, 0);
                var name = JdbcRead.GetString(rs, 1) ?? string.Empty;
                var description = JdbcRead.GetString(rs, 2);
                var attributeValueType = JdbcRead.GetString(rs, 3);
                var isInstanceAttribute = string.Equals(JdbcRead.GetString(rs, 4), "Y", StringComparison.Ordinal);
                //  Add label for product attributes if there are any
                if (!productLine && !isInstanceAttribute)
                {
                    var group = new CPanel();
                    group.SetBorder(new VLine(Msg.Translate(Env.GetCtx(), "IsProductAttribute")));
                    group.Controls.Add(new Panel { Height = VLine.SPACE });
                    AddRow(group, new ALayoutConstraint(row++, 0));
                    productLine = true;
                }

                //  Add label for Instances attributes
                if (!instanceLine && isInstanceAttribute)
                {
                    var group = new CPanel();
                    group.Controls.Add(new Panel { Height = VLine.SPACE });
                    group.SetBorder(new VLine(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute")));
                    group.Controls.Add(new Panel { Height = VLine.SPACE });
                    AddRow(group, new ALayoutConstraint(row++, 0));
                    instanceLine = true;
                }

                //
                var label = new CLabel(name);
                if (!string.IsNullOrEmpty(description))
                {
                    label.ToolTipText = description;
                }

                AddRow(label, new ALayoutConstraint(row++, 0));
                Control? field;
                if (MAttribute.ATTRIBUTEVALUETYPE_List.Equals(attributeValueType))
                {
                    field = new VComboBox(GetAttributeList(attributeId));
                }
                else if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributeValueType))
                {
                    field = new VNumber(name, false, false, true, DisplayType.Number, name);
                }
                else
                {
                    field = new VString(name, false, false, true, 10, 40, null, null);
                }

                label.SetLabelFor(field);
                AddRow(field, null);
                //
                field.Name = attributeId.ToString(CultureInfo.InvariantCulture);
                if (isInstanceAttribute)
                {
                    m_instanceEditors.Add(field);
                }
                else
                {
                    m_productEditors.Add(field);
                }

                //  To (numbers)
                Control? fieldTo = null;
                if (MAttribute.ATTRIBUTEVALUETYPE_Number.Equals(attributeValueType))
                {
                    fieldTo = new VNumber(name, false, false, true, DisplayType.Number, name);
                    AddRow(new CLabel("-"), null);
                    AddRow(fieldTo, null);
                }

                if (isInstanceAttribute)
                {
                    m_instanceEditorsTo.Add(fieldTo);
                }
                else
                {
                    m_productEditorsTo.Add(fieldTo);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //  print instance line if not printed
        if (!instanceLine)
        {
            var isGuarantee = true;
            var isSerial = true;
            var isLot = true;
            if (p_M_AttributeSet_ID > 0)
            {
                var attributeSet = new MAttributeSet(Env.GetCtx(), p_M_AttributeSet_ID, null);
                isGuarantee = string.Equals(attributeSet.IsGuaranteeDate, "Y", StringComparison.Ordinal);
                isSerial = string.Equals(attributeSet.IsSerNo, "Y", StringComparison.Ordinal);
                isLot = string.Equals(attributeSet.IsLot, "Y", StringComparison.Ordinal);
            }

            if (isGuarantee || isSerial || isLot)
            {
                var group = new CPanel();
                group.SetBorder(new VLine(Msg.Translate(Env.GetCtx(), "IsInstanceAttribute")));
                group.Controls.Add(new Panel { Height = VLine.SPACE });
                AddRow(group, new ALayoutConstraint(row++, 0));
                instanceLine = true;
            }
        }

        return row;
    }   //  addAttributes

    /// <summary>
    /// Gets the attribute value list (Java <c>getAttributeList</c>).
    /// </summary>
    /// <param name="mAttributeId">the attribute.</param>
    /// <returns>the key/name pairs, with an empty entry first.</returns>
    private static KeyNamePair[] GetAttributeList(int mAttributeId)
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
            using var pstmt = DB.PrepareStatement(sql, [mAttributeId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 2)));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return list.ToArray();
    }   //  getAttributeList

    /// <summary>
    /// Initialises the lot selection (Java <c>initLotSelection</c>).
    /// </summary>
    private void InitLotSelection()
    {
        var keyNamePairLotList = MLot.GetByAttributeSetId(Env.GetCtx(), p_M_AttributeSet_ID, null)
            .Select(lot => new KeyNamePair(lot.M_Lot_ID, lot.Name))
            .ToList();
        lotSelection = new VComboBox(keyNamePairLotList.ToArray());
    }   //  initLotSelection

    /// <summary>
    /// Action listener (Java <c>actionPerformed</c>): OK builds the query and closes, Cancel clears the result and closes.
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    private void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            SetDisplay();
            CreateQuery();
            Dispose();
        }
        else if (actionCommand.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_query = null;
            m_display = null;
            Dispose();
        }
    }   //  actionPerformed

    /// <summary>
    /// Creates the query (Java <c>createQuery</c>).
    /// <para>Available synonyms: <c>M_Product p</c>, <c>M_ProductPrice pr</c>, <c>M_AttributeSet pa</c>.</para>
    /// </summary>
    /// <returns>the query.</returns>
    private string? CreateQuery()
    {
        /***    Instance Attributes       ***/
        var sb = new StringBuilder();
        //  Serial No
        var s = serNoField.Text;
        if (s.Length > 0)
        {
            _ = sb.Append(" AND asi.SerNo");
            if (s.IndexOf('%') == -1 && s.IndexOf('_') == 1)
            {
                _ = sb.Append('=');
            }
            else
            {
                _ = sb.Append(" LIKE ");
            }

            _ = sb.Append(DB.To_String(s));
        }

        //  Lot Number
        s = lotField.Text;
        if (s.Length > 0)
        {
            _ = sb.Append(" AND asi.Lot");
            if (s.IndexOf('%') == -1 && s.IndexOf('_') == 1)
            {
                _ = sb.Append('=');
            }
            else
            {
                _ = sb.Append(" LIKE ");
            }

            _ = sb.Append(DB.To_String(s));
        }

        //  Lot ID
        if (lotSelection?.GetValue() is KeyNamePair lotPair && lotPair.Key != -1)
        {
            _ = sb.Append(" AND asi.M_Lot_ID=").Append(lotPair.Key);
        }

        //  Guarantee Date
        if (guaranteeDateField.GetTimestamp() is { } ts)
        {
            _ = sb.Append(" AND TRUNC(asi.GuaranteeDate, 'DD')");
            var index = guaranteeDateSelection?.SelectedIndex ?? 0;    //   < = >
            if (index == 0)
            {
                _ = sb.Append('<');
            }
            else if (index == 1)
            {
                _ = sb.Append('=');
            }
            else
            {
                _ = sb.Append('>');
            }

            _ = sb.Append(DB.To_Date(ts, true));
        }

        //  Instance Editors
        AppendAttributeEditors(sb, m_instanceEditors, m_instanceEditorsTo, "asi");
        //  finish Instance Attributes
        if (sb.Length > 0)
        {
            _ = sb.Insert(0, " AND EXISTS (SELECT * FROM M_Storage s"
                + " INNER JOIN M_AttributeSetInstance asi ON (s.M_AttributeSetInstance_ID=asi.M_AttributeSetInstance_ID) "
                + "WHERE s.M_Product_ID=p.M_Product_ID");
            _ = sb.Append(')');
        }

        //  Product Attributes
        AppendAttributeEditors(sb, m_productEditors, m_productEditorsTo, "p");
        //
        m_query = null;
        if (sb.Length > 0)
        {
            m_query = sb.ToString();
        }

        s_log.Config(m_query ?? string.Empty);
        return m_query;
    }   //  createQuery

    /// <summary>
    /// Appends one editor group to the query: instance attributes restrict
    /// <c>asi.M_AttributeSetInstance_ID</c>, product attributes <c>p.M_AttributeSetInstance_ID</c> (Java's two identical
    /// loops of <c>createQuery</c>, factored into one method).
    /// </summary>
    /// <param name="sb">the query buffer.</param>
    /// <param name="editors">the editors.</param>
    /// <param name="editorsTo">the "to" editors (entries may be <see langword="null"/>).</param>
    /// <param name="alias">the table alias of the outcome clause (<c>asi</c> or <c>p</c>).</param>
    private static void AppendAttributeEditors(StringBuilder sb, List<Control> editors, List<Control?> editorsTo,
        string alias)
    {
        for (var i = 0; i < editors.Count; i++)
        {
            var attribute = new StringBuilder();
            var c = editors[i];
            var cTo = editorsTo[i];
            var mAttributeId = int.Parse(c.Name, CultureInfo.InvariantCulture);
            if (c is VComboBox comboBox)
            {
                if (comboBox.GetValue() is KeyNamePair pair && pair.Key != -1)
                {
                    _ = attribute.Append("M_Attribute_ID=").Append(mAttributeId)
                        .Append(" AND M_AttributeValue_ID=").Append(pair.Key);
                }
            }
            else if (c is VNumber number)
            {
                var value = number.GetValue() is decimal numberValue ? numberValue : (decimal?)null;
                var valueTo = cTo is VNumber numberTo && numberTo.GetValue() is decimal toValue
                    ? toValue
                    : (decimal?)null;
                if (value is not null || valueTo is not null)
                {
                    _ = attribute.Append("M_Attribute_ID=").Append(mAttributeId)
                        .Append(" AND ValueNumber");
                    if (value is not null && valueTo is null)
                    {
                        _ = attribute.Append('=').Append(FormatNumber(value.Value));
                    }
                    else if (value is null && valueTo is not null)
                    {
                        _ = attribute.Append("<=").Append(FormatNumber(valueTo.Value));
                    }
                    else if (value is not null && valueTo is not null)
                    {
                        _ = attribute.Append(" BETWEEN ").Append(FormatNumber(value.Value))
                            .Append(" AND ").Append(FormatNumber(valueTo.Value));
                    }
                }
            }
            else
            {
                var field = (VString)c;
                var value = field.Text;
                if (value.Length > 0)
                {
                    _ = attribute.Append("M_Attribute_ID=").Append(mAttributeId)
                        .Append(" AND Value");
                    if (value.IndexOf('%') == -1 && value.IndexOf('_') == -1)
                    {
                        _ = attribute.Append('=');
                    }
                    else
                    {
                        _ = attribute.Append(" LIKE ");
                    }

                    _ = attribute.Append(DB.To_String(value));
                }
            }

            //  Add to where
            if (attribute.Length > 0)
            {
                _ = sb.Append(" AND ").Append(alias).Append(".M_AttributeSetInstance_ID IN "
                    + "(SELECT M_AttributeSetInstance_ID FROM M_AttributeInstance "
                    + "WHERE ")
                    .Append(attribute).Append(')');
            }
        }
    }   //  AppendAttributeEditors

    /// <summary>
    /// Formats a number the way Java's <c>BigDecimal.toString</c> does for the SQL text (invariant, no thousands
    /// separators).
    /// </summary>
    /// <param name="value">the number.</param>
    /// <returns>the text.</returns>
    private static string FormatNumber(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets the display (Java <c>getDisplay</c>).
    /// </summary>
    /// <returns>the string representation of the attribute set instances.</returns>
    public string? GetDisplay() => m_display;

    /// <summary>
    /// Sets the display text (Java <c>setDisplay</c>).
    /// </summary>
    private void SetDisplay()
    {
        var display = new StringBuilder();
        if (serNoField.GetValue()?.ToString() is { Length: > 0 } serNo)
        {
            _ = display.Append(serNo).Append('-');
        }

        if (lotField.GetValue()?.ToString() is { Length: > 0 } lot)
        {
            _ = display.Append(lot).Append('-');
        }

        if (lotSelection is not null && lotSelection.GetDisplay().Length > 0)
        {
            _ = display.Append(lotSelection.GetDisplay()).Append('-');
        }

        if (guaranteeDateField.GetValue() is not null && guaranteeDateSelection is not null)
        {
            _ = display.Append(guaranteeDateSelection.GetDisplay())
                .Append(guaranteeDateField.GetValue()?.ToString()).Append('-');
        }

        AppendEditorDisplays(display, m_productEditors, m_productEditorsTo);
        AppendEditorDisplays(display, m_instanceEditors, m_instanceEditorsTo);
        //  TODO - there is a more elegant way to do this.
        while (display.ToString().Contains("--", StringComparison.Ordinal) && display.Length > 1)
        {
            _ = display.Remove(display.ToString().IndexOf("--", StringComparison.Ordinal), 1);
        }

        while (display.ToString().StartsWith("-", StringComparison.Ordinal) && display.Length >= 1)
        {
            _ = display.Remove(0, 1);
        }

        while (display.ToString().EndsWith("-", StringComparison.Ordinal) && display.Length >= 1)
        {
            _ = display.Remove(display.Length - 1, 1);
        }

        m_display = display.ToString();
    }   //  setDisplay

    /// <summary>
    /// Appends the displays of one editor group (Java's two identical <c>setDisplay</c> loops).
    /// </summary>
    /// <param name="display">the display buffer.</param>
    /// <param name="editors">the editors.</param>
    /// <param name="editorsTo">the "to" editors.</param>
    private static void AppendEditorDisplays(StringBuilder display, List<Control> editors, List<Control?> editorsTo)
    {
        for (var i = 0; i < editors.Count; i++)
        {
            var c = editors[i];
            var cTo = editorsTo[i];
            if (c is VComboBox comboBox)
            {
                _ = display.Append(comboBox.GetDisplay()).Append('-');
            }
            else if (c is VNumber number)
            {
                _ = display.Append(number.GetDisplay()).Append('-');
                if (cTo is VNumber numberTo)
                {
                    _ = display.Append(numberTo.GetDisplay()).Append('-');
                }
            }
            else
            {
                var field = (VString)c;
                _ = display.Append(field.GetDisplay()).Append('-');
            }
        }
    }   //  AppendEditorDisplays

    /// <summary>
    /// Gets the resulting query WHERE clause (Java <c>getWhereClause</c>).
    /// </summary>
    /// <returns>the query, or <see langword="null"/>.</returns>
    public string? GetWhereClause() => m_query;

    /// <summary>
    /// Adds a control to the centre panel at an <see cref="ALayoutConstraint"/> position (Java
    /// <c>centerPanel.add(comp, constraint)</c>); the panel's own <see cref="ALayout"/> engine places it.
    /// </summary>
    /// <param name="control">the control, or <see langword="null"/> (ignored).</param>
    /// <param name="constraint">the grid position, or <see langword="null"/> to append to the last row (as in Java).</param>
    private void AddRow(Control? control, ALayoutConstraint? constraint)
    {
        if (control is null)
        {
            return;
        }

        centerLayout.AddLayoutComponent(control, constraint);
        centerPanel.Controls.Add(control);
    }

    /// <summary>
    /// Shows the dialog centred over its parent (Java <c>AEnv.showCenterWindow(parent, this)</c>; the ported
    /// <see cref="AEnv"/> has no owner-relative centring, so it falls back to its screen-centred member — the same
    /// substitution the ported <c>AChat</c> and the ported info windows record).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to show.</param>
    private static void ShowCenterWindow(Form? parent, Form window)
    {
        _ = parent;
        AEnv.ShowCenterScreen(window);
    }
}   //  InfoPAttribute

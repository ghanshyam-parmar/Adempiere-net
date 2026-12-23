using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Product;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Product attribute set product/instance dialog editor: shows the new/edit switch, the "select existing instance" button,
/// one editor per attribute (list combo, number or text), the lot (with its combo and "new lot" button), the serial number,
/// the guarantee date and the instance description, and saves the instance with its attribute values. Called from
/// <see cref="VPAttribute.ActionPerformed"/>. Port of <c>org.compiere.grid.ed.VPAttributeDialog</c> (894 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); <c>super(frame, title, true)</c> keeps the
/// Java owner/title/modal arguments. <c>getContentPane()</c> work disappears because a WinForms form <i>is</i> its content
/// pane.</item>
/// <item><b>Showing the dialog:</b> Java's constructor ends with <c>AEnv.showCenterWindow(frame, this)</c>, i.e. it packs
/// <i>and shows</i> the dialog itself. The port keeps construction side-effect-free like the sibling dialogs
/// (<see cref="VLocationDialog"/>, <see cref="VLocatorDialog"/>): the constructor centres the dialog with
/// <see cref="AEnv.PositionCenterScreen"/> and the caller shows it with <see cref="Form.ShowDialog()"/>. When
/// <see cref="InitAttributes"/> fails Java disposes the dialog and returns; the port keeps that <see cref="Control.Dispose()"/>,
/// so the caller checks <see cref="Form.IsDisposed"/> before showing it (as <see cref="VPAttribute"/> does).</item>
/// <item><c>BorderLayout</c>/<c>ALayout</c>: the Java <c>BorderLayout</c> of the content pane becomes docking
/// (<see cref="DockStyle.Fill"/> for the centre panel, <see cref="DockStyle.Bottom"/> for the confirm panel), and the
/// <c>ALayout(5,5,true)</c> of the centre panel is the ported <see cref="ALayout"/> used exactly as Java used it:
/// <see cref="ALayout.AddLayoutComponent(Control, object?)"/> receives the <see cref="ALayoutConstraint"/> that Java passed to
/// <c>Container.add(Component, Object)</c>, and a <see langword="null"/> constraint appends the field to the last row.
/// <see cref="ALayout.PreferredLayoutSize"/> replaces Java's <c>getPreferredSize</c>/<c>pack()</c>.</item>
/// <item><c>Insets</c>/<c>Dimension</c>: the only <c>Dimension</c> is the clamped preferred size of the centre panel
/// (<see cref="PackDialog"/>); a WinForms control's preferred size is read-only, so the dialog's
/// <see cref="Form.ClientSize"/> carries it.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>setLabelFor</c> → <see cref="CLabel.SetLabelFor"/>;
/// <c>setFont(new Font(name, BOLD, size))</c> → <see cref="CLabel.SetFontBold"/>; <c>JTextField</c> →
/// <see cref="CTextField"/>; <c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>JButton</c> → the ported
/// <see cref="CButton"/>; <c>JComboBox</c> → the ported <see cref="CComboBox"/> (its model API is
/// <see cref="CComboBox.AddElement"/>/<see cref="CComboBox.GetItemAt"/>/<see cref="CComboBox.GetItemCount"/> instead of
/// <c>addItem</c>/<c>getItemAt</c>/<c>getItemCount"/>); <c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>;
/// <c>CMenuItem</c> → the ported <see cref="CMenuItem"/>; <c>Icon</c> → <see cref="Image"/>.</item>
/// <item><c>Env.getImageIcon("PAttribute16.gif")</c>/<c>"Zoom16.gif"</c> → Font Awesome glyphs through <see cref="AIcon"/>:
/// the local <see cref="AttributeGlyph"/> (<c>fa-tags</c>) and <see cref="ZoomGlyph"/>
/// (<c>fa-magnifying-glass-plus</c>) stand in, because the port ships no GIF resources and <see cref="AIcon"/> declares no
/// attribute/zoom glyph.</item>
/// <item><c>ActionListener</c>/<c>actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>(command, source), the
/// signature of <see cref="AppsAction.ActionListenerHandler"/>; the Java <c>e.getSource()</c> comparisons are
/// reference comparisons on the ported controls and <c>e.getActionCommand()</c> is carried explicitly. The confirm panel is
/// wired with <see cref="ConfirmPanel.AddActionListener"/> plus <see cref="ConfirmPanel.WireButton"/> and the buttons/combo
/// boxes use <see cref="Control.Click"/>/<see cref="ComboBox.SelectionChangeCommitted"/>; Java attaches its listener to the
/// lot combo only after the initial selection, so the port wires the same event only at that same point.</item>
/// <item><c>MouseAdapter.mouseClicked</c> (popup on the lot combo) → <see cref="Control.MouseClick"/> with
/// <see cref="MouseButtons.Right"/>, the ported <c>VPAttributeDialog_mouseAdapter</c> nested class.</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// with the Java <c>setInt</c> calls folded into its positional parameter array, plus a <see cref="System.Data.Common.DbDataReader"/>
/// read through <see cref="JdbcRead"/> (Java's 1-based ordinals become 0-based); <c>DB.close(rs, pstmt)</c> is the
/// <c>using</c> scope. <c>DB.getSQLValueString</c> (which swallows SQL errors in Java) → <see cref="GetSQLValueString"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>;
/// <c>RoundingMode.HALF_UP</c>/<c>setScale(1)</c> → <see cref="decimal.Round(decimal,int,MidpointRounding)"/> with
/// <see cref="MidpointRounding.AwayFromZero"/> when the value has no fraction, which stores the same "x.0" text.</item>
/// <item><c>MAttributeSet.isLot()/isSerNo()/isGuaranteeDate()</c> and their <c>*Mandatory()</c> companions are not ported
/// (the generated <c>X_M_AttributeSet</c> has the <c>Is*</c> string columns): the local <see cref="IsLot"/>,
/// <see cref="IsSerNo"/>, <see cref="IsGuaranteeDate"/>, <see cref="IsLotMandatory"/>, <see cref="IsSerNoMandatory"/> and
/// <see cref="IsGuaranteeDateMandatory"/> are the same <c>"Y".equals(...)</c> tests. <c>MAttribute.isMandatory()</c> is
/// likewise missing and becomes <see cref="IsMandatory(MAttribute)"/>.</item>
/// <item><c>MAttributeSetInstance.getLot()/setLot()/getSerNo()/setSerNo()/getGuaranteeDate()/setGuaranteeDate()/
/// getM_Lot_ID()/setM_Lot_ID()</c> → the generated <c>X_M_AttributeSetInstance</c> properties
/// (<c>Lot</c>, <c>SerNo</c>, <c>GuaranteeDate</c>, <c>M_Lot_ID</c>); <c>getGuaranteeDate(true)</c> is the ported
/// <see cref="MAttributeSetInstance.GetGuaranteeDate(bool)"/> and the no-argument <c>getGuaranteeDate()</c> is its
/// <c>false</c> call (the port only declares the single method); <c>save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>MAttributeSetInstance.createLot(int)</c> is omitted by the ported model (its remarks record that); the Java body is
/// reproduced locally in <see cref="CreateLot"/> on the now-ported <see cref="MLotCtl"/>.</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, name)</c>, its <c>windowNo|context</c>-only overload and
/// <c>Env.isSOTrx(ctx, WindowNo)</c> are not declared by the ported <see cref="Env"/>: the private
/// <see cref="GetContextAsInt(IDictionary{string,object?},int,string)"/>,
/// <see cref="GetContextAsInt(IDictionary{string,object?},int,string,bool)"/> and <see cref="IsSOTrx"/> copies are
/// behaviour-verbatim stand-ins (delete them once <see cref="Env"/> gains the members). <see cref="Env.TAB_INFO"/> is the
/// ported constant, used directly for the tab context writes, as <see cref="VLocationDialog"/> documents.</item>
/// <item><c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>, so the numeric default is <c>0m</c>.</item>
/// <item><c>MDocType.DOCBASETYPE_MaterialPhysicalInventory</c> is not declared by the ported <see cref="MDocType"/> (it carries
/// the other <c>DOCBASETYPE_*</c> constants): the local <see cref="DOCBASETYPE_MaterialPhysicalInventory"/> holds Java's
/// <c>"MMI"</c>; <c>getDocBaseType()</c> is the generated <c>DocBaseType</c> property.</item>
/// <item><c>Env.getImageIcon</c>, <c>Env.getFrame</c> and <c>AEnv.showScreen(frame, SwingConstants.EAST)</c> have no ported
/// counterpart; the zoom (<see cref="CmdZoom"/>) follows the substitution <c>Info.Zoom</c> documents: the dialog is disposed
/// (a WinForms form's modality cannot be dropped after <c>ShowDialog</c>, which is what Java's <c>setModal(false)</c> did) and
/// the Lot window is centred from a short-lived background thread instead of being placed on the east screen edge.</item>
/// <item><c>ADialog.error(WindowNo, Component, AD_Message, String)</c> exists in the port only as the
/// <c>(WindowNo, parent, message)</c> overload, so the <c>FillMandatory</c> token is formatted with the
/// <see cref="Msg.GetMsg(IDictionary{string,object?},string?,object?[])"/> overload — the same user-visible text Java built
/// (the substitution <see cref="VLocationDialog"/> documents).</item>
/// <item><c>dispose()</c> → a <see cref="Form.Dispose(bool)"/> override performing the Java clean-up (remove the children,
/// clear the window context, write the <c>TAB_INFO</c> instance/locator context) before the base dispose. Java's
/// <c>removeAll()</c> is <see cref="Control.Controls"/>' <see cref="Control.ControlCollection.Clear"/>.</item>
/// <item><c>MLot.getByAttributeSetId(...).stream().map(...).collect(...)</c> → a LINQ projection into the same
/// <see cref="KeyNamePair"/> list; <c>toArray()</c> is <see cref="ToItems{T}"/>.</item>
/// <item>Java's quirks are preserved: <c>SAVE_ATTRIBUTES</c> indexes the editor list with the attribute index (the list only
/// holds the writable editors, so Java can overrun it — the port throws the same out-of-range error instead of masking it),
/// the lot combo is only added to the layout when the attribute set <i>has</i> lots, and <c>setDescription</c> is called
/// without arguments as Java did.</item>
/// </list>
/// <para><b>Parallel-wave dependency:</b> <see cref="PAttributeInstance"/> is the ported dialog in
/// <c>Compiere.Apps.Search</c> (ported in this same wave), so it is a normal type reference, not a gap. <c>IsLot</c> etc.
/// document the model getters the ported <see cref="MAttributeSet"/> lacks.</para>
/// </remarks>
public class VPAttributeDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -1062346984681892620L;

    /// <summary>
    /// The Java <c>X_C_DocType.DOCBASETYPE_MaterialPhysicalInventory</c> value (<c>"MMI"</c>), which the ported
    /// <see cref="MDocType"/> does not declare (port-only constant; see the type remarks).
    /// </summary>
    private const string DOCBASETYPE_MaterialPhysicalInventory = "MMI";

    /// <summary>The Font Awesome <c>fa-tags</c> code point used in place of the Java <c>images/PAttribute16.gif</c>.</summary>
    private const char AttributeGlyph = '\uf02c';

    /// <summary>The Font Awesome <c>fa-magnifying-glass-plus</c> code point used in place of the Java <c>images/Zoom16.gif</c>.</summary>
    private const char ZoomGlyph = '\uf00e';

    /// <summary>Length of an instance value (Java <c>INSTANCE_VALUE_LENGTH</c>, 40).</summary>
    private const int INSTANCE_VALUE_LENGTH = 40;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(VPAttributeDialog));

    /// <summary>Whether the dialog is read-write (Java <c>m_readWrite</c>).</summary>
    private bool m_readWrite;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>
    /// The attribute set instance being edited (Java <c>attributeSetInstance</c>). Java has no null checks on it after
    /// <see cref="InitAttributes"/>; the port keeps the field nullable-free with <c>null!</c>, like the sibling dialogs do for
    /// their constructor-assigned controls.
    /// </summary>
    private MAttributeSetInstance m_attributeSetInstance = null!;

    /// <summary>The attribute set instance id (Java <c>attributeSetInstanceId</c>).</summary>
    private int m_attributeSetInstanceId;

    /// <summary>The locator selected with the instance (Java <c>locatorId</c>).</summary>
    private int m_locatorId;

    /// <summary>The instance name returned to the caller (Java <c>attributeSetInstanceName</c>).</summary>
    private string? m_attributeSetInstanceName;

    /// <summary>The product id (Java <c>productId</c>).</summary>
    private int m_productId;

    /// <summary>The business partner id (Java <c>partnerId</c>).</summary>
    private int m_partnerId;

    /// <summary>The calling column id (Java <c>columnId</c>).</summary>
    private int m_columnId;

    /// <summary>The calling window number (Java <c>windowNoParent</c>).</summary>
    private int m_windowNoParent;

    /// <summary>Whether product attributes are entered, i.e. the product window (Java <c>productWindow</c>).</summary>
    private bool m_productWindow;

    /// <summary>Whether the dialog result changed (Java <c>changed</c>).</summary>
    private bool m_changed;

    /// <summary>The layout row counter (Java <c>row</c>).</summary>
    private int m_row;

    /// <summary>The list of writable editors, one per editable attribute (Java <c>editors</c>).</summary>
    private readonly List<CEditor> m_editors = new();

    /// <summary>The "new/edit instance" check box (Java <c>cbNewEdit</c>).</summary>
    private readonly CCheckBox cbNewEdit = new();

    /// <summary>The "select existing instance" button (Java <c>bSelect</c>).</summary>
    private readonly CButton bSelect = new(AIcon.GetIcon(AttributeGlyph, 16));

    /// <summary>The lot text field (Java <c>fieldLotString</c>).</summary>
    private readonly VString fieldLotString = new("Lot", false, false, true, 20, 20, null, null);

    /// <summary>The lot combo box (Java <c>fieldLot</c>), created in <see cref="InitAttributes"/> when the set has lots.</summary>
    private CComboBox? fieldLot;

    /// <summary>The "new lot" button (Java <c>bLot</c>).</summary>
    private readonly CButton bLot = new(Msg.GetMsg(Env.GetCtx(), "New"));

    /// <summary>The lot popup menu (Java <c>popupMenu</c>).</summary>
    private readonly ContextMenuStrip popupMenu = new();

    /// <summary>The lot "zoom" menu item (Java <c>mZoom</c>).</summary>
    private CMenuItem? m_zoom;

    /// <summary>The serial number field (Java <c>fieldSerNo</c>).</summary>
    private readonly VString fieldSerNo = new("SerNo", false, false, true, 20, 20, null, null);

    /// <summary>The "new serial number" button (Java <c>bSerNo</c>).</summary>
    private readonly CButton bSerNo = new(Msg.GetMsg(Env.GetCtx(), "New"));

    /// <summary>The guarantee date field (Java <c>fieldGuaranteeDate</c>).</summary>
    private readonly VDate fieldGuaranteeDate = new("GuaranteeDate", false, false, true, DisplayType.Date,
        Msg.Translate(Env.GetCtx(), "GuaranteeDate"));

    /// <summary>The read-only description field (Java <c>fieldDescription</c>).</summary>
    private readonly CTextField fieldDescription = new(20);

    /// <summary>The centre panel holding the dynamic attribute rows (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel;

    /// <summary>The Java <c>ALayout(5,5,true)</c> layout of the centre panel (Java <c>centerLayout</c>).</summary>
    private readonly ALayout centerLayout = new(5, 5, true);

    /// <summary>The OK/Cancel bar (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The column name of the attribute field, read from <c>AD_Column</c> (Java <c>m_columnName</c>).</summary>
    private string? m_columnName;

    /// <summary>
    /// The product (Java <c>m_product</c>). Java leaves it null for the non-product path and only reads it after assigning it;
    /// the port keeps the field non-nullable with <c>null!</c> for the same reason as
    /// <see cref="m_attributeSetInstance"/>.
    /// </summary>
    private MProduct m_product = null!;

    /// <summary>Whether the product window shows product attributes (Java <c>m_productASI</c>).</summary>
    private bool m_productASI;

    /// <summary>Mouse listener for the popup menu (Java <c>VPAttributeDialog_mouseAdapter</c>).</summary>
    /// <remarks>
    /// Ported as a nested class that is given its owning dialog explicitly (C# nested classes do not capture their outer
    /// instance); Java's <c>mouseClicked</c> only opened the popup menu on a right click.
    /// </remarks>
    private sealed class VPAttributeDialog_mouseAdapter
    {
        /// <summary>The owning dialog (Java's implicit outer instance).</summary>
        private readonly VPAttributeDialog m_adaptee;

        /// <summary>Creates the adapter for a dialog (Java <c>VPAttributeDialog_mouseAdapter(VPAttributeDialog)</c>).</summary>
        /// <param name="adaptee">the dialog.</param>
        public VPAttributeDialog_mouseAdapter(VPAttributeDialog adaptee)
        {
            m_adaptee = adaptee;
        }

        /// <summary>Shows the popup menu on a right click (Java <c>mouseClicked</c>).</summary>
        /// <param name="sender">the control that raised the event.</param>
        /// <param name="e">the mouse event.</param>
        public void MouseClicked(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && sender is Control control)
            {
                m_adaptee.popupMenu.Show(control, e.Location);
            }
        }
    }

    /// <summary>Creates the product attribute instance dialog (Java's constructor).</summary>
    /// <param name="frame">the parent frame, or <see langword="null"/>.</param>
    /// <param name="M_AttributeSetInstance_ID">the product attribute set instance id.</param>
    /// <param name="M_Product_ID">the product id.</param>
    /// <param name="C_BPartner_ID">the business partner id.</param>
    /// <param name="productWindow">whether this is the product window (define the product instance).</param>
    /// <param name="AD_Column_ID">the calling column id.</param>
    /// <param name="WindowNo">the calling window number.</param>
    /// <param name="readWrite">whether the dialog is read-write.</param>
    public VPAttributeDialog(Form? frame, int M_AttributeSetInstance_ID, int M_Product_ID, int C_BPartner_ID,
        bool productWindow, int AD_Column_ID, int WindowNo, bool readWrite)
        : base(frame, Msg.Translate(Env.GetCtx(), "M_AttributeSetInstance_ID"), true)
    {
        centerPanel = new CPanel(centerLayout);
        Log.Config("M_AttributeSetInstance_ID=" + M_AttributeSetInstance_ID
                   + ", M_Product_ID=" + M_Product_ID
                   + ", C_BPartner_ID=" + C_BPartner_ID
                   + ", ProductW=" + productWindow + ", Column=" + AD_Column_ID);
        m_windowNo = Env.CreateWindowNo(this);
        m_attributeSetInstanceId = M_AttributeSetInstance_ID;
        m_productId = M_Product_ID;
        m_partnerId = C_BPartner_ID;
        m_productWindow = productWindow;
        m_columnId = AD_Column_ID;
        m_windowNoParent = WindowNo;
        m_readWrite = readWrite;

        //	get columnName from ad_column
        m_columnName = GetSQLValueString(null, "SELECT ColumnName FROM AD_Column WHERE AD_Column_ID = ?", m_columnId);
        if (string.IsNullOrWhiteSpace(m_columnName))
        {
            //	fallback
            m_columnName = "M_AttributeSetInstance_ID";
        }

        try
        {
            JbInit();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "VPAttributeDialog" + ex);
        }

        //	Dynamic Init
        if (!InitAttributes())
        {
            Dispose();
            return;
        }

        //	Java: AEnv.showCenterWindow(frame, this) — packs and shows the dialog; the port centres it (the caller shows it,
        //	see the type remarks).
        AEnv.PositionCenterScreen(this);
    }

    /// <summary>Layout (Java <c>jbInit</c>): the centre panel and the confirm bar, wired to <see cref="ActionPerformed"/>.</summary>
    private void JbInit()
    {
        //	Java: getContentPane().setLayout(mainLayout); add(centerPanel, CENTER); add(confirmPanel, SOUTH).
        Controls.Add(centerPanel);
        centerPanel.Dock = DockStyle.Fill;
        Controls.Add(confirmPanel);
        confirmPanel.Dock = DockStyle.Bottom;
        //
        confirmPanel.AddActionListener((command, source) => ActionPerformed(command, source));
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        AcceptButton = confirmPanel.GetOKButton();
        CancelButton = confirmPanel.GetCancelButton();
    }
    /// <summary>Dynamic initialisation of the attribute lines (Java <c>initAttributes</c>).</summary>
    /// <returns>whether the dialog was initialised.</returns>
    private bool InitAttributes()
    {
        if (m_productId == 0 && !m_productWindow)
        {
            return false;
        }

        MAttributeSet? attributeSet;

        if (m_productId != 0)
        {
            //	Get Model
            m_product = MProduct.Get(Env.GetCtx(), m_productId)!;
            if (m_product.M_AttributeSetInstance_ID > 0)
            {
                m_productASI = true;
                //	The product has an instance associated with it.
                if (m_attributeSetInstanceId != m_product.M_AttributeSetInstance_ID)
                {
                    Log.Fine("Different ASI than what is specified on Product!");
                }
            }
            else
            {
                //	Only show product attributes when in the product window.
                m_productASI = m_productWindow;
            }

            var newInstance = MAttributeSetInstance.Get(Env.GetCtx(), m_attributeSetInstanceId, m_productId);
            if (newInstance is null)
            {
                Log.Severe("No Model for M_AttributeSetInstance_ID=" + m_attributeSetInstanceId + ", M_Product_ID="
                           + m_productId);
                return false;
            }

            m_attributeSetInstance = newInstance;
            Env.SetContext(Env.GetCtx(), m_windowNo, "M_AttributeSet_ID", m_attributeSetInstance.M_AttributeSet_ID);

            //	Get Attribute Set
            attributeSet = m_attributeSetInstance.GetMAttributeSet();
        }
        else
        {
            var attributeSetId = GetContextAsInt(Env.GetCtx(), m_windowNoParent, "M_AttributeSet_ID");
            m_attributeSetInstance = new MAttributeSetInstance(Env.GetCtx(), 0, attributeSetId, null);
            attributeSet = m_attributeSetInstance.GetMAttributeSet();
        }

        //	Product has no Attribute Set: Java's error dialog is commented out (see the Java source).
        var mas = attributeSet;

        //	BF3468823 Show Product Attributes
        //	Product attributes can be shown in any window but are read/write only in the product window. Instance attributes
        //	are shown in any window but the product window and are always read/write. The two are exclusive and can't co-exist.
        if (!m_productWindow || !m_productASI)	//	Set Instance Attributes and dialog controls
        {
            if (!m_productASI)	//	Instance attributes possible. Set up controls.
            {
                //	New/Edit - Selection
                if (m_attributeSetInstanceId == 0)	//	new
                {
                    cbNewEdit.Text = Msg.GetMsg(Env.GetCtx(), "NewRecord");
                }
                else
                {
                    cbNewEdit.Text = Msg.GetMsg(Env.GetCtx(), "EditRecord");
                }

                cbNewEdit.Click += (_, _) => ActionPerformed(null, cbNewEdit);
                AddLabelRow(cbNewEdit);
                bSelect.Text = Msg.GetMsg(Env.GetCtx(), "SelectExisting");
                bSelect.Click += (_, _) => ActionPerformed(null, bSelect);
                Append(bSelect);
            }

            //	Add the Instance Attributes if any. If its a product attribute set this will do nothing.
            var attributes = mas!.GetMAttributes(true);
            Log.Fine("Instance Attributes=" + attributes.Length);
            for (var i = 0; i < attributes.Length; i++)
            {
                AddAttributeLine(attributes[i], false, false);
            }
        }

        if (mas is not null)
        {
            //	Product attributes can be shown in any window but are read/write in the Product window only.
            //	This will do nothing if it is an instance attribute set.
            var attributes = mas.GetMAttributes(false);	//	False = product attribute instances
            Log.Fine("Product Attributes=" + attributes.Length);
            for (var i = 0; i < attributes.Length; i++)
            {
                AddAttributeLine(attributes[i], true, !m_productWindow);
            }
        }

        //	Lot
        if ((!m_productWindow || !m_productASI) && IsLot(mas!))
        {
            var label = new CLabel(Msg.Translate(Env.GetCtx(), "Lot"));
            label.SetLabelFor(fieldLotString);
            AddLabelRow(label);
            Append(fieldLotString);
            fieldLotString.Text = m_attributeSetInstance.Lot ?? string.Empty;
            var keyNamePairLotList = MLot.GetByAttributeSetId(Env.GetCtx(), m_attributeSetInstance.M_AttributeSet_ID,
                    m_attributeSetInstance.Get_TrxName())
                .Select(lot => new KeyNamePair(lot.M_Lot_ID, lot.Name))
                .ToList();
            var lotCombo = new CComboBox(ToItems(keyNamePairLotList));
            fieldLot = lotCombo;
            label = new CLabel(Msg.Translate(Env.GetCtx(), "M_Lot_ID"));
            label.SetLabelFor(lotCombo);
            AddLabelRow(label);
            Append(lotCombo);
            if (m_attributeSetInstance.M_Lot_ID != 0)
            {
                for (var i = 1; i < lotCombo.GetItemCount(); i++)
                {
                    if (lotCombo.GetItemAt(i) is KeyNamePair pp && pp.Key == m_attributeSetInstance.M_Lot_ID)
                    {
                        lotCombo.SelectedIndex = i;
                        fieldLotString.ReadOnly = true;	//	Java: setEditable(false)
                        break;
                    }
                }
            }

            lotCombo.SelectionChangeCommitted += (_, _) => ActionPerformed(null, lotCombo);
            //	New Lot Button
            if (m_attributeSetInstance.GetMAttributeSet()!.M_LotCtl_ID != 0 && m_readWrite)
            {
                if (MRole.GetDefault().IsTableAccess(MLot.Table_ID, false)
                    && MRole.GetDefault().IsTableAccess(MLotCtl.Table_ID, false)
                    && !m_attributeSetInstance.IsExcludeLot(m_columnId,
                        IsSOTrx(Env.GetCtx(), m_windowNoParent)))
                {
                    Append(bLot);
                    bLot.Click += (_, _) => ActionPerformed(null, bLot);
                }
            }

            //	Popup
            var mouseAdapter = new VPAttributeDialog_mouseAdapter(this);
            lotCombo.MouseClick += mouseAdapter.MouseClicked;
            var zoomMenu = new CMenuItem(Msg.GetMsg(Env.GetCtx(), "Zoom"), AIcon.GetIcon(ZoomGlyph, 16)!);
            m_zoom = zoomMenu;
            //	Java compares e.getSource() == mZoom; a ToolStripMenuItem is not a Control, so the action command carries
            //	the same information (see the type remarks).
            zoomMenu.Click += (_, _) => ActionPerformed(ConfirmPanel.A_ZOOM, null);
            _ = popupMenu.Items.Add(zoomMenu);
        }	//	Lot

        //	SerNo
        if ((!m_productWindow || !m_productASI) && IsSerNo(mas!))
        {
            var label = new CLabel(Msg.Translate(Env.GetCtx(), "SerNo"));
            label.SetLabelFor(fieldSerNo);
            fieldSerNo.Text = m_attributeSetInstance.SerNo ?? string.Empty;
            AddLabelRow(label);
            Append(fieldSerNo);
            //	New SerNo Button
            if (m_attributeSetInstance.GetMAttributeSet()!.M_SerNoCtl_ID != 0 && m_readWrite)
            {
                if (MRole.GetDefault().IsTableAccess(MSerNoCtl.Table_ID, false)
                    && !m_attributeSetInstance.IsExcludeSerNo(m_columnId,
                        IsSOTrx(Env.GetCtx(), m_windowNoParent)))
                {
                    Append(bSerNo);
                    bSerNo.Click += (_, _) => ActionPerformed(null, bSerNo);
                }
            }
        }	//	SerNo

        //	GuaranteeDate
        if ((!m_productWindow || !m_productASI) && IsGuaranteeDate(mas!))
        {
            var label = new CLabel(Msg.Translate(Env.GetCtx(), "GuaranteeDate"));
            label.SetLabelFor(fieldGuaranteeDate);
            if (m_attributeSetInstanceId == 0)
            {
                fieldGuaranteeDate.SetValue(m_attributeSetInstance.GetGuaranteeDate(true));
            }
            else
            {
                fieldGuaranteeDate.SetValue(m_attributeSetInstance.GetGuaranteeDate(false));
            }

            AddLabelRow(label);
            Append(fieldGuaranteeDate);
        }	//	GuaranteeDate

        if (m_row == 0)
        {
            ADialog.Error(m_windowNo, this, "PAttributeNoInfo");
            //	return false;
        }

        //	New/Edit Window
        if ((!m_productWindow || !m_productASI) && m_columnId != 0 && m_readWrite)
        {
            cbNewEdit.Checked = m_attributeSetInstanceId == 0;
            CmdNewEdit();
        }

        //	Attribute Set Instance Description
        var descriptionLabel = new CLabel(Msg.Translate(Env.GetCtx(), "Description"));
        descriptionLabel.SetLabelFor(fieldDescription);
        fieldDescription.Text = m_attributeSetInstance.Description ?? string.Empty;
        fieldDescription.ReadOnly = true;
        AddLabelRow(descriptionLabel);
        Append(fieldDescription);

        //	Window usually to wide (??)
        PackDialog();
        return true;
    }

    /// <summary>Adds an attribute editor line (Java <c>addAttributeLine</c>).</summary>
    /// <param name="attribute">the attribute.</param>
    /// <param name="product">whether it is a product-level attribute.</param>
    /// <param name="readOnly">whether the value is read-only.</param>
    private void AddAttributeLine(MAttribute attribute, bool product, bool readOnly)
    {
        Log.Fine(attribute + ", Product=" + product + ", R/O=" + readOnly);
        var label = new CLabel(attribute.Name);
        if (product)
        {
            label.SetFontBold(true);	//	Java: setFont(new Font(name, Font.BOLD, size))
        }

        if (attribute.Description is not null)
        {
            label.ToolTipText = attribute.Description;
        }

        AddLabelRow(label);
        //
        var instance = attribute.GetMAttributeInstance(m_attributeSetInstanceId);
        if (string.Equals(MAttribute.ATTRIBUTEVALUETYPE_List, attribute.AttributeValueType, StringComparison.Ordinal))
        {
            var values = attribute.GetMAttributeValues() ?? Array.Empty<MAttributeValue?>();	//	optional = null
            var editor = new CComboBox(ToItems(values));
            var found = false;
            if (instance is not null)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    if (values[i] is { } attributeValue
                        && attributeValue.M_AttributeValue_ID == instance.M_AttributeValue_ID)
                    {
                        editor.SelectedIndex = i;
                        found = true;
                        break;
                    }
                }

                if (found)
                {
                    Log.Fine("Attribute=" + attribute.Name + " #" + values.Length + " - found: " + instance);
                }
                else
                {
                    Log.Warning("Attribute=" + attribute.Name + " #" + values.Length + " - NOT found: " + instance);
                }
            }	//	setComboBox
            else
            {
                Log.Fine("Attribute=" + attribute.Name + " #" + values.Length + " no instance");
            }

            label.SetLabelFor(editor);
            Append(editor);
            if (readOnly)
            {
                editor.Enabled = false;		//	Java: setEnabled(false)
            }
            else
            {
                m_editors.Add(editor);
            }
        }
        else if (string.Equals(MAttribute.ATTRIBUTEVALUETYPE_Number, attribute.AttributeValueType, StringComparison.Ordinal))
        {
            var editor = new VNumber(attribute.Name, IsMandatory(attribute), readOnly, !readOnly, DisplayType.Number,
                attribute.Name);
            if (instance is not null)
            {
                editor.SetValue(instance.ValueNumber);
            }
            else
            {
                editor.SetValue(0m);	//	Java: Env.ZERO (the ported Env does not declare it)
            }

            label.SetLabelFor(editor);
            Append(editor);
            if (readOnly)
            {
                editor.Enabled = false;
            }
            else
            {
                m_editors.Add(editor);
            }
        }
        else	//	Text Field
        {
            var editor = new VString(attribute.Name, IsMandatory(attribute), false, true, 20, INSTANCE_VALUE_LENGTH, null,
                null);
            if (instance is not null)
            {
                editor.Text = instance.Value ?? string.Empty;
            }

            label.SetLabelFor(editor);
            Append(editor);
            if (readOnly)
            {
                editor.Enabled = false;
            }
            else
            {
                m_editors.Add(editor);
            }
        }
    }

    /// <summary>
    /// Adds a label in the first column of the next row and advances the row counter (Java's
    /// <c>centerPanel.add(label, new ALayoutConstraint(row++, 0))</c>).
    /// </summary>
    /// <param name="control">the control to add.</param>
    private void AddLabelRow(Control control)
    {
        centerPanel.Controls.Add(control);
        centerLayout.AddLayoutComponent(control, new ALayoutConstraint(m_row++, 0));
    }

    /// <summary>
    /// Appends a field to the last row (Java's <c>centerPanel.add(field, null)</c>, which the ported
    /// <see cref="ALayout"/> implements as "end of the last row" for a <see langword="null"/> constraint).
    /// </summary>
    /// <param name="control">the control to add.</param>
    private void Append(Control control)
    {
        centerPanel.Controls.Add(control);
        centerLayout.AddLayoutComponent(control, null);
    }

    /// <summary>
    /// Sizes the dialog from the centre panel and the confirm bar, clamping the width to 500 pixels as Java did before
    /// <c>pack()</c> (Java <c>initAttributes</c>' tail plus <c>AEnv.showCenterWindow</c>'s pack).
    /// </summary>
    private void PackDialog()
    {
        PerformLayout();
        var size = centerLayout.PreferredLayoutSize(centerPanel);
        size.Width = Math.Min(500, size.Width);
        var southHeight = Math.Max(32, confirmPanel.GetPreferredSize(Size.Empty).Height);
        ClientSize = new Size(Math.Max(320, size.Width + 20), size.Height + southHeight + 20);
    }

    /// <summary>
    /// Disposes the dialog and writes the instance/locator into the info tab context (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Controls.Clear();	//	Java: removeAll()
            Env.ClearWinContext(Env.GetCtx(), m_windowNo);	//	Java: Env.clearWinContext(windowNo)
            //
        Env.SetContext(Env.GetCtx(), m_windowNo, Env.TAB_INFO, m_columnName,
                m_attributeSetInstanceId.ToString(CultureInfo.InvariantCulture));
        Env.SetContext(Env.GetCtx(), m_windowNo, Env.TAB_INFO, "M_Locator_ID",
                m_locatorId.ToString(CultureInfo.InvariantCulture));
        }

        base.Dispose(disposing);
    }

    /// <summary>Handles every button, the check box, the lot combo and the confirm bar (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the Java action command (OK/Cancel), or <see langword="null"/> for a control event.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        //	Select Instance
        if (ReferenceEquals(source, bSelect))
        {
            if (CmdSelect())
            {
                Dispose();
            }
        }
        //	New/Edit
        else if (ReferenceEquals(source, cbNewEdit))
        {
            CmdNewEdit();
        }
        //	Select Lot from existing
        else if (ReferenceEquals(source, fieldLot))
        {
            if (fieldLot?.SelectedItem is KeyNamePair pp && pp.Key != -1)
            {
                fieldLotString.Text = pp.Name ?? string.Empty;
                fieldLotString.ReadOnly = true;
                m_attributeSetInstance.M_Lot_ID = pp.Key;
            }
            else
            {
                fieldLotString.ReadOnly = false;
                m_attributeSetInstance.M_Lot_ID = 0;
            }
        }
        //	Create New Lot
        else if (ReferenceEquals(source, bLot))
        {
            var pp = CreateLot(m_productId);
            if (pp is not null && fieldLot is not null)
            {
                fieldLot.AddElement(pp);
                fieldLot.SetSelectedItem(pp);
                fieldLotString.Text = m_attributeSetInstance.Lot ?? string.Empty;
                fieldLotString.ReadOnly = true;
            }
        }
        //	Create New SerNo
        else if (ReferenceEquals(source, bSerNo))
        {
            fieldSerNo.Text = m_attributeSetInstance.GetSerNo(true) ?? string.Empty;
        }

        //	OK
        else if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            if (SaveSelection())
            {
                Dispose();
            }
        }
        //	Cancel
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            if (m_productWindow || !m_productASI)
            {
                m_changed = m_attributeSetInstanceId != 0;
                m_attributeSetInstanceId = 0;
                m_locatorId = 0;
            }

            Dispose();
        }
        //	Zoom M_Lot — Java: else if (e.getSource() == mZoom). A ToolStripMenuItem is not a Control, so the click also
        //	carries ConfirmPanel.A_ZOOM as its action command; the source comparison is kept because Java has it.
        else if (ReferenceEquals(source, m_zoom)
                 || string.Equals(actionCommand, ConfirmPanel.A_ZOOM, StringComparison.Ordinal))
        {
            CmdZoom();
        }
        else
        {
            Log.Severe("not found - " + actionCommand + " / " + source);
        }
    }

    /// <summary>Instance selection button (Java <c>cmd_select</c>).</summary>
    /// <returns>whether an instance was selected.</returns>
    private bool CmdSelect()
    {
        Log.Config("");

        var warehouseId = GetContextAsInt(Env.GetCtx(), m_windowNoParent, "M_Warehouse_ID");

        var docTypeId = GetContextAsInt(Env.GetCtx(), m_windowNoParent, "C_DocType_ID");
        if (docTypeId > 0)
        {
            var docType = new MDocType(Env.GetCtx(), docTypeId, null);
            var docBase = docType.DocBaseType;
            //	consider also old lot numbers at inventory
            if (string.Equals(docBase, MDocType.DOCBASETYPE_MaterialReceipt, StringComparison.Ordinal)
                || string.Equals(docBase, DOCBASETYPE_MaterialPhysicalInventory, StringComparison.Ordinal))
            {
                warehouseId = 0;
            }
        }

        //	teo_sarca [ 1564520 ] Inventory Move: can't select existing attributes
        //	Trifon - Always read Locator from Context. There are too many windows to read explicitly one by one.
        var locatorId = GetContextAsInt(Env.GetCtx(), m_windowNoParent, X_M_MovementLine.COLUMNNAME_M_Locator_ID,
            onlyWindow: true);

        var title = "";
        //	Get Text
        var sql = "SELECT p.Name, w.Name, w.M_Warehouse_ID FROM M_Product p, M_Warehouse w "
                  + "WHERE p.M_Product_ID=? AND w.M_Warehouse_ID"
                  + (locatorId <= 0
                      ? "=?"
                      : " IN (SELECT M_Warehouse_ID FROM M_Locator where M_Locator_ID=?)"); //	teo_sarca [ 1564520 ]
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_productId, locatorId <= 0 ? warehouseId : locatorId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                title = ": " + JdbcRead.GetString(rs, 0) + " - " + JdbcRead.GetString(rs, 1);
                warehouseId = JdbcRead.GetInt(rs, 2);	//	fetch the actual warehouse - teo_sarca [ 1564520 ]
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //
        using var pai = new PAttributeInstance(this, title, warehouseId, locatorId, m_productId, m_partnerId);
        _ = pai.ShowDialog();

        //
        if (m_attributeSetInstanceId != pai.GetM_AttributeSetInstance_ID()
            || !(m_attributeSetInstanceId == 0 && pai.GetM_AttributeSetInstance_ID() == -1))
        {
            m_changed = true;
            //
            if (pai.GetM_AttributeSetInstance_ID() != -1)
            {
                m_attributeSetInstanceId = pai.GetM_AttributeSetInstance_ID();
                m_attributeSetInstanceName = pai.GetM_AttributeSetInstanceName();
                m_locatorId = pai.GetM_Locator_ID();
            }
            else
            {
                m_attributeSetInstanceId = 0;
                m_attributeSetInstanceName = "";
                //	Leave the locator alone
            }
        }

        return m_changed;
    }

    /// <summary>Instance new/edit switch (Java <c>cmd_newEdit</c>).</summary>
    private void CmdNewEdit()
    {
        var rw = cbNewEdit.Checked;
        Log.Config("R/W=" + rw + " " + m_attributeSetInstance);
        //
        fieldLotString.ReadOnly = !(rw && m_attributeSetInstance.M_Lot_ID == 0);
        fieldLot?.SetReadWrite(rw);
        bLot.SetReadWrite(rw);
        fieldSerNo.SetReadWrite(rw);
        bSerNo.SetReadWrite(rw);
        fieldGuaranteeDate.SetReadWrite(rw);
        //
        for (var i = 0; i < m_editors.Count; i++)
        {
            var editor = m_editors[i];
            editor.SetReadWrite(rw);
        }
    }

    /// <summary>Zooms to the lot window (Java <c>cmd_zoom</c>).</summary>
    private void CmdZoom()
    {
        var lotId = 0;
        if (fieldLot?.SelectedItem is KeyNamePair pp)
        {
            lotId = pp.Key;
        }

        var zoomQuery = new MQuery("M_Lot");
        zoomQuery.AddRestriction("M_Lot_ID", MQuery.EQUAL, lotId);
        Log.Info(zoomQuery.ToString());
        //
        Cursor = Cursors.WaitCursor;
        //
        var adWindowId = MWindow.GetWindow_ID("Lot");		//	Lot
        var frame = new AWindow();
        if (frame.InitWindow(adWindowId, zoomQuery))
        {
            //	Java: setVisible(false); setModal(false); setVisible(true); AEnv.addToWindowManager(frame);
            //	A WinForms form's modality cannot be removed after ShowDialog, so the dialog is disposed as Info.Zoom
            //	documents, and the Lot window is shown centred (Java's AEnv.showScreen(frame, SwingConstants.EAST) has no
            //	ported counterpart).
            AEnv.AddToWindowManager(frame);
            Cursor = Cursors.Default;
            Dispose();
            //	Java: async window - not able to get feedback.
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    System.Threading.Thread.Sleep(50);
                }
                catch (Exception)
                {
                    //	Java swallows the interruption too.
                }

                AEnv.ShowCenterScreen(frame);
            })
            {
                IsBackground = true,
            };
            thread.Start();
            return;
        }

        //
        Cursor = Cursors.Default;
    }

    /// <summary>Save selection (Java <c>saveSelection</c>).</summary>
    /// <returns>whether it was saved.</returns>
    private bool SaveSelection()
    {
        if (!m_readWrite)
        {
            return true;
        }

        Log.Info("");
        var attributeSet = m_attributeSetInstance.GetMAttributeSet();
        if (attributeSet is null)
        {
            return true;
        }

        //
        m_changed = false;
        var mandatory = "";
        if ((!m_productWindow || !m_productASI) && IsLot(attributeSet))
        {
            Log.Fine("Lot=" + fieldLotString.Text);
            var text = fieldLotString.Text;
            m_attributeSetInstance.Lot = text;
            if (IsLotMandatory(attributeSet) && text.Length == 0)
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "Lot");
            }

            m_changed = true;
        }	//	Lot

        if ((!m_productWindow || !m_productASI) && IsSerNo(attributeSet))
        {
            Log.Fine("SerNo=" + fieldSerNo.Text);
            var text = fieldSerNo.Text;
            m_attributeSetInstance.SerNo = text;
            if (IsSerNoMandatory(attributeSet) && text.Length == 0)
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "SerNo");
            }

            m_changed = true;
        }	//	SerNo

        if ((!m_productWindow || !m_productASI) && IsGuaranteeDate(attributeSet))
        {
            Log.Fine("GuaranteeDate=" + fieldGuaranteeDate.GetValue());
            //	Java: (Timestamp) fieldGuaranteeDate.getValue().
            var ts = fieldGuaranteeDate.GetTimestamp();
            m_attributeSetInstance.GuaranteeDate = ts;
            if (IsGuaranteeDateMandatory(attributeSet) && ts is null)
            {
                mandatory += " - " + Msg.Translate(Env.GetCtx(), "GuaranteeDate");
            }

            m_changed = true;
        }	//	GuaranteeDate

        //	***	Save Attributes ***
        //	New Instance
        if (m_changed || m_attributeSetInstance.M_AttributeSetInstance_ID == 0)
        {
            m_attributeSetInstance.Save();
            m_attributeSetInstanceId = m_attributeSetInstance.M_AttributeSetInstance_ID;
            m_attributeSetInstanceName = m_attributeSetInstance.Description;
        }

        //	Save attributes
        if (m_attributeSetInstanceId > 0 && m_readWrite)
        {
            //	Save Instance Attributes
            var attributes = attributeSet.GetMAttributes(!m_productASI);
            for (var i = 0; i < attributes.Length; i++)
            {
                if (string.Equals(MAttribute.ATTRIBUTEVALUETYPE_List, attributes[i].AttributeValueType,
                        StringComparison.Ordinal))
                {
                    var editor = (CComboBox)m_editors[i];
                    var value = editor.SelectedItem as MAttributeValue;
                    Log.Fine(attributes[i].Name + "=" + value);
                    if (IsMandatory(attributes[i]) && value is null)
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    attributes[i].SetMAttributeInstance(m_attributeSetInstanceId, value);
                }
                else if (string.Equals(MAttribute.ATTRIBUTEVALUETYPE_Number, attributes[i].AttributeValueType,
                             StringComparison.Ordinal))
                {
                    var editor = (VNumber)m_editors[i];
                    decimal? value = editor.GetValue() as decimal?;
                    Log.Fine(attributes[i].Name + "=" + value);
                    if (IsMandatory(attributes[i]) && value is null)
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    //	setMAttributeInstance doesn't work without decimal point
                    if (value is { } number && decimal.Truncate(number) == number)
                    {
                        value = decimal.Round(number, 1, MidpointRounding.AwayFromZero);
                    }

                    attributes[i].SetMAttributeInstance(m_attributeSetInstanceId, value);
                }
                else
                {
                    var editor = (VString)m_editors[i];
                    var value = editor.Text;
                    Log.Fine(attributes[i].Name + "=" + value);
                    if (IsMandatory(attributes[i]) && value.Length == 0)
                    {
                        mandatory += " - " + attributes[i].Name;
                    }

                    attributes[i].SetMAttributeInstance(m_attributeSetInstanceId, value);
                }
            }	//	for all attributes
            m_changed = true;
        }	//	for all attributes

        //	Save Model
        if (m_changed)
        {
            m_attributeSetInstance.SetDescription();
            m_attributeSetInstance.Save();
        }

        m_attributeSetInstanceId = m_attributeSetInstance.M_AttributeSetInstance_ID;
        m_attributeSetInstanceName = m_attributeSetInstance.Description;
        //
        if (mandatory.Length > 0)
        {
            ADialog.Error(m_windowNo, this, Msg.GetMsg(Env.GetCtx(), "FillMandatory", new object?[] { mandatory }));
            return false;
        }

        return true;
    }

    /// <summary>Gets the instance id (Java <c>getM_AttributeSetInstance_ID</c>).</summary>
    /// <returns>the <c>M_AttributeSetInstance_ID</c>.</returns>
    public int GetM_AttributeSetInstance_ID() => m_attributeSetInstanceId;

    /// <summary>Gets the instance name (Java <c>getM_AttributeSetInstanceName</c>).</summary>
    /// <returns>the instance name, or <see langword="null"/>.</returns>
    public string? GetM_AttributeSetInstanceName() => m_attributeSetInstanceName;

    /// <summary>Gets the locator id (Java <c>getM_Locator_ID</c>).</summary>
    /// <returns>the <c>M_Locator_ID</c>.</returns>
    public int GetM_Locator_ID() => m_locatorId;

    /// <summary>Whether the value changed (Java <c>isChanged</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsChanged() => m_changed;

    /// <summary>
    /// Creates a new lot for the product and selects it (the local reproduction of the Java
    /// <c>MAttributeSetInstance.createLot(int)</c> body, which the ported model omits; see the type remarks).
    /// </summary>
    /// <param name="M_Product_ID">the product id.</param>
    /// <returns>the new lot as a key/name pair, or <see langword="null"/> when the attribute set has no lot control.</returns>
    private KeyNamePair? CreateLot(int M_Product_ID)
    {
        var lotCtlId = m_attributeSetInstance.GetMAttributeSet()!.M_LotCtl_ID;
        if (lotCtlId == 0)
        {
            return null;
        }

        var ctl = new MLotCtl(Env.GetCtx(), lotCtlId, m_attributeSetInstance.Get_TrxName());
        var lot = ctl.CreateLot(M_Product_ID);
        m_attributeSetInstance.M_Lot_ID = lot.M_Lot_ID;
        return new KeyNamePair(m_attributeSetInstance.M_Lot_ID, lot.Name);
    }

    /// <summary>
    /// The local stand-in for the unported <c>MAttributeSet.isLot()</c> (<c>"Y".equals(IsLot)</c>).
    /// </summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks lots.</returns>
    private static bool IsLot(MAttributeSet attributeSet) => attributeSet.IsLot == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isSerNo()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks serial numbers.</returns>
    private static bool IsSerNo(MAttributeSet attributeSet) => attributeSet.IsSerNo == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isGuaranteeDate()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether the set tracks guarantee dates.</returns>
    private static bool IsGuaranteeDate(MAttributeSet attributeSet) => attributeSet.IsGuaranteeDate == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isLotMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a lot is required.</returns>
    private static bool IsLotMandatory(MAttributeSet attributeSet) => attributeSet.IsLotMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isSerNoMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a serial number is required.</returns>
    private static bool IsSerNoMandatory(MAttributeSet attributeSet) => attributeSet.IsSerNoMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttributeSet.isGuaranteeDateMandatory()</c>.</summary>
    /// <param name="attributeSet">the attribute set.</param>
    /// <returns>whether a guarantee date is required.</returns>
    private static bool IsGuaranteeDateMandatory(MAttributeSet attributeSet)
        => attributeSet.IsGuaranteeDateMandatory == "Y";

    /// <summary>The local stand-in for the unported <c>MAttribute.isMandatory()</c> (<c>"Y".equals(IsMandatory)</c>).</summary>
    /// <param name="attribute">the attribute.</param>
    /// <returns>whether a value is required.</returns>
    private static bool IsMandatory(MAttribute attribute) => attribute.IsMandatory == "Y";

    /// <summary>
    /// Reads an integer window context value (the private copy of the unported
    /// <c>Env.getContextAsInt(ctx, WindowNo, name)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string name)
        => GetContextAsInt(ctx, windowNo, name, onlyWindow: false);

    /// <summary>
    /// Reads an integer window context value, optionally without the global fallback (the private copy of the unported
    /// <c>Env.getContextAsInt(ctx, WindowNo, name, onlyWindow)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="name">the context key.</param>
    /// <param name="onlyWindow">when <see langword="true"/>, no global context value is used.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string name, bool onlyWindow)
    {
        var value = Env.GetContext(ctx, windowNo, name, onlyWindow);
        if (value.Length == 0 && !onlyWindow)
        {
            value = Env.GetContext(ctx, windowNo, name);
        }

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    /// <summary>
    /// Whether the window is a sales transaction (the private copy of the unported <c>Env.isSOTrx(ctx, WindowNo)</c>:
    /// only the window-scoped <c>IsSOTrx</c> is read, default <see langword="true"/>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the flag.</returns>
    private static bool IsSOTrx(IDictionary<string, object?> ctx, int windowNo)
        => !string.Equals(Env.GetContext(ctx, windowNo, "IsSOTrx", onlyWindow: true), "N", StringComparison.Ordinal);

    /// <summary>
    /// The local stand-in for <c>DB.getSQLValueString(trxName, sql, params)</c>, which Java implements by logging the
    /// exception and returning <see langword="null"/>; the ported <see cref="DB.GetSQLValueStringEx"/> throws instead, so the
    /// Java behaviour is reproduced here.
    /// </summary>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <param name="sql">the SQL statement.</param>
    /// <param name="parameters">the positional parameters.</param>
    /// <returns>the first column of the first row as a string, or <see langword="null"/>.</returns>
    private static string? GetSQLValueString(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            return DB.GetSQLValueStringEx(trxName, sql, parameters);
        }
        catch (Exception exception)
        {
            Log.Log(LogLevel.Severe, sql, exception);
            return null;
        }
    }

    /// <summary>Boxes the items for a <see cref="CComboBox"/> model array (Java's <c>Object[]</c> constructor).</summary>
    /// <typeparam name="T">the item type.</typeparam>
    /// <param name="items">the items.</param>
    /// <returns>the item array.</returns>
    private static object?[] ToItems<T>(IEnumerable<T> items) => items.Select(item => (object?)item).ToArray();
}

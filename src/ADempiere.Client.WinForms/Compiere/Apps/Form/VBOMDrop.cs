using Adempiere.Controller.Form;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Drop-BOM form: selects a BOM in the upper selection panel, lists the BOM lines (optionally grouped into collapsible
/// feature groups) and saves the selected lines to the hosting document. Port of
/// <c>org.compiere.apps.form.VBOMDrop</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>BOMDropForm</c> and <c>ActionListener</c>; the
/// controller <c>BOMDropController</c> drives the view through the <see cref="BOMDropForm"/> contract. The port keeps that
/// split: it extends <see cref="CPanel"/>, implements <see cref="FormPanel"/> and <see cref="BOMDropForm"/>, and exposes
/// the confirm action as <see cref="ActionPerformed"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.dispose()</c> is implemented explicitly (<c>void FormPanel.Dispose()</c>) because a
/// <see cref="Control"/> already has <see cref="Control.Dispose()"/>; <see cref="BOMDropForm"/>'s
/// <c>IDisposable.Dispose</c> is satisfied by the same explicit implementation chain (the form disposes the frame and
/// clears its groups).</item>
/// <item>The <see cref="BOMDropForm"/> constants the Java class inherited unqualified (<c>MSG_SELECTIONPANEL</c>,
/// <c>MSG_SELECTBOMLINES</c>, <c>MSG_ClickToOpen</c>, <c>ITEMTYPE_CHECK</c>, <c>ITEMTYPE_RADIO</c>) are qualified with the
/// interface name, which C# requires for constants reached through an implemented interface.</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c> → a <see cref="TableLayoutPanel"/> with four columns for the BOM
/// lines (check, name, quantity, UOM) and explicit rows; <c>GridBagConstraints.RELATIVE</c> inside a feature group becomes
/// the group's next row; <c>RELATIVE</c>/<c>lineCount</c> at the root becomes the root's next row;
/// <c>Insets</c> → <see cref="Control.Margin"/>; <c>ipadx/ipady</c> have no counterpart and are folded into the
/// <see cref="Control.MinimumSize"/>; <c>fill/anchor/weightx</c> → <see cref="DockStyle.Fill"/> plus a column style.</item>
/// <item><c>JScrollPane(this)</c> wrapping the form and <c>setColumnHeaderView(header)</c> → the header is docked above the
/// scroll pane in a host panel (the ported <see cref="CScrollPane"/> has no column-header view), and the scroll pane hosts
/// the form itself, as in Java.</item>
/// <item><c>TitledBorder</c> → <see cref="TitledBorder"/> (the ported border type) through
/// <see cref="CPanel.SetBorder"/>; <c>JSeparator</c> → a one-pixel <see cref="Panel"/> (documented deviation);
/// <c>CollapsiblePanel</c> is the ported panel (<see cref="CollapsiblePanel.SetTitle"/>,
/// <see cref="CollapsiblePanel.SetCollapsed"/>, <see cref="CollapsiblePanel.GetCollapsiblePane"/>).</item>
/// <item><c>ButtonGroup</c> has no WinForms counterpart: the port keeps one list of radio buttons per feature group and
/// unchecks the others when one is selected (same single-selection behaviour).</item>
/// <item><c>VLookup</c>/<c>VNumber</c>/<c>VCheckBox</c>/<c>VRadioButton</c> are the ported editors; their Java-named
/// methods are used (<c>SetValue</c>, <c>SetPreferredSize</c> → <see cref="Control.MinimumSize"/>,
/// <c>AddVetoableChangeListener</c>).</item>
/// <item><c>DisplayType.isLookup/isNumeric</c> → <see cref="DisplayType.IsLookup"/>/<see cref="DisplayType.IsNumeric"/>;
/// <c>DisplayType.ID</c>/<c>DisplayType.YesNo</c>/<c>DisplayType.Quantity</c> are the ported constants.</item>
/// <item><c>ADialog.info(windowNo, parent, message, result)</c>: the ported <see cref="ADialog"/> only declares the
/// three-argument form, so the private <see cref="ShowInfo"/> folds the result into the message and calls
/// <see cref="ADialog.Info(int,IWin32Window?,string?)"/> (the same substitution as the other ported forms).</item>
/// <item><c>GraphicsEnvironment</c>/<c>GraphicsDevice</c> screen enumeration → <see cref="Screen.AllScreens"/>; the
/// partially-off-screen test keeps the Java semantics (intersects but not contained → re-centre).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>getPreferredSize()</c> override → <see cref="Control.GetPreferredSize"/>.</item>
/// </list>
/// <para><b>Constants:</b> <see cref="SerialVersionUid"/> and the private preferred widths
/// (<see cref="WINDOW_WIDTH"/>, <see cref="SEARCH_WIDTH"/>, <see cref="QTY_WIDTH"/>, <see cref="UOM_WIDTH"/>,
/// <see cref="NAME_WIDTH"/>, <see cref="CHECK_WIDTH"/>), which keep their Java values. The class has no nested type in
/// Java.</para>
/// </remarks>
public class VBOMDrop : CPanel, FormPanel, BOMDropForm
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -6952031736723743235L;

    /// <summary>Preferred window width (Java <c>WINDOW_WIDTH</c>).</summary>
    private const int WINDOW_WIDTH = 600;

    /// <summary>Preferred width of the search editor (Java <c>SEARCH_WIDTH</c>).</summary>
    private const int SEARCH_WIDTH = 120;

    /// <summary>Preferred width of the quantity editor (Java <c>QTY_WIDTH</c>).</summary>
    private const int QTY_WIDTH = 60;

    /// <summary>Preferred width of the UOM editor (Java <c>UOM_WIDTH</c>).</summary>
    private const int UOM_WIDTH = 60;

    /// <summary>Preferred width of the name editor (Java <c>NAME_WIDTH</c>).</summary>
    private const int NAME_WIDTH = 120;

    /// <summary>Preferred width of the check editor (Java <c>CHECK_WIDTH</c>).</summary>
    private const int CHECK_WIDTH = 15;

    /// <summary>The controller of this form (Java <c>controller</c>).</summary>
    private readonly BOMDropController m_controller;

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>The hosting form frame (Java <c>formFrame</c>).</summary>
    private FormFrame? m_formFrame;

    /// <summary>Line counter (Java <c>lineCount</c>).</summary>
    private int m_lineCount;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VBOMDrop));

    /// <summary>Alternative group lists: the radio buttons of each collapsible group (Java <c>buttonGroups</c>).</summary>
    private Dictionary<CollapsiblePanel, List<VRadioButton>> m_buttonGroups = [];

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>BOM selection panel (Java <c>selectionPanel</c>).</summary>
    private readonly CPanel m_selectionPanel = new();

    /// <summary>The layout of the selection panel (Java's <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_selectionLayout = new();

    /// <summary>Option group lists (Java <c>groupboxes</c>).</summary>
    private Dictionary<string, object> m_groupboxes = [];

    /// <summary>The layout of each feature group (the port of the group's <c>GridBagLayout</c> content pane).</summary>
    private readonly Dictionary<CollapsiblePanel, Compiere.Swing.Layout.GridBagLayout> m_groupLayouts = [];

    /// <summary>Number of rows added to each feature group.</summary>
    private readonly Dictionary<CollapsiblePanel, int> m_groupRows = [];

    /// <summary>The pane that holds the BOM list (Java <c>scroll</c>).</summary>
    private CScrollPane? m_scroll;

    /// <summary>BOM list header (Java <c>header</c>).</summary>
    private readonly CPanel m_header = new();

    /// <summary>The layout of the form itself (Java's <c>GridBagLayout</c> on the panel).</summary>
    /// <summary>The root selection grid (Java's <c>this</c> GridBagLayout, VBOMDrop.java:163).</summary>
    private readonly CPanel m_layout = new();

    /// <summary>The ported GridBagLayout of the root grid (Java <c>setLayout(new GridBagLayout())</c>).</summary>
    private readonly Compiere.Swing.Layout.GridBagLayout m_layoutManager = new();

    /// <summary>Tooltip service of the collapsible groups (the port's replacement for <c>setToolTipText</c>).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>
    /// Standard constructor (Java <c>VBOMDrop()</c>).
    /// </summary>
    public VBOMDrop()
        : base()
    {
        m_controller = new BOMDropController(this);
    }

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        log.Info(string.Empty);
        m_windowNo = windowNo;
        m_formFrame = frame;

        if (!m_controller.Init(frame.GetProcessInfo(), windowNo))
        {
            ((FormPanel)this).Dispose();
        }

        m_selectionPanel.SetBorder(new TitledBorder(Msg.Translate(Env.GetCtx(), BOMDropForm.MSG_SELECTIONPANEL)));
        m_selectionPanel.Controls.Add(m_selectionLayout);
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

        var title = Msg.GetMsg(Env.GetCtx(), BOMDropForm.MSG_SELECTBOMLINES);
        m_scroll = new CScrollPane(this)
        {
            Dock = DockStyle.Fill,
        };
        //	CScrollPane has no setBorder; the titled border goes on a host panel (documented substitution).
        var scrollBorder = new CPanel
        {
            Dock = DockStyle.Fill,
        };
        scrollBorder.SetBorder(new TitledBorder(title));
        scrollBorder.Controls.Add(m_scroll);

        var contentPane = m_formFrame.GetContentPane();
        if (contentPane is not null)
        {
            //	Java: NORTH selection panel, CENTER scroll (with the column header view), SOUTH confirm panel.
            var center = new CPanel
            {
                Dock = DockStyle.Fill,
            };
            m_header.Dock = DockStyle.Top;
            m_header.AutoSize = true;
            m_header.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            center.Controls.Add(scrollBorder);
            center.Controls.Add(m_header);

            contentPane.Controls.Add(center);
            m_selectionPanel.Dock = DockStyle.Top;
            m_selectionPanel.AutoSize = true;
            m_selectionPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            contentPane.Controls.Add(m_selectionPanel);
            m_confirmPanel.Dock = DockStyle.Bottom;
            contentPane.Controls.Add(m_confirmPanel);
        }

        SizeIt();

        Dock = DockStyle.Fill;
        //	Java (VBOMDrop.java:163): the panel itself is a GridBagLayout with four columns (check box, label, quantity, UOM).
        Controls.Add(m_layout);
        m_layout.Dock = DockStyle.Fill;
        m_layout.AutoSize = true;
        m_layout.SetLayout(m_layoutManager);

        m_scroll.Visible = false; // Hide it until ready
    }	//	init

    /// <summary>
    /// Sizes the window to its content, limited to <see cref="WINDOW_WIDTH"/> (Java <c>sizeIt</c>).
    /// </summary>
    public void SizeIt()
    {
        if (m_formFrame is null)
        {
            return;
        }

        //  Reset the preferred size to the default behavior
        m_formFrame.SetPreferredSize(null);

        // Calculates the size based on the content
        var size = new Size(m_formFrame.GetPreferredSize().Width, m_formFrame.GetPreferredSize().Height);

        // Limit the width
        size.Width = WINDOW_WIDTH;
        m_formFrame.SetPreferredSize(size);

        m_formFrame.Pack();

        var window = m_formFrame.GetWindow();
        if (window is null)
        {
            return;
        }

        var myBounds = window.Bounds;
        foreach (var screen in Screen.AllScreens)
        {
            var screenBounds = screen.Bounds;
            if (screenBounds.IntersectsWith(myBounds) && !screenBounds.Contains(myBounds))
            {
                // The window is partially off the screen.
                AEnv.PositionCenterScreen(window);
                break;
            }
        }
    }	//	size

    /// <summary>
    /// Disposes the form and its groups (Java <c>dispose</c>); explicit because <see cref="Control.Dispose()"/> already
    /// exists.
    /// </summary>
    void FormPanel.Dispose()
    {
        m_formFrame?.Dispose();
        m_formFrame = null;

        Controls.Clear();

        m_buttonGroups.Clear();
        m_buttonGroups = [];
    }	//	dispose

    /// <summary>
    /// Java's <c>dispose</c> is also the <see cref="BOMDropForm"/> disposal (the interface extends
    /// <see cref="IDisposable"/>); the port routes it through the same implementation.
    /// </summary>
    void IDisposable.Dispose() => ((FormPanel)this).Dispose();

    /// <summary>
    /// Preferred size, capped at <see cref="WINDOW_WIDTH"/> (Java <c>getPreferredSize</c>).
    /// </summary>
    /// <param name="proposedSize">the proposed size.</param>
    /// <returns>the preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        if (size.Width > WINDOW_WIDTH)
        {
            size.Width = WINDOW_WIDTH - 30;
        }

        return size;
    }	//	getPreferredSize

    /// <summary>
    /// Handles the confirm panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Config(actionCommand);

        //	OK
        if (actionCommand == ConfirmPanel.A_OK)
        {
            m_controller.ConfirmOK();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            m_controller.ConfirmCancel();
        }
    }	//	actionPerformed

    /// <summary>
    /// Creates an editor in the BOM selection panel (Java <c>createSelectionEditor</c>).
    /// </summary>
    /// <param name="displayType">the display type.</param>
    /// <param name="lookup">the look up, when the editor needs one.</param>
    /// <param name="columnName">the column.</param>
    /// <param name="name">the label.</param>
    /// <param name="description">the tooltip.</param>
    /// <param name="row">the grid row.</param>
    /// <param name="col">the grid column.</param>
    /// <returns>the editor created.</returns>
    /// <exception cref="ArgumentException">when the display type is not handled.</exception>
    public CEditor CreateSelectionEditor(int displayType, MLookup? lookup, string columnName, string? name,
        string? description, int row, int col)
    {
        EnsureSelectionColumns(col + 1);

        if (DisplayType.IsLookup(displayType) || displayType == DisplayType.ID)
        {
            var editor = new VLookup(lookup?.GetColumnName() ?? columnName, false, false, true, lookup);
            editor.MinimumSize = new Size(SEARCH_WIDTH, editor.MinimumSize.Height);
            var label = new CLabel(name);
            label.SetLabelFor(editor);

            m_selectionLayout.Controls.Add(label, col, row);
            m_selectionLayout.Controls.Add(editor, col + 1, row);

            return editor;
        }

        if (DisplayType.IsNumeric(displayType))
        {
            var editor = new VNumber(columnName, true, false, true, displayType, columnName);
            editor.MinimumSize = new Size(QTY_WIDTH, editor.MinimumSize.Height);

            var label = new CLabel(columnName);
            label.SetLabelFor(editor);
            m_selectionLayout.Controls.Add(label, col, row);
            m_selectionLayout.Controls.Add(editor, col + 1, row);

            return editor;
        }

        if (DisplayType.YesNo == displayType)
        {
            var editor = new VCheckBox(columnName, false, false, true, name, description, false);
            m_selectionLayout.Controls.Add(editor, col, row);
            return editor;
        }

        throw new ArgumentException("Unhandled display type " + displayType, nameof(displayType));
    }

    /// <summary>
    /// Enables or disables the OK button (Java <c>enableConfirmOK</c>).
    /// </summary>
    /// <param name="enable">whether the button is enabled.</param>
    public void EnableConfirmOK(bool enable)
    {
        m_confirmPanel.GetOKButton().Enabled = enable;
    }

    /// <summary>
    /// Shows a message with a result (Java <c>showDialog</c>; the ported <see cref="ADialog"/> has no four-argument
    /// info).
    /// </summary>
    /// <param name="message">the message.</param>
    /// <param name="result">the result.</param>
    public void ShowDialog(string? message, string? result)
    {
        ShowInfo(m_windowNo, message, result);
    }

    /// <summary>
    /// Clears the BOM list and hides it (Java <c>clearBOMList</c>).
    /// </summary>
    public void ClearBOMList()
    {
        Controls.Clear();
        Controls.Add(m_layout);
        PerformLayout();
        Invalidate();
        m_lineCount = 0;
        //
        m_buttonGroups.Clear();
        m_groupboxes.Clear();
        if (m_scroll is not null)
        {
            m_scroll.Visible = false;
        }
    }

    /// <summary>
    /// Creates a collapsible feature group (Java <c>createFeature</c>).
    /// </summary>
    /// <param name="featureKey">the unique key.</param>
    /// <param name="caption">the initial caption.</param>
    /// <returns>the group handle.</returns>
    public object CreateFeature(string featureKey, string? caption)
    {
        log.Fine("Groupbox=" + featureKey);

        // Create a group box to show the items
        var optionGroup = new CollapsiblePanel(caption);
        m_groupboxes[featureKey] = optionGroup;
        optionGroup.SetCollapsed(true);
        //	Java: the feature group's content pane is a GridBagLayout with the check box/radio and its label.
        var groupPanel = new CPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var groupLayout = new Compiere.Swing.Layout.GridBagLayout();
        groupPanel.SetLayout(groupLayout);
        optionGroup.GetCollapsiblePane().Controls.Add(groupPanel);
        m_groupLayouts[optionGroup] = groupLayout;
        m_groupRows[optionGroup] = 0;
        m_toolTip.SetToolTip(optionGroup, Msg.GetMsg(Env.GetCtx(), BOMDropForm.MSG_ClickToOpen));

        EnsureRootRows(m_lineCount);
        AddRoot(optionGroup, 0, m_lineCount++);

        return optionGroup;
    }

    /// <summary>
    /// Updates a group's caption (Java <c>updateFeatureCaption</c>).
    /// </summary>
    /// <param name="feature">the group handle.</param>
    /// <param name="caption">the new caption.</param>
    /// <exception cref="ArgumentException">when the handle is not a <see cref="CollapsiblePanel"/>.</exception>
    public void UpdateFeatureCaption(object? feature, string? caption)
    {
        if (feature is not CollapsiblePanel optionGroup)
        {
            throw new ArgumentException("Feature type not an instance of CollapsiblePanel " + feature, nameof(feature));
        }

        optionGroup.SetTitle(caption);
    }

    /// <summary>
    /// Adds a check or radio button (Java <c>addCheck</c>).
    /// </summary>
    /// <param name="feature">the group handle, or <see langword="null"/>.</param>
    /// <param name="itemType">the item type.</param>
    /// <param name="name">the label.</param>
    /// <returns>the editor created, or <see langword="null"/> for an unknown item type.</returns>
    /// <exception cref="ArgumentException">when a radio button is requested without a feature group.</exception>
    public CEditor AddCheck(object? feature, string itemType, string name)
    {
        var label = new CLabel(name)
        {
            TextAlign = ContentAlignment.MiddleLeft,
            MinimumSize = new Size(NAME_WIDTH, 0),
        };

        if (BOMDropForm.ITEMTYPE_CHECK == itemType)
        {
            VCheckBox cb;

            if (feature is CollapsiblePanel optionGroup)
            {
                cb = new VCheckBox(name, false, false, true, name, "", true);
                cb.AddVetoableChangeListener(m_controller);
                cb.Enabled = true;
                cb.Checked = false;
                cb.MinimumSize = new Size(CHECK_WIDTH, cb.MinimumSize.Height);

                var groupLayout = m_groupLayouts[optionGroup];
                var row = NextGroupRow(optionGroup, groupLayout);
                AddToGroup(optionGroup, groupLayout, cb, 0, row);
                AddToGroup(optionGroup, groupLayout, label, 1, row);
            }
            else
            {
                cb = new VCheckBox(name, false, true, false, name, "", true);
                cb.AddVetoableChangeListener(m_controller);
                cb.Checked = true;
                cb.MinimumSize = new Size(CHECK_WIDTH, cb.MinimumSize.Height);

                EnsureRootRows(m_lineCount);
                AddRoot(cb, 0, m_lineCount);
                AddRoot(label, 1, m_lineCount);
            }

            return cb;
        }

        if (BOMDropForm.ITEMTYPE_RADIO == itemType)
        {
            if (feature is not CollapsiblePanel optionGroup)
            {
                throw new ArgumentException("Can't have radiobutton type without a group!", nameof(feature));
            }

            var rb = new VRadioButton(name, false, false, true, name, "", true);
            rb.AddVetoableChangeListener(m_controller);
            rb.MinimumSize = new Size(CHECK_WIDTH, rb.MinimumSize.Height);

            if (!m_buttonGroups.TryGetValue(optionGroup, out var buttonGroup))
            {
                buttonGroup = [];
                m_buttonGroups[optionGroup] = buttonGroup;
                buttonGroup.Add(rb);
                rb.SetValue(true);
            }
            else
            {
                buttonGroup.Add(rb);
            }

            //	ButtonGroup replacement: enforce single selection inside the group.
            rb.CheckedChanged += (_, _) =>
            {
                if (rb.Checked)
                {
                    foreach (var other in buttonGroup)
                    {
                        if (!ReferenceEquals(other, rb))
                        {
                            other.Checked = false;
                        }
                    }
                }
            };

            var groupLayout = m_groupLayouts[optionGroup];
            var row = NextGroupRow(optionGroup, groupLayout);
            AddToGroup(optionGroup, groupLayout, rb, 0, row);
            AddToGroup(optionGroup, groupLayout, label, 1, row);

            return rb;
        }

        log.Severe("Unhandled Item type: " + itemType);
        return default!;	//	Java returned null for an unknown item type; the ported interface is non-nullable
    }

    /// <summary>
    /// Adds a quantity editor to the current line (Java <c>addQty</c>).
    /// </summary>
    /// <param name="feature">the group handle, or <see langword="null"/>.</param>
    /// <param name="qty">the initial quantity.</param>
    /// <returns>the editor created.</returns>
    public CEditor AddQty(object? feature, decimal qty)
    {
        var qtyEditor = new VNumber("Qty", true, false, true, DisplayType.Quantity,
            Msg.Translate(Env.GetCtx(), "Qty"));
        qtyEditor.MinimumSize = new Size(QTY_WIDTH, qtyEditor.MinimumSize.Height);
        qtyEditor.SetValue(qty);

        //	Add to List & display
        if (feature is CollapsiblePanel optionGroup)
        {
            var groupLayout = m_groupLayouts[optionGroup];
            var row = m_groupRows[optionGroup];
            AddToGroup(optionGroup, groupLayout, qtyEditor, 1, row);
        }
        else
        {
            EnsureRootRows(m_lineCount);
            AddRoot(qtyEditor, 2, m_lineCount);
        }

        return qtyEditor;
    }

    /// <summary>
    /// Adds a UOM editor to the current line (Java <c>addUOM</c>).
    /// </summary>
    /// <param name="feature">the group handle, or <see langword="null"/>.</param>
    /// <param name="uomLookup">the look up.</param>
    /// <param name="c_uom_id">the initial UOM id.</param>
    /// <returns>the editor created.</returns>
    public CEditor AddUOM(object? feature, MLookup? uomLookup, int c_uom_id)
    {
        var uomEditor = new VLookup(uomLookup?.GetColumnName() ?? "C_UOM_ID", true, false, true, uomLookup);
        uomEditor.MinimumSize = new Size(UOM_WIDTH, uomEditor.MinimumSize.Height);
        uomEditor.SetValue(c_uom_id);

        //	Add to List & display
        if (feature is CollapsiblePanel optionGroup)
        {
            var groupLayout = m_groupLayouts[optionGroup];
            var row = m_groupRows[optionGroup];
            AddToGroup(optionGroup, groupLayout, uomEditor, 1, row);
        }
        else
        {
            EnsureRootRows(m_lineCount);
            AddRoot(uomEditor, 3, m_lineCount++);
        }

        return uomEditor;
    }

    /// <summary>
    /// Enables the BOM list (Java <c>enableBOMList</c>).
    /// </summary>
    public void EnableBOMList()
    {
        var dummy = CreateSeparator();

        //	Java: the separator spans all four columns.
        m_layoutManager.Add(m_layout, dummy, new Compiere.Swing.Layout.GridBagConstraints(0, m_lineCount, 4, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            Padding.Empty, 0, 0));
        if (m_scroll is not null)
        {
            m_scroll.Visible = true;
        }
    }

    /// <summary>
    /// Sets the column headers of the BOM list (Java <c>setBOMListHeaders</c>).
    /// </summary>
    /// <param name="checkName">the check header.</param>
    /// <param name="productName">the product header.</param>
    /// <param name="qtyName">the quantity header.</param>
    /// <param name="uomName">the UOM header.</param>
    public void SetBOMListHeaders(string? checkName, string? productName, string? qtyName, string? uomName)
    {
        m_header.Controls.Clear();
        //	Java (VBOMDrop.java: header panel, GridBagLayout): four fixed columns (check, name, quantity, UOM) and a separator row.
        var headerPanel = new CPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var headerLayout = new Compiere.Swing.Layout.GridBagLayout();
        headerPanel.SetLayout(headerLayout);
        m_header.Controls.Add(headerPanel);

        var selectLabel = new CLabel(checkName, SwingConstants.LEFT) { MinimumSize = new Size(CHECK_WIDTH, 22) };
        var nameLabel = new CLabel(productName, SwingConstants.LEFT) { MinimumSize = new Size(NAME_WIDTH, 22) };
        var qtyLabel = new CLabel(qtyName, SwingConstants.CENTER) { MinimumSize = new Size(QTY_WIDTH, 22) };
        var uomLabel = new CLabel(uomName, SwingConstants.CENTER) { MinimumSize = new Size(UOM_WIDTH, 22) };

        headerLayout.Add(headerPanel, selectLabel, new Compiere.Swing.Layout.GridBagConstraints(0, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));
        headerLayout.Add(headerPanel, nameLabel, new Compiere.Swing.Layout.GridBagConstraints(1, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));
        headerLayout.Add(headerPanel, qtyLabel, new Compiere.Swing.Layout.GridBagConstraints(2, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));
        headerLayout.Add(headerPanel, uomLabel, new Compiere.Swing.Layout.GridBagConstraints(3, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.CENTER, Compiere.Swing.Layout.GridBagConstraints.NONE, Padding.Empty, 0, 0));

        var dummy = CreateSeparator();
        headerLayout.Add(headerPanel, dummy, new Compiere.Swing.Layout.GridBagConstraints(0, 1, 4, 1, 1.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL, Padding.Empty, 0, 0));

        if (m_scroll is not null)
        {
            m_scroll.Visible = true;
        }
    }

    /// <summary>
    /// Creates the one-pixel separator that stands in for Java's <c>JSeparator</c>.
    /// </summary>
    /// <returns>the separator control.</returns>
    private static Panel CreateSeparator()
        => new()
        {
            Height = 1,
            Dock = DockStyle.Top,
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary2(),
        };

    /// <summary>
    /// Ensures the root layout has the requested row.
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <summary>Adds a cell to the root grid at the Java column/row (port-only helper for the GridBagLayout).</summary>
    /// <param name="control">the control.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private void AddRoot(Control control, int column, int row)
        => m_layoutManager.Add(m_layout, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            Padding.Empty, 0, 0));

    /// <summary>Adds a cell to a feature group's grid at the Java column/row (port-only helper for the GridBagLayout).</summary>
    /// <param name="feature">the group handle.</param>
    /// <param name="layout">the group's grid.</param>
    /// <param name="control">the control.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private void AddToGroup(CollapsiblePanel feature, Compiere.Swing.Layout.GridBagLayout layout, Control control,
        int column, int row)
    {
        //	Java: the group content pane is a GridBagLayout; cells are WEST/HORIZONTAL in reading order.
        var parent = feature.GetCollapsiblePane().Controls.Count > 0
            ? feature.GetCollapsiblePane().Controls[0] as CPanel
            : null;
        if (parent is null)
        {
            return;
        }

        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            Padding.Empty, 0, 0));
    }

    private void EnsureRootRows(int row)
    {
        //	The ported GridBagLayout grows on demand (a row exists as soon as a cell is added to it), so Java's row-style
        //	pre-registration is not needed; the method stays because its call sites document the line/row counter.
        _ = row;
    }

    /// <summary>
    /// Ensures the selection layout has the requested column.
    /// </summary>
    /// <param name="column">the column index.</param>
    private void EnsureSelectionColumns(int column)
    {
        while (m_selectionLayout.ColumnCount <= column)
        {
            m_selectionLayout.ColumnCount++;
            m_selectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        while (m_selectionLayout.RowCount == 0)
        {
            m_selectionLayout.RowCount = 1;
        }
    }

    /// <summary>
    /// Returns the next free row of a feature group and advances its counter.
    /// </summary>
    /// <param name="feature">the feature group.</param>
    /// <param name="layout">the group's layout.</param>
    /// <returns>the row.</returns>
    private int NextGroupRow(CollapsiblePanel feature, Compiere.Swing.Layout.GridBagLayout layout)
    {
        _ = layout;
        var row = m_groupRows[feature];
        m_groupRows[feature] = row + 1;
        return row;
    }

    /// <summary>
    /// Shows a message with an additional result (substitute for the unported 4-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="message">the message.</param>
    /// <param name="result">the result.</param>
    private void ShowInfo(int windowNo, string? message, string? result)
    {
        var text = message ?? string.Empty;
        if (!string.IsNullOrEmpty(result))
        {
            text += Environment.NewLine + result;
        }

        ADialog.Info(windowNo, this, text);
    }

    /// <summary>
    /// Confirms panel callback: forwards the Java action command (the <see cref="AppsAction.ActionListenerHandler"/>
    /// shape).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised it (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }
}	//	VBOMDrop

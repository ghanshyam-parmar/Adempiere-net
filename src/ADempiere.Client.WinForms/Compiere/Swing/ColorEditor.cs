using System.Globalization;
using Adempiere.Plaf;
using Compiere.Plaf;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere colour editor: the modal dialog that configures a <see cref="CompiereColor"/> background (flat, gradient, lines
/// or texture) and previews it. Port of <c>org.compiere.swing.ColorEditor</c> (682 Java lines).
/// </summary>
/// <remarks>
/// <para>Every field, constructor, method and constant of the Java class is reproduced: the type combo box and the per-type
/// fields, the visibility switching of <c>updateFields</c>, the live preview, the OK/Cancel handling and the
/// <c>showDialog</c>/<c>isSaved</c>/<c>getColor</c> contract used by <c>VColor</c>.</para>
/// <para><b>Documented gaps and substitutions:</b></para>
/// <list type="bullet">
/// <item><b><c>java.beans.PropertyEditor</c> has no .NET counterpart</b>, so the class does not implement that interface —
/// the port does not fake it. The whole dialog is ported, and every interface member that is meaningful without
/// <c>java.beans</c> is kept as an ordinary public method: <see cref="SetValue"/>, <see cref="GetValue"/>,
/// <see cref="IsPaintable"/>, <see cref="PaintValue"/>, <see cref="GetJavaInitializationString"/>, <see cref="GetAsText"/>,
/// <see cref="SetAsText"/>, <see cref="GetTags"/>, <see cref="GetCustomEditor"/> and
/// <see cref="SupportsCustomEditor"/>. The only Java members not ported are
/// <c>addPropertyChangeListener</c>/<c>removePropertyChangeListener</c>: they merely delegated to the Swing component's bean
/// property-change support, which <see cref="Control"/> does not have, and nothing in the port raises editor property-change
/// events.</item>
/// <item><c>JDialog</c>/<c>Frame</c>/<c>Dialog</c> → <see cref="CDialog"/>/<see cref="Form"/>; the Java constructor families
/// (a <c>Frame</c> owner and a <c>Dialog</c> owner) and the two <c>showDialog</c> overloads collapse into one
/// <see cref="Form"/>-owner constructor and one <see cref="ShowDialog(Form?, CompiereColor?)"/> method, one window type
/// being all that WinForms has.</item>
/// <item><c>JColorChooser.showDialog(Component, String, Color)</c> → <see cref="System.Windows.Forms.ColorDialog"/>
/// through <see cref="ShowColorDialog"/>. The Swing chooser's title argument has no WinForms counterpart (a
/// <see cref="System.Windows.Forms.ColorDialog"/> is untitled), and Java's cancelled chooser returns
/// <see langword="null"/> where the ported <see cref="CompiereColor"/> accessors take non-nullable colours, so a cancelled
/// choice keeps the initial colour instead of pushing <see langword="null"/> into them — a documented guard, the only
/// behavioural deviation in this file.</item>
/// <item><c>GridBagLayout</c> with <c>GridBagConstraints</c>/<c>Insets</c> → a <see cref="TableLayoutPanel"/> with 2 columns
/// and 11 rows, each cell margin <see cref="Padding"/>(5) (the Java <c>Insets(5,5,5,5)</c>); <c>GridBagConstraints.NONE</c>
/// and <c>HORIZONTAL</c> both become a filled cell, which is how a <see cref="TableLayoutPanel"/> sizes its children.
/// <c>FlowLayout.RIGHT</c> → a <see cref="FlowLayoutPanel"/> with <see cref="FlowDirection.RightToLeft"/> in the
/// <see cref="DockStyle.Bottom"/> panel, so Cancel sits left of OK as in Java. <c>BorderLayout</c> →
/// <see cref="DockStyle"/>; <c>Dimension</c> → <see cref="Size"/>.</item>
/// <item><c>ActionListener</c> and <c>ActionEvent.getSource()</c> → the per-control WinForms events
/// (<see cref="Control.Click"/> for the buttons, <see cref="ListControl.SelectedIndexChanged"/> for the combo boxes and the
/// ENTER key of the text fields), all of which call <see cref="ActionPerformed"/> with the control Java's
/// <c>e.getSource()</c> returned. Java's <c>m_setting</c> guard still protects against re-entrancy from programmatic combo
/// selections.</item>
/// <item><c>ResourceBundle.getBundle("org.compiere.plaf.PlafRes")</c> → the ported <see cref="PlafRes"/> bundle.</item>
/// <item><c>getContentPane().add(..., BorderLayout.X)</c> → <see cref="Control.Controls"/> with the matching
/// <see cref="DockStyle"/>; the content pane of a Swing dialog <i>is</i> the WinForms form.</item>
/// <item><c>setOpaque(true)</c> has no WinForms property; the preview panel becomes opaque as soon as
/// <see cref="CPanel.SetBackgroundColor"/> gives it a background colour.</item>
/// <item><c>repaint()</c> → <see cref="Control.Invalidate"/>.</item>
/// <item><b>Preview painting.</b> Java's <c>CompierePanelUI</c> paints the <see cref="CompiereColor"/> stored in the
/// panel's <c>BACKGROUND</c> client property. The ported <see cref="CPanel"/> stores that property but does not paint it, so
/// the editor subscribes to the preview panel's <see cref="Control.Paint"/> event and paints the colour with
/// <see cref="CompiereColor.Paint"/> — the same pixels the Swing UI delegate produced (this is UI wiring, not a Java
/// member). The raised bevel, painted by <see cref="BorderSupport"/> from the panel's earlier paint handler, is then
/// repainted over the preview so the border stays visible (Swing paints the background first and the border last).</item>
/// <item><b>Blocking.</b> Java's constructor ends with <c>AdempierePLAF.showCenterScreen(this)</c>, which blocks because the
/// dialog is modal. A WinForms constructor cannot block, so the port centres the dialog
/// (<see cref="Form.StartPosition"/>) and <see cref="ShowDialog(Form?, CompiereColor?)"/> runs it modally with
/// <see cref="Form.ShowDialog()"/>: the visible behaviour and the Java caller's wait are identical.</item>
/// <item>The Java preferred sizes (<see cref="Size"/>(400,150) for the field panel, (400,200) for the preview) are kept as
/// <see cref="Control.MinimumSize"/> hints; the field grid is auto-sized so the 11 rows (invisible components keep their
/// grid cell in <c>GridBagLayout</c> as well) are not clipped the way the fixed Java preferred height clips them.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// <para><b>Not present in this Java version</b>, although a generic port plan might mention them: this class has no
/// <c>JTabbedPane</c>, <c>JTable</c>, <c>JScrollPane</c> or <c>TitledBorder</c>. The background type is chosen with a combo
/// box, and the only border is the raised bevel of the preview panel.</para>
/// </remarks>
public class ColorEditor : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>); declared <c>new</c> because
    /// <see cref="CDialog"/> already carries its own constant.</summary>
    public new const long SerialVersionUid = -484760951046013782L;

    /// <summary>The resource bundle (Java <c>res</c>).</summary>
    private static readonly PlafRes s_res = new();

    /// <summary>The working colour; never <see langword="null"/> after construction (Java <c>m_cc</c>).</summary>
    private CompiereColor? m_cc;

    /// <summary>Whether the user pressed OK (Java <c>m_saved</c>).</summary>
    private bool m_saved;

    /// <summary>Re-entrancy guard for <see cref="UpdateFields"/> (Java <c>m_setting</c>).</summary>
    private bool m_setting;

    /// <summary>The panel with the type and the per-type fields (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>The panel with the OK/Cancel buttons (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = AdempierePLAF.GetOKButton();

    /// <summary>The Cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton bCancel = AdempierePLAF.GetCancelButton();

    /// <summary>The right-aligned button flow (Java <c>southLayout</c>, a <c>FlowLayout</c>).</summary>
    private readonly FlowLayoutPanel southLayout = new();

    /// <summary>The 2-column, 11-row field grid (Java <c>northLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel northLayout = new();

    /// <summary>The type label (Java <c>typeLabel</c>).</summary>
    private readonly CLabel typeLabel = new();

    /// <summary>The background type combo box (Java <c>typeField</c>).</summary>
    private readonly CComboBox typeField = new(CompiereColor.TYPES);

    /// <summary>The gradient upper-colour button (Java <c>gradientUpper</c>).</summary>
    private readonly CButton gradientUpper = new();

    /// <summary>The gradient lower-colour button (Java <c>gradientLower</c>).</summary>
    private readonly CButton gradientLower = new();

    /// <summary>The texture URL label (Java <c>urlLabel</c>).</summary>
    private readonly CLabel urlLabel = new();

    /// <summary>The texture URL field (Java <c>urlField</c>).</summary>
    private readonly CTextField urlField = new(30);

    /// <summary>The texture alpha label (Java <c>alphaLabel</c>).</summary>
    private readonly CLabel alphaLabel = new();

    /// <summary>The texture alpha field (Java <c>alphaField</c>).</summary>
    private readonly CTextField alphaField = new(10);

    /// <summary>The texture taint-colour button (Java <c>taintColor</c>).</summary>
    private readonly CButton taintColor = new();

    /// <summary>The line-colour button (Java <c>lineColor</c>).</summary>
    private readonly CButton lineColor = new();

    /// <summary>The line background-colour button (Java <c>backColor</c>).</summary>
    private readonly CButton backColor = new();

    /// <summary>The line-width label (Java <c>widthLabel</c>).</summary>
    private readonly CLabel widthLabel = new();

    /// <summary>The line-width field (Java <c>widthField</c>).</summary>
    private readonly CTextField widthField = new(10);

    /// <summary>The line-distance label (Java <c>distanceLabel</c>).</summary>
    private readonly CLabel distanceLabel = new();

    /// <summary>The line-distance field (Java <c>distanceField</c>).</summary>
    private readonly CTextField distanceField = new(10);

    /// <summary>The preview panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel = new();

    /// <summary>The flat-colour button (Java <c>flatField</c>).</summary>
    private readonly CButton flatField = new();

    /// <summary>The gradient start-point combo box (Java <c>gradientStartField</c>).</summary>
    private readonly CComboBox gradientStartField = new(CompiereColor.GRADIENT_SP);

    /// <summary>The gradient repeat-distance field (Java <c>gradientDistanceField</c>).</summary>
    private readonly CTextField gradientDistanceField = new(10);

    /// <summary>The gradient start-point label (Java <c>gradientStartLabel</c>).</summary>
    private readonly CLabel gradientStartLabel = new();

    /// <summary>The gradient repeat-distance label (Java <c>gradientDistanceLabel</c>).</summary>
    private readonly CLabel gradientDistanceLabel = new();

    /// <summary>
    /// Shows the colour dialog and returns the chosen colour (Java <c>showDialog(Frame, CompiereColor)</c> and
    /// <c>showDialog(Dialog, CompiereColor)</c>).
    /// </summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="color">the initial colour, or <see langword="null"/> for the default background.</param>
    /// <returns>the chosen colour, or <paramref name="color"/> when the dialog was cancelled.</returns>
    public static CompiereColor? ShowDialog(Form? owner, CompiereColor? color)
    {
        var cce = new ColorEditor(owner, color);
        //	Java: the modal dialog blocks the constructor in showCenterScreen; the port blocks in ShowDialog.
        if (owner is null)
        {
            ((Form)cce).ShowDialog();
        }
        else
        {
            ((Form)cce).ShowDialog(owner);
        }

        var result = cce.IsSaved() ? cce.GetColor() : color;
        cce.Dispose();
        return result;
    }

    /// <summary>
    /// Creates the colour dialog (Java <c>ColorEditor(Frame, CompiereColor)</c> and
    /// <c>ColorEditor(Dialog, CompiereColor)</c>).
    /// </summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="color">the initial colour, or <see langword="null"/> for the default background.</param>
    public ColorEditor(Form? owner, CompiereColor? color)
        : base(owner, string.Empty, true)
    {
        Init(color);
    }

    /// <summary>
    /// Initialises the dialog and binds the controls (Java <c>init</c>).
    /// </summary>
    /// <param name="color">the initial colour, or <see langword="null"/>.</param>
    private void Init(CompiereColor? color)
    {
        try
        {
            JbInit();
        }
        catch (Exception e)
        {
            //	Java: e.printStackTrace().
            Console.Error.WriteLine(e);
        }

        //	Java: one ActionListener (this) on every control that reports a change.
        bOK.Click += OnAction;
        bCancel.Click += OnAction;
        typeField.SelectedIndexChanged += OnAction;
        flatField.Click += OnAction;
        gradientUpper.Click += OnAction;
        gradientLower.Click += OnAction;
        urlField.KeyDown += OnTextFieldKeyDown;
        alphaField.KeyDown += OnTextFieldKeyDown;
        taintColor.Click += OnAction;
        lineColor.Click += OnAction;
        backColor.Click += OnAction;
        widthField.KeyDown += OnTextFieldKeyDown;
        distanceField.KeyDown += OnTextFieldKeyDown;
        gradientStartField.SelectedIndexChanged += OnAction;
        gradientDistanceField.KeyDown += OnTextFieldKeyDown;

        if (color is null)
        {
            SetColor(m_cc);
        }
        else
        {
            SetColor(new CompiereColor(color));
        }

        //	Java: AdempierePLAF.showCenterScreen(this) — the port centres here and blocks in ShowDialog (see the remarks).
        StartPosition = FormStartPosition.CenterScreen;
    }

    /// <summary>
    /// Static layout: the field panel on top, the preview in the centre and the buttons at the bottom (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        Text = s_res.GetString("AdempiereColorEditor");

        //	South — Java's FlowLayout(FlowLayout.RIGHT): the buttons are right aligned, Cancel left of OK.
        southLayout.Dock = DockStyle.Fill;
        southLayout.FlowDirection = FlowDirection.RightToLeft;
        southLayout.WrapContents = false;
        southLayout.Controls.Add(bOK);
        southLayout.Controls.Add(bCancel);
        southPanel.Dock = DockStyle.Bottom;
        southPanel.Height = 40;
        southPanel.Controls.Add(southLayout);

        //	North — Java's GridBagLayout: two columns and the eleven rows the Java constraints use.
        northLayout.Dock = DockStyle.Top;
        northLayout.AutoSize = true;
        northLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        northLayout.ColumnCount = 2;
        northLayout.RowCount = 11;
        northLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        northLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (var row = 0; row < 11; row++)
        {
            northLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        northPanel.Dock = DockStyle.Top;
        northPanel.AutoSize = true;
        northPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        northPanel.MinimumSize = new Size(400, 150);	//	Java preferred size
        northPanel.Controls.Add(northLayout);

        //	Label texts (Java: res.getString(...)).
        typeLabel.Text = s_res.GetString("AdempiereType");
        gradientUpper.Text = s_res.GetString("GradientUpperColor");
        gradientLower.Text = s_res.GetString("GradientLowerColor");
        gradientStartLabel.Text = s_res.GetString("GradientStart");
        gradientDistanceLabel.Text = s_res.GetString("GradientDistance");
        urlLabel.Text = s_res.GetString("TextureURL");
        alphaLabel.Text = s_res.GetString("TextureAlpha");
        taintColor.Text = s_res.GetString("TextureTaintColor");
        lineColor.Text = s_res.GetString("LineColor");
        backColor.Text = s_res.GetString("LineBackColor");
        widthLabel.Text = s_res.GetString("LineWidth");
        distanceLabel.Text = s_res.GetString("LineDistance");
        flatField.Text = s_res.GetString("FlatColor");
        foreach (var label in new[] { typeLabel, gradientStartLabel, gradientDistanceLabel, urlLabel, alphaLabel,
                     widthLabel, distanceLabel })
        {
            //	Java: GridBagConstraints.EAST.
            label.TextAlign = ContentAlignment.MiddleRight;
        }

        //	Java: JComboBox is not editable by default, the ported CComboBox is.
        typeField.SetEditable(false);
        gradientStartField.SetEditable(false);

        //	Centre — the preview (Java: raised bevel, preferred size, opaque).
        centerPanel.Dock = DockStyle.Fill;
        centerPanel.SetBorder(BorderFactory.CreateRaisedBevelBorder());
        centerPanel.MinimumSize = new Size(400, 200);	//	Java preferred size
        centerPanel.Paint += OnCenterPanelPaint;

        //	Java's GridBagConstraints: (column, row), urlField spans both columns.
        AddNorth(typeLabel, 0, 0);
        AddNorth(typeField, 0, 1);
        AddNorth(flatField, 1, 1);
        AddNorth(gradientUpper, 2, 0);
        AddNorth(gradientLower, 2, 1);
        AddNorth(gradientStartLabel, 3, 0);
        AddNorth(gradientStartField, 3, 1);
        AddNorth(gradientDistanceLabel, 4, 0);
        AddNorth(gradientDistanceField, 4, 1);
        AddNorth(urlLabel, 5, 0);
        AddNorth(urlField, 5, 1, 2);
        AddNorth(alphaLabel, 6, 0);
        AddNorth(alphaField, 6, 1);
        AddNorth(taintColor, 7, 1);
        AddNorth(lineColor, 8, 0);
        AddNorth(backColor, 8, 1);
        AddNorth(widthLabel, 9, 0);
        AddNorth(widthField, 9, 1);
        AddNorth(distanceLabel, 10, 0);
        AddNorth(distanceField, 10, 1);

        //	Java: getContentPane().add(...) — Fill first, then the docked edges (the VImageDialog idiom).
        Controls.Add(centerPanel);
        Controls.Add(northPanel);
        Controls.Add(southPanel);
        ClientSize = new Size(400, 610);
    }

    /// <summary>
    /// Adds a control to the field grid (Java: <c>northPanel.add(control, new GridBagConstraints(...))</c>).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="row">the grid row.</param>
    /// <param name="column">the grid column.</param>
    /// <param name="columnSpan">the number of columns the control spans.</param>
    private void AddNorth(Control control, int row, int column, int columnSpan = 1)
    {
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(5);	//	Java Insets(5,5,5,5)
        northLayout.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            northLayout.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>
    /// The button click and combo selection handler (Java <c>actionPerformed(ActionEvent)</c>, the <c>this</c> listener
    /// registration of <c>init</c>).
    /// </summary>
    /// <param name="sender">the control that raised the event.</param>
    /// <param name="e">the event arguments.</param>
    private void OnAction(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(sender as Control);
    }

    /// <summary>
    /// The text-field ENTER handler: Swing's text field fires <c>actionPerformed</c> on ENTER, so this is the port's
    /// counterpart of the Java action listener on the text fields.
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextFieldKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }

        e.SuppressKeyPress = true;	//	no Windows "ding"; Java's action event consumed ENTER as well.
        ActionPerformed(sender as Control);
    }

    /// <summary>
    /// Paints the preview: Java's look-and-feel paints the panel's <c>BACKGROUND</c> client property, the ported
    /// <see cref="CPanel"/> only stores it (see the type remarks).
    /// </summary>
    /// <param name="sender">the preview panel.</param>
    /// <param name="e">the paint event.</param>
    private void OnCenterPanelPaint(object? sender, PaintEventArgs e)
    {
        _ = sender;
        if (m_cc is null || centerPanel.Width <= 0 || centerPanel.Height <= 0)
        {
            return;
        }

        m_cc.Paint(e.Graphics, centerPanel);

        //	BorderSupport paints the border from CPanel's own Paint handler, which ran before this one; the preview would
        //	cover the bevel, so the border is painted again on top (Swing paints the background first, the border last).
        centerPanel.GetBorder()?.PaintBorder(centerPanel, e.Graphics, 0, 0, centerPanel.Width, centerPanel.Height);
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed</c>): OK/Cancel, then the field changes of the control identified by
    /// <paramref name="source"/>, and finally a refresh of the display.
    /// </summary>
    /// <param name="source">the control that raised the action (Java <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        if (m_setting)
        {
            return;
        }

        if (ReferenceEquals(source, bOK))
        {
            m_saved = true;
            Dispose();
            return;
        }

        if (ReferenceEquals(source, bCancel))
        {
            Dispose();
            return;
        }

        /**** Field Changes ****/
        try
        {
            var cc = m_cc!;

            //	Type
            if (ReferenceEquals(source, typeField))
            {
                Cmd_type();
            }
            //	Flat
            else if (ReferenceEquals(source, flatField))
            {
                cc.SetFlatColor(ShowColorDialog(this, flatField.Text, cc.GetFlatColor()));
            }
            //	Gradient
            else if (ReferenceEquals(source, gradientUpper))
            {
                cc.SetGradientUpperColor(ShowColorDialog(this, gradientUpper.Text, cc.GetGradientUpperColor() ?? Color.White));
            }
            else if (ReferenceEquals(source, gradientLower))
            {
                cc.SetGradientLowerColor(ShowColorDialog(this, gradientLower.Text, cc.GetGradientLowerColor() ?? Color.White));
            }
            else if (ReferenceEquals(source, gradientStartField))
            {
                //	Java: ((KeyNamePair)gradientStartField.getSelectedItem()).getKey().
                if (gradientStartField.SelectedItem is KeyNamePair keyNamePair)
                {
                    cc.SetGradientStartPoint(keyNamePair.Key);
                }
            }
            else if (ReferenceEquals(source, gradientDistanceField))
            {
                cc.SetGradientRepeatDistance(gradientDistanceField.Text);
            }
            //	Texture
            else if (ReferenceEquals(source, urlField))
            {
                cc.SetTextureURL(urlField.Text);
            }
            else if (ReferenceEquals(source, alphaField))
            {
                cc.SetTextureCompositeAlpha(alphaField.Text);
            }
            else if (ReferenceEquals(source, taintColor))
            {
                cc.SetTextureTaintColor(ShowColorDialog(this, taintColor.Text, cc.GetTextureTaintColor() ?? Color.White));
            }
            //	Lines
            else if (ReferenceEquals(source, lineColor))
            {
                cc.SetLineColor(ShowColorDialog(this, lineColor.Text, cc.GetLineColor() ?? Color.White));
            }
            else if (ReferenceEquals(source, backColor))
            {
                cc.SetLineBackColor(ShowColorDialog(this, backColor.Text, cc.GetLineBackColor() ?? Color.White));
            }
            else if (ReferenceEquals(source, widthField))
            {
                cc.SetLineWidth(widthField.Text);
            }
            else if (ReferenceEquals(source, distanceField))
            {
                cc.SetLineDistance(distanceField.Text);
            }
        }
        catch (Exception)
        {
            //	Java swallows every exception of the field changes as well.
        }

        SetColor(m_cc);
    }

    /// <summary>
    /// Sets the background type with default values (Java <c>cmd_type</c>).
    /// </summary>
    private void Cmd_type()
    {
        if (typeField.SelectedItem is not ValueNamePair vp)
        {
            return;
        }

        if (vp.Value.Equals(CompiereColor.TYPE_FLAT, StringComparison.Ordinal))
        {
            m_cc = new CompiereColor(CompiereColor.TYPE_FLAT);
        }
        else if (vp.Value.Equals(CompiereColor.TYPE_GRADIENT, StringComparison.Ordinal))
        {
            m_cc = new CompiereColor(CompiereColor.TYPE_GRADIENT);
        }
        else if (vp.Value.Equals(CompiereColor.TYPE_TEXTURE, StringComparison.Ordinal))
        {
            m_cc = new CompiereColor(CompiereColor.TYPE_TEXTURE);
        }
        else if (vp.Value.Equals(CompiereColor.TYPE_LINES, StringComparison.Ordinal))
        {
            m_cc = new CompiereColor(CompiereColor.TYPE_LINES);
        }

        SetColor(m_cc);
    }

    /// <summary>
    /// Sets the colour and refreshes the display (Java <c>setColor</c>).
    /// </summary>
    /// <param name="color">the colour, or <see langword="null"/> to install the default background.</param>
    public void SetColor(CompiereColor? color)
    {
        if (color is null && m_cc is not null)
        {
            return;
        }

        m_cc = color ?? CompiereColor.GetDefaultBackground();

        //	Update the display.
        UpdateFields();
        centerPanel.SetBackgroundColor(m_cc);
        centerPanel.Invalidate();
    }

    /// <summary>
    /// Updates the fields from the working colour (Java <c>updateFields</c>).
    /// </summary>
    private void UpdateFields()
    {
        m_setting = true;
        var cc = m_cc!;

        //	Type
        for (var i = 0; i < CompiereColor.TYPES.Length; i++)
        {
            if (string.Equals(cc.GetColorType(), CompiereColor.TYPE_VALUES[i], StringComparison.Ordinal))
            {
                typeField.SetSelectedItem(CompiereColor.TYPES[i]);
                break;
            }
        }

        //
        if (cc.IsFlat())
        {
            flatField.Visible = true;
            gradientUpper.Visible = false;
            gradientLower.Visible = false;
            gradientStartLabel.Visible = false;
            gradientDistanceLabel.Visible = false;
            gradientStartField.Visible = false;
            gradientDistanceField.Visible = false;
            urlLabel.Visible = false;
            urlField.Visible = false;
            alphaLabel.Visible = false;
            alphaField.Visible = false;
            taintColor.Visible = false;
            lineColor.Visible = false;
            backColor.Visible = false;
            widthLabel.Visible = false;
            widthField.Visible = false;
            distanceLabel.Visible = false;
            distanceField.Visible = false;
            //
            flatField.BackColor = cc.GetFlatColor();
        }
        else if (cc.IsGradient())
        {
            flatField.Visible = false;
            gradientUpper.Visible = true;
            gradientLower.Visible = true;
            gradientStartLabel.Visible = true;
            gradientDistanceLabel.Visible = true;
            gradientStartField.Visible = true;
            gradientDistanceField.Visible = true;
            urlLabel.Visible = false;
            urlField.Visible = false;
            alphaLabel.Visible = false;
            alphaField.Visible = false;
            taintColor.Visible = false;
            lineColor.Visible = false;
            backColor.Visible = false;
            widthLabel.Visible = false;
            widthField.Visible = false;
            distanceLabel.Visible = false;
            distanceField.Visible = false;
            //
            gradientUpper.BackColor = cc.GetGradientUpperColor() ?? Color.White;
            gradientLower.BackColor = cc.GetGradientLowerColor() ?? Color.White;
            gradientDistanceField.Text = cc.GetGradientRepeatDistance().ToString(CultureInfo.InvariantCulture);
            for (var i = 0; i < CompiereColor.GRADIENT_SP.Length; i++)
            {
                if (cc.GetGradientStartPoint() == CompiereColor.GRADIENT_SP_VALUES[i])
                {
                    gradientStartField.SetSelectedItem(CompiereColor.GRADIENT_SP[i]);
                    break;
                }
            }
        }
        else if (cc.IsTexture())
        {
            flatField.Visible = false;
            gradientUpper.Visible = false;
            gradientLower.Visible = false;
            gradientStartLabel.Visible = false;
            gradientDistanceLabel.Visible = false;
            gradientStartField.Visible = false;
            gradientDistanceField.Visible = false;
            urlLabel.Visible = true;
            urlField.Visible = true;
            alphaLabel.Visible = true;
            alphaField.Visible = true;
            taintColor.Visible = true;
            lineColor.Visible = false;
            backColor.Visible = false;
            widthLabel.Visible = false;
            widthField.Visible = false;
            distanceLabel.Visible = false;
            distanceField.Visible = false;
            //
            urlField.Text = cc.GetTextureURL()?.ToString() ?? string.Empty;
            alphaField.Text = cc.GetTextureCompositeAlpha().ToString(CultureInfo.InvariantCulture);
            taintColor.BackColor = cc.GetTextureTaintColor() ?? Color.White;
        }
        else if (cc.IsLine())
        {
            flatField.Visible = false;
            gradientUpper.Visible = false;
            gradientLower.Visible = false;
            gradientStartLabel.Visible = false;
            gradientDistanceLabel.Visible = false;
            gradientStartField.Visible = false;
            gradientDistanceField.Visible = false;
            urlLabel.Visible = false;
            urlField.Visible = false;
            alphaLabel.Visible = false;
            alphaField.Visible = false;
            taintColor.Visible = false;
            lineColor.Visible = true;
            backColor.Visible = true;
            widthLabel.Visible = true;
            widthField.Visible = true;
            distanceLabel.Visible = true;
            distanceField.Visible = true;
            //
            lineColor.BackColor = cc.GetLineColor() ?? Color.White;
            backColor.BackColor = cc.GetLineBackColor() ?? Color.White;
            widthField.Text = cc.GetLineWidth().ToString(CultureInfo.InvariantCulture);
            distanceField.Text = cc.GetLineDistance().ToString(CultureInfo.InvariantCulture);
        }

        m_setting = false;
    }

    /// <summary>
    /// Returns the colour the dialog holds (Java <c>getColor</c>).
    /// </summary>
    /// <returns>the colour, or <see langword="null"/> before the dialog was initialised.</returns>
    public CompiereColor? GetColor() => m_cc;

    /// <summary>
    /// Whether the selection was saved with OK (Java <c>isSaved</c>).
    /// </summary>
    /// <returns><see langword="true"/> when OK was pressed.</returns>
    public bool IsSaved() => m_saved;

    /*************************************************************************/

    /// <summary>
    /// Sets the colour to be edited (Java <c>PropertyEditor.setValue</c>).
    /// </summary>
    /// <param name="value">a <see cref="CompiereColor"/>; the colour is copied, as Java requires.</param>
    /// <exception cref="ArgumentException">when <paramref name="value"/> is not a <see cref="CompiereColor"/>.</exception>
    public void SetValue(object? value)
    {
        if (value is CompiereColor cc)
        {
            SetColor(new CompiereColor(cc));
        }
        else
        {
            throw new ArgumentException("AdempiereColorEditor.setValue requires AdempiereColor");
        }
    }

    /// <summary>
    /// Returns the edited colour (Java <c>PropertyEditor.getValue</c>).
    /// </summary>
    /// <returns>the colour.</returns>
    public object? GetValue() => GetColor();

    /// <summary>
    /// Whether the editor is paintable (Java <c>PropertyEditor.isPaintable</c>): it is not.
    /// </summary>
    /// <returns><see langword="false"/>, as in Java.</returns>
    public bool IsPaintable() => false;

    /// <summary>
    /// Paints a representation of the value — not implemented in Java either (Java <c>PropertyEditor.paintValue</c> throws).
    /// </summary>
    /// <param name="gfx">the graphics.</param>
    /// <param name="box">the rectangle to paint into.</param>
    /// <exception cref="NotSupportedException">always; Java throws <c>UnsupportedOperationException</c>.</exception>
    public void PaintValue(Graphics gfx, Rectangle box)
    {
        _ = gfx;
        _ = box;
        throw new NotSupportedException("Method paintValue() not yet implemented.");
    }

    /// <summary>
    /// The Java initialisation fragment (Java <c>PropertyEditor.getJavaInitializationString</c>).
    /// </summary>
    /// <returns>the Java code fragment.</returns>
    public string GetJavaInitializationString() => "new AdempiereColor()";

    /// <summary>
    /// The edited value as text (Java <c>PropertyEditor.getAsText</c>).
    /// </summary>
    /// <returns>the string representation of the colour.</returns>
    public string GetAsText() => m_cc?.ToString() ?? string.Empty;

    /// <summary>
    /// Parsing is not supported, as in Java (Java <c>PropertyEditor.setAsText</c>).
    /// </summary>
    /// <param name="text">the text; ignored.</param>
    /// <exception cref="ArgumentException">always.</exception>
    public void SetAsText(string? text)
    {
        _ = text;
        throw new ArgumentException("AdempiereColorEditor.setAsText not supported");
    }

    /// <summary>
    /// The tagged values — none, as in Java (Java <c>PropertyEditor.getTags</c>).
    /// </summary>
    /// <returns><see langword="null"/>.</returns>
    public string[]? GetTags() => null;

    /// <summary>
    /// The custom editor, which is this dialog (Java <c>PropertyEditor.getCustomEditor</c>).
    /// </summary>
    /// <returns>this dialog.</returns>
    public Control GetCustomEditor() => this;

    /// <summary>
    /// Whether a custom editor is supported (Java <c>PropertyEditor.supportsCustomEditor</c>).
    /// </summary>
    /// <returns><see langword="true"/>, as in Java.</returns>
    public bool SupportsCustomEditor() => true;

    /// <summary>
    /// Shows a colour chooser for the given initial colour (Java <c>JColorChooser.showDialog(Component, String, Color)</c>).
    /// </summary>
    /// <param name="parent">the parent control.</param>
    /// <param name="title">the chooser title; WinForms' chooser has none.</param>
    /// <param name="initial">the colour the chooser starts with.</param>
    /// <returns>the chosen colour, or <paramref name="initial"/> when the chooser was cancelled.</returns>
    private static Color ShowColorDialog(Control? parent, string? title, Color initial)
    {
        _ = title;	//	System.Windows.Forms.ColorDialog has no title property.
        using var dialog = new System.Windows.Forms.ColorDialog
        {
            Color = initial,
            AllowFullOpen = true,
            FullOpen = true,
            AnyColor = true,
        };
        var result = parent is null ? dialog.ShowDialog() : dialog.ShowDialog(parent);
        return result == DialogResult.OK ? dialog.Color : initial;
    }
}

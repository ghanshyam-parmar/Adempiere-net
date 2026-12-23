using System.Globalization;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Colour editor: a button that shows the colour of the current record, opens the <see cref="ColorEditor"/> dialog and writes
/// the chosen attributes back to the tab. Port of <c>org.compiere.grid.ed.VColor</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CButton</c> and implements <c>VEditor</c> and <c>ActionListener</c>; the port extends the ported
/// <see cref="CButton"/> and implements the ported <see cref="VEditor"/> (which already extends <see cref="CEditor"/>), so
/// the data-binding contract is unchanged: <see cref="SetValue(object?)"/> loads the colour attributes from the tab, the
/// button paints it and <see cref="ActionPerformed"/> writes the attributes of the colour chosen in the dialog back.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CButton</c> → the ported <see cref="CButton"/>; <c>setText</c>/<c>getText</c> → <see cref="Control.Text"/>;
/// <c>setBackgroundColor(CompiereColor)</c> → <see cref="CButton.SetBackgroundColor(CompiereColor?)"/>; <c>repaint</c> →
/// <see cref="Control.Invalidate"/>; <c>setReadWrite</c> → <see cref="CButton.SetReadWrite"/>.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> with no arguments (the Java event
/// carried nothing this class used) and <c>this.addActionListener(this)</c> → the <see cref="Control.Click"/> handler
/// installed in the constructor. <c>addActionListener(ActionListener)</c> → <see cref="AddActionListener"/>.</item>
/// <item><c>ColorEditor.showDialog((JFrame)Env.getParent(this), m_cc)</c> → <see
/// cref="ColorEditor.ShowDialog(Form?, CompiereColor?)"/> with <see cref="Control.FindForm"/>. <c>Env.getParent</c> has no
/// port (the same substitution <c>VString</c>/<c>VText</c> record); the two Java <c>showDialog</c> overloads (a
/// <c>Frame</c> and a <c>Dialog</c> owner) collapse into the single <see cref="Form"/>-owner method because WinForms has one
/// window type.</item>
/// <item><c>java.math.BigDecimal</c> → <see langword="decimal"/> on both directions: Java reads
/// <c>(BigDecimal)getValue("LineWidth")</c> and writes <c>new BigDecimal(...)</c> for <c>RepeatDistance</c>,
/// <c>ImageAlpha</c> and the RGB channels; the port keeps the same <see langword="decimal"/> values (the ported grid stores
/// <see langword="decimal"/> for number columns, while integer columns are stored as <see cref="int"/>).</item>
/// <item>Java's <c>(Integer)</c> casts of tab values → <see cref="ToInt"/>: the ported <see cref="GridTab"/> returns the boxed
/// type of the column (<see cref="int"/> for <c>Integer</c>, <see langword="decimal"/> for <c>Number</c>, <see cref="string"/>
/// for text), so the helper accepts all of them instead of throwing a cast exception. A malformed
/// <c>StartPoint</c> string yields 0 where Java's <c>Integer.parseInt</c> would throw (documented guard).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>setInt</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with the positional parameter list and <see cref="JdbcRead.GetString(DbDataReader, int)"/>; <c>SQLException</c> →
/// <see cref="Exception"/> (the port's ADO.NET provider exceptions are not SQL exceptions), logged at
/// <see cref="LogLevel.Severe"/> exactly as Java's <c>log.log(Level.SEVERE, sql, e)</c>.</item>
/// <item><c>setOpaque(false)</c> plus <c>putClientProperty(CompiereLookAndFeel.BACKGROUND, null)</c> → the no-argument
/// <see cref="CButton.SetBackgroundColor()"/>: a WinForms button always paints its own surface and the ported
/// <see cref="CButton"/> stores a <see cref="CompiereColor"/> for every background, so "no custom background" is rendered as
/// the standard (form) background instead of Swing's transparency.</item>
/// <item><c>dispose()</c> (Java nulls <c>m_mTab</c>) → a <see cref="Control.Dispose(bool)"/> override that clears the same
/// field before the base disposal, the idiom <c>VString</c>/<c>VNumber</c> use.</item>
/// <item><c>setBackground(boolean)</c> is an empty override in Java and is kept as an empty <c>new</c> method here; it hides
/// <see cref="CButton.SetBackground(bool)"/> (which the class re-maps, see below).</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item><b>VEditor members.</b> <see cref="AddVetoableChangeListener"/> and <see cref="AddValueChangeListener"/> forward to
/// the ported <see cref="CButton"/>, where they are no-ops exactly as in Java's <c>CButton</c>; this class never fires a
/// vetoable change, so <see cref="RemoveVetoableChangeListener"/> is an empty method — there is no registered listener to
/// remove. <see cref="VEditor.SetBorder"/> is inherited from <see cref="CButton"/>; <see cref="SetName"/>/<see
/// cref="GetName"/>, <see cref="SetFont"/> and <see cref="SetForeground"/> are implemented over the WinForms
/// <see cref="Control.Name"/>/<see cref="Control.Font"/>/<see cref="Control.ForeColor"/> properties.</item>
/// <item><b>Interface dispatch:</b> the class re-lists <see cref="CEditor"/> in its base list on purpose. The
/// <c>SetValue</c>/<c>GetValue</c>/<c>GetDisplay</c>/<c>GetField</c>/<c>SetMandatory</c>/<c>IsMandatory</c>/
/// <c>SetBackground</c>/<c>PropertyChange</c> members are declared <c>new</c> (they hide the button's own implementations);
/// without the re-listing a cast through <see cref="CEditor"/> would keep <see cref="CButton"/>'s interface map and call the
/// button version. Re-listing forces the compiler to map the interface onto this class's members — the C# counterpart of
/// Java's single virtual dispatch (the precedent is <c>VString</c> and <c>VCheckBox</c>).</item>
/// <item><b>Java bug preserved:</b> <c>actionPerformed</c> calls <c>getValue("LineWidth")</c>/<c>getValue("LineDistance")</c>
/// and discards the result for the line background; the port keeps those no-op reads so the tab access sequence is
/// identical.</item>
/// </list>
/// </remarks>
public class VColor : CButton, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3881508174949938138L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VColor));

    /// <summary>The tab the attributes are read from and written to (Java <c>m_mTab</c>).</summary>
    private GridTab? m_mTab;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The colour shown by the button, or <see langword="null"/> (Java <c>m_cc</c>).</summary>
    private CompiereColor? m_cc;

    /// <summary>The field value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Creates the colour editor for a tab (Java <c>VColor(GridTab, boolean, boolean)</c>).
    /// </summary>
    /// <param name="mTab">the tab.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    public VColor(GridTab mTab, bool mandatory, bool isReadOnly)
    {
        m_mTab = mTab;
        SetMandatory(mandatory);
        SetReadWrite(!isReadOnly);
        //	Java: this.addActionListener(this).
        Click += OnClick;
    }

    /// <summary>
    /// Disposes the editor and clears the tab reference (Java <c>dispose</c>).
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Control.Dispose()"/>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_mTab = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Sets the mandatory state; the button does not repaint itself for it (Java <c>setMandatory</c>).
    /// </summary>
    /// <param name="mandatory">whether a value is required.</param>
    public new void SetMandatory(bool mandatory) => m_mandatory = mandatory;

    /// <summary>
    /// Whether a value is required (Java <c>isMandatory</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public new bool IsMandatory() => m_mandatory;

    /// <summary>
    /// Sets the background by error state — a no-op, as in Java (Java's <c>setBackground(boolean)</c> override).
    /// </summary>
    /// <param name="error">the error state.</param>
    public new void SetBackground(bool error)
    {
        _ = error;
    }

    /// <summary>
    /// Sets the editor to a value: the colour is loaded from the tab, displayed in the button and, when there is none, the
    /// standard background is shown (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    public new void SetValue(object? value)
    {
        log.Config("Value=" + value);
        m_value = value;
        m_cc = GetAdempiereColor();

        //	Display it.
        Text = GetDisplay();
        if (m_cc is not null)
        {
            SetBackgroundColor(m_cc);
        }
        else
        {
            //	Java: setOpaque(false); putClientProperty(CompiereLookAndFeel.BACKGROUND, null) — see the type remarks.
            SetBackgroundColor();
        }

        Invalidate();
    }

    /// <summary>
    /// Returns the value (Java <c>getValue</c>).
    /// </summary>
    /// <returns>the value.</returns>
    public new object? GetValue() => m_value;

    /// <summary>
    /// Returns the text the button displays: a blank when a colour is shown, <c>"-/-"</c> otherwise (Java <c>getDisplay</c>).
    /// </summary>
    /// <returns>the display text.</returns>
    public new string GetDisplay() => m_cc is null ? "-/-" : " ";

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> loads the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
            SetBackground(false);
        }
    }

    /// <summary>
    /// Sets the field and makes it fire on every change (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        mField.SetValueNoFire(false);	//	fire every time
        m_mField = mField;
    }

    /// <summary>
    /// The field this editor shows (Java <c>getField</c>).
    /// </summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>
    /// Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>
    /// Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>
    /// Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Registers an action listener (Java <c>addActionListener</c>; the WinForms counterpart is the click event).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener) => Click += listener;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>): the ported <see cref="CButton"/> keeps no
    /// listeners and this editor never fires a vetoable change, exactly as in Java.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddVetoableChangeListener(IVetoableChangeListener listener)
        => base.AddVetoableChangeListener(listener);

    /// <summary>
    /// Registers a value-change listener (Java <c>addValueChangeListener</c>): not used, as in Java.
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddValueChangeListener(ValueChangeListener listener)
        => base.AddValueChangeListener(listener);

    /// <summary>
    /// Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>, required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    /// <remarks>This editor registers no vetoable-change listeners, so there is nothing to remove; Java inherits the same
    /// empty bean-support implementation from <c>CButton</c> (see the type remarks).</remarks>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener) => _ = listener;

    /*************************************************************************/

    /// <summary>
    /// Loads the colour from the tab (Java <c>getAdempiereColor</c>).
    /// </summary>
    /// <returns>the colour, or <see langword="null"/> when the tab has no colour type (or the editor was disposed).</returns>
    /// <seealso cref="CompiereColor"/>
    private CompiereColor? GetAdempiereColor()
    {
        var mTab = m_mTab;
        if (mTab is null)
        {
            //	Java would throw a NullReferenceException after dispose; the port reports "no colour".
            return null;
        }

        var adColorId = mTab.GetValue("AD_Color_ID");
        log.Fine("AD_Color_ID=" + adColorId);
        CompiereColor? cc;

        //	Colour type.
        var colorType = mTab.GetValue("ColorType") as string;
        if (colorType is null)
        {
            log.Fine("No ColorType");
            return null;
        }

        //
        if (colorType.Equals(CompiereColor.TYPE_FLAT, StringComparison.Ordinal))
        {
            cc = new CompiereColor(GetColor(true), true);
        }
        else if (colorType.Equals(CompiereColor.TYPE_GRADIENT, StringComparison.Ordinal))
        {
            var repeatDistance = ToInt(mTab.GetValue("RepeatDistance"));
            var startPoint = ToInt(mTab.GetValue("StartPoint"));	//	Java parses the String with Integer.parseInt
            cc = new CompiereColor(GetColor(true), GetColor(false), startPoint, repeatDistance);
        }
        else if (colorType.Equals(CompiereColor.TYPE_LINES, StringComparison.Ordinal))
        {
            var lineWidth = ToInt(mTab.GetValue("LineWidth"));
            var lineDistance = ToInt(mTab.GetValue("LineDistance"));
            cc = new CompiereColor(GetColor(false), GetColor(true), lineWidth, lineDistance);
        }
        else if (colorType.Equals(CompiereColor.TYPE_TEXTURE, StringComparison.Ordinal))
        {
            var adImageId = ToNullableInt(mTab.GetValue("AD_Image_ID"));
            var url = GetURL(adImageId);
            if (url is null)
            {
                return null;
            }

            var imageAlpha = ToDecimal(mTab.GetValue("ImageAlpha"));
            var compositeAlpha = imageAlpha is null ? 0.7f : (float)imageAlpha.Value;
            cc = new CompiereColor(url, GetColor(true), compositeAlpha);
        }
        else
        {
            return null;
        }

        log.Fine("AdempiereColor=" + cc);
        return cc;
    }

    /// <summary>
    /// Reads the primary or secondary colour from the tab (Java <c>getColor</c>).
    /// </summary>
    /// <param name="primary"><see langword="true"/> for the primary (<c>Red</c>/<c>Green</c>/<c>Blue</c>), otherwise the
    /// <c>_1</c> suffixed columns.</param>
    /// <returns>the colour.</returns>
    private Color GetColor(bool primary)
    {
        var add = primary ? string.Empty : "_1";
        var mTab = m_mTab!;	//	GetAdempiereColor verified the tab.
        //	Is either BD or Int.
        var red = ToInt(mTab.GetValue("Red" + add));
        var green = ToInt(mTab.GetValue("Green" + add));
        var blue = ToInt(mTab.GetValue("Blue" + add));
        //
        return Color.FromArgb(red, green, blue);
    }

    /// <summary>
    /// Reads the image URL of an <c>AD_Image</c> (Java <c>getURL</c>).
    /// </summary>
    /// <param name="AD_Image_ID">the image id, or <see langword="null"/>.</param>
    /// <returns>the URL, or <see langword="null"/>.</returns>
    private string? GetURL(int? AD_Image_ID)
    {
        if (AD_Image_ID is null || AD_Image_ID.Value == 0)
        {
            return null;
        }

        string? retValue = null;
        const string sql = "SELECT ImageURL FROM AD_Image WHERE AD_Image_ID=?";
        try
        {
            //	Java: pstmt = DB.prepareStatement(sql, null); pstmt.setInt(1, AD_Image_ID).
            using var pstmt = DB.PrepareStatement(sql, [AD_Image_ID.Value], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = JdbcRead.GetString(rs, 0);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    }

    /*************************************************************************/

    /// <summary>
    /// Action listener — opens the colour dialog and writes the chosen attributes back to the tab (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    public void ActionPerformed()
    {
        //	Show the dialog.
        var cc = ColorEditor.ShowDialog(FindForm(), m_cc);
        if (cc is null)
        {
            log.Info("VColor.actionPerformed - no color");
            return;
        }

        SetBackgroundColor(cc);	//	set button
        Invalidate();

        var mTab = m_mTab;
        if (mTab is null)
        {
            //	Java would throw a NullReferenceException after dispose.
            m_cc = cc;
            return;
        }

        //	Update the values.
        mTab.SetValue("ColorType", cc.GetColorType());
        if (cc.IsFlat())
        {
            SetColor(cc.GetFlatColor(), true);
        }
        else if (cc.IsGradient())
        {
            SetColor(cc.GetGradientUpperColor()!.Value, true);
            SetColor(cc.GetGradientLowerColor()!.Value, false);
            mTab.SetValue("RepeatDistance", (decimal)cc.GetGradientRepeatDistance());
            mTab.SetValue("StartPoint", cc.GetGradientStartPoint().ToString(CultureInfo.InvariantCulture));
        }
        else if (cc.IsLine())
        {
            SetColor(cc.GetLineBackColor()!.Value, true);
            SetColor(cc.GetLineColor()!.Value, false);
            //	Java reads (and discards) the two line attributes here; the no-op reads are preserved.
            _ = mTab.GetValue("LineWidth");
            _ = mTab.GetValue("LineDistance");
        }
        else if (cc.IsTexture())
        {
            SetColor(cc.GetTextureTaintColor()!.Value, true);
            //	URL url = cc.getTextureURL(); m_mTab.setValue("AD_Image_ID");
            mTab.SetValue("ImageAlpha", (decimal)cc.GetTextureCompositeAlpha());
        }

        m_cc = cc;
    }

    /// <summary>
    /// Writes a colour into the tab (Java <c>setColor</c>).
    /// </summary>
    /// <param name="c">the colour.</param>
    /// <param name="primary"><see langword="true"/> for the primary columns, otherwise the <c>_1</c> suffixed ones.</param>
    private void SetColor(Color c, bool primary)
    {
        var add = primary ? string.Empty : "_1";
        var mTab = m_mTab!;	//	ActionPerformed verified the tab.
        //	Java: new BigDecimal(c.getRed()) etc.
        mTab.SetValue("Red" + add, (decimal)c.R);
        mTab.SetValue("Green" + add, (decimal)c.G);
        mTab.SetValue("Blue" + add, (decimal)c.B);
    }

    /// <summary>
    /// The click handler installed by the constructor (Java <c>this.addActionListener(this)</c>).
    /// </summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed();
    }

    /// <summary>
    /// Converts a tab value to an <see cref="int"/> (Java's <c>(Integer)</c> cast and <c>Integer.parseInt(String)</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the number, or 0 when the value is <see langword="null"/> or not numeric.</returns>
    private static int ToInt(object? value) => value switch
    {
        null => 0,
        int intValue => intValue,
        long longValue => (int)longValue,
        short shortValue => shortValue,
        decimal decimalValue => (int)decimalValue,
        double doubleValue => (int)doubleValue,
        float floatValue => (int)floatValue,
        string stringValue when int.TryParse(stringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            => parsed,
        _ => 0,
    };

    /// <summary>
    /// Converts a tab value to a nullable <see cref="int"/> (Java's <c>(Integer)</c> cast).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the number, or <see langword="null"/>.</returns>
    private static int? ToNullableInt(object? value) => value is null ? null : ToInt(value);

    /// <summary>
    /// Converts a tab value to a nullable <see langword="decimal"/> (Java's <c>(BigDecimal)</c> cast).
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the number, or <see langword="null"/>.</returns>
    private static decimal? ToDecimal(object? value) => value switch
    {
        null => null,
        decimal decimalValue => decimalValue,
        int intValue => intValue,
        long longValue => longValue,
        double doubleValue => (decimal)doubleValue,
        float floatValue => (decimal)floatValue,
        _ => null,
    };
}

using System.Text;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// General button editor for the special buttons of a window (PaymentRule, DocAction, CreateFrom, Record_ID/Zoom and
/// Posted) and for any dictionary button column. Port of <c>org.compiere.grid.ed.VButton</c>.
/// </summary>
/// <remarks>
/// <para>Java is a <c>final</c> class that extends <c>CButton</c> and implements <c>VEditor</c>; the port is
/// <c>sealed</c> and extends the ported <see cref="CButton"/>. The <see cref="VEditor"/>/<see cref="CEditor"/>
/// contract comes partly from <see cref="CButton"/> (read-write, mandatory, background, value/display, border, field) and
/// is completed here with the members <see cref="CButton"/> does not carry.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JButton</c> â†’ <see cref="CButton"/>; <c>setName</c>/<c>getName</c> â†’ <see cref="Control.Name"/> through
/// <see cref="GetName"/>/<see cref="SetName"/>; <c>setFont</c> â†’ <see cref="Control.Font"/>; <c>setForeground</c> â†’
/// <see cref="Control.ForeColor"/>; <c>setBorder</c> is inherited from the ported <see cref="CButton"/>.</item>
/// <item><c>setText</c>/<c>setIcon</c> â†’ <see cref="Control.Text"/>/<see cref="ButtonBase.Image"/>;
/// <c>setActionCommand</c> â†’ <see cref="CButton.ActionCommand"/>; <c>setToolTipText</c> â†’
/// <see cref="CButton.ToolTipText"/>, which stores the text (a WinForms control shows a tooltip only through a
/// <see cref="ToolTip"/> provider â€” the ported <see cref="CButton"/>'s documented policy).</item>
/// <item><c>ActionListener.actionPerformed</c> does not exist in this class (it only registers listeners);
/// <c>addActionListener(ActionListener)</c> â†’ <see cref="AddActionListener"/> plus the <see cref="Control.Click"/> event.
/// The stored listener (Java's unused <c>m_actionListener</c>) is detached again when the control is disposed.</item>
/// <item><c>Color.blue</c>/<c>Color.magenta</c> â†’ <see cref="Color.Blue"/>/<see cref="Color.Magenta"/>.</item>
/// <item><c>Env.getImageIcon("Payment16.gif")</c>, <c>"Process16.gif"</c>, <c>"Copy16.gif"</c>, <c>"Zoom16.gif"</c>,
/// <c>"InfoAccount16.gif"</c>: the ported <c>Env</c> has no <c>getImageIcon</c>, so the private
/// <see cref="GetImageIcon"/> helper resolves the names to the client's Font Awesome glyphs (the repository's GIF â†’ glyph
/// policy, the same one <c>AppsAction</c> applies). Process and Zoom map onto the glyphs <c>AppsAction</c> already uses
/// for those action names; Payment, Copy and InfoAccount have no glyph, so they return <see langword="null"/> â€” the same
/// visual result as a missing Java image resource (the button then shows its text only).</item>
/// <item><c>MLookup</c>/<c>MLookupFactory</c> are the ported model classes (<c>Compiere.Model.Lookup</c>);
/// <c>MLookupFactory.get(ctx, windowNo, tabNo, columnId, displayType)</c> keeps the same arguments and
/// <c>DisplayType.Search</c>/<c>DisplayType.List</c>.</item>
/// <item><c>HashMap&lt;String, String&gt;</c> â†’ <see cref="Dictionary{TKey,TValue}"/>; <c>NamePair.getName()</c> â†’
/// <see cref="NamePair.Name"/>.</item>
/// <item><c>readReference</c>: <c>PreparedStatement</c>/<c>ResultSet</c>/<c>setInt</c> â†’ <see cref="DB.PrepareStatement"/> with
/// a positional parameter, <see cref="SqlStatement.ExecuteReader"/>, <see cref="JdbcRead"/> and <c>using</c> instead of
/// <c>DB.close(rs, pstmt)</c>; <c>SQLException</c> â†’ <see cref="Exception"/> (the database layer surfaces no JDBC
/// exception type). The Java string concatenation of the translated SQL is kept, so the query text is identical.</item>
/// <item><c>CLogger.getCLogger(VButton.class)</c> â†’ <see cref="CLogger.GetCLogger(Type)"/>; <c>Level.SEVERE</c> â†’
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>getDisplay()</c> returns <c>m_value.toString()</c> and therefore throws on a <see langword="null"/> value in
/// Java; the port keeps that failure mode with the null-forgiving dereference instead of returning an invented empty
/// string.</item>
/// <item><c>addVetoableChangeListener</c>/<c>addValueChangeListener</c> are inherited from <c>JComponent</c>/<c>CEditor</c>
/// in Java and are the ported <see cref="CButton"/>'s no-ops; the class never fires a vetoable change (Java has no
/// <c>fireVetoableChange</c> here), so the registration has no observable effect. <c>removeVetoableChangeListener</c> is
/// required by <see cref="VEditor"/> and is the matching no-op.</item>
/// <item><c>dispose()</c> (which drops the listener and clears the value map) â†’ an override of
/// <see cref="Control.Dispose(bool)"/>, so the <see cref="VEditor.Dispose"/> path and normal control disposal both release
/// the state.</item>
/// <item><c>serialVersionUID</c> â†’ <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item><c>toString</c> â†’ <see cref="ToString"/>; the Java <c>StringBuffer</c> â†’ <see cref="StringBuilder"/>.</item>
/// </list>
/// </remarks>
public sealed class VButton : CButton, VEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 567682963060073664L;

    /// <summary>Mnemonic saved for the label (Java <c>m_savedMnemonic</c>).</summary>
    private char m_savedMnemonic;

    /// <summary>The column name (Java <c>m_columnName</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The button text to fall back to (Java <c>m_text</c>).</summary>
    private readonly string? m_text;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>The last value set (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>The registered action listener, if any (Java <c>m_actionListener</c>).</summary>
    private EventHandler? m_actionListener;

    /// <summary>The value/name map of a reference list (Java <c>m_values</c>).</summary>
    private Dictionary<string, string>? m_values;

    /// <summary>The description, shown as the tooltip (Java <c>m_description</c>).</summary>
    private readonly string m_description;

    /// <summary>The help text (Java <c>m_help</c>).</summary>
    private readonly string m_help;

    /// <summary>The process to start, or 0 (Java <c>m_AD_Process_ID</c>).</summary>
    private readonly int m_AD_Process_ID;

    /// <summary>The lookup for the values of the column, or <see langword="null"/> (Java <c>m_lookup</c>).</summary>
    private MLookup? m_lookup;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VButton));

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Creates the button editor (Java
    /// <c>VButton(String, boolean, boolean, boolean, String, String, String, int)</c>).
    /// </summary>
    /// <param name="columnName">the column name, used as the control name, the action command and the vetoed property.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field is read-only.</param>
    /// <param name="isUpdateable">whether the field is updateable.</param>
    /// <param name="text">the button text.</param>
    /// <param name="description">the tooltip text.</param>
    /// <param name="help">the help text.</param>
    /// <param name="AD_Process_ID">the process to start, or 0.</param>
    public VButton(string? columnName, bool mandatory, bool isReadOnly, bool isUpdateable, string? text,
        string? description, string? help, int AD_Process_ID)
        : base(text)
    {
        //	Java: super.setName(columnName); super.setActionCommand(columnName).
        Name = columnName ?? string.Empty;
        ActionCommand = columnName ?? string.Empty;
        m_text = text;
        m_columnName = columnName ?? string.Empty;
        //
        SetMandatory(mandatory);
        if (isReadOnly || !isUpdateable)
        {
            SetReadWrite(false);
        }
        else
        {
            SetReadWrite(true);
        }

        //	Special Buttons
        if (string.Equals(m_columnName, "PaymentRule", StringComparison.Ordinal))
        {
            ReadReference(195);
            SetForeground(Color.Blue);					//	Java: this.setForeground(Color.blue).
            Image = GetImageIcon("Payment");		//  29*14
        }
        else if (string.Equals(m_columnName, "DocAction", StringComparison.Ordinal))
        {
            ReadReference(135);
            SetForeground(Color.Blue);					//	Java: this.setForeground(Color.blue).
            Image = GetImageIcon("Process");		//  16*16
        }
        else if (string.Equals(m_columnName, "CreateFrom", StringComparison.Ordinal))
        {
            Image = GetImageIcon("Copy");			//  16*16
        }
        else if (string.Equals(m_columnName, "Record_ID", StringComparison.Ordinal))
        {
            Image = GetImageIcon("Zoom");			//  16*16
            Text = Msg.GetMsg(Env.GetCtx(), "ZoomDocument");
        }
        else if (string.Equals(m_columnName, "Posted", StringComparison.Ordinal))
        {
            ReadReference(234);
            SetForeground(Color.Magenta);				//	Java: this.setForeground(Color.magenta).
            Image = GetImageIcon("InfoAccount");	//  16*16
        }

        //	Description & Help
        m_description = string.IsNullOrEmpty(description) ? " " : description;
        if (!string.IsNullOrEmpty(description))
        {
            ToolTipText = m_description;
        }

        //
        m_help = help ?? string.Empty;
        m_AD_Process_ID = AD_Process_ID;
    }

    /// <summary>
    /// Releases the state the Java <c>dispose()</c> released: the action listener, the value map and the value map
    /// reference.
    /// </summary>
    /// <param name="disposing">whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (m_actionListener is not null)
            {
                //	Java only drops the reference; WinForms keeps the delegate list on the control, so it is detached.
                Click -= m_actionListener;
            }

            m_actionListener = null;
            if (m_values is not null)
            {
                m_values.Clear();
            }

            m_values = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Sets the value and the button text that represents it (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value.</param>
    public new void SetValue(object? value)
    {
        m_value = value;
        var text = m_text;

        //	Nothing to show or Record_ID
        if (value is null || string.Equals(m_columnName, "Record_ID", StringComparison.Ordinal))
        {
            //	Nothing to show.
        }
        else if (m_values is not null)
        {
            //	Java: text = (String)m_values.get(value).
            text = m_values.TryGetValue((string)value!, out var name) ? name : null;
        }
        else if (m_lookup is not null)
        {
            var pp = m_lookup.Get(value);
            if (pp is not null)
            {
                text = pp.Name;
            }
        }

        //	Display it
        Text = text ?? string.Empty;
    }

    /// <summary>
    /// Receives property changes: a change of <see cref="GridField.PROPERTY"/> sets the new value (Java
    /// <c>propertyChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public new void PropertyChange(PropertyChangeEvent evt)
    {
        if (string.Equals(evt.PropertyName, GridField.PROPERTY, StringComparison.Ordinal))
        {
            SetValue(evt.NewValue);
        }
    }

    /// <summary>The value (Java <c>getValue</c>).</summary>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public new object? GetValue() => m_value;

    /// <summary>
    /// The display value (Java <c>getDisplay</c>, which returns <c>m_value.toString()</c>).
    /// </summary>
    /// <returns>the value's string form.</returns>
    /// <remarks>Java throws a <c>NullPointerException</c> for a <see langword="null"/> value; the null-forgiving
    /// dereference reproduces that failure mode rather than inventing a display value.</remarks>
    public new string GetDisplay() => m_value!.ToString()!;

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>; Java's version only stores the flag).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public new void SetMandatory(bool mandatory) => m_mandatory = mandatory;

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public new bool IsMandatory() => m_mandatory;

    /// <summary>Sets the background according to the error state â€” a no-op, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state (ignored).</param>
    public new void SetBackground(bool error)
    {
        _ = error;
    }

    /// <summary>The column name (Java <c>getColumnName</c>).</summary>
    /// <returns>the column name.</returns>
    public string GetColumnName() => m_columnName;

    /// <summary>The description (Java <c>getDescription</c>).</summary>
    /// <returns>the description, or the single space Java uses when there is none.</returns>
    public string GetDescription() => m_description;

    /// <summary>The help text (Java <c>getHelp</c>).</summary>
    /// <returns>the help text, or the empty string.</returns>
    public string GetHelp() => m_help;

    /// <summary>The process to start (Java <c>getProcess_ID</c>).</summary>
    /// <returns>the <c>AD_Process_ID</c>, or 0.</returns>
    public int GetProcess_ID() => m_AD_Process_ID;

    /// <summary>
    /// Registers an action listener (Java <c>addActionListener</c>): the listener is stored, as Java stored it in
    /// <c>m_actionListener</c>, and subscribed to the button's <see cref="Control.Click"/> event (Java's
    /// <c>super.addActionListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddActionListener(EventHandler listener)
    {
        m_actionListener = listener;
        Click += listener;
    }

    /// <summary>
    /// Removes a vetoable-change listener (required by <see cref="VEditor"/>; Java inherits it from <c>JComponent</c>).
    /// The class never fires a vetoable change, so this is the matching no-op.
    /// </summary>
    /// <param name="listener">the listener (ignored).</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
    {
        _ = listener;
    }

    /// <summary>Sets the column name (Java inherits <c>Component.setName</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>Returns the column name (Java inherits <c>Component.getName</c>; required by <see cref="VEditor"/>).</summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>
    /// Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// The string representation (Java <c>toString</c>): <c>VButton[columnName=value]</c>.
    /// </summary>
    /// <returns>the text.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("VButton[");
        sb.Append(m_columnName);
        sb.Append('=').Append(m_value).Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Fills the value/name map from <c>AD_Ref_List</c> (Java <c>readReference</c>).
    /// </summary>
    /// <param name="adReferenceId">the <c>AD_Reference_ID</c>.</param>
    private void ReadReference(int adReferenceId)
    {
        m_values = new Dictionary<string, string>();
        string sql;
        if (Env.IsBaseLanguage(Env.GetCtx(), "AD_Ref_List"))
        {
            sql = "SELECT Value, Name FROM AD_Ref_List WHERE IsActive='Y' AND AD_Reference_ID=?";	// @Trifon
        }
        else
        {
            sql = "SELECT l.Value, t.Name FROM AD_Ref_List l, AD_Ref_List_Trl t "
                + "WHERE l.AD_Ref_List_ID=t.AD_Ref_List_ID"
                + " AND l.IsActive='Y' "	// @Trifon
                + " AND t.IsActive='Y' "	// @Trifon
                + " AND t.AD_Language='" + Env.GetAD_Language(Env.GetCtx()) + "'"
                + " AND l.AD_Reference_ID=?";
        }

        try
        {
            //	Java: pstmt = DB.prepareStatement(SQL, null); pstmt.setInt(1, AD_Reference_ID).
            using var pstmt = DB.PrepareStatement(sql, [adReferenceId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var value = JdbcRead.GetString(rs, 0);
                var name = JdbcRead.GetString(rs, 1);
                //	Java: m_values.put(value, name) â€” both AD_Ref_List columns are NOT NULL, so a null read is normalised.
                m_values[value ?? string.Empty] = name ?? string.Empty;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }
    }

    /// <summary>The value/name map of a reference list (Java <c>getValues</c>).</summary>
    /// <returns>the map, or <see langword="null"/> when the column has no reference list.</returns>
    public Dictionary<string, string>? GetValues() => m_values;

    /// <summary>
    /// Sets the field and, for <c>*_ID</c> and list columns, the lookup used to translate the value into the button text
    /// (Java <c>setField</c>).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField)
    {
        if (mField.GetColumnName().EndsWith("_ID", StringComparison.Ordinal)
            && !string.Equals(mField.GetColumnName(), "Record_ID", StringComparison.Ordinal))
        {
            m_lookup = MLookupFactory.Get(Env.GetCtx(), mField.GetWindowNo(), 0, mField.GetAD_Column_ID(),
                DisplayType.Search);
        }
        else if (mField.GetAD_Reference_Value_ID() != 0)
        {
            //	Assuming List
            m_lookup = MLookupFactory.Get(Env.GetCtx(), mField.GetWindowNo(), 0, mField.GetAD_Column_ID(),
                DisplayType.List);
        }

        m_mField = mField;
    }

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>The saved mnemonic (Java <c>getSavedMnemonic</c>).</summary>
    /// <returns>the mnemonic character, or <c>'\0'</c>.</returns>
    public char GetSavedMnemonic() => m_savedMnemonic;

    /// <summary>Sets the saved mnemonic (Java <c>setSavedMnemonic</c>).</summary>
    /// <param name="savedMnemonic">the mnemonic character.</param>
    public void SetSavedMnemonic(char savedMnemonic) => m_savedMnemonic = savedMnemonic;

    /// <summary>
    /// Resolves a Java image name to a client glyph (the private replacement for Java's <c>Env.getImageIcon</c>, which
    /// the ported <c>Env</c> does not have â€” see the type remarks).
    /// </summary>
    /// <param name="name">the Java image file name.</param>
    /// <returns>the image, or <see langword="null"/> when the icon font is unavailable or the name has no glyph.</returns>
    private static Image? GetImageIcon(string name) => name switch
    {
        //	Java Process16.gif -> the glyph AppsAction uses for the "Process" action.
        "Process16.gif" => AIcon.GetIcon(AIcon.Process),
        //	Java Zoom16.gif -> the glyph AppsAction uses for the "Zoom" action.
        "Zoom16.gif" => AIcon.GetIcon(AIcon.Query),
        //	Java Payment16/Copy16/InfoAccount16 were unmapped, so those buttons showed only their text.
        "Payment16.gif" => AIcon.GetIcon(AIcon.Payment),
        "Copy16.gif" => AIcon.GetIcon(AIcon.Copy),
        "InfoAccount16.gif" => AIcon.GetIcon(AIcon.Query),
        _ => null,
    };
}
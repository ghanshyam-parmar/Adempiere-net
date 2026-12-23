using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Image editor/display for an <c>AD_Image_ID</c> column: the button shows the stored image and clicking it opens
/// <see cref="VImageDialog"/> to replace it. Port of <c>org.compiere.grid.ed.VImage</c> (260 Java lines).
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CButton"/>'s ancestor <c>JButton</c> and implements <c>VEditor</c> and
/// <c>ActionListener</c>; the port extends the ported <see cref="CButton"/> and implements <see cref="VEditor"/>, whose
/// listener interface becomes the button's <see cref="Control.Click"/> event.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>setText</c>/<c>getText</c> → <see cref="Control.Text"/>,
/// <c>setIcon</c>/<c>getIcon</c> → <see cref="ButtonBase.Image"/>, <c>setToolTipText</c> → the ported
/// <see cref="Compiere.Swing.CButton.ToolTipText"/> (a WinForms control has no tooltip property of its own; the same
/// policy <see cref="CButton"/> follows).</item>
/// <item><c>VEditor</c> extends <c>CEditor</c> in Java. The ported <see cref="CButton"/> declares <c>CEditor</c> with
/// no-op listener members (a documented gap of that class: Java's <c>JComponent</c> owns the real
/// <c>VetoableChangeSupport</c>), so <see cref="CEditor"/> is listed explicitly on this class to <i>re-implement</i> it —
/// otherwise <c>((CEditor)editor).AddVetoableChangeListener(...)</c>/<c>SetValue(...)</c> would bind to the base class
/// members instead of the real ones declared here.</item>
/// <item><c>ImageIcon</c>/<c>java.awt.Image</c> → <see cref="Bitmap"/>/<see cref="Image"/>; <c>MImage.getImage()</c> and
/// <c>MImage.getIcon()</c> are documented gaps of the ported <see cref="MImage"/> (it exposes only the bytes), so the
/// button decodes <see cref="MImage.GetData"/> itself — the same local substitution <see cref="VImageDialog"/> documents.
/// Java's <c>getScaledInstance(-1, 220, SCALE_DEFAULT)</c> (keep the aspect ratio, fix one edge) becomes the local
/// <see cref="ScaleImage"/> helper built on the <see cref="Bitmap"/> copy constructor.</item>
/// <item><c>isEnabled</c>/<c>setEnabled</c> → <see cref="Control.Enabled"/>: Java's <c>setReadWrite</c> only changes the
/// enabled flag, which the port keeps and also mirrors into the ported <see cref="CButton"/> read-write state.</item>
/// <item><c>m_mandatory</c>/<c>setMandatory</c>/<c>isMandatory</c>: Java keeps its own flag; the port uses the identical
/// flag and accessors the ported <see cref="CButton"/> already provides (its <c>setBackground(false)</c> is a no-op just
/// as this class's background overrides are).</item>
/// <item><c>setBackground(Color)</c> (a no-op in Java) → the <see cref="Control.BackColor"/> override with an empty
/// setter; <c>setBackground()</c> and <c>setBackground(boolean)</c> (both no-ops) are kept as the parameterless and
/// <see cref="Control"/>-state overloads next to the inherited one.</item>
/// <item><c>fireVetoableChange(propertyName, oldValue, newValue)</c> (Java's inherited <c>JComponent</c> bean support) has
/// no port: the listeners are kept in an explicit list (see <see cref="AddVetoableChangeListener"/>) and raised through
/// <see cref="PropertyChangeEvent"/>; <see cref="PropertyVetoException"/> is caught exactly where Java catches it.</item>
/// <item><c>Env.getWindow(WindowNo)</c> has no port: the owner form is found among the open <see cref="AWindow"/>s by its
/// window number, with the active form as fallback — the same lookup <see cref="RecordInfo.Start"/> documents.</item>
/// <item><c>VImageDialog.setVisible(true)</c> → <see cref="Form.ShowDialog()"/>: Java's dialog is modal, so
/// <c>setVisible</c> blocks until it closes; <see cref="AEnv.ShowCenterScreen"/> (used elsewhere in the port) is modeless
/// and would return before the user answered, which would make both the new image and the vetoed value wrong.</item>
/// <item><c>dispose()</c> (Java sets <c>m_mImage = null</c>) → the <see cref="Control.Dispose(bool)"/> override, so the
/// model reference is released through the normal .NET disposal path.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/>; a WinForms event carries no
/// action command, so the command is a parameter (unused here — the button has a single action, the same one Java had).</item>
/// <item><c>addValueChangeListener</c> has an empty body in Java; the inherited <see cref="CButton"/> no-op is the same
/// behaviour and is recorded here instead of being redeclared.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET); <see cref="CButton"/>
/// has no such constant, so it is not declared <see langword="new"/>.</item>
/// <item>Java's <c>Integer</c> value is a boxed <see cref="int"/> here, and a <see langword="null"/> value clears the
/// image exactly as Java's <c>newValue == 0</c> path does.</item>
/// <item>Java assigns the column-name parameter without a guard (and would then fail on a null one when firing the veto);
/// the port keeps the field's Java default <c>AD_Image_ID</c> for a <see langword="null"/> column name.</item>
/// </list>
/// </remarks>
public class VImage : CButton, VEditor, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 368261613546756534L;

    /// <summary>Largest edge length of the image shown in the button (Java <c>COLUMNSIZE</c>).</summary>
    private const int ColumnSize = 220;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VImage));

    /// <summary>The window number, used to find the owner of the image dialog (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>The image model, or <see langword="null"/> (Java <c>m_mImage</c>).</summary>
    private MImage? m_mImage;

    /// <summary>The column name, used as the vetoed property name (Java <c>m_columnName</c>, default
    /// <c>AD_Image_ID</c>).</summary>
    private readonly string m_columnName;

    /// <summary>The field this editor shows, or <see langword="null"/> (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Registered vetoable-change listeners (the port replacement for Java's inherited
    /// <c>VetoableChangeSupport</c>, see the type remarks).
    /// </summary>
    private readonly List<IVetoableChangeListener> m_vetoableChangeListeners = new();

    /// <summary>Creates the image editor (Java <c>VImage(String, int)</c>).</summary>
    /// <param name="columnName">the column name, used as the vetoed property.</param>
    /// <param name="windowNo">the window number the editor belongs to.</param>
    public VImage(string? columnName, int windowNo)
        : base("-")
    {
        m_columnName = columnName ?? "AD_Image_ID";
        m_WindowNo = windowNo;
        //	Java: super.addActionListener(this).
        Click += OnClick;
    }

    /// <summary>
    /// Sets the value: 0/<see langword="null"/> clears the image, any other integer loads and displays that
    /// <c>AD_Image_ID</c> (Java <c>setValue</c>).
    /// </summary>
    /// <param name="value">the value; only an <see cref="int"/> is accepted, as Java accepted only an
    /// <c>Integer</c>.</param>
    public new void SetValue(object? value)
    {
        var newValue = 0;
        if (value is int intValue)
        {
            newValue = intValue;
        }

        if (newValue == 0)
        {
            m_mImage = null;
            Text = "-";
            Image = null;
            ToolTipText = string.Empty;
            return;
        }

        //  Get/Create Image
        MImage imageModel;
        if (m_mImage is not null && newValue == m_mImage.GetID())
        {
            imageModel = m_mImage;
        }
        else
        {
            imageModel = MImage.Get(Env.GetCtx(), newValue);
        }

        m_mImage = imageModel;
        log.Fine(imageModel.ToString());
        Text = string.Empty;

        //	Java: if (m_mImage.getImage() == null) return; — the ported model exposes the bytes instead of an image.
        var data = imageModel.GetData();
        if (data is null || data.Length == 0)
        {
            return;
        }

        Bitmap bitmap;
        try
        {
            bitmap = new Bitmap(new MemoryStream(data));
        }
        catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException)
        {
            log.Warning("decode image: " + exception.Message);
            return;
        }

        if (bitmap.Height > ColumnSize || bitmap.Width > ColumnSize)
        {
            if (bitmap.Height > bitmap.Width)
            {
                //	Java: getScaledInstance(-1, COLUMNSIZE, Image.SCALE_DEFAULT).
                Image = ScaleImage(bitmap, -1, ColumnSize);
            }
            else
            {
                //	Java: getScaledInstance(COLUMNSIZE, -1, Image.SCALE_DEFAULT).
                Image = ScaleImage(bitmap, ColumnSize, -1);
            }
        }
        else
        {
            //  the image is smaller than the COLUMNSIZE — Java used the model's cached getIcon().
            Image = bitmap;
        }

        ToolTipText = imageModel.Name ?? string.Empty;
        //	Java: invalidate().
        Invalidate();
    }

    /// <summary>The image ID as a boxed integer (Java <c>getValue</c>).</summary>
    /// <returns>the <c>AD_Image_ID</c>, or <see langword="null"/> when there is no image.</returns>
    public new object? GetValue()
    {
        if (m_mImage is null || m_mImage.GetID() == 0)
        {
            return null;
        }

        return m_mImage.GetID();
    }

    /// <summary>The image name (Java <c>getDisplay</c>).</summary>
    /// <returns>the name, or the empty string when no image is loaded (Java would throw).</returns>
    public new string GetDisplay() => m_mImage?.Name ?? string.Empty;

    /// <summary>
    /// Enables or disables the editor (Java <c>setReadWrite</c>: it only toggles the enabled flag).
    /// </summary>
    /// <param name="rw">whether the button accepts input.</param>
    public new void SetReadWrite(bool rw) => base.SetReadWrite(rw);

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>: the enabled flag).</summary>
    /// <returns>the flag.</returns>
    public new bool IsReadWrite() => Enabled;

    /// <summary>Sets the background — a no-op, as in Java (Java's <c>setBackground(Color)</c> override).</summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            //	Java: public void setBackground(Color color) { } — the button keeps its look-and-feel background.
        }
    }

    /// <summary>Sets the background — a no-op, as in Java (Java's no-argument <c>setBackground()</c> override).</summary>
    public void SetBackground()
    {
    }

    /// <summary>Sets the background by error state — a no-op, as in Java (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public new void SetBackground(bool error) => _ = error;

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

    /// <summary>
    /// Action listener: opens the image dialog, reloads the value and reports the change as a vetoable change (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/> (unused — the button has a single
    /// action).</param>
    public void ActionPerformed(string? actionCommand)
    {
        _ = actionCommand;
        var owner = FindWindow(m_WindowNo);
        int adImageId;
        using (var vid = new VImageDialog(owner, m_mImage))
        {
            //	Java: vid.setVisible(true) — the dialog is modal, so the call blocks until it is closed.
            if (owner is null)
            {
                vid.ShowDialog();
            }
            else
            {
                vid.ShowDialog(owner);
            }

            adImageId = vid.GetAD_Image_ID();
        }

        int? newValue = adImageId != 0 ? adImageId : null;
        m_mImage = null;	//	force reload
        SetValue(newValue);	//	set explicitly
        //
        try
        {
            FireVetoableChange(m_columnName, null, newValue);
        }
        catch (PropertyVetoException)
        {
            //	Java swallows the veto as well.
        }
    }

    /// <summary>
    /// Sets the field (Java <c>setField</c>; a NOP for value preferences, it only stores the field).
    /// </summary>
    /// <param name="mField">the field.</param>
    public void SetField(GridField mField) => m_mField = mField;

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public new GridField? GetField() => m_mField;

    /// <summary>
    /// Sets the column name (Java inherits <c>java.awt.Component.setName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <param name="columnName">the name; <see langword="null"/> becomes the empty string.</param>
    public void SetName(string? columnName) => Name = columnName ?? string.Empty;

    /// <summary>
    /// Returns the column name (Java inherits <c>java.awt.Component.getName</c>; required by <see cref="VEditor"/>).
    /// </summary>
    /// <returns>the name.</returns>
    public string GetName() => Name;

    /// <summary>
    /// Registers an action listener (Java <c>addActionListener</c>; the WinForms counterpart is the click event).
    /// </summary>
    /// <param name="listener">the listener, invoked when the button is clicked.</param>
    public void AddActionListener(EventHandler listener) => Click += listener;

    /// <summary>
    /// Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>; the port keeps the listeners so
    /// <see cref="ActionPerformed"/> can raise the event, see the type remarks).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public new void AddVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Add(listener);

    /// <summary>
    /// Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>, required by
    /// <see cref="VEditor"/>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void RemoveVetoableChangeListener(IVetoableChangeListener listener)
        => m_vetoableChangeListeners.Remove(listener);

    /// <summary>Sets the font (Java inherits <c>Component.setFont</c>; required by <see cref="VEditor"/>).</summary>
    /// <param name="font">the font.</param>
    public void SetFont(Font font) => Font = font;

    /// <summary>Sets the foreground colour (Java inherits <c>Component.setForeground</c>; required by
    /// <see cref="VEditor"/>).</summary>
    /// <param name="color">the colour.</param>
    public void SetForeground(Color color) => ForeColor = color;

    /// <summary>
    /// Releases the image model (Java <c>dispose</c>, which sets <c>m_mImage = null</c>).
    /// </summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            m_mImage = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The click handler Java installed with <c>super.addActionListener(this)</c>; it reports the (empty) action command
    /// of the single action this button has.
    /// </summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event arguments.</param>
    private void OnClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ActionPerformed(null);
    }

    /// <summary>
    /// Finds the owner form for a window number (Java <c>Env.getWindow(WindowNo)</c>, which the port does not expose):
    /// the open <see cref="AWindow"/> carrying that window number, with the active form as fallback.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the owner form, or <see langword="null"/>.</returns>
    private static Form? FindWindow(int windowNo)
    {
        foreach (Form openForm in Application.OpenForms)
        {
            if (openForm is AWindow aWindow && aWindow.GetWindowNo() == windowNo)
            {
                return aWindow;
            }
        }

        return Form.ActiveForm;
    }

    /// <summary>
    /// Scales an image, keeping its aspect ratio when one edge is negative (Java's
    /// <c>Image.getScaledInstance(width, height, SCALE_DEFAULT)</c>, where -1 means "compute from the aspect ratio").
    /// </summary>
    /// <param name="image">the source image.</param>
    /// <param name="width">the target width, or -1 to compute it.</param>
    /// <param name="height">the target height, or -1 to compute it.</param>
    /// <returns>the scaled bitmap.</returns>
    private static Bitmap ScaleImage(Image image, int width, int height)
    {
        var ratio = (double)image.Width / image.Height;
        var targetWidth = width;
        var targetHeight = height;
        if (targetWidth < 0)
        {
            targetWidth = Math.Max(1, (int)Math.Round(targetHeight * ratio));
        }
        else
        {
            targetHeight = Math.Max(1, (int)Math.Round(targetWidth / ratio));
        }

        return new Bitmap(image, new Size(targetWidth, targetHeight));
    }

    /// <summary>
    /// Raises a vetoable change (Java's inherited <c>fireVetoableChange</c>): every listener is called with the same event
    /// and may reject the change by throwing <see cref="PropertyVetoException"/>.
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the previous value.</param>
    /// <param name="newValue">the proposed value.</param>
    private void FireVetoableChange(string propertyName, object? oldValue, object? newValue)
    {
        if (m_vetoableChangeListeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in m_vetoableChangeListeners.ToArray())
        {
            listener.VetoableChange(evt);
        }
    }
}

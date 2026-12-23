using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Controller.Ed;

/// <summary>
/// Abstract controller of the view editors of specific fields: it manages the interaction with the model in a consistent
/// way across all view types. Port of the <c>org.adempiere.controller.ed.CAbstractEditorController</c> class.
/// </summary>
/// <remarks>
/// <para>The class implements the <see cref="CEditorController"/> contract but stays abstract (as in Java), so the members
/// that only a concrete editor can answer — <c>actionText</c>, <c>actionButton</c>, <c>enableControls</c>,
/// <c>generateZoomQuery</c>'s callers and the abstract <see cref="SetError"/> — are left to the derived types.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.lang.Object</c> → <see cref="object"/>? for the value and the remembered old value; Java initialises the
/// value with <c>new Object()</c> and the old value with <c>0</c>, which the port keeps as <c>new object()</c> and boxed
/// <c>0</c> so a fresh controller never reports a change against a <see langword="null"/> baseline.</item>
/// <item><c>org.compiere.model.Lookup</c> → <see cref="Compiere.Model.Lookup.Lookup"/> written fully qualified: in this
/// namespace the simple name <c>Lookup</c> would bind to the ported namespace of that name (the same spelling the
/// <see cref="CEditorController"/> contract uses).</item>
/// <item><c>org.compiere.swing.CEditor</c> → the ported <see cref="CEditor"/> interface; the editor is nullable because the
/// field-less constructors legitimately leave it <see langword="null"/> until the concrete editor assigns it.</item>
/// <item><c>void dispose()</c> → <see cref="Dispose"/>: Java's spelling of the .NET pattern (the contract extends
/// <see cref="IDisposable"/>), and the lookup is disposed through <see cref="Compiere.Model.Lookup.Lookup.Dispose"/>.</item>
/// <item><c>setGridField(null)</c>: the Java default constructor passes <see langword="null"/> to the setter, but the ported
/// contract declares the argument non-nullable. The null branch therefore lives in the private
/// <see cref="ApplyGridField"/> helper, which the public setter delegates to; the behaviour is identical.</item>
/// <item><c>equals()</c> comparisons → <see cref="object.Equals(object?, object?)"/> for the change test of
/// <see cref="HasChanged"/>, and reference comparison (<c>==</c>) for the editor look-ups, exactly as Java compared object
/// identity there.</item>
/// <item><c>getZoomQuery()</c> throws when no zoom was generated, as Java does; the contract's nullable return type is
/// kept because a caller may still treat it as absent, but the non-null path is the one the code returns.</item>
/// <item>The Java <c>int</c> <c>ad_column_id</c>, <c>windowNo</c> and <c>zoomAD_Window_ID</c> are plain
/// <see cref="int"/> (no value nullability is needed anywhere in the class).</item>
/// </list>
/// </remarks>
public abstract class CAbstractEditorController : CEditorController
{
    /// <summary>The tab the editor resides in (Java <c>gridTab</c>), or <see langword="null"/> for a free-standing editor.</summary>
    protected GridTab? gridTab;

    /// <summary>The field associated with the editor (Java <c>gridField</c>), or <see langword="null"/> before it is known.</summary>
    protected GridField? gridField;

    /// <summary>The window number used for this editor (Java <c>windowNo</c>).</summary>
    protected int windowNo;

    /// <summary>The lookup of the field (Java <c>lookup</c>), or <see langword="null"/> when the field has none.</summary>
    protected Compiere.Model.Lookup.Lookup? lookup;

    /// <summary>Flag for the read-only state (Java <c>readOnly</c>).</summary>
    protected bool readOnly;

    /// <summary>Flag for the updateable state (Java <c>isUpdateable</c>).</summary>
    protected bool isUpdateable = true;

    /// <summary>Flag for the mandatory state (Java <c>mandatory</c>).</summary>
    protected bool mandatory;

    /// <summary>The data value (Java <c>value</c>, initialised with <c>new Object()</c>).</summary>
    private object? value = new();

    /// <summary>Record of the value for comparison at a point in the future (Java <c>oldValue</c>, initialised with <c>0</c>).</summary>
    protected object? oldValue = 0;

    /// <summary>The calling column id (Java <c>ad_column_id</c>).</summary>
    protected int ad_column_id;

    /// <summary>The column name (Java <c>columnName</c>).</summary>
    protected string? columnName;

    /// <summary>The generic editor representing the field (Java <c>editor</c>), or <see langword="null"/> until assigned.</summary>
    protected CEditor? editor;

    /// <summary>Flag for the button-enabled state (Java <c>isButtonEnabled</c>).</summary>
    protected bool isButtonEnabled;

    /// <summary>Flag for the display-enabled state (Java <c>isDisplayEnabled</c>).</summary>
    protected bool isDisplayEnabled;

    /// <summary>The zoom query (Java <c>zoomQuery</c>), or <see langword="null"/> until generated.</summary>
    private MQuery? zoomQuery;

    /// <summary>The zoom key table name (Java <c>zoomKeyTableName</c>).</summary>
    private string? zoomKeyTableName;

    /// <summary>The zoom key column name (Java <c>zoomKeyColumnName</c>).</summary>
    private string? zoomKeyColumnName;

    /// <summary>The zoom window id (Java <c>zoomAD_Window_ID</c>).</summary>
    private int zoomAD_Window_ID;

    /// <summary>
    /// The last display value (Java <c>lastDisplay</c>): the displayed text can change without the underlying value
    /// changing, so this is the baseline the UI compares against.
    /// </summary>
    protected string? lastDisplay;

    /// <summary>
    /// Standard constructor where the editor is not bound to a tab or model field (Java
    /// <c>CAbstractEditorController()</c>).
    /// </summary>
    public CAbstractEditorController()
    {
        gridTab = null;
        ApplyGridField(null);
        SetLookup(null);
        windowNo = 0;
    }

    /// <summary>
    /// Standard constructor where the editor is in a tab but the model field has not been identified yet (Java
    /// <c>CAbstractEditorController(CEditor, GridTab, boolean, boolean, boolean, int, Lookup)</c>).
    /// </summary>
    /// <param name="editor">the generic editor representing this field.</param>
    /// <param name="tab">the model tab controlling the field.</param>
    /// <param name="mandatory">whether a value is required.</param>
    /// <param name="isReadOnly">whether the field may not be edited.</param>
    /// <param name="isUpdateable">whether the field may be updated.</param>
    /// <param name="windowNo">the window number for this editor.</param>
    /// <param name="lookup">the lookup of the field, or <see langword="null"/>.</param>
    public CAbstractEditorController(CEditor? editor, GridTab? tab, bool mandatory, bool isReadOnly,
        bool isUpdateable, int windowNo, Compiere.Model.Lookup.Lookup? lookup)
    {
        gridTab = tab;
        gridField = null; //	set directly rather than using the setter function.
        this.editor = editor;
        SetMandatory(mandatory);
        SetReadOnly(isReadOnly);
        SetUpdateable(isUpdateable);
        this.windowNo = windowNo;
        SetLookup(lookup);
    }

    /// <summary>
    /// Standard constructor where the editor is in a tab and the model field is known (Java
    /// <c>CAbstractEditorController(CEditor, GridTab, GridField)</c>).
    /// </summary>
    /// <param name="editor">the generic editor representing this field.</param>
    /// <param name="tab">the model tab controlling the field.</param>
    /// <param name="field">the model field for this editor.</param>
    public CAbstractEditorController(CEditor? editor, GridTab? tab, GridField? field)
        : this(tab, field)
    {
        this.editor = editor;
    }

    /// <summary>
    /// Private constructor where the editor is in a tab and the model field is known; the editor itself has to be
    /// assigned by the public constructors (Java <c>CAbstractEditorController(GridTab, GridField)</c>).
    /// </summary>
    /// <param name="tab">the model tab controlling the field.</param>
    /// <param name="field">the model field for this editor.</param>
    private CAbstractEditorController(GridTab? tab, GridField? field)
    {
        gridTab = tab;
        ApplyGridField(field);

        if (gridTab is not null)
        {
            windowNo = gridTab.GetWindowNo();
        }

        if (gridField is not null)
        {
            SetLookup(gridField.GetLookup());
        }
    }

    /// <summary>Initialises the controller from the field (Java <c>init</c>).</summary>
    public void Init()
    {
        Set_oldValue();
        editor?.SetReadWrite(!readOnly && isUpdateable);
    }

    /// <summary>Releases the model/lookup references (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        gridTab = null;
        gridField = null;
        lookup?.Dispose();
        SetLookup(null);
    }

    /// <summary>The column name the controller edits (Java <c>getColumnName</c>).</summary>
    /// <returns>the column name.</returns>
    public string? GetColumnName() => columnName;

    /// <summary>Sets the column name the controller edits (Java <c>setColumnName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    public void SetColumnName(string? columnName) => this.columnName = columnName;

    /// <summary>
    /// Sets the grid field and derives the column name, the column id, the mandatory/read-only state and the lookup from it
    /// (Java <c>setGridField</c>).
    /// </summary>
    /// <param name="field">the model field.</param>
    public void SetGridField(GridField field) => ApplyGridField(field);

    /// <summary>
    /// Sets the grid field, accepting <see langword="null"/> for the field-less state (the body of Java's
    /// <c>setGridField</c>, which that setter could receive).
    /// </summary>
    /// <param name="field">the model field, or <see langword="null"/>.</param>
    private void ApplyGridField(GridField? field)
    {
        gridField = field;

        if (gridField is not null)
        {
            columnName = gridField.GetColumnName();
            ad_column_id = gridField.GetAD_Column_ID();
            mandatory = gridField.IsMandatory(false);
            readOnly = gridField.IsReadOnly();
            SetLookup(gridField.GetLookup());
        }
        else
        {
            columnName = "";
            ad_column_id = 0;
            mandatory = false;
            readOnly = false;
            lookup = null;
        }
    }

    /// <summary>The grid field the controller edits (Java <c>getGridField</c>).</summary>
    /// <returns>the field, or <see langword="null"/> when none was set.</returns>
    public GridField? GetGridField() => gridField;

    /// <summary>The old value explicitly set in the past (Java <c>get_oldValue</c>).</summary>
    /// <returns>the old value.</returns>
    public object? Get_oldValue() => oldValue;

    /// <summary>
    /// Saves the current value as the old value for future comparisons (Java <c>set_oldValue</c>).
    /// </summary>
    public void Set_oldValue() => oldValue = GetValue();

    /// <summary>Whether the field changed over time (Java <c>hasChanged</c>).</summary>
    /// <returns><see langword="true"/> if the old value differs from the current one.</returns>
    public bool HasChanged()
    {
        // Both or either could be null
        // Don't think a test of Value is needed as value is not set by the search window
        var current = GetValue();
        if (current is not null)
        {
            return oldValue is null || !oldValue.Equals(current);
        }

        // getValue() is null
        return oldValue is not null;
    }

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    public void SetMandatory(bool mandatory) => this.mandatory = mandatory;

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => mandatory;

    /// <summary>Whether the field is read-only (Java <c>isReadOnly</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadOnly() => readOnly;

    /// <summary>Sets the read-only state (Java <c>setReadOnly</c>).</summary>
    /// <param name="readOnly">whether the field may not be edited.</param>
    public void SetReadOnly(bool readOnly) => this.readOnly = readOnly;

    /// <summary>The current value (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    public object? GetValue() => value;

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value, or <see langword="null"/>.</param>
    public void SetValue(object? value) => this.value = value;

    /// <summary>Sets the editor error flags (Java <c>setError</c>); implemented by the concrete editor.</summary>
    public abstract void SetError();

    /// <summary>The last display value (Java <c>getLastDisplay</c>).</summary>
    /// <returns>the display text.</returns>
    public string? GetLastDisplay() => lastDisplay;

    /// <summary>Sets the last display value (Java <c>setLastDisplay</c>).</summary>
    /// <param name="lastDisplay">the display text.</param>
    public void SetLastDisplay(string? lastDisplay) => this.lastDisplay = lastDisplay;

    /// <summary>
    /// Builds the zoom query for the current value and resolves the zoom target through the lookup (Java
    /// <c>generateZoomQuery</c>).
    /// </summary>
    /// <exception cref="AdempiereException">when the zoom table or key column is unknown.</exception>
    public void GenerateZoomQuery()
    {
        if (string.IsNullOrEmpty(zoomKeyTableName) || string.IsNullOrEmpty(zoomKeyColumnName))
        {
            throw new AdempiereException("Can't zoom. Unknown zoom table and key column");
        }

        zoomQuery = new MQuery();
        var zoomValue = GetValue() ?? 0;

        zoomQuery.AddRestriction(zoomKeyColumnName!, MQuery.EQUAL, zoomValue);
        zoomQuery.SetZoomColumnName(zoomKeyColumnName);
        zoomQuery.SetZoomTableName(zoomKeyTableName);
        zoomQuery.SetZoomValue(zoomValue);
        zoomQuery.SetRecordCount(1); //	guess

        zoomAD_Window_ID = lookup?.GetZoom(zoomQuery) ?? 0;
    }

    /// <summary>The zoom key table name (Java <c>getZoomKeyTableName</c>).</summary>
    /// <returns>the table name, or <see langword="null"/>.</returns>
    protected string? GetZoomKeyTableName() => zoomKeyTableName;

    /// <summary>Sets the zoom key table name (Java <c>setZoomKeyTableName</c>).</summary>
    /// <param name="zoomKeyTableName">the table name.</param>
    protected void SetZoomKeyTableName(string? zoomKeyTableName) => this.zoomKeyTableName = zoomKeyTableName;

    /// <summary>The zoom key column name (Java <c>getZoomKeyColumnName</c>).</summary>
    /// <returns>the column name, or <see langword="null"/>.</returns>
    protected string? GetZoomKeyColumnName() => zoomKeyColumnName;

    /// <summary>Sets the zoom key column name (Java <c>setZoomKeyColumnName</c>).</summary>
    /// <param name="zoomKeyColumnName">the column name.</param>
    protected void SetZoomKeyColumnName(string? zoomKeyColumnName) => this.zoomKeyColumnName = zoomKeyColumnName;

    /// <summary>The window id the zoom query drills into (Java <c>getZoomAD_Window_ID</c>).</summary>
    /// <returns>the <c>AD_Window_ID</c>, or <c>0</c>.</returns>
    public int GetZoomAD_Window_ID() => zoomAD_Window_ID;

    /// <summary>Sets the window id the zoom query drills into (Java <c>setZoomAD_Window_ID</c>).</summary>
    /// <param name="zoomAD_Window_ID">the window id.</param>
    protected void SetZoomAD_Window_ID(int zoomAD_Window_ID) => this.zoomAD_Window_ID = zoomAD_Window_ID;

    /// <summary>The zoom query (Java <c>getZoomQuery</c>).</summary>
    /// <returns>the query, never <see langword="null"/>.</returns>
    /// <exception cref="AdempiereException">when the query was not generated yet.</exception>
    public MQuery? GetZoomQuery()
        => zoomQuery ?? throw new AdempiereException("Zoom Query not initialized.");

    /// <summary>Sets the zoom query (Java <c>setZoomQuery</c>).</summary>
    /// <param name="zoomQuery">the query.</param>
    protected void SetZoomQuery(MQuery? zoomQuery) => this.zoomQuery = zoomQuery;

    /// <summary>The window number the controller belongs to (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => windowNo;

    /// <summary>Sets the window number (Java <c>setWindowNo</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    protected void SetWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Whether the field may be updated (Java <c>isUpdateable</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsUpdateable() => isUpdateable;

    /// <summary>Sets the updateable state (Java <c>setUpdateable</c>).</summary>
    /// <param name="isUpdateable">whether the field may be updated.</param>
    protected void SetUpdateable(bool isUpdateable) => this.isUpdateable = isUpdateable;

    /// <summary>The lookup of the field (Java <c>getLookup</c>).</summary>
    /// <returns>the lookup, or <see langword="null"/> when the field has none.</returns>
    public Compiere.Model.Lookup.Lookup? GetLookup() => lookup;

    /// <summary>Sets the lookup of the field (Java <c>setLookup</c>).</summary>
    /// <param name="lookup">the lookup, or <see langword="null"/>.</param>
    protected void SetLookup(Compiere.Model.Lookup.Lookup? lookup) => this.lookup = lookup;

    /// <summary>Handles the action requested by the text editor (Java <c>actionText</c>).</summary>
    public abstract void ActionText();

    /// <summary>Handles the action requested by the button editor (Java <c>actionButton</c>).</summary>
    public abstract void ActionButton();

    /// <summary>Enables/disables the controls according to the current state (Java <c>enableControls</c>).</summary>
    public abstract void EnableControls();
}

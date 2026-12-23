using Compiere.Model.Process;
using Adempiere.Exceptions;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Generic MVC controller behind the "small views" (process parameter panel, smart-browser criteria): it owns the
/// <see cref="GridField"/> model list and the matching <see cref="CEditor"/> list, wires the change events in both
/// directions, applies defaults and dynamic display, and validates the fields. Port of
/// <c>org.adempiere.controller.SmallViewController</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>VetoableChangeListener</c>/<c>PropertyChangeListener</c>/<c>ValueChangeListener</c> → the ported
/// <see cref="IVetoableChangeListener"/>, the <see cref="ValueChangeListener"/> interface and the controller's own
/// <see cref="PropertyChange"/> handler (the ported <see cref="GridField"/> raises property changes as
/// <see cref="EventHandler{TEventArgs}"/> over <see cref="PropertyChangeEvent"/>, so no listener interface is needed).</item>
/// <item><c>PropertyVetoException</c> → the ported <see cref="PropertyVetoException"/>; <see cref="IVetoableChangeListener"/>
/// declares no checked exception, which is why the Java <c>throws</c> clause is not repeated.</item>
/// <item>The <c>webui</c>/<c>zk.ui</c> stack-trace probe of the Java constructor (it decides Swing vs ZK event wiring) has no
/// counterpart in a WinForms-only port: <see cref="m_IsSwing"/> is always <see langword="true"/> and the ZK
/// <c>ValueChange</c> path is ported for API completeness only.</item>
/// <item><c>java.beans.PropertyChangeEvent</c> → the ported <see cref="PropertyChangeEvent"/>;
/// <c>org.adempiere.exceptions.ValueChangeEvent</c> → the ported <see cref="ValueChangeEvent"/>.</item>
/// <item><c>LinkedHashMap</c>/<c>ArrayList</c>/<c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/> and
/// <see cref="List{T}"/> (insertion order is preserved by <see cref="Dictionary{TKey,TValue}"/> in practice and the
/// <c>getParameters</c> contract only needs a name→editor map).</item>
/// <item><c>createField(MBrowseField, int)</c>: the Java method builds its own <c>GridFieldVO</c>. The ported
/// <see cref="MBrowseField.createGridFieldVO(MBrowseField,int)"/> already carries that same <c>createVO</c> body (it was
/// ported with the browser classes), so <see cref="CreateField(MBrowseField,int)"/> delegates to it and only reproduces
/// the range ("To") half and the info-only bookkeeping locally — the single documented deviation of this file.</item>
/// <item><c>Env.ZERO.equals(BigDecimal)</c> in <c>ProcessController</c> is not used here; numeric comparisons use
/// <see langword="decimal"/>.</item>
/// <item><c>field.getVO().IsMandatory</c> → <see cref="GridField.GetVO"/> + <c>IsMandatory</c>; <c>lookupLoadComplete</c> →
/// <see cref="GridField.LookupLoadComplete"/>.</item>
/// </list>
/// </remarks>
public abstract class SmallViewController : SmallViewEditable, IVetoableChangeListener, ValueChangeListener
{
    /// <summary>Max display length (Java <c>MAXDISPLAY_LENGTH</c>).</summary>
    public const int MAXDISPLAY_LENGTH = 30;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(SmallViewController));

    /// <summary>The model fields, first half of a range (Java <c>fields</c>).</summary>
    private readonly List<GridField> m_fields = [];

    /// <summary>The model fields, second half of a range or <see langword="null"/> (Java <c>fieldsTo</c>).</summary>
    private readonly List<GridField?> m_fieldsTo = [];

    /// <summary>Info-only flags by column name alias (Java <c>fieldsInfoOnly</c>).</summary>
    private readonly Dictionary<string, bool> m_fieldsInfoOnly = new(StringComparer.Ordinal);

    /// <summary>The editors, first half of a range (Java <c>editors</c>).</summary>
    private readonly List<CEditor?> m_editors = [];

    /// <summary>The editors, second half of a range (Java <c>editorsTo</c>).</summary>
    private readonly List<CEditor?> m_editorsTo = [];

    /// <summary>The search/parameter map (Java <c>m_search</c>).</summary>
    private Dictionary<string, object?>? m_search;

    /// <summary>Whether the controller finished <see cref="Init"/> (Java <c>m_IsLoaded</c>).</summary>
    protected bool m_IsLoaded;

    /// <summary>Whether the Swing event wiring is used (Java <c>m_IsSwing</c>; always <see langword="true"/> in the port).</summary>
    private readonly bool m_IsSwing = true;

    /// <summary>Whether the view has parameters (Java <c>m_HasParameters</c>).</summary>
    private bool m_HasParameters;

    /// <summary>Loads the fields of the view (Java abstract <c>loadData</c>).</summary>
    /// <returns>whether fields were created.</returns>
    public abstract bool LoadData();

    /// <summary>Creates the editor of a field (Java abstract <c>createEditor</c>).</summary>
    /// <param name="field">the field.</param>
    /// <returns>the editor.</returns>
    public abstract CEditor CreateEditor(GridField field);

    /// <summary>Shows or hides the components of an editor (Java abstract <c>setComponentVisibility</c>).</summary>
    /// <param name="index">the editor index.</param>
    /// <param name="visible">whether it is visible.</param>
    /// <param name="isRange">whether it is a range.</param>
    public abstract void SetComponentVisibility(int index, bool visible, bool isRange);

    /// <summary>Builds the static view structure (Java abstract <c>initComponents</c>).</summary>
    public abstract void InitComponents();

    /// <summary>Formats the editor pair of a field (declared by the views, called by <see cref="Init"/>).</summary>
    /// <param name="editor">the editor.</param>
    /// <param name="editorTo">the "To" editor, or <see langword="null"/>.</param>
    public abstract void FormatEditor(CEditor editor, CEditor? editorTo);

    /// <summary>
    /// Initialises the controller: load the data, create the editors, build the view, format the editors and apply the
    /// defaults (Java <c>init</c>).
    /// </summary>
    /// <returns>whether the view has fields.</returns>
    public bool Init()
    {
        m_IsLoaded = false;

        if (LoadData())
        {
            m_search = new Dictionary<string, object?>(StringComparer.Ordinal);
            SetHasParameters(true);
            CreateEditors();
            InitComponents();
            for (var i = 0; i < m_editors.Count; i++)
            {
                if (m_editors[i] is { } editor)
                {
                    FormatEditor(editor, m_editorsTo[i]);
                }
            }

            DynamicDisplay();
            SetLoaded(true);
            return HasParameters();
        }

        InitComponents();

        Dispose();
        return false;
    }

    /// <summary>Creates the editors of every field (Java <c>createEditors</c>).</summary>
    private void CreateEditors()
    {
        for (var i = 0; i < m_fields.Count; i++)
        {
            CreateEditors(m_fields[i], m_fieldsTo[i]);
        }
    }

    /// <summary>Creates the editors of one field/fieldTo pair and wires the events (Java <c>createEditors(GridField,GridField)</c>).</summary>
    /// <param name="field">the field.</param>
    /// <param name="fieldTo">the "To" field, or <see langword="null"/>.</param>
    private void CreateEditors(GridField? field, GridField? fieldTo)
    {
        if (field is null)
        {
            m_editors.Add(null);
            return;
        }

        //	Make sure the lookup has been fully loaded.
        field.LookupLoadComplete();

        var editor = CreateEditor(field);
        if (editor is null)
        {
            m_editors.Add(null);
            return;
        }

        m_editors.Add(editor);

        //	Add to the list of parameters.
        SetParameter(field.GetColumnNameAlias(), editor);

        //	Set the default value before the events are set to avoid unnecessary events.
        var defaultObject = field.GetDefault();
        field.SetValue(defaultObject, false);
        _ = field.ValidateValue();
        editor.SetValue(field.GetValue());

        //	Add event handling — Swing uses vetoable change listeners, ZK value change listeners.
        if (m_IsSwing)
        {
            editor.AddVetoableChangeListener(this);
        }
        else
        {
            editor.AddValueChangeListener(this);
        }

        //	GridFields use property change events to propagate changes back to the editors and the controller.
        field.AddPropertyChangeListener((_, e) => editor.PropertyChange(e));
        field.AddPropertyChangeListener(PropertyChange);

        //	To
        if (fieldTo is null)
        {
            m_editorsTo.Add(null);
            return;
        }

        fieldTo.LookupLoadComplete();

        var editorTo = CreateEditor(fieldTo);
        if (editorTo is null)
        {
            m_editorsTo.Add(null);
            return;
        }

        m_editorsTo.Add(editorTo);
        SetParameter(fieldTo.GetColumnNameAlias(), editorTo);

        var defaultObject2 = fieldTo.GetDefault();
        fieldTo.SetValue(defaultObject2, false);
        _ = fieldTo.ValidateValue();
        editorTo.SetValue(fieldTo.GetValue());

        if (m_IsSwing)
        {
            editorTo.AddVetoableChangeListener(this);
        }
        else
        {
            editorTo.AddValueChangeListener(this);
        }

        fieldTo.AddPropertyChangeListener((_, e) => editorTo.PropertyChange(e));
        fieldTo.AddPropertyChangeListener(PropertyChange);
    }

    /// <summary>Whether the view has parameters (Java <c>hasParameters</c>).</summary>
    /// <returns>the flag.</returns>
    public bool HasParameters() => m_HasParameters;

    /// <summary>Sets the has-parameters flag (Java <c>setHasParameters</c>).</summary>
    /// <param name="hasParameters">the flag.</param>
    public void SetHasParameters(bool hasParameters) => m_HasParameters = hasParameters;

    /// <summary>The number of fields (Java <c>getFieldSize</c>).</summary>
    /// <returns>the count.</returns>
    public int GetFieldSize() => m_fields.Count;

    /// <summary>Returns a field (Java <c>getField</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the field.</returns>
    public GridField GetField(int index) => m_fields[index];

    /// <summary>Returns the "To" field (Java <c>getFieldTo</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the field, or <see langword="null"/>.</returns>
    public GridField? GetFieldTo(int index) => m_fieldsTo[index];

    /// <summary>Returns an editor (Java <c>getEditor</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the editor, or <see langword="null"/>.</returns>
    public CEditor? GetEditor(int index) => m_editors[index];

    /// <summary>Returns the "To" editor (Java <c>getEditorTo</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the editor, or <see langword="null"/>.</returns>
    public CEditor? GetEditorTo(int index) => m_editorsTo[index];

    /// <summary>Creates the model field of a smart-browser field (Java <c>createField(MBrowseField,int)</c>).</summary>
    /// <param name="field">the browse field.</param>
    /// <param name="windowNo">the window number.</param>
    protected void CreateField(MBrowseField field, int windowNo)
    {
        //	Java: GridFieldVO voBase = createVO(field, false, windowNo); GridField gField = new GridField(voBase); fields.add(gField);
        var voBase = CreateVO(field, isTo: false, windowNo);
        var gField = new GridField(voBase);
        m_fields.Add(gField);
        //	Field Info Only
        m_fieldsInfoOnly[gField.GetColumnNameAlias()] = field.IsInfoOnly == "Y";
        //
        if (voBase.IsRange)
        {
            //	Java: GridFieldVO voBase_To = createVO(field, true, windowNo); fieldsTo.add(new GridField(voBase_To));
            m_fieldsTo.Add(new GridField(CreateVO(field, isTo: true, windowNo)));
        }
        else
        {
            m_fieldsTo.Add(null);
        }
    }

    /// <summary>
    /// Builds the field VO of a browse field (Java <c>SmallViewController.createVO(MBrowseField, boolean, int)</c>).
    /// </summary>
    /// <param name="field">the browse field.</param>
    /// <param name="isTo">whether the "To" half of a range is built.</param>
    /// <param name="windowNo">the window number used for the context.</param>
    /// <returns>the field VO.</returns>
    /// <remarks>
    /// Java builds the VO from scratch; the port starts from <see cref="MBrowseField.createGridFieldVO(MBrowseField,int)"/>, which
    /// already resolves <c>AD_Column_ID</c>/<c>AD_Table_ID</c>/<c>ColumnSQL</c> from the view column, and then applies the values
    /// Java's own method sets: the alias with the <c>_To</c> suffix, displayed/read-only/updateable, always-updateable, the range
    /// default values, field/display length (MAXDISPLAY_LENGTH when unset), <c>IsColumnSQLReference</c> and the translated "To"
    /// header.
    /// </remarks>
    private GridFieldVO CreateVO(MBrowseField field, bool isTo, int windowNo)
    {
        var viewColumn = field.getAD_View_Column();
        var uniqueName = (viewColumn.ColumnName ?? string.Empty) + (isTo ? "_To" : string.Empty);
        var valueObject = MBrowseField.createGridFieldVO(field, windowNo).GetVO();

        valueObject.isProcess = true;
        valueObject.IsDisplayed = true;
        valueObject.IsReadOnly = false;
        valueObject.IsUpdateable = true;
        valueObject.IsAlwaysUpdateable = true;
        valueObject.WindowNo = windowNo;
        //	FR [ 344 ]
        valueObject.ColumnSQL = viewColumn.ColumnSQL ?? string.Empty;
        //	Set unique alias
        valueObject.ColumnNameAlias = uniqueName;
        valueObject.DefaultValue = (isTo ? field.DefaultValue2 : field.DefaultValue) ?? string.Empty;
        valueObject.DefaultValue2 = field.DefaultValue2 ?? string.Empty;
        if (field.FieldLength == 0)
        {
            field.FieldLength = MAXDISPLAY_LENGTH;
        }

        valueObject.FieldLength = field.FieldLength;
        valueObject.DisplayLength = field.FieldLength;
        //	FR [ 349 ]
        valueObject.IsRange = field.IsRange == "Y";
        valueObject.Description = field.GetDescription() ?? string.Empty;
        valueObject.Help = field.GetHelp() ?? string.Empty;
        valueObject.Header = isTo ? Msg.GetMsg(Env.GetCtx(), "To") : field.GetName() ?? string.Empty;
        valueObject.IsColumnSQLReference = true;
        valueObject.InitFinish();
        return valueObject;
    }
    /// <summary>Creates the model field(s) of a process parameter (Java <c>createField(MProcessPara,int)</c>).</summary>
    /// <param name="processParameter">the process parameter.</param>
    /// <param name="windowNo">the window number.</param>
    protected void CreateField(MProcessPara processParameter, int windowNo)
    {
        var voF = GridFieldVO.CreateParameter(Env.GetCtx(), windowNo, processParameter);
        var field = new GridField(voF);
        m_fields.Add(field);

        if (voF.IsRange)
        {
            var voF2 = GridFieldVO.CreateParameter(voF);
            //	BR [ 298 ]
            voF2.DefaultValue = voF2.DefaultValue2;
            voF2.ColumnName = voF2.ColumnName + "_To";
            m_fieldsTo.Add(new GridField(voF2));
        }
        else
        {
            m_fieldsTo.Add(null);
        }
    }

    /// <summary>
    /// Swing editor listener: an editor fires a vetoable change when the user changes the value; the controller applies it
    /// to the field or vetoes it (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        Log.Fine(evt.PropertyName + "=" + evt.NewValue + " (" + evt.OldValue + ")");

        //	Which GridField needs to know about this change?
        if (evt.Source is not CEditor source)
        {
            return;
        }

        var changedField = source.GetField();
        if (changedField is null)
        {
            return;
        }

        //	Deal with new null values: some editors return "" instead of null.
        if ((evt.NewValue is null || evt.NewValue.ToString()?.Length == 0)
            && evt.OldValue is not null && evt.OldValue.ToString()?.Length > 0)
        {
            //	#283 Set value to null - veto if the field is mandatory.
            if (!changedField.GetVO().IsMandatory)
            {
                changedField.SetValue(null, false);		//	-> PropertyChanged -> dynamicDisplay
            }
            else
            {
                throw new PropertyVetoException("FillMandatory", evt);
            }
        }
        else
        {
            //	The new value is not null or empty: save it only when it differs from the old value.
            if (evt.NewValue is not null && !evt.NewValue.Equals(evt.OldValue))
            {
                changedField.SetValue(evt.NewValue, false);
            }
        }
    }

    /// <summary>
    /// Sets the field default values again where the context or another field changed, and applies visibility, read/write
    /// state and the mandatory/error background (Java <c>dynamicDisplay</c>).
    /// </summary>
    protected virtual void DynamicDisplay()
    {
        for (var index = 0; index < m_fields.Count; index++)
        {
            var field = GetField(index);
            if (field is null)
            {
                continue;
            }

            if (!field.IsDisplayed(true))
            {
                SetComponentVisibility(index, false, field.IsRange());
                continue;
            }

            SetComponentVisibility(index, true, field.IsRange());
            var rw = field.IsEditablePara(true);
            SetEditorRw(index, rw);
            var valueSet = false;
            var value = field.GetValue();

            //	If the field is null, test the defaults again; also when initialising or read-only.
            if (value is null || value.ToString()?.Length == 0 || !m_IsLoaded || !rw)
            {
                var defaultValue = field.GetDefault();
                if (defaultValue is not null
                    && (field.GetOldValue() is null || !defaultValue.Equals(field.GetOldValue())
                        || DisplayType.IsNumeric(field.GetVO().displayType))
                    && (value is null || !value.Equals(defaultValue)))
                {
                    //	Setting the value fires the property change events that re-enter this method.
                    field.SetValue(defaultValue, false);
                    valueSet = true;

                    //	Check for valid values, mandatory (similar to GridController).
                    var noValue = field.GetValue() is null || field.GetValue()?.ToString()?.Length == 0;
                    var manMissing = noValue && field.IsEditable(true) && field.IsMandatory(true);
                    var editor = GetEditor(index);
                    editor?.SetBackground(manMissing || field.IsError());
                }

                if (field.IsRange() && GetFieldTo(index) is { } fieldTo)
                {
                    rw = fieldTo.IsEditablePara(true);
                    SetEditorToRw(index, rw);
                    var valueTo = fieldTo.GetValue();
                    if (valueTo is null
                        || valueTo.ToString()?.Length == 0
                        || !m_IsLoaded
                        || (!rw && (DisplayType.IsNumeric(fieldTo.GetVO().displayType)
                            || DisplayType.IsDate(fieldTo.GetVO().displayType))))
                    {
                        var defaultValueTo = fieldTo.GetDefault();
                        if (defaultValueTo is not null
                            && (fieldTo.GetOldValue() is null || !defaultValueTo.Equals(fieldTo.GetOldValue())
                                || DisplayType.IsNumeric(fieldTo.GetVO().displayType))
                            && (valueTo is null || !valueTo.Equals(defaultValueTo)))
                        {
                            fieldTo.SetValue(defaultValueTo, false);
                            valueSet = true;
                            var noValueTo = fieldTo.GetValue() is null
                                || fieldTo.GetValue()?.ToString()?.Length == 0;
                            var manMissingTo = noValueTo && fieldTo.IsEditable(true) && fieldTo.IsMandatory(true);
                            GetEditorTo(index)?.SetBackground(manMissingTo || fieldTo.IsError());
                        }
                    }
                }

                if (valueSet)
                {
                    break;
                }
            }
        }
    }

    /// <summary>Handles a field change: process the dependencies and re-evaluate the display (Java <c>fieldChange</c>).</summary>
    /// <param name="field">the changed field.</param>
    /// <param name="propertyName">the property name.</param>
    private void FieldChange(GridField? field, string propertyName)
    {
        if (field is not null)
        {
            ProcessDependencies(field);
        }

        ProcessNewValue(propertyName);
    }

    /// <summary>Evaluates the dependent fields of a changed field (Java <c>processDependencies</c>).</summary>
    /// <param name="changedField">the changed field.</param>
    private void ProcessDependencies(GridField changedField)
    {
        //	Written fully qualified: in the Adempiere.Controller namespace the simple name Util would bind to the
        //	Adempiere.Util namespace (the same substitution RecordInfoController documents).
        var columnName = Compiere.Util.Util.IsEmpty(changedField.GetColumnNameAlias())
            ? changedField.GetColumnName()
            : changedField.GetColumnNameAlias();

        foreach (var field in m_fields)
        {
            if (field is null || ReferenceEquals(field, changedField))
            {
                continue;
            }

            VerifyChangedField(field, columnName);
        }

        foreach (var field in m_fieldsTo)
        {
            if (field is null || ReferenceEquals(field, changedField))
            {
                continue;
            }

            VerifyChangedField(field, columnName);
        }
    }

    /// <summary>Updates a dependent field whose lookup is parameterised by the changed column (Java <c>verifyChangedField</c>).</summary>
    /// <param name="field">the dependent field.</param>
    /// <param name="columnName">the changed column name.</param>
    private void VerifyChangedField(GridField field, string columnName)
    {
        var list = field.GetDependentOn();
        if (!list.Contains(columnName))
        {
            return;
        }

        var value = field.GetValue();
        if (field.GetLookup() is MLookup mLookup)
        {
            //	If the lookup is dynamic (i.e. contains this columnName as a variable).
            if (mLookup.GetValidation().Contains("@" + columnName + "@", StringComparison.Ordinal))
            {
                Log.Fine(columnName + " changed - " + field.GetColumnName() + " set to null");
                _ = mLookup.Refresh();
            }

            if (mLookup.ContainsKey(value))
            {
                mLookup.SetSelectedItem(mLookup.Get(value));
            }
            else
            {
                field.SetValue(field.GetDefault(), false);
            }
        }
    }

    /// <summary>Validates every field for its value and mandatory state (Java <c>validateFields</c>).</summary>
    /// <returns>the comma-separated headers of the invalid fields, or <see langword="null"/>.</returns>
    public string? ValidateFields()
    {
        Log.Config("");

        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < m_fields.Count; i++)
        {
            var field = m_fields[i];

            //	FR [ 566 ] Only information.
            if (field is null || field.IsInfoOnly() || !field.IsDisplayed(true))
            {
                continue;
            }

            //	validateValue tests the mandatory values and the lookup selection.
            if (!field.ValidateValue())
            {
                if (sb.Length > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(field.GetHeader());
                m_editors[i]?.SetBackground(field.IsError());
            }

            //	Check for range.
            var fieldTo = m_fieldsTo[i];
            if (fieldTo is not null && !fieldTo.ValidateValue())
            {
                if (sb.Length > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(fieldTo.GetHeader());
                m_editorsTo[i]?.SetBackground(fieldTo.IsError());
            }
        }

        return sb.Length != 0 ? sb.ToString() : null;
    }

    /// <summary>Convenience alias of <see cref="ValidateFields"/> (Java <c>validateParameters</c>).</summary>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public string? ValidateParameters() => ValidateFields();

    /// <summary>Releases the model and editor lists (Java <c>dispose</c>).</summary>
    public virtual void Dispose()
    {
        if (!IsLoaded())
        {
            return;
        }

        m_fields.Clear();
        m_fieldsTo.Clear();
        m_editors.Clear();
        m_editorsTo.Clear();
        SetLoaded(false);
    }

    /// <summary>Registers a named parameter editor (Java <c>setParameter</c>).</summary>
    /// <param name="name">the column name.</param>
    /// <param name="value">the editor.</param>
    private void SetParameter(string name, object? value)
    {
        if (value is not null && !IsInfoOnly(name))
        {
            m_search![name] = value;
        }
    }

    /// <summary>Returns the search/parameter map (Java <c>getParameters</c>).</summary>
    /// <returns>the name→editor map.</returns>
    public Dictionary<string, object?> GetParameters()
        => m_search ?? new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Whether a column is information only (Java <c>isInfoOnly</c>).</summary>
    /// <param name="columnName">the column name.</param>
    /// <returns>the flag.</returns>
    public bool IsInfoOnly(string columnName)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return false;
        }

        return m_fieldsInfoOnly.TryGetValue(columnName, out var isInfoOnly) && isInfoOnly;
    }

    /// <summary>Sets the read/write state of an editor (Java <c>setEditor_RW</c>).</summary>
    /// <param name="index">the index.</param>
    /// <param name="readWrite">the state.</param>
    private void SetEditorRw(int index, bool readWrite) => GetEditor(index)?.SetReadWrite(readWrite);

    /// <summary>Sets the read/write state of a "To" editor (Java <c>setEditorTo_RW</c>).</summary>
    /// <param name="index">the index.</param>
    /// <param name="readWrite">the state.</param>
    private void SetEditorToRw(int index, bool readWrite) => GetEditorTo(index)?.SetReadWrite(readWrite);

    /// <summary>Applies a value change to the display (Java <c>processNewValue</c>).</summary>
    /// <param name="name">the property name.</param>
    private void ProcessNewValue(string name)
    {
        _ = name;
        DynamicDisplay();
    }

    /// <summary>Whether the controller is fully initialised (Java <c>isLoaded</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsLoaded() => m_IsLoaded;

    /// <summary>Sets the initialised flag (Java <c>setLoaded</c>).</summary>
    /// <param name="loaded">the flag.</param>
    protected void SetLoaded(bool loaded) => m_IsLoaded = loaded;

    /// <summary>Handles a property change raised by a field (Java <c>propertyChange</c>).</summary>
    /// <param name="sender">the field.</param>
    /// <param name="evt">the event.</param>
    public void PropertyChange(object? sender, PropertyChangeEvent evt)
    {
        if (evt.Source is not GridField changedField)
        {
            return;
        }

        FieldChange(changedField, evt.PropertyName);
    }

    /// <summary>Handles a ZK value change (Java <c>valueChange</c>); ported for API completeness.</summary>
    /// <param name="evt">the event.</param>
    public void ValueChange(ValueChangeEvent evt)
    {
        if (evt.Source is not CEditor source || source.GetField() is not { } changedField)
        {
            return;
        }

        if ((evt.NewValue is null || evt.NewValue.ToString()?.Length == 0)
            && evt.OldValue is not null && evt.OldValue.ToString()?.Length > 0)
        {
            if (!changedField.GetVO().IsMandatory)
            {
                changedField.SetValue(null, false);
            }
            else
            {
                throw new AdempiereException("FillMandatory");
            }
        }
        else if (evt.NewValue is not null && !evt.NewValue.Equals(evt.OldValue))
        {
            changedField.SetValue(evt.NewValue, false);
        }
    }

    /// <summary>Refreshes the context and the field values (Java <c>refreshContext</c>).</summary>
    public void RefreshContext() => DynamicDisplay();

    /// <summary>Restores the values of all fields from the context (Java <c>restoreContext</c>).</summary>
    public void RestoreContext()
    {
        for (var i = 0; i < m_fields.Count; i++)
        {
            m_fields[i]?.RestoreValue();
            m_fieldsTo[i]?.RestoreValue();
        }
    }

    /// <summary>Returns the displayed text of an editor (Java <c>getDisplay</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the text.</returns>
    protected string? GetDisplay(int index) => GetEditor(index)?.GetDisplay();

    /// <summary>Returns the displayed text of a "To" editor (Java <c>getDisplay_To</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the text.</returns>
    protected string? GetDisplayTo(int index) => GetEditorTo(index)?.GetDisplay();

    /// <summary>Returns the value of a field (Java <c>getValue</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the value.</returns>
    protected object? GetValue(int index) => GetField(index).GetValue();

    /// <summary>Returns the value of a "To" field (Java <c>getValue_To</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the value.</returns>
    protected object? GetValueTo(int index) => GetFieldTo(index)?.GetValue();

    /// <summary>Sets a field value from an editor (Java <c>setValue</c>).</summary>
    /// <param name="index">the index.</param>
    /// <param name="value">the value.</param>
    protected void SetValue(int index, object? value) => GetField(index).SetValue(value, false);

    /// <summary>Sets a "To" field value from an editor (Java <c>setValue_To</c>).</summary>
    /// <param name="index">the index.</param>
    /// <param name="value">the value.</param>
    protected void SetValueTo(int index, object? value) => GetFieldTo(index)?.SetValue(value, false);
}

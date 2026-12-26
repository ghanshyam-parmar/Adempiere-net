using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WEditor</c> (752 J, first part): the abstract editor base - GridField, read-write flag,
/// the component handle. (WStringEditor is a further stub so the two small editors below compile.)
/// </summary>
public abstract class WEditor : Compiere.Swing.CEditor
{
    /// <summary>Java private static final String[] LISTENER_EVENTS (empty in the base editor).</summary>
    private static readonly string[] LISTENER_EVENTS = [];

    /// <summary>Java protected GridTab gridTab.</summary>
    protected GridTab? gridTab;

    /// <summary>Java protected Label label.</summary>
    protected Component.Label? label;

    /// <summary>Java ArrayList&lt;ValueChangeListener&gt; listeners.</summary>
    protected readonly List<ValueChangeListener> listeners = [];

    /// <summary>Java String strLabel.</summary>
    protected string? strLabel;

    /// <summary>Java private String description.</summary>
    public string? description { get; private set; }

    /// <summary>Java private boolean readOnly.</summary>
    public bool readOnly { get; private set; }

    /// <summary>Java private boolean updateable.</summary>
    public bool updateable { get; private set; }

    /// <summary>Java private String columnName.</summary>
    private string? columnName;

    /// <summary>Java protected boolean hasFocus.</summary>
    protected bool hasFocus;

    /// <summary>Java protected int rowIndex = -1.</summary>
    protected int rowIndex = -1;

    /// <summary>Java private IADTabPanel tabPanel.</summary>
    private object? tabPanel;

    /// <summary>Java private Object m_oldValue.</summary>
    private object? m_oldValue;

    /// <summary>Java STYLE_ZOOMABLE_LABEL.</summary>
    private const string STYLE_ZOOMABLE_LABEL = "cursor: pointer; text-decoration: underline !important;";

    /// <summary>Java STYLE_NORMAL_LABEL.</summary>
    private const string STYLE_NORMAL_LABEL = "color:black;";

    /// <summary>Java STYLE_EMPTY_MANDATORY_LABEL.</summary>
    private const string STYLE_EMPTY_MANDATORY_LABEL = "color: red !important;";

    /// <summary>The grid field (Java getGridField).</summary>
    public GridField? gridField { get; }

    /// <summary>Java ctor.</summary>
    protected WEditor(GridField? gridField) => this.gridField = gridField;

    /// <summary>Java <c>WEditor(Component comp, String columnName, String label, String description, boolean mandatory,
    /// boolean readonly, boolean updateable)</c>: constructor for use if a grid field is unavailable.</summary>
    protected WEditor(object? comp, string? columnName, string? label, string? description, bool mandatory, bool readOnly,
        bool updateable)
    {
        if (comp is null)
        {
            throw new ArgumentException("Component cannot be null");
        }

        setComponent(comp);
        this.readOnly = readOnly;
        this.description = description;
        this.updateable = updateable;
        strLabel = label;
        setColumnName(columnName);
        setMandatory(mandatory);
        //	Java WEditor.init(): the label component is created from strLabel and the read-write state follows
        //	readonly/updateable. (The grid-field constructors keep their historical port behaviour.)
        this.label = new Component.Label(strLabel);
        setReadWrite(!(readOnly || !updateable));
    }

    /// <summary>Java <c>setComponent(Component comp)</c>.</summary>
    protected void setComponent(object? comp) => m_component = comp;

    /// <summary>Java protected Component component (stored by setComponent).</summary>
    protected object? m_component { get; set; }

    /// <summary>Java <c>getGridField()</c>.</summary>
    public virtual GridField? getGridField() => gridField;

    /// <summary>Visible state (Java isVisible/setVisible; the ZK label follows the component).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Java <c>setVisible(boolean)</c>.</summary>
    public virtual void setVisible(bool visible) => Visible = visible;

    /// <summary>Java <c>isReadWrite()</c>.</summary>
    public virtual bool isReadWrite() => true;

    /// <summary>The mandatory flag (Java mandatory).</summary>
    private bool editorMandatory;

    /// <summary>Java <c>isMandatory()</c>.</summary>
    public virtual bool isMandatory() => editorMandatory;

    /// <summary>Java <c>setMandatory(boolean)</c>.</summary>
    public virtual void setMandatory(bool mandatory) => editorMandatory = mandatory;

    /// <summary>Java <c>fillHorizontal()</c>: stretch the component to fill the grid cell (ZK only).</summary>
    public virtual void fillHorizontal()
    {
    }

    /// <summary>Java <c>getPopupMenu()</c>: the editor context menu (null in the base).</summary>
    public virtual WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>dynamicDisplay()</c>: reload the component's display (no-op in the base).</summary>
    /// <summary>Java <c>onEvent(Event event)</c> (abstract-like in the ZK editors).</summary>
    public virtual void onEvent(object? eventArg)
    {
    }

    public virtual void dynamicDisplay()
    {
    }

    /// <summary>Java <c>getValue()</c> (abstract in Java; overridden by every concrete editor).</summary>
    public virtual object? getValue() => null;

    /// <summary>Java <c>setValue(Object)</c> (abstract in Java; overridden by every concrete editor).</summary>
    public virtual void setValue(object? value)
    {
    }

    /// <summary>Java <c>getDisplay()</c> (abstract in Java; overridden by every concrete editor).</summary>
    public virtual string getDisplay() => string.Empty;

    /// <summary>Java <c>getComponent()</c>: the ZK component of the editor (abstract in Java).</summary>
    public virtual object? getComponent() => null;

    /// <summary>Java <c>setReadWrite(boolean)</c> (abstract in Java; overridden by every concrete editor).</summary>
    public virtual void setReadWrite(bool readWrite)
    {
    }

    /// <summary>Java <c>setADTabPanel(IADTabPanel)</c>.</summary>
    public void setADTabPanel(object? panel) => tabPanel = panel;

    /// <summary>Java <c>getADTabPanel()</c>.</summary>
    public object? getADTabPanel() => tabPanel;

    /// <summary>Java <c>getDescription()</c>.</summary>
    public string? getDescription() => description;

    /// <summary>Java <c>getField()</c> (Swing compatibility).</summary>
    public GridField? getField() => gridField;

    /// <summary>Java <c>getColumnName()</c>.</summary>
    public string? getColumnName() => columnName;

    /// <summary>Java <c>cleanColumnName(String)</c>: removes the table qualifier ("TABLE.COLUMN" -> "COLUMN").</summary>
    protected string cleanColumnName(string originalColumnName)
        => System.Text.RegularExpressions.Regex.Replace(originalColumnName, @".*\.", string.Empty);

    /// <summary>Java <c>setColumnName(String)</c>.</summary>
    protected void setColumnName(string? columnName) => this.columnName = cleanColumnName(columnName ?? string.Empty);

    /// <summary>Java <c>repaintComponent()</c>.</summary>
    public void repaintComponent() => repaintComponent(false);

    /// <summary>Java <c>repaintComponent(boolean isRow)</c>: applies the mandatory label style (the ZK sclass work is
    /// represented by the label style only).</summary>
    public void repaintComponent(bool isRow)
    {
        if (gridField != null)
        {
            if (isMandatoryStyle())
            {
                setMandatoryStyle();
            }
        }
    }

    /// <summary>Java <c>setGridTab(GridTab)</c>.</summary>
    public void setGridTab(GridTab? gridTab) => this.gridTab = gridTab;

    /// <summary>Java <c>propertyChange(PropertyChangeEvent)</c>: sets the value when the property is GridField.PROPERTY,
    /// then repaints.</summary>
    public virtual void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args
            && args.PropertyName == "Value")
        {
            //	the port's PropertyChanged carries no new value; the GridField.PROPERTY path is a no-op here
        }

        repaintComponent();
    }

    /// <summary>Java <c>addValueChangeListener(ValueChangeListener)</c>.</summary>
    public void addValueChangeListener(ValueChangeListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        if (!listeners.Contains(listener))
        {
            listeners.Add(listener);
        }
    }

    /// <summary>Java <c>addValueChangeListener(ValueChangeListener)</c> with the <c>org.adempiere.exceptions</c>
    /// listener used by the controller contracts (documented adaptation: the port's editor listeners use the webui
    /// event types, so the listener is wrapped into an adapter that converts the event).</summary>
    public void addValueChangeListener(Adempiere.Exceptions.ValueChangeListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        addValueChangeListener(new ExceptionValueChangeListenerAdapter(listener));
    }

    /// <summary>Java <c>removeValuechangeListener(ValueChangeListener)</c>.</summary>
    public bool removeValuechangeListener(ValueChangeListener listener) => listeners.Remove(listener);

    /// <summary>Java <c>fireValueChange(ValueChangeEvent)</c>: notifies a snapshot of the listeners.</summary>
    protected void fireValueChange(ValueChangeEvent evt)
    {
        var snapshot = listeners.ToArray();
        foreach (var listener in snapshot)
        {
            listener.valueChange(evt);
        }
    }

    /// <summary>Java <c>getLabel()</c>.</summary>
    public Component.Label? getLabel() => label;

    /// <summary>Java <c>setLabel(String)</c>: sets the label text.</summary>
    public void setLabel(string? labelStr)
    {
        strLabel = labelStr;
        if (label is not null)
        {
            label.setValue(labelStr);
        }
    }

    /// <summary>Java <c>setBackground(boolean error)</c> - no-op.</summary>
    public void setBackground(bool error)
    {
    }

    /// <summary>Java <c>toString()</c>: class name [columnName=value].</summary>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder(30);
        sb.Append(GetType().Name);
        sb.Append('[').Append(getColumnName());
        sb.Append('=');
        sb.Append(getValue()).Append(']');
        return sb.ToString();
    }

    /// <summary>Java <c>getDisplayTextForGridView(Object value)</c>: sets the value, reads the display and maps "&lt;0&gt;"
    /// to an empty string.</summary>
    public virtual string getDisplayTextForGridView(object? value)
    {
        setValue(value);
        var s = getDisplay();
        if ("<0>".Equals(s))
        {
            s = string.Empty;
        }

        return s;
    }

    /// <summary>Java <c>getEvents()</c> (the base editor has no events).</summary>
    public virtual string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>setMandatoryLabels()</c>: marks the label mandatory when the value is null or empty.</summary>
    public void setMandatoryLabels()
    {
        object? value = getValue();
        if (this is WAccountEditor && value is int accountValue && accountValue == 0)
        {
            value = null;
        }

        if (getLabel() is not null)
        {
            var mandatoryLabel = isMandatory() && !readOnly && (gridField?.IsEditable(true) ?? false)
                && (value is null || value.ToString()!.Length == 0);
            markMandatory(mandatoryLabel);
        }
    }

    /// <summary>Java <c>markMandatory(boolean)</c>.</summary>
    private void markMandatory(bool mandatory)
    {
        getLabel()?.setStyle((isZoomable() ? STYLE_ZOOMABLE_LABEL : string.Empty)
            + (mandatory ? STYLE_EMPTY_MANDATORY_LABEL : STYLE_NORMAL_LABEL));
    }

    /// <summary>Java <c>set_oldValue()</c>: stores the current value for the change comparison.</summary>
    public virtual void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public virtual object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>: true when the current value differs from the stored old value.</summary>
    public virtual bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Java <c>isHasFocus()</c>.</summary>
    public bool isHasFocus() => hasFocus;

    /// <summary>Java <c>setHasFocus(boolean)</c>.</summary>
    public void setHasFocus(bool b) => hasFocus = b;

    /// <summary>Java <c>setMandatoryStyle()</c>.</summary>
    public void setMandatoryStyle()
    {
        var l = getLabel();
        if (l is not null)
        {
            l.setStyle((l.getStyle() ?? string.Empty) + STYLE_EMPTY_MANDATORY_LABEL);
        }
    }

    /// <summary>Java <c>updateLabelStyle()</c>.</summary>
    public void updateLabelStyle()
    {
        var l = getLabel();
        if (l is not null)
        {
            var style = (isZoomable() ? STYLE_ZOOMABLE_LABEL : string.Empty)
                + (isMandatoryStyle() ? STYLE_EMPTY_MANDATORY_LABEL : STYLE_NORMAL_LABEL);
            l.setStyle(style);
        }
    }

    /// <summary>Java <c>isMandatoryStyle()</c>: mandatory, writable, editable and empty.</summary>
    public bool isMandatoryStyle()
        => isMandatory() && !readOnly && (gridField?.IsEditable(true) ?? false) && isNullOrEmpty();

    /// <summary>Java <c>isNullOrEmpty()</c>.</summary>
    public bool isNullOrEmpty()
    {
        var value = getValue();
        return value is null || value.ToString()!.Trim().Length == 0;
    }

    /// <summary>Java <c>isZoomable()</c>: the popup menu has zoom enabled and the editor implements IZoomableEditor.</summary>
    public bool isZoomable()
    {
        var menu = getPopupMenu();
        return menu is not null && menu.isZoomEnabled() && this is IZoomableEditor;
    }

    /// <summary>Java <c>getRowIndex()</c>.</summary>
    public int getRowIndex() => rowIndex;

    /// <summary>Java <c>setRowIndex(int)</c>.</summary>
    public void setRowIndex(int rowIndex) => this.rowIndex = rowIndex;

    /// <summary>Java <c>addVetoableChangeListener(VetoableChangeListener)</c> - not used in ZK.</summary>
    public void addVetoableChangeListener(object? listener)
    {
    }

    /// <summary>Adapts the <c>org.adempiere.exceptions.ValueChangeListener</c> of the controller contracts to the
    /// webui <see cref="ValueChangeListener"/> the ported editors fire.</summary>
    private sealed class ExceptionValueChangeListenerAdapter : ValueChangeListener
    {
        private readonly Adempiere.Exceptions.ValueChangeListener listener;

        public ExceptionValueChangeListenerAdapter(Adempiere.Exceptions.ValueChangeListener listener)
            => this.listener = listener;

        public void valueChange(ValueChangeEvent evt)
            => listener.ValueChange(new Adempiere.Exceptions.ValueChangeEvent(evt.getSource(), evt.getPropertyName(),
                evt.getOldValue(), evt.getNewValue()));
    }

    //	--- Compiere.Swing.CEditor: Java WEditor implements CEditor through its get/set methods below. ---

    /// <inheritdoc />
    void Compiere.Swing.CEditor.SetReadWrite(bool readWrite) => setReadWrite(readWrite);

    /// <inheritdoc />
    bool Compiere.Swing.CEditor.IsReadWrite() => isReadWrite();

    /// <inheritdoc />
    void Compiere.Swing.CEditor.SetMandatory(bool mandatory) => setMandatory(mandatory);

    /// <inheritdoc />
    bool Compiere.Swing.CEditor.IsMandatory() => isMandatory();

    /// <inheritdoc />
    void Compiere.Swing.CEditor.SetBackground(bool error) => setBackground(error);

    /// <inheritdoc />
    void Compiere.Swing.CEditor.SetValue(object? value) => setValue(value);

    /// <inheritdoc />
    object? Compiere.Swing.CEditor.GetValue() => getValue();

    /// <inheritdoc />
    string Compiere.Swing.CEditor.GetDisplay() => getDisplay();

    /// <inheritdoc />
    void Compiere.Swing.CEditor.AddVetoableChangeListener(Compiere.Util.IVetoableChangeListener listener)
        => addVetoableChangeListener(listener);

    /// <inheritdoc />
    void Compiere.Swing.CEditor.AddValueChangeListener(Adempiere.Exceptions.ValueChangeListener listener)
        => addValueChangeListener(listener);

    /// <inheritdoc />
    GridField? Compiere.Swing.CEditor.GetField() => getField();

    /// <inheritdoc />
    void Compiere.Swing.CEditor.PropertyChange(Compiere.Util.PropertyChangeEvent evt) => propertyChange(evt);
}

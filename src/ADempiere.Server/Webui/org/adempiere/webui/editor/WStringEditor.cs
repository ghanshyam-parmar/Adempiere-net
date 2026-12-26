using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WStringEditor</c> (273 J): the string editor over a
/// <see cref="Component.StringBox"/> (text box).</summary>
public class WStringEditor : WEditor
{
    private const string EDITOR_EVENT = "EDITOR";

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onChange", "onOK"];

    /// <summary>The string box (Java component: new StringBox()).</summary>
    private readonly Component.StringBox box;

    /// <summary>Java oldValue.</summary>
    private string? oldValue;

    /// <summary>Java tableEditor.</summary>
    private bool tableEditor;

    /// <summary>Java <c>WStringEditor()</c>.</summary>
    public WStringEditor() : base(null)
    {
        box = new Component.StringBox();
    }

    /// <summary>Java <c>WStringEditor(GridField)</c>.</summary>
    public WStringEditor(GridField? GridField) : base(GridField)
    {
        box = new Component.StringBox();
        init(GridField?.GetObscureType());
    }

    /// <summary>Java <c>WStringEditor(GridField, boolean tableEditor)</c>.</summary>
    public WStringEditor(GridField? GridField, bool tableEditor) : base(GridField)
    {
        box = new Component.StringBox();
        this.tableEditor = tableEditor;
        init(GridField?.GetObscureType());
    }

    /// <summary>Java <c>WStringEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable, int displayLength, int maxLength, MLookup lookup, String editor)</c>: a string editor for a form field without a GridField.</summary>
    public WStringEditor(string? columnName, bool mandatory, bool readOnly, bool updateable, int displayLength,
        int maxLength, object? lookup, object? editor) : base(null)
    {
        box = new Component.StringBox();
        setColumnName(columnName);
        setMandatory(mandatory);
        getComponent()?.setCols(displayLength > 0 ? displayLength : 10);
        getComponent()?.setMaxlength(maxLength);
        setReadWrite(!readOnly && updateable);
    }

    /// <summary>Password type (Java setTypePassword).</summary>
    public bool TypePassword { get; private set; }

    /// <summary>Readonly (Java getComponent().setReadonly).</summary>
    public bool Readonly { get; private set; }

    /// <summary>Java <c>getComponent()</c>: the inner textbox of the StringBox.</summary>
    public override Component.Textbox? getComponent() => box?.getTextBox();

    /// <summary>Java <c>init(String obscureType)</c>: column count/multiline rows from the grid field display type,
    /// the popup menu and the obscure type.</summary>
    private void init(string? obscureType)
    {
        if (gridField != null)
        {
            var displayLength = gridField.GetDisplayLength();
            if (displayLength <= 0 || displayLength > 35)
            {
                displayLength = 35;
            }

            getComponent()?.setCols(displayLength);
            var displayType = gridField.GetDisplayType();
            if (displayType == DisplayType.Text)
            {
                getComponent()?.setMultiline(true);
                getComponent()?.setRows(3);
            }
            else if (displayType == DisplayType.TextLong)
            {
                getComponent()?.setMultiline(true);
                getComponent()?.setRows(5);
            }
            else if (displayType == DisplayType.Memo)
            {
                getComponent()?.setMultiline(true);
                getComponent()?.setRows(8);
            }

            popupMenu = new WEditorPopupMenu(false, false, true);
            if (!(getComponent()?.isReadonly() ?? false))
            {
                //	Java adds the "Editor" menu item here (the WTextEditorDialog is not ported)
            }

            if (gridField.GetGridTab() != null && popupMenu != null)
            {
                //	Java: WRecordInfo.addMenu(popupMenu) - the popup menu entries are not modelled
            }

            getComponent()?.setObscureType(obscureType);
        }
    }

    /// <summary>Java popupMenu (WEditorPopupMenu).</summary>
    private WEditorPopupMenu? popupMenu;

    /// <summary>Java <c>isReadWrite()</c>: !getComponent().isReadonly().</summary>
    public override bool isReadWrite() => !(getComponent()?.isReadonly() ?? false);

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>: setReadonly(!readWrite).</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setReadonly(!readWrite);

    /// <summary>Java <c>onEvent(Event event)</c>: onChange / onOK fire the value change event when the text changed.</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>getDisplay()</c>: the component value.</summary>
    public override string getDisplay() => getComponent()?.getValue() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => getComponent()?.getValue();

    /// <summary>Java <c>setValue(Object value)</c>: the text (empty when null) and stores the old value.</summary>
    public override void setValue(object? value)
    {
        if (value is not null)
        {
            getComponent()?.setValue(value.ToString());
        }
        else
        {
            getComponent()?.setValue(string.Empty);
        }

        oldValue = getComponent()?.getValue();
    }

    /// <summary>Java <c>setTypePassword(boolean password)</c>: password type + removes the popup menu, else text.</summary>
    public void setTypePassword(bool password)
    {
        TypePassword = password;
        if (password)
        {
            getComponent()?.setType("password");
            popupMenu = null;
        }
        else
        {
            getComponent()?.setType("text");
        }
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: preference / editor / change-log actions.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.PREFERENCE_EVENT.Equals(evt.getContextEvent()))
        {
            ValuePreference.start(getGridField(), getValue());
        }
        else if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }

    /// <summary>Java <c>dynamicDisplay()</c>: refreshes the autocomplete list (the port's text box has no autocomplete list).</summary>
    public override void dynamicDisplay()
    {
    }

    /// <summary>Sets the readonly state (Java getComponent().setReadonly).</summary>
    public void setComponentReadonly(bool readOnly)
    {
        Readonly = readOnly;
        getComponent()?.setReadonly(readOnly);
    }
}

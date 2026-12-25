using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WButtonEditor</c> (278 J, partial): the button field editor.</summary>
public class WButtonEditor : WEditor
{
    private object? value;

    /// <summary>The process id (Java getProcess_ID).</summary>
    public int Process_ID { get; set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? Component { get; private set; }

    /// <summary>The values (Java getValues).</summary>
    public Dictionary<string, string> Values { get; } = [];

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java ctor.</summary>
    public WButtonEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Button();
    }

    /// <summary>Java <c>getProcess_ID</c>.</summary>
    public int GetProcess_ID() => Process_ID;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void SetMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Button? GetComponent() => Component;

    /// <summary>Java <c>getValues()</c>.</summary>
    public Dictionary<string, string> GetValues() => Values;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void AddActionListener(org.adempiere.webui.@event.ActionListener actionListener) => ActionListeners.Add(actionListener);

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];
}

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WebEditorFactory</c> (236 J, partial): the editor factory. The Java factory switches on the
/// field display type / reference and builds the matching W*Editor; the port currently returns the generic string editor for every field
/// (documented reduction) until all the W*Editor classes are ported.
/// </summary>
public static class WebEditorFactory
{
    /// <summary>Java <c>getEditor(GridField, boolean tableEditor)</c>.</summary>
    public static WEditor GetEditor(GridField gridField, bool tableEditor) => new WStringEditor(gridField);

    /// <summary>Java <c>getEditor(GridTab, GridField, boolean tableEditor)</c>.</summary>
    public static WEditor GetEditor(GridTab gridTab, GridField gridField, bool tableEditor) => new WStringEditor(gridField);
}

/// <summary>Port of <c>org.adempiere.webui.editor.WEditorPopupMenu</c> (303 J, partial): the editor context-menu event/action constants.</summary>
public class WEditorPopupMenu
{
    /// <summary>EVENT.</summary>
    public const string EVENT_ATTRIBUTE = "EVENT";

    /// <summary>ZOOM.</summary>
    public const string ZOOM_EVENT = "ZOOM";

    /// <summary>REQUERY.</summary>
    public const string REQUERY_EVENT = "REQUERY";

    /// <summary>VALUE_PREFERENCE.</summary>
    public const string PREFERENCE_EVENT = "VALUE_PREFERENCE";

    /// <summary>NEW_RECORD.</summary>
    public const string NEW_EVENT = "NEW_RECORD";

    /// <summary>UPDATE_RECORD.</summary>
    public const string UPDATE_EVENT = "UPDATE_RECORD";

    /// <summary>CHANGE_LOG.</summary>
    public const string CHANGE_LOG_EVENT = "CHANGE_LOG";

    /// <summary>ZOOM action.</summary>
    public const string ACTION_ZOOM = "ZOOM";

    /// <summary>REQUERY action.</summary>
    public const string ACTION_REQUERY = "REQUERY";

    /// <summary>VALUE_PREFERENCE action.</summary>
    public const string ACTION_PREFERENCE = "VALUE_PREFERENCE";

    /// <summary>NEW_RECORD action.</summary>
    public const string ACTION_NEW = "NEW_RECORD";

    /// <summary>UPDATE_RECORD action.</summary>
    public const string ACTION_UPDATE = "UPDATE_RECORD";

    /// <summary>CHANGE_LOG action.</summary>
    public const string ACTION_CHANGE_LOG = "CHANGE_LOG";

    /// <summary>The actions (Java ACTIONS).</summary>
    public static readonly string[] ACTIONS =
    [
        ACTION_ZOOM, ACTION_REQUERY, ACTION_PREFERENCE, ACTION_NEW, ACTION_UPDATE, ACTION_CHANGE_LOG,
    ];

    /// <summary>_TabInfo_PopupMenuDisable.</summary>
    public const string CTX_PopupMenuitemDisable = "_TabInfo_PopupMenuDisable";
}

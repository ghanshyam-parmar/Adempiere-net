using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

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

    /// <summary>Zoom menu enabled (Java zoomEnabled).</summary>
    public bool zoomEnabled { get; private set; }

    /// <summary>Requery menu enabled (Java requeryEnabled).</summary>
    public bool requeryEnabled { get; private set; }

    /// <summary>Preferences menu enabled (Java preferencesEnabled).</summary>
    public bool preferencesEnabled { get; private set; }

    /// <summary>New record menu enabled (Java newEnabled).</summary>
    public bool newEnabled { get; private set; }

    /// <summary>Update record menu enabled (Java updateEnabled).</summary>
    public bool updateEnabled { get; private set; }

    /// <summary>Java <c>WEditorPopupMenu(boolean zoom, boolean requery, boolean preferences)</c>.</summary>
    public WEditorPopupMenu(bool zoom, bool requery, bool preferences) : this(zoom, requery, preferences, false, false)
    {
    }

    /// <summary>Java <c>WEditorPopupMenu(boolean, boolean, boolean, boolean newRecord)</c>.</summary>
    public WEditorPopupMenu(bool zoom, bool requery, bool preferences, bool newRecord) : this(zoom, requery, preferences, newRecord, false)
    {
    }

    /// <summary>Java <c>WEditorPopupMenu(boolean, boolean, boolean, boolean, boolean updateRecord)</c>.</summary>
    public WEditorPopupMenu(bool zoom, bool requery, bool preferences, bool newRecord, bool updateRecord)
    {
        zoomEnabled = zoom;
        requeryEnabled = requery;
        preferencesEnabled = preferences;
        newEnabled = newRecord;
        updateEnabled = updateRecord;
        if (zoomEnabled)
        {
            var menu = new Component.Menuitem();
            menu.setParent(this);
            children.Add(menu);
        }
    }

    /// <summary>The ZK children (Java <c>getChildren()</c>; the port creates one zoom <see cref="Menuitem"/> when zoom is
    /// enabled).</summary>
    private readonly List<object?> children = [];

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => children;

    /// <summary>The component id (Java ZK <c>getId()</c>; the id used as the cells' context).</summary>
    private string? id;

    /// <summary>Java ZK <c>getId()</c>: generates a stable id per popup when none was set.</summary>
    public string? getId() => id ??= "popup_" + Guid.NewGuid().ToString("N");

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? value) => id = value;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => children.Add(child);

    /// <summary>The ZK component attributes (Java <c>getAttribute</c>/<c>setAttribute</c>; cursor ref, &quot;ref&quot;).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>The event listeners by event name (Java ZK <c>addEventListener</c>; the ZK dispatch is not ported).</summary>
    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>.</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }

    /// <summary>Java mapDisabledItems (action -> disabled).</summary>
    private readonly Dictionary<string, bool> mapDisabledItems = [];

    /// <summary>Java menuListeners (ContextMenuListener list).</summary>
    private readonly List<org.adempiere.webui.@event.ContextMenuListener> menuListeners = [];

    /// <summary>Java <c>isZoomEnabled()</c>.</summary>
    public bool isZoomEnabled() => zoomEnabled;

    /// <summary>Java <c>addMenuListener(ContextMenuListener listener)</c>.</summary>
    public void addMenuListener(org.adempiere.webui.@event.ContextMenuListener? listener)
    {
        if (listener is null)
        {
            return;
        }

        if (!menuListeners.Contains(listener))
        {
            menuListeners.Add(listener);
        }
    }

    /// <summary>Java <c>isDisabledDynamical(String name)</c>.</summary>
    public bool isDisabledDynamical(string? name)
        => name is not null && mapDisabledItems.TryGetValue(name, out var disabled) && disabled;

    /// <summary>Java <c>setDisableItemDynamic(String name, boolean disabled)</c>.</summary>
    public void setDisableItemDynamic(string name, bool disabled)
    {
        mapDisabledItems[name] = disabled;
    }

    /// <summary>Java <c>buildDisableItemContext(String action, String columnName)</c>.</summary>
    private static string buildDisableItemContext(string? action, string? columnName)
        => CTX_PopupMenuitemDisable + "|" + action + "|" + columnName;

    /// <summary>Java <c>setDisableItemInContext(int windowNo, int tabNo, String columnName, String action, Boolean value)</c>:
    /// writes the Y/N context value for the popup menu item.</summary>
    public static void setDisableItemInContext(int windowNo, int tabNo, string? columnName, string? action, bool? value)
    {
        var context = buildDisableItemContext(action, columnName);
        var valueStr = value is null ? null : (value.Value ? "Y" : "N");
        Compiere.Util.Env.SetContext(Compiere.Util.Env.GetCtx(), windowNo, tabNo, context, valueStr);
    }

    /// <summary>Java <c>onEvent(Event event)</c>: fires the context menu event to all menu listeners (the ZK Event is not
    /// ported; callers can build a ContextMenuEvent and invoke the listeners).</summary>
    public void onEvent(object? evt)
    {
    }
}

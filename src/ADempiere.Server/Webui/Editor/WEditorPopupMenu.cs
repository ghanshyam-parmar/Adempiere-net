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
    }

    /// <summary>Java <c>isZoomEnabled()</c>.</summary>
    public bool isZoomEnabled() => zoomEnabled;
}

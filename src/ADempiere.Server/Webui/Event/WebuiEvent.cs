namespace Adempiere.Server.Webui.Event;

/// <summary>
/// Port of org.adempiere.webui.event (15 Java files): the webui event/listener pairs.
/// </summary>
/// <remarks>
/// <para>Java's ZK event base (<c>org.zkoss.zk.ui.event.Event</c>, <c>org.zkoss.zul.event.ListDataEvent</c>) has no .NET counterpart; the port
/// carries the two minimal bases below (<see cref="ZkEvent"/>, <see cref="ZkListDataEvent"/>) with the same accessors the Java events use
/// (getName/getTarget/getData). The rest of the classes keep the Java names, fields and method names.</para>
/// </remarks>
public class ZkEvent
{
    /// <summary>Java <c>Event.getName()</c>.</summary>
    public string? Name { get; }

    /// <summary>Java <c>Event.getTarget()</c>.</summary>
    public object? Target { get; }

    /// <summary>Java <c>Event.getData()</c>.</summary>
    public object? Data { get; }

    /// <summary>Java <c>Event(String, Component, Object)</c>.</summary>
    /// <param name="name">the event name.</param>
    /// <param name="target">the target.</param>
    /// <param name="data">the data.</param>
    public ZkEvent(string? name, object? target, object? data)
    {
        Name = name;
        Target = target;
        Data = data;
    }
}

/// <summary>Minimal substitute for <c>org.zkoss.zul.event.ListDataEvent</c> (type constants + constructor data).</summary>
public class ZkListDataEvent
{
    /// <summary>CONTENTS_CHANGED.</summary>
    public const int CONTENTS_CHANGED = 0;

    /// <summary>INTERVAL_ADDED.</summary>
    public const int INTERVAL_ADDED = 1;

    /// <summary>INTERVAL_REMOVED.</summary>
    public const int INTERVAL_REMOVED = 2;

    /// <summary>The event type.</summary>
    public int Type { get; }

    /// <summary>Java <c>ListDataEvent(Object source, int type, int index0, int index1)</c>.</summary>
    protected ZkListDataEvent(int type)
    {
        Type = type;
    }
}

/// <summary>Port of <c>ActionEvent</c> (80 J).</summary>
public class ActionEvent
{
    /// <summary>The event source.</summary>
    protected object? source;

    private readonly string? propertyName;
    private readonly string? eventName;

    /// <summary>Creates the event.</summary>
    public ActionEvent(object? source, string? propertyName, string? eventName)
    {
        this.source = source;
        this.propertyName = propertyName;
        this.eventName = eventName;
    }

    /// <summary>The property name.</summary>
    public string? GetPropertyName() => propertyName;

    /// <summary>The source.</summary>
    public object? GetSource() => source;

    /// <summary>The event name.</summary>
    public string? GetEventName() => eventName;
}

/// <summary>Port of <c>ActionListener</c> (30 J).</summary>
public interface ActionListener
{
    /// <summary>Handles the event (Java <c>actionPerformed</c>).</summary>
    void ActionPerformed(ActionEvent e);
}

/// <summary>Port of <c>ContextMenuEvent</c> (39 J).</summary>
public class ContextMenuEvent
{
    private readonly string contextEvent;

    /// <summary>Creates the event.</summary>
    public ContextMenuEvent(string contextEvent) => this.contextEvent = contextEvent;

    /// <summary>The context event name.</summary>
    public string GetContextEvent() => contextEvent;
}

/// <summary>Port of <c>ContextMenuListener</c> (29 J).</summary>
public interface ContextMenuListener
{
    /// <summary>Handles the menu event (Java <c>onMenu</c>).</summary>
    void OnMenu(ContextMenuEvent evt);
}

/// <summary>Port of <c>DrillEvent</c> (33 J; extends ZK Event).</summary>
public class DrillEvent : ZkEvent
{
    /// <summary>onDrillDown.</summary>
    public const string ON_DRILL_DOWN = "onDrillDown";

    /// <summary>onDrillAcross.</summary>
    public const string ON_DRILL_ACROSS = "onDrillAcross";

    /// <summary>Creates the event.</summary>
    public DrillEvent(string name, object? target, object? data) : base(name, target, data)
    {
    }
}

/// <summary>Port of <c>MenuListener</c> (29 J).</summary>
public interface MenuListener
{
    /// <summary>Handles a selected menu (Java <c>onMenuSelected</c>).</summary>
    void OnMenuSelected(int menuId);
}

/// <summary>Port of <c>ValueChangeEvent</c> (79 J; @Deprecated in Java as well).</summary>
public class ValueChangeEvent
{
    /// <summary>The event source.</summary>
    protected object? source;

    private readonly string? propertyName;
    private readonly object? newValue;
    private readonly object? oldValue;

    /// <summary>Creates the event.</summary>
    public ValueChangeEvent(object? source, string? propertyName, object? newValue, object? oldValue)
    {
        this.source = source;
        this.propertyName = propertyName;
        this.newValue = newValue;
        this.oldValue = oldValue;
    }

    /// <summary>The new value.</summary>
    public object? GetNewValue() => newValue;

    /// <summary>The old value.</summary>
    public object? GetOldValue() => oldValue;

    /// <summary>The property name.</summary>
    public string? GetPropertyName() => propertyName;

    /// <summary>The source.</summary>
    public object? GetSource() => source;
}

/// <summary>Port of <c>ValueChangeListener</c> (30 J).</summary>
public interface ValueChangeListener
{
    /// <summary>Handles the event (Java <c>valueChange</c>).</summary>
    void ValueChange(ValueChangeEvent evt);
}

/// <summary>Port of <c>TableValueChangeEvent</c> (73 J; extends ValueChangeEvent).</summary>
public class TableValueChangeEvent : ValueChangeEvent
{
    private readonly int m_row;
    private readonly int m_column;

    /// <summary>Creates the event.</summary>
    public TableValueChangeEvent(object? source, string? propertyName, object? newValue, object? oldValue, int row, int column)
        : base(source, propertyName, newValue, oldValue)
    {
        m_row = row;
        m_column = column;
    }

    /// <summary>The column.</summary>
    public int GetColumn() => m_column;

    /// <summary>The row.</summary>
    public int GetRow() => m_row;
}

/// <summary>Port of <c>TableValueChangeListener</c> (37 J).</summary>
public interface TableValueChangeListener
{
    /// <summary>Handles the event (Java <c>tableValueChange</c>).</summary>
    void TableValueChange(TableValueChangeEvent e);
}

/// <summary>Port of <c>TokenEvent</c> (38 J; extends ZK Event).</summary>
public class TokenEvent : ZkEvent
{
    /// <summary>onUserToken.</summary>
    public const string ON_USER_TOKEN = "onUserToken";

    /// <summary>Creates the event.</summary>
    public TokenEvent(string name, object? target, object? data) : base(name, target, data)
    {
    }
}

/// <summary>Port of <c>ZoomEvent</c> (32 J; extends ZK Event).</summary>
public class ZoomEvent : ZkEvent
{
    private const string EVENT_NAME = "onZoom";

    /// <summary>Creates the event.</summary>
    public ZoomEvent(object? target, object? data) : base(EVENT_NAME, target, data)
    {
    }
}

/// <summary>Port of <c>ToolbarListener</c> (142 J): the window-toolbar action callbacks.</summary>
public interface ToolbarListener
{
    /// <summary>Ignore user changes.</summary>
    void OnIgnore();

    /// <summary>Create new record.</summary>
    void OnNew();

    /// <summary>Navigate to the first record.</summary>
    void OnFirst();

    /// <summary>Navigate to the last record.</summary>
    void OnLast();

    /// <summary>Next record.</summary>
    void OnNext();

    /// <summary>Previous record.</summary>
    void OnPrevious();

    /// <summary>Parent record.</summary>
    void OnParentRecord();

    /// <summary>Detail record.</summary>
    void OnDetailRecord();

    /// <summary>Refresh.</summary>
    void OnRefresh();

    /// <summary>Print.</summary>
    void OnPrint();

    /// <summary>Report.</summary>
    void OnReport();

    /// <summary>Toggle.</summary>
    void OnToggle();

    /// <summary>Help.</summary>
    void OnHelp();

    /// <summary>Delete.</summary>
    void OnDelete();

    /// <summary>Save.</summary>
    void OnSave();

    /// <summary>Find.</summary>
    void OnFind();

    /// <summary>Attachment.</summary>
    void OnAttachment();

    /// <summary>History records.</summary>
    void OnHistoryRecords();

    /// <summary>Archive.</summary>
    void OnArchive();

    /// <summary>Zoom across.</summary>
    void OnZoomAcross();

    /// <summary>Active workflows.</summary>
    void OnActiveWorkflows();

    /// <summary>Process.</summary>
    void OnProcess();

    /// <summary>Requests.</summary>
    void OnRequests();

    /// <summary>Product info.</summary>
    void OnProductInfo();

    /// <summary>Quick entry.</summary>
    void OnQuickEntry();
}

/// <summary>Port of <c>WTableModelEvent</c> (137 J; extends ListDataEvent).</summary>
public class WTableModelEvent : ZkListDataEvent
{
    /// <summary>All rows.</summary>
    public const int ALL_ROWS = -1;

    /// <summary>All columns.</summary>
    public const int ALL_COLUMNS = -1;

    /// <summary>Header row.</summary>
    public const int HEADER_ROW = -1;

    /// <summary>The column.</summary>
    protected int m_column;
    private readonly int m_firstRow;
    private readonly int m_lastRow;

    /// <summary>All rows changed. Java <c>WTableModelEvent(ListModel)</c>.</summary>
    public WTableModelEvent(object? source) : base(CONTENTS_CHANGED)
    {
        m_firstRow = 0;
        m_lastRow = int.MaxValue;
        m_column = ALL_COLUMNS;
    }

    /// <summary>One row. Java <c>WTableModelEvent(ListModel, int)</c>.</summary>
    public WTableModelEvent(object? source, int row) : base(CONTENTS_CHANGED)
    {
        m_firstRow = m_lastRow = row;
        m_column = ALL_COLUMNS;
    }

    /// <summary>One row/column. Java <c>WTableModelEvent(ListModel, int, int)</c>.</summary>
    public WTableModelEvent(object? source, int row, int column) : base(CONTENTS_CHANGED)
    {
        m_firstRow = m_lastRow = row;
        m_column = column;
    }

    /// <summary>An interval. Java <c>WTableModelEvent(ListModel, int, int, int, int)</c>.</summary>
    public WTableModelEvent(object? source, int firstRow, int lastRow, int column, int type) : base(type)
    {
        m_firstRow = firstRow;
        m_lastRow = lastRow;
        m_column = column;
    }

    /// <summary>The column.</summary>
    public int GetColumn() => m_column;

    /// <summary>The first row.</summary>
    public int GetFirstRow() => m_firstRow;

    /// <summary>The last row.</summary>
    public int GetLastRow() => m_lastRow;

    /// <summary>The event type (Java <c>getType()</c>; renamed - <c>object.GetType()</c> exists in C#).</summary>
    public int GetEventType() => Type;
}

/// <summary>Port of <c>WTableModelListener</c> (37 J).</summary>
public interface WTableModelListener
{
    /// <summary>Handles the table-model event (Java <c>tableChanged</c>).</summary>
    void TableChanged(WTableModelEvent e);
}

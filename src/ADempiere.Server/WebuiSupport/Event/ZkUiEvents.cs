namespace org.zkoss.zul.@event
{
    /// <summary>Minimal stand-in for the ZK <c>TreeDataEvent</c> (type, first index, last index, source): the tree data
    /// model uses it for its contents-changed/interval-added/interval-removed notifications.</summary>
    public class TreeDataEvent
    {
        /// <summary>Contents changed (Java <c>TreeDataEvent.CONTENTS_CHANGED</c>).</summary>
        public const int CONTENTS_CHANGED = 0;

        /// <summary>Interval added (Java <c>TreeDataEvent.INTERVAL_ADDED</c>).</summary>
        public const int INTERVAL_ADDED = 1;

        /// <summary>Interval removed (Java <c>TreeDataEvent.INTERVAL_REMOVED</c>).</summary>
        public const int INTERVAL_REMOVED = 2;

        /// <summary>Java <c>TreeDataEvent(Object source, int type, int index0, int index1)</c>.</summary>
        public TreeDataEvent(object? source, int type, int index0, int index1)
        {
            Source = source;
            Type = type;
            Index0 = index0;
            Index1 = index1;
        }

        /// <summary>The event source (the tree model).</summary>
        public object? Source { get; }

        /// <summary>The event type (CONTENTS_CHANGED/INTERVAL_ADDED/INTERVAL_REMOVED).</summary>
        public int Type { get; }

        /// <summary>The first affected index.</summary>
        public int Index0 { get; }

        /// <summary>The last affected index.</summary>
        public int Index1 { get; }

        /// <summary>Java <c>getType()</c>.</summary>
        public int getType() => Type;

        /// <summary>Java <c>getSource()</c>.</summary>
        public object? getSource() => Source;

        /// <summary>Java <c>getIndex0()</c>.</summary>
        public int getIndex0() => Index0;

        /// <summary>Java <c>getIndex1()</c>.</summary>
        public int getIndex1() => Index1;
    }

    /// <summary>Minimal stand-in for the ZK <c>TreeDataListener</c>: notified when the tree model changes.</summary>
    public interface TreeDataListener
    {
        /// <summary>Java <c>onChange(TreeDataEvent event)</c>.</summary>
        void onChange(TreeDataEvent evt);
    }
}

namespace org.zkoss.zk.ui.@event
{
    /// <summary>Minimal stand-in for the ZK <c>Event</c> (name, target, data) used by the ported zkwebui classes.</summary>
    public class Event
    {
        /// <summary>Java <c>Event(String name, Component target)</c>.</summary>
        public Event(string? name, object? target) : this(name, target, null)
        {
        }

        /// <summary>Java <c>Event(String name, Component target, Object data)</c>.</summary>
        public Event(string? name, object? target, object? data)
        {
            Name = name;
            Target = target;
            Data = data;
        }

        /// <summary>The event name.</summary>
        public string? Name { get; }

        /// <summary>The event target.</summary>
        public object? Target { get; }

        /// <summary>The event data.</summary>
        public object? Data { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string? getName() => Name;

        /// <summary>Java <c>getTarget()</c>.</summary>
        public object? getTarget() => Target;

        /// <summary>Java <c>getData()</c>.</summary>
        public object? getData() => Data;
    }

    /// <summary>
    /// Minimal stand-in for the ZK <c>Events</c> helper: the event-name constants and the post/echo event requests (the
    /// ZK event queue is not ported; posted/echoed events are recorded for the host layer).
    /// </summary>
    public static class Events
    {
        /// <summary>onClick.</summary>
        public const string ON_CLICK = "onClick";

        /// <summary>onChange.</summary>
        public const string ON_CHANGE = "onChange";

        /// <summary>onOK.</summary>
        public const string ON_OK = "onOK";

        /// <summary>onSelect.</summary>
        public const string ON_SELECT = "onSelect";

        /// <summary>onCheck.</summary>
        public const string ON_CHECK = "onCheck";

        /// <summary>onFocus.</summary>
        public const string ON_FOCUS = "onFocus";

        /// <summary>onBlur.</summary>
        public const string ON_BLUR = "onBlur";

        /// <summary>onDoubleClick.</summary>
        public const string ON_DOUBLE_CLICK = "onDoubleClick";

        /// <summary>onRightClick.</summary>
        public const string ON_RIGHT_CLICK = "onRightClick";

        /// <summary>onDrop.</summary>
        public const string ON_DROP = "onDrop";

        /// <summary>onCtrlKey.</summary>
        public const string ON_CTRL_KEY = "onCtrlKey";

        /// <summary>onCancel (the ZK escape/cancel event used by Messagebox).</summary>
        public const string ON_CANCEL = "onCancel";

        /// <summary>Java <c>Events.inEventListener()</c>: whether the current thread is dispatching a ZK event. The port has
        /// no ZK event thread, so this is false (the Messagebox then chooses the highlighted rather than modal mode, as
        /// Java does outside a listener).</summary>
        public static bool inEventListener() => false;

        /// <summary>Events sent with <see cref="sendEvent"/> (in order; port-only).</summary>
        public static List<(object? Target, Event? Event)> SentEvents { get; } = [];

        /// <summary>Java <c>Events.sendEvent(Component target, Event evt)</c>: records the synchronous event delivery
        /// (the ZK event dispatch is not ported; the target's handlers are invoked by the calling ported code).</summary>
        public static void sendEvent(object? target, Event? evt)
        {
            SentEvents.Add((target, evt));
        }

        /// <summary>Events posted with <see cref="postEvent"/> (in order; port-only).</summary>
        public static List<Event> PostedEvents { get; } = [];

        /// <summary>Echo requests (name, target, data) recorded by <see cref="echoEvent"/> (port-only).</summary>
        public static List<(string? Name, object? Target, object? Data)> EchoRequests { get; } = [];

        /// <summary>Java <c>Events.postEvent(Event evt)</c>: records the event for the host event loop.</summary>
        public static void postEvent(Event? evt)
        {
            if (evt != null)
            {
                PostedEvents.Add(evt);
            }
        }

        /// <summary>Java <c>Events.postEvent(String name, Component target, Object data)</c>.</summary>
        public static void postEvent(string? name, object? target, object? data)
            => postEvent(new Event(name, target, data));

        /// <summary>Java <c>Events.echoEvent(String name, Component target, Object data)</c>: records the echo request
        /// (the ZK client echo is not ported).</summary>
        public static void echoEvent(string? name, object? target, object? data)
        {
            EchoRequests.Add((name, target, data));
        }
    }

    /// <summary>
    /// Minimal stand-in for the ZK <c>KeyEvent</c> used by the ported toolbar key handling: the key code, the modifier
    /// flags, the target and the propagation stop; the <c>F1</c>–<c>F12</c> and navigation key constants carry the Java
    /// ZK values.
    /// </summary>
    public class KeyEvent : Event
    {
        /// <summary>F1.</summary>
        public const int F1 = 112;

        /// <summary>F2.</summary>
        public const int F2 = 113;

        /// <summary>F3.</summary>
        public const int F3 = 114;

        /// <summary>F4.</summary>
        public const int F4 = 115;

        /// <summary>F5.</summary>
        public const int F5 = 116;

        /// <summary>F6.</summary>
        public const int F6 = 117;

        /// <summary>F7.</summary>
        public const int F7 = 118;

        /// <summary>F8.</summary>
        public const int F8 = 119;

        /// <summary>F9.</summary>
        public const int F9 = 120;

        /// <summary>F10.</summary>
        public const int F10 = 121;

        /// <summary>F11.</summary>
        public const int F11 = 122;

        /// <summary>F12.</summary>
        public const int F12 = 123;

        /// <summary>LEFT.</summary>
        public const int LEFT = 37;

        /// <summary>UP.</summary>
        public const int UP = 38;

        /// <summary>RIGHT.</summary>
        public const int RIGHT = 39;

        /// <summary>DOWN.</summary>
        public const int DOWN = 40;

        /// <summary>PAGE_UP.</summary>
        public const int PAGE_UP = 33;

        /// <summary>PAGE_DOWN.</summary>
        public const int PAGE_DOWN = 34;

        /// <summary>Java ctor <c>KeyEvent(String name, Component target, int keyCode, boolean altKey, boolean ctrlKey,
        /// boolean shiftKey)</c>.</summary>
        public KeyEvent(string? name, object? target, int keyCode, bool altKey, bool ctrlKey, bool shiftKey)
            : base(name, target)
        {
            KeyCode = keyCode;
            AltKey = altKey;
            CtrlKey = ctrlKey;
            ShiftKey = shiftKey;
        }

        /// <summary>The key code (Java <c>getKeyCode()</c>).</summary>
        public int KeyCode { get; }

        /// <summary>Alt modifier (Java <c>isAltKey()</c>).</summary>
        public bool AltKey { get; }

        /// <summary>Ctrl modifier (Java <c>isCtrlKey()</c>).</summary>
        public bool CtrlKey { get; }

        /// <summary>Shift modifier (Java <c>isShiftKey()</c>).</summary>
        public bool ShiftKey { get; }

        /// <summary>Whether <see cref="stopPropagation"/> was called (port-only).</summary>
        public bool Stopped { get; private set; }

        /// <summary>Java <c>getKeyCode()</c>.</summary>
        public int getKeyCode() => KeyCode;

        /// <summary>Java <c>isAltKey()</c>.</summary>
        public bool isAltKey() => AltKey;

        /// <summary>Java <c>isCtrlKey()</c>.</summary>
        public bool isCtrlKey() => CtrlKey;

        /// <summary>Java <c>isShiftKey()</c>.</summary>
        public bool isShiftKey() => ShiftKey;

        /// <summary>Java <c>stopPropagation()</c>: records that the event propagation was stopped.</summary>
        public void stopPropagation() => Stopped = true;
    }
}

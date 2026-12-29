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

        /// <summary>onDoubleClick.</summary>
        public const string ON_DOUBLE_CLICK = "onDoubleClick";

        /// <summary>onRightClick.</summary>
        public const string ON_RIGHT_CLICK = "onRightClick";

        /// <summary>onDrop.</summary>
        public const string ON_DROP = "onDrop";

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
}

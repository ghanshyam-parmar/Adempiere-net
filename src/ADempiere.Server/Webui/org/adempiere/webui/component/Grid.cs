namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Grid</c> (179 J, partial): no-strip, newRows, odd-row sclass.</summary>
public class Grid
{
    /// <summary>Whether no-strip was set (Java makeNoStrip).</summary>
    public bool noStrip { get; private set; }

    /// <summary>The rows (Java newRows).</summary>
    public Rows? Rows { get; private set; }

    /// <summary>Java oddRowSclass.</summary>
    private string? oddRowSclass;

    /// <summary>Java listener info (priority + listener).</summary>
    private sealed class EventListenerInfo
    {
        public int priority;
        public object? listener;
    }

    /// <summary>Java transient Map&lt;String, List&lt;EventListenerInfo&gt;&gt; listeners.</summary>
    private readonly Dictionary<string, List<EventListenerInfo>> listenerMap = [];

    /// <summary>Java <c>makeNoStrip()</c>.</summary>
    public void makeNoStrip() => noStrip = true;

    /// <summary>Java <c>newRows()</c>.</summary>
    public Rows newRows()
    {
        Rows = new Rows();
        return Rows;
    }

    /// <summary>Java <c>insertBefore(Component child, Component refChild)</c>: no-strip applies to the new Rows.</summary>
    public bool insertBefore(object? child, object? refChild)
    {
        var ok = refChild is null || Rows is null;
        if (child is Rows rows)
        {
            Rows = rows;
            if (noStrip)
            {
                rows.setNoStrip(true);
            }
        }

        return ok || child is not null;
    }

    /// <summary>Java <c>getOddRowSclass()</c>: null when the odd row sclass was cleared.</summary>
    public string? getOddRowSclass() => oddRowSclass;

    /// <summary>Java <c>setOddRowSclass(String scls)</c>: empty string clears the sclass.</summary>
    public void setOddRowSclass(string? scls) => oddRowSclass = string.IsNullOrEmpty(scls) ? null : scls;

    /// <summary>Java <c>addEventListener(String evtnm, EventListener listener)</c>.</summary>
    public bool addEventListener(string? evtnm, object? listener) => addEventListener(0, evtnm, listener);

    /// <summary>Java <c>addEventListener(int priority, String evtnm, EventListener listener)</c>: stores the listener and its
    /// priority (Express listeners get 1000).</summary>
    public bool addEventListener(int priority, string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null)
        {
            return false;
        }

        if (!listenerMap.TryGetValue(evtnm, out var list))
        {
            list = [];
            listenerMap[evtnm] = list;
        }

        foreach (var li in list)
        {
            if (Equals(li.listener, listener))
            {
                if (li.priority == priority)
                {
                    return false;
                }

                list.Remove(li);
                break;
            }
        }

        list.Add(new EventListenerInfo { priority = priority, listener = listener });
        return true;
    }

    /// <summary>Java <c>removeEventListener(String evtnm, EventListener listener)</c>.</summary>
    public bool removeEventListener(string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null || !listenerMap.TryGetValue(evtnm, out var list))
        {
            return false;
        }

        foreach (var li in list)
        {
            if (Equals(li.listener, listener))
            {
                list.Remove(li);
                return true;
            }
        }

        return false;
    }

    /// <summary>Java <c>copyEventListeners(Grid grid)</c>: copies every listener except onInitModel.</summary>
    public void copyEventListeners(Grid grid)
    {
        foreach (var evtnm in listenerMap.Keys)
        {
            if (evtnm == "onInitModel")
            {
                continue;
            }

            foreach (var info in listenerMap[evtnm])
            {
                grid.addEventListener(info.priority, evtnm, info.listener);
            }
        }
    }
}

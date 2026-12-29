namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Grid</c> (179 J, partial): no-strip, newRows, odd-row sclass.</summary>
public class Grid
{
    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
    public string? Id { get; private set; }

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Whether no-strip was set (Java makeNoStrip).</summary>
    public bool noStrip { get; private set; }

    /// <summary>The style (Java ZK getStyle/setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>The inner width (Java ZK <c>getInnerWidth()</c>/<c>setInnerWidth(String)</c>).</summary>
    public string? InnerWidth { get; private set; }

    /// <summary>Java ZK <c>setInnerWidth(String)</c>.</summary>
    public void setInnerWidth(string? innerWidth) => InnerWidth = innerWidth;

    /// <summary>Java ZK <c>getInnerWidth()</c>.</summary>
    public string? getInnerWidth() => InnerWidth;

    /// <summary>The rows (Java newRows).</summary>
    public Rows? Rows { get; private set; }

    /// <summary>The children (Java ZK <c>getChildren()</c>; the Rows created by <see cref="newRows"/>).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>getFirstChild()</c>.</summary>
    public object? getFirstChild() => Children.Count > 0 ? Children[0] : null;

    /// <summary>Java ZK <c>appendChild(Component)</c>: a Rows child becomes the grid's rows.</summary>
    public void appendChild(object? child)
    {
        Children.Add(child);
        if (child is Rows rows)
        {
            Rows = rows;
        }
    }

    /// <summary>Java ZK <c>detach()</c>: removes the grid from its parent (recorded; the port keeps no parent link).
    /// </summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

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

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>The height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public string? Height { get; private set; }

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Fixed layout (Java ZK <c>getFixedLayout()</c>/<c>setFixedLayout(boolean)</c>).</summary>
    public bool FixedLayout { get; private set; }

    /// <summary>Java ZK <c>getFixedLayout()</c>.</summary>
    public bool getFixedLayout() => FixedLayout;

    /// <summary>Java ZK <c>setFixedLayout(boolean)</c>.</summary>
    public void setFixedLayout(bool fixedLayout) => FixedLayout = fixedLayout;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>The mold (Java ZK <c>getMold()</c>/<c>setMold(String)</c>): "paging" enables the paging mold.</summary>
    public string? Mold { get; private set; }

    /// <summary>Java ZK <c>setMold(String)</c>.</summary>
    public void setMold(string? mold) => Mold = mold;

    /// <summary>Java ZK <c>getMold()</c>.</summary>
    public string? getMold() => Mold;

    /// <summary>The page size (Java ZK <c>getPageSize()</c>/<c>setPageSize(int)</c>).</summary>
    public int PageSize { get; private set; }

    /// <summary>Java ZK <c>setPageSize(int)</c>.</summary>
    public void setPageSize(int pageSize) => PageSize = pageSize;

    /// <summary>Java ZK <c>getPageSize()</c>.</summary>
    public int getPageSize() => PageSize;

    /// <summary>Visible (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Vflex (Java ZK <c>getVflex()</c>/<c>setVflex(boolean)</c>; FindWindow's simple-query grid).</summary>
    public bool Vflex { get; private set; }

    /// <summary>Java ZK <c>setVflex(boolean)</c>.</summary>
    public void setVflex(bool vflex) => Vflex = vflex;

    /// <summary>Java ZK <c>getVflex()</c>.</summary>
    public bool getVflex() => Vflex;

    /// <summary>Java ZK <c>removeChild(Component)</c>.</summary>
    public bool removeChild(object? child)
    {
        var removed = Children.Remove(child);
        if (removed && ReferenceEquals(child, Rows))
        {
            Rows = null;
        }

        return removed;
    }

    /// <summary>Java <c>newRows()</c>.</summary>
    public Rows newRows()
    {
        Rows = new Rows();
        Children.Add(Rows);
        return Rows;
    }

    /// <summary>Java ZK <c>getRows()</c>: the grid's rows (null before <see cref="newRows"/>).</summary>
    public Rows? getRows() => Rows;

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

            if (!Children.Contains(rows))
            {
                Children.Add(rows);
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

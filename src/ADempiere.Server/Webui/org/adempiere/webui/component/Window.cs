namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Window</c> (65 J): ZK Window with the MODE/INSERT constants and dispose.</summary>
public class Window
{
    /// <summary>modal.</summary>
    public const string MODE_MODAL = "modal";

    /// <summary>popup.</summary>
    public const string MODE_POPUP = "popup";

    /// <summary>overlapped.</summary>
    public const string MODE_OVERLAPPED = "overlapped";

    /// <summary>embedded.</summary>
    public const string MODE_EMBEDDED = "embedded";

    /// <summary>highlighted.</summary>
    public const string MODE_HIGHLIGHTED = "highlighted";

    /// <summary>mode.</summary>
    public const string MODE_KEY = "mode";

    /// <summary>insertPosition.</summary>
    public const string INSERT_POSITION_KEY = "insertPosition";

    /// <summary>insertEnd.</summary>
    public const string INSERT_END = "insertEnd";

    /// <summary>insertNext.</summary>
    public const string INSERT_NEXT = "insertNext";

    /// <summary>The title (Java getTitle/setTitle).</summary>
    public string? Title { get; set; }

    /// <summary>The page (Java ZK <c>getPage()</c>/<c>setPage(Page)</c>).</summary>
    public object? Page { get; private set; }

    /// <summary>Java ZK <c>getPage()</c>.</summary>
    public object? getPage() => Page;

    /// <summary>Java ZK <c>setPage(Page)</c>.</summary>
    public void setPage(object? page) => Page = page;

    /// <summary>The parent component (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component parent)</c>: sets the parent and attaches this window to a ported
    /// parent's children when present.</summary>
    public void setParent(object? parent)
    {
        Parent = parent;
        if (parent is HtmlBasedComponent parentComponent && !parentComponent.Children.Contains(this))
        {
            parentComponent.appendChild(this);
        }
    }

    /// <summary>Java ZK <c>getPreviousSibling()</c>: the previous child of the parent component (null when first or
    /// no parent).</summary>
    public object? getPreviousSibling()
    {
        if (Parent is HtmlBasedComponent parentComponent)
        {
            var index = parentComponent.Children.IndexOf(this);
            if (index > 0)
            {
                return parentComponent.Children[index - 1];
            }
        }

        return null;
    }

    /// <summary>The tooltip text (Java ZK <c>getTooltiptext()</c>/<c>setTooltiptext(String)</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltiptext) => Tooltiptext = tooltiptext;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>The left position (Java ZK <c>getLeft()</c>/<c>setLeft(String)</c>).</summary>
    public string? Left { get; private set; }

    /// <summary>The top position (Java ZK <c>getTop()</c>/<c>setTop(String)</c>).</summary>
    public string? Top { get; private set; }

    /// <summary>Java ZK <c>setLeft(String)</c>.</summary>
    public void setLeft(string? left) => Left = left;

    /// <summary>Java ZK <c>getLeft()</c>.</summary>
    public string? getLeft() => Left;

    /// <summary>Java ZK <c>setTop(String)</c>.</summary>
    public void setTop(string? top) => Top = top;

    /// <summary>Java ZK <c>getTop()</c>.</summary>
    public string? getTop() => Top;

    /// <summary>The id (Java getId).</summary>
    public string? Id { get; set; }

    /// <summary>The child components (Java ZK getChildren/appendChild).</summary>
    public List<object?> Children { get; } = [];

    /// <summary>The width (Java ZK getWidth/setWidth).</summary>
    public string? Width { get; private set; }

    /// <summary>The height (Java ZK getHeight/setHeight).</summary>
    public string? Height { get; private set; }

    /// <summary>The style (Java ZK getStyle/setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>The border (Java ZK getBorder/setBorder).</summary>
    public string? Border { get; private set; }

    /// <summary>Closable (Java ZK isClosable/setClosable).</summary>
    public bool Closable { get; private set; } = true;

    /// <summary>Sizable (Java ZK isSizable/setSizable).</summary>
    public bool Sizable { get; private set; } = true;

    /// <summary>Maximizable (Java ZK isMaximizable/setMaximizable).</summary>
    public bool Maximizable { get; private set; } = true;

    /// <summary>Java ZK <c>setMaximizable(boolean)</c>.</summary>
    public void setMaximizable(bool maximizable) => Maximizable = maximizable;

    /// <summary>Visible (Java ZK <c>setVisible(boolean)</c>/<c>isVisible()</c>).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>The position (Java ZK <c>getPosition()</c>/<c>setPosition(String)</c>).</summary>
    public string? Position { get; private set; }

    /// <summary>Java ZK <c>setPosition(String)</c>.</summary>
    public void setPosition(string? position) => Position = position;

    /// <summary>Java ZK <c>getPosition()</c>.</summary>
    public string? getPosition() => Position;

    /// <summary>Java ZK <c>isMaximizable()</c>.</summary>
    public bool isMaximizable() => Maximizable;

    /// <summary>The component attributes (Java ZK getAttribute/setAttribute).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>shadow (Java setShadow(false) in the ctor).</summary>
    public bool shadow { get; set; }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child) => Children.Add(child);

    /// <summary>Java ZK <c>getTitle()</c>.</summary>
    public string? getTitle() => Title;

    /// <summary>Java ZK <c>setTitle(String)</c>.</summary>
    public void setTitle(string? title) => Title = title;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getBorder()</c>.</summary>
    public string? getBorder() => Border;

    /// <summary>Java ZK <c>setBorder(String)</c>.</summary>
    public void setBorder(string? border) => Border = border;

    /// <summary>Java ZK <c>isClosable()</c>.</summary>
    public bool isClosable() => Closable;

    /// <summary>Java ZK <c>setClosable(boolean)</c>.</summary>
    public void setClosable(bool closable) => Closable = closable;

    /// <summary>Java ZK <c>isSizable()</c>.</summary>
    public bool isSizable() => Sizable;

    /// <summary>Java ZK <c>setSizable(boolean)</c>.</summary>
    public void setSizable(bool sizable) => Sizable = sizable;

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>Content style (Java ZK <c>getContentStyle</c>/<c>setContentStyle</c>).</summary>
    public string? ContentStyle { get; private set; }

    /// <summary>Java ZK <c>setContentStyle(String)</c>.</summary>
    public void setContentStyle(string? style) => ContentStyle = style;

    /// <summary>Java ZK <c>getContentStyle()</c>.</summary>
    public string? getContentStyle() => ContentStyle;

    /// <summary>The content CSS class (Java ZK <c>getContentSclass()</c>/<c>setContentSclass(String)</c>).</summary>
    public string? ContentSclass { get; private set; }

    /// <summary>Java ZK <c>setContentSclass(String)</c>.</summary>
    public void setContentSclass(string? contentSclass) => ContentSclass = contentSclass;

    /// <summary>Java ZK <c>getContentSclass()</c>.</summary>
    public string? getContentSclass() => ContentSclass;

    /// <summary>Maximized (Java ZK <c>isMaximized</c>/<c>setMaximized</c>).</summary>
    public bool Maximized { get; private set; }

    /// <summary>Java ZK <c>setMaximized(boolean)</c>.</summary>
    public void setMaximized(bool maximized) => Maximized = maximized;

    /// <summary>Java ZK <c>isMaximized()</c>.</summary>
    public bool isMaximized() => Maximized;

    /// <summary>Java <c>Window()</c>: setShadow(false).</summary>
    public Window()
    {
        shadow = false;
    }

    /// <summary>Java <c>dispose()</c>: detaches the window.</summary>
    public void dispose()
    {
        Disposed = true;
    }

    /// <summary>The number of <see cref="invalidate"/> calls (port-only; replaces the ZK browser re-render).</summary>
    public int InvalidateCount { get; private set; }

    /// <summary>Java ZK <c>invalidate()</c>: requests a re-render (recorded in <see cref="InvalidateCount"/>).</summary>
    public void invalidate() => InvalidateCount++;

    /// <summary>Java ZK <c>detach()</c>: removes the window from its parent (recorded; the port keeps no parent link).
    /// </summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: records the listener under the event name (the
    /// ZK client dispatch is not ported).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }

    /// <summary>The component uuid (Java ZK <c>getUuid()</c>): generated per instance, as ZK does.</summary>
    private readonly string uuid = Guid.NewGuid().ToString("N");

    /// <summary>Java ZK <c>getUuid()</c>.</summary>
    public string getUuid() => uuid;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Whether Dispose was called.</summary>
    public bool Disposed { get; private set; }
}

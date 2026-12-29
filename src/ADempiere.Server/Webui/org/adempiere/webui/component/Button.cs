namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Button</c> (74 J): a ZK Button with Name and Enabled helpers.</summary>
public class Button : ISclassComponent
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the parent component (the list cell for a rendered editor).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The popup opened by the button (Java ZK <c>getPopup()</c>/<c>setPopup(Popup)</c>).</summary>
    public object? Popup { get; private set; }

    /// <summary>Java ZK <c>setPopup(Popup)</c>.</summary>
    public void setPopup(object? popup) => Popup = popup;

    /// <summary>Java ZK <c>getPopup()</c>.</summary>
    public object? getPopup() => Popup;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>The tab index (Java ZK <c>getTabindex()</c>/<c>setTabindex(int)</c>).</summary>
    public int Tabindex { get; private set; }

    /// <summary>Java ZK <c>setTabindex(int)</c>.</summary>
    public void setTabindex(int tabindex) => Tabindex = tabindex;

    /// <summary>Java ZK <c>getTabindex()</c>.</summary>
    public int getTabindex() => Tabindex;

    /// <summary>The client action script (Java ZK <c>getAction()</c>/<c>setAction(String)</c>).</summary>
    public string? Action { get; private set; }

    /// <summary>Java ZK <c>setAction(String)</c>.</summary>
    public void setAction(string? action) => Action = action;

    /// <summary>Java ZK <c>getAction()</c>.</summary>
    public string? getAction() => Action;

    /// <summary>Java ZK <c>setDisabled(boolean)</c>: disables the button when true.</summary>
    public void setDisabled(bool disabled) => Enabled = !disabled;

    /// <summary>Java ZK <c>isDisabled()</c>.</summary>
    public bool isDisabled() => !Enabled;

    /// <summary>The style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>The image content (Java ZK <c>setImageContent(Object)</c>; the port stores the ZK image stand-in).</summary>
    public object? ImageContent { get; private set; }

    /// <summary>Java ZK <c>setImageContent(Object)</c>.</summary>
    public void setImageContent(object? imageContent) => ImageContent = imageContent;

    /// <summary>Java ZK <c>getImageContent()</c>.</summary>
    public object? getImageContent() => ImageContent;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>The label (Java super(label)).</summary>
    public string? Label { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Java <c>Button()</c>.</summary>
    public Button()
    {
    }

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>The tooltip text (Java ZK setTooltiptext/getTooltiptext).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? text) => Tooltiptext = text;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java <c>Button(String label)</c>.</summary>
    public Button(string label) => Label = label;

    /// <summary>The focus state (Java ZK <c>setFocus(boolean)</c>/<c>getFocus()</c>).</summary>
    public bool Focus { get; private set; }

    /// <summary>Java ZK <c>setFocus(boolean)</c>.</summary>
    public void setFocus(bool focus) => Focus = focus;

    /// <summary>Java ZK <c>getFocus()</c>.</summary>
    public bool getFocus() => Focus;

    /// <summary>Java <c>setName</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getName</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>The visible state (Java ZK setVisible/isVisible).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>Java ZK <c>getId()</c>: the action command / name of the button.</summary>
    public string? getId() => Name;


    /// <summary>Java ZK <c>setId(String)</c>: the port carries the id in <see cref="Name"/>.</summary>
    public void setId(string? id) => Name = id;

    /// <summary>The CSS class (Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>).</summary>
    public string? Sclass { get; private set; }

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => Sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? sclass) => Sclass = sclass;

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>.</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java <c>setPressed(boolean)</c>.</summary>
    /// <summary>Java ZK <c>setImage(String)</c>: the image path.</summary>
    public string? Image { get; set; }

    /// <summary>Java ZK <c>getImage()</c>.</summary>
    public string? getImage() => Image;

    /// <summary>Java ZK <c>setImage(String)</c>.</summary>
    public void setImage(string? image) => Image = image;

    /// <summary>Java ZK <c>setSrc(String)</c> (Toolbarbutton): the image source, mapped to <see cref="Image"/>.</summary>
    public void setSrc(string? src) => Image = src;

    /// <summary>Java ZK <c>getSrc()</c>.</summary>
    public string? getSrc() => Image;

    public bool pressed { get; private set; }

    /// <summary>Java <c>setPressed(boolean)</c>.</summary>
    public void setPressed(bool pressed) => this.pressed = pressed;

    /// <summary>Java <c>isPressed()</c>.</summary>
    public bool isPressed() => pressed;

    /// <summary>Java <c>addActionListener(EventListener listener)</c>: registers the listener for onClick.</summary>
    public void addActionListener(object? listener) => addEventListener("onClick", listener);

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;
}

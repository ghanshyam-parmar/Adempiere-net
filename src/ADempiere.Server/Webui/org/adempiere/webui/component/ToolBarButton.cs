using org.adempiere.webui;
namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ToolBarButton</c> (84 J): the toolbar button with the disableFilter/depressed sclass logic.</summary>
public class ToolBarButton : ISclassComponent
{
    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The label.</summary>
    public string? Label { get; set; }

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>disabled (Java setDisabled).</summary>
    public bool disabled { get; set; }

    /// <summary>pressed (Java setPressed).</summary>
    public bool pressed { get; set; }

    private string? sclass;

    /// <inheritdoc />
    public string? getSclass() => sclass;

    /// <inheritdoc />
    public void setSclass(string? value) => sclass = value;

    /// <summary>Java <c>setDisabled</c>: adds/removes the disableFilter class.</summary>
    public void setDisabled(bool disabled)
    {
        this.disabled = disabled;
        if (disabled)
        {
            LayoutUtils.addSclass("disableFilter", this);
        }
        else if (sclass is not null && sclass.Contains("disableFilter", StringComparison.Ordinal))
        {
            sclass = sclass.Replace("disableFilter", string.Empty);
        }
    }

    /// <summary>Java <c>isDisabled</c>.</summary>
    public bool isDisabled() => disabled;

    /// <summary>Java <c>setPressed</c>: adds/removes the depressed class when not disabled.</summary>
    public void setPressed(bool pressed)
    {
        this.pressed = pressed;
        if (!isDisabled())
        {
            if (pressed)
            {
                LayoutUtils.addSclass("depressed", this);
            }
            else if (sclass is not null)
            {
                sclass = sclass.Replace("depressed", string.Empty);
            }
        }
    }

    /// <summary>Java <c>ToolBarButton()</c>.</summary>
    public ToolBarButton()
    {
    }

    /// <summary>Java <c>ToolBarButton(String name)</c>.</summary>
    public ToolBarButton(string? name)
    {
        Name = name;
    }

    /// <summary>Java ZK <c>Toolbarbutton(String label, String image)</c>.</summary>
    public ToolBarButton(string? label, string? image)
    {
        Label = label;
        Image = image;
    }

    /// <summary>The droppable type (Java ZK <c>getDroppable()</c>/<c>setDroppable(String)</c>).</summary>
    public string? Droppable { get; private set; }

    /// <summary>Java ZK <c>setDroppable(String)</c>.</summary>
    public void setDroppable(string? droppable) => Droppable = droppable;

    /// <summary>Java ZK <c>getDroppable()</c>.</summary>
    public string? getDroppable() => Droppable;

    /// <summary>The style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java <c>getName()</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setName(String)</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>isPressed()</c>.</summary>
    public bool isPressed() => pressed;

    /// <summary>ZK Button label (Java <c>setLabel(String)</c>).</summary>
    public string? getLabel() => Label;

    public void setLabel(string? label) => Label = label;

    /// <summary>ZK Button image (Java <c>setImage(String)</c>).</summary>
    public string? Image { get; set; }

    public void setImage(string? image) => Image = image;

    /// <summary>Link target (Java ZK <c>getHref()</c>/<c>setHref(String)</c>).</summary>
    public string? Href { get; private set; }

    /// <summary>Java ZK <c>setHref(String)</c>.</summary>
    public void setHref(string? href) => Href = href;

    /// <summary>Java ZK <c>getHref()</c>.</summary>
    public string? getHref() => Href;

    /// <summary>Link target window (Java ZK <c>getTarget()</c>/<c>setTarget(String)</c>).</summary>
    public string? Target { get; private set; }

    /// <summary>Java ZK <c>setTarget(String)</c>.</summary>
    public void setTarget(string? target) => Target = target;

    /// <summary>Java ZK <c>getTarget()</c>.</summary>
    public string? getTarget() => Target;

    /// <summary>ZK event listeners (Java <c>addEventListener(String, EventListener)</c>).</summary>
    public List<object?> Listeners { get; } = [];

    public void addEventListener(string evt, object? listener) => Listeners.Add(listener);

    /// <summary>Tab index (Java ZK <c>getTabindex()</c>/<c>setTabindex(int)</c>).</summary>
    public int Tabindex { get; private set; }

    /// <summary>Java ZK <c>setTabindex(int)</c>.</summary>
    public void setTabindex(int tabindex) => Tabindex = tabindex;

    /// <summary>Java ZK <c>getTabindex()</c>.</summary>
    public int getTabindex() => Tabindex;

    /// <summary>The parent component (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>: attaches this button to the parent's children when the parent is a
    /// ported <see cref="HtmlBasedComponent"/>.</summary>
    public void setParent(object? parent)
    {
        Parent = parent;
        if (parent is HtmlBasedComponent parentComponent && !parentComponent.Children.Contains(this))
        {
            parentComponent.appendChild(this);
        }
    }

    /// <summary>Java ZK <c>detach()</c>: marks the button detached (the port keeps no parent link).</summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>The visible state.</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java <c>setTooltiptext(String tooltiptext)</c>.</summary>
    public void setTooltiptext(string? tooltiptext) => tooltipText = tooltiptext;

    /// <summary>The tooltip text (Java getTooltiptext).</summary>
    public string? tooltipText { get; private set; }

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => tooltipText;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;
}

using org.adempiere.webui;

namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Label</c> (122 J): value (strips '&amp;'), mandatory flag and
/// mandatory decorator, visibility, right-align and zoomable flag.</summary>
public class Label : ISclassComponent
{
    /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    private string? value;
    private bool m_zoomable;
    private bool visible = true;

    /// <summary>The value (Java getValue/setValue: '&amp;' stripped).</summary>
    public string? Value
    {
        get => value;
        set => setValue(value);
    }

    /// <summary>mandatory (Java isMandatory).</summary>
    public bool mandatory { get; private set; }

    /// <summary>The mandatory decorator (component/descriptor).</summary>
    public object? Decorator => decorator;

    /// <summary>The mandatory decorator label (Java Component decorator).</summary>
    private Label? decorator;

    private string? sclass;

    private string? style;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => this.style = style;

    /// <inheritdoc />
    public string? getSclass() => sclass;

    /// <inheritdoc />
    public void setSclass(string? value) => sclass = value;

    /// <summary>Java <c>Label()</c>.</summary>
    public Label()
    {
    }

    /// <summary>Java <c>Label(String value)</c>: '&amp;' removed.</summary>
    public Label(string? value) => setValue(value);

    /// <summary>Java <c>getValue()</c>.</summary>
    public string? getValue() => value;

    /// <summary>Java <c>setValue(String)</c>: strips '&amp;' and hides the decorator for an empty value.</summary>
    public void setValue(string? newValue)
    {
        value = newValue?.Replace("&", string.Empty);
        if ((newValue is null || newValue.Trim().Length == 0) && decorator is not null)
        {
            decorator.setVisible(false);
        }
    }

    /// <summary>Java <c>isMandatory()</c>.</summary>
    public bool isMandatory() => mandatory;

    /// <summary>Java <c>setMandatory</c>: sets the mandatory-field-label class and the decorator.</summary>
    public void setMandatory(bool mandatory)
    {
        this.mandatory = mandatory;
        setupMandatoryDecorator();
        if (mandatory)
        {
            setSclass("mandatory-field-label");
        }
    }

    /// <summary>Java <c>getDecorator()</c>.</summary>
    public object? getDecorator() => decorator;

    /// <summary>Java <c>setVisible(boolean)</c>: the decorator follows the label.</summary>
    public bool setVisible(bool visible)
    {
        if (decorator is not null)
        {
            if (visible)
            {
                decorator.setVisible(getValue() is not null && getValue()!.Trim().Length > 0 && mandatory);
            }
            else
            {
                decorator.setVisible(false);
            }
        }

        this.visible = visible;
        return visible;
    }

    /// <summary>Java <c>isVisible()</c> (the base ZK Component state).</summary>
    public bool isVisible() => visible;

    /// <summary>Java <c>setupMandatoryDecorator()</c>.</summary>
    private void setupMandatoryDecorator()
    {
        if (decorator is null)
        {
            createMandatoryDecorator();
        }

        var current = getValue();
        if (mandatory && current is not null && current.Trim().Length > 0)
        {
            decorator!.setVisible(true);
        }
        else
        {
            decorator!.setVisible(false);
        }
    }

    /// <summary>Java <c>createMandatoryDecorator()</c>: the "*" label with the decorator class.</summary>
    private void createMandatoryDecorator()
    {
        decorator = new Label("*");
        decorator.setSclass("mandatory-decorator-text");
    }

    /// <summary>Java <c>setText(String)</c>: alias for setValue (strips '&amp;').</summary>
    public void setText(string? translate)
    {
        if (translate is not null)
        {
            translate = translate.Replace("&", string.Empty);
        }

        setValue(translate);
    }

    /// <summary>Java <c>rightAlign()</c>.</summary>
    public object? rightAlign() => LayoutUtils.makeRightAlign(this);

    /// <summary>Java <c>isZoomable()</c>.</summary>
    public bool isZoomable() => m_zoomable;

    /// <summary>Java <c>setZoomable(boolean)</c>.</summary>
    public void setZoomable(bool zoomable) => m_zoomable = zoomable;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? text) => Tooltiptext = text;

    /// <summary>The registered event listeners by event name (Java ZK <c>addEventListener(String, EventListener)</c>).
    /// </summary>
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

    /// <summary>The parent component (Java ZK <c>getParent()</c>).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component parent)</c>: sets the parent and attaches this label to a ported
    /// parent's children.</summary>
    public void setParent(object? parent)
    {
        Parent = parent;
        if (parent is HtmlBasedComponent parentComponent && !parentComponent.Children.Contains(this))
        {
            parentComponent.appendChild(this);
        }
    }

    /// <summary>Java ZK <c>detach()</c>: marks the label detached.</summary>
    public void detach() => Detached = true;

    /// <summary>Whether <see cref="detach"/> was called (port-only).</summary>
    public bool Detached { get; private set; }

    /// <summary>The registered event listeners by event name.</summary>
    public Dictionary<string, object?> EventListeners => eventListeners;

    /// <summary>The tooltip text (Java ZK <c>getTooltiptext()</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Preformatted flag (Java ZK <c>setPre(boolean)</c>/<c>isPre()</c>; used by the payment-select status label).</summary>
    public bool Pre { get; private set; }

    /// <summary>Java ZK <c>setPre(boolean)</c>.</summary>
    public void setPre(bool pre) => Pre = pre;

    /// <summary>Java ZK <c>isPre()</c>.</summary>
    public bool isPre() => Pre;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;
}

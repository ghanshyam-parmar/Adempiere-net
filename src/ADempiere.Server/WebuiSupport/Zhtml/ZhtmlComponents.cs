using Component = org.adempiere.webui.component;

namespace org.zkoss.zhtml;

/// <summary>
/// Minimal stand-ins for the ZK zhtml components (<c>org.zkoss.zhtml.Table</c>, <c>Tr</c>, <c>Td</c>, <c>Th</c>) used
/// by the ported zkwebui classes (NumberBox calculator layout, NewPassPanel login table). They carry the component
/// children, style/sclass state and the dynamic HTML properties (border/cellpadding/cellspacing/colspan); the browser
/// rendering is not ported.
/// </summary>
public class Table : Component.HtmlBasedComponent
{
    private readonly Dictionary<string, string> dynamicProperties = [];

    /// <summary>Java zhtml <c>setDynamicProperty(String name, String value)</c>: an HTML attribute of the table.</summary>
    public void setDynamicProperty(string name, string value) => dynamicProperties[name] = value;

    /// <summary>Java zhtml <c>getDynamicProperty(String name)</c>.</summary>
    public string? getDynamicProperty(string name)
        => dynamicProperties.TryGetValue(name, out var value) ? value : null;

    /// <summary>The dynamic HTML properties (port-only accessor).</summary>
    public Dictionary<string, string> DynamicProperties => dynamicProperties;
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Tr</c>: a table row.</summary>
public class Tr : Component.HtmlBasedComponent
{
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Td</c>: a table cell.</summary>
public class Td : Component.HtmlBasedComponent
{
    private readonly Dictionary<string, string> dynamicProperties = [];

    /// <summary>Java zhtml <c>setDynamicProperty(String name, String value)</c> (e.g. colspan).</summary>
    public void setDynamicProperty(string name, string value) => dynamicProperties[name] = value;

    /// <summary>Java zhtml <c>getDynamicProperty(String name)</c>.</summary>
    public string? getDynamicProperty(string name)
        => dynamicProperties.TryGetValue(name, out var value) ? value : null;

    /// <summary>The dynamic HTML properties (port-only accessor).</summary>
    public Dictionary<string, string> DynamicProperties => dynamicProperties;
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Th</c>: a table header cell.</summary>
public class Th : Component.HtmlBasedComponent
{
    private readonly Dictionary<string, string> dynamicProperties = [];

    /// <summary>Java zhtml <c>setDynamicProperty(String name, String value)</c>.</summary>
    public void setDynamicProperty(string name, string value) => dynamicProperties[name] = value;

    /// <summary>Java zhtml <c>getDynamicProperty(String name)</c>.</summary>
    public string? getDynamicProperty(string name)
        => dynamicProperties.TryGetValue(name, out var value) ? value : null;
}

/// <summary>
/// Stand-in for <c>org.zkoss.zhtml.Text</c>: a text node (value, children of the ported Messagebox message panel).
/// </summary>
public class Text : Component.HtmlBasedComponent
{
    /// <summary>The text value (Java <c>getValue()</c>/<c>setValue(String)</c>).</summary>
    public string? Value { get; private set; }

    /// <summary>Java <c>getValue()</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java <c>setValue(String)</c>.</summary>
    public void setValue(string? value) => Value = value;
}

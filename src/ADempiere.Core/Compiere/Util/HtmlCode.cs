using System.IO;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Component that renders its registered elements as a single HTML fragment: an ordered, keyed collection of elements
/// whose rendering is their concatenation.
/// Port of <c>org.compiere.util.HtmlCode</c> (107 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitution</b>: the Java class extends the legacy ECS container
/// <c>org.adempiere.legacy.apache.ecs.MultiPartElement</c> and implements <c>Printable</c>. The port has no ECS layer, so
/// the same behaviour is expressed directly: elements are stored in insertion order (ECS's registry order), keyed reads
/// replace the previous element with the same key, and rendering is the concatenation of each element's rendering —
/// which is exactly what <c>MultiPartElement</c> does for a container whose tag text, start tag char and end tag char
/// are blank and that does not need a closing tag (the values this class's constructor sets).</para>
/// <para>Java's element type is ECS <c>Element</c>; here an element is either a string (already-rendered HTML) or any
/// object, rendered through its <see cref="object.ToString"/> unless it implements a nested
/// <see cref="IHtmlElement"/>.</para>
/// <para>The ECS setters called by the Java constructor (<c>setNeedClosingTag</c>, <c>setTagText</c>,
/// <c>setStartTagChar</c>, <c>setEndTagChar</c>) are not exposed: their only effect was to make the container render as a
/// bare concatenation, which is what <see cref="ToString()"/> does unconditionally. This is documented, not silent.</para>
/// </remarks>
public class HtmlCode
{
    /// <summary>Registered elements, in insertion order (Java ECS registry).</summary>
    private readonly List<KeyValuePair<string, object?>> elements = [];

    /// <summary>Renders as a container without a closing tag (the Java constructor's ECS setup).</summary>
    public HtmlCode()
    {
    }

    /// <summary>
    /// A renderable HTML element, the substitute for the ECS <c>Element</c>/<c>Printable</c> contract.
    /// </summary>
    public interface IHtmlElement
    {
        /// <summary>Renders this element (Java ECS <c>toString(PrintWriter)</c>).</summary>
        /// <returns>the HTML fragment.</returns>
        string ToHtml();
    }

    /// <summary>Adds or replaces an element under a key (Java <c>addElement(String, Element)</c>).</summary>
    /// <param name="hashcode">element key.</param>
    /// <param name="element">element.</param>
    /// <returns>this.</returns>
    public HtmlCode AddElement(string hashcode, object? element)
    {
        AddElementToRegistry(hashcode, element);
        return this;
    }

    /// <summary>Adds a string element under a key (Java <c>addElement(String, String)</c>).</summary>
    /// <param name="hashcode">element key.</param>
    /// <param name="element">element.</param>
    /// <returns>this.</returns>
    public HtmlCode AddElement(string hashcode, string? element)
    {
        AddElementToRegistry(hashcode, element);
        return this;
    }

    /// <summary>Adds an element (Java <c>addElement(Element)</c>).</summary>
    /// <param name="element">element.</param>
    /// <returns>this.</returns>
    public HtmlCode AddElement(object? element)
    {
        AddElementToRegistry(element);
        return this;
    }

    /// <summary>Adds a string element (Java <c>addElement(String)</c>).</summary>
    /// <param name="element">element.</param>
    /// <returns>this.</returns>
    public HtmlCode AddElement(string? element)
    {
        AddElementToRegistry(element);
        return this;
    }

    /// <summary>Removes the element stored under a key (Java <c>removeElement</c>).</summary>
    /// <param name="hashcode">element key.</param>
    /// <returns>this.</returns>
    public HtmlCode RemoveElement(string hashcode)
    {
        RemoveElementFromRegistry(hashcode);
        return this;
    }

    /// <summary>Renders all registered elements in insertion order.</summary>
    /// <returns>the concatenated HTML.</returns>
    public override string ToString()
    {
        var builder = new StringBuilder();
        foreach (var element in elements)
        {
            builder.Append(RenderElement(element.Value));
        }

        return builder.ToString();
    }

    /// <summary>Writes the rendered HTML (ECS <c>print(PrintWriter)</c>).</summary>
    /// <param name="writer">target writer.</param>
    public void Print(TextWriter writer) => writer.Write(ToString());

    /// <summary>Adds or replaces an element under a key (ECS <c>addElementToRegistry</c>).</summary>
    /// <param name="hashcode">element key.</param>
    /// <param name="element">element.</param>
    private void AddElementToRegistry(string? hashcode, object? element)
    {
        if (string.IsNullOrEmpty(hashcode))
        {
            return;
        }

        for (var i = 0; i < elements.Count; i++)
        {
            if (elements[i].Key == hashcode)
            {
                elements[i] = new KeyValuePair<string, object?>(hashcode, element);
                return;
            }
        }

        elements.Add(new KeyValuePair<string, object?>(hashcode, element));
    }

    /// <summary>Adds an element under a generated key (ECS <c>addElementToRegistry(Element)</c>).</summary>
    /// <param name="element">element.</param>
    private void AddElementToRegistry(object? element)
        => AddElementToRegistry(elements.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), element);

    /// <summary>Removes the element stored under a key (ECS <c>removeElementFromRegistry</c>).</summary>
    /// <param name="hashcode">element key.</param>
    private void RemoveElementFromRegistry(string? hashcode)
    {
        for (var i = 0; i < elements.Count; i++)
        {
            if (elements[i].Key == hashcode)
            {
                elements.RemoveAt(i);
                return;
            }
        }
    }

    /// <summary>Renders one element.</summary>
    /// <param name="element">element.</param>
    /// <returns>the HTML fragment.</returns>
    private static string RenderElement(object? element) => element switch
    {
        null => string.Empty,
        string text => text,
        IHtmlElement htmlElement => htmlElement.ToHtml(),
        _ => element.ToString() ?? string.Empty,
    };
}

using System.Text;

namespace Compiere.Util;

/// <summary>
/// XHTML Document.
/// Port of <c>org.compiere.util.WebDoc</c> (405 lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the document structure. <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>OutputStream</c> →
/// <see cref="Stream"/>; <c>PrintWriter</c> → <see cref="TextWriter"/>; <c>System.out</c> in the Java test harness is
/// omitted with it.
/// <para>
/// Substitutions for the absent ECS HTML library (deliberately not invented as a framework, exactly like the
/// <c>LogRecord</c> stand-in of <c>CLogErrorBuffer</c>):
/// <list type="bullet">
/// <item><c>org.adempiere.legacy.apache.ecs.Element</c> and the <c>xhtml</c> element classes are not ported. The element
/// contract that <see cref="WebDoc"/> uses is carried by this class: <see cref="Element"/> is the tree node (tag name,
/// ordered attributes, children/raw text, <see cref="Element.Output(TextWriter)"/>), and the nested
/// <see cref="Html"/>, <see cref="Head"/>, <see cref="Body"/>, <see cref="Title"/>, <see cref="Link"/>,
/// <see cref="Script"/>, <see cref="Meta"/>, <see cref="Table"/>, <see cref="Tr"/>, <see cref="Td"/>, <see cref="H1"/>,
/// <see cref="A"/>, <see cref="Img"/>, <see cref="Input"/> and <see cref="StoredHtmlSrc"/> classes reproduce the ECS
/// constructors/fluent setters the Java code calls (an ECS method returns the receiver as <c>Element</c>; the port does
/// the same). The types <see cref="Table"/>/<see cref="Tr"/>/<see cref="Td"/>/<see cref="Element"/> are public because
/// the Java class returns them from its public accessors; the rest are internal to this class.</item>
/// <item>ECS serialization itself (the element registry, the case conversion and the output filters/pretty printing) is
/// not reproduced. <see cref="ToString"/> renders the same tree with lowercase tag names, quoted attributes and the
/// single-part elements without a closing tag; raw text added with <c>addElement(String)</c> (the <see cref="NBSP"/>
/// non-breaking space, the forward script) is written unchanged, exactly as ECS wrote the printable text it was given.
/// <see cref="Output(Stream)"/> writes UTF-8 without BOM (Java's <c>html.output(OutputStream)</c> used the default
/// encoding).</item>
/// <item><c>org.compiere.util.StoredHtmlSrc</c> loads the <c>STYLE</c> text from the classpath. Neither a classpath nor
/// the resource loader is ported; <see cref="StoredHtmlSrc"/> therefore logs the same "failed to load html-src" warning
/// and keeps the empty tag text, which is what the Java class itself does when the resource is missing.</item>
/// <item><c>AlignType</c> is a String-constant interface in ECS; only the four values this class passes
/// (<see cref="CENTER"/>, <see cref="LEFT"/>, <see cref="RIGHT"/>, <see cref="MIDDLE"/>) are declared, as a private
/// constant holder.</item>
/// <item><c>WebEnv.getLogo()</c> is not ported (it returned an ECS <c>img</c>); <see cref="SetUp"/> reproduces it inline
/// from the ported <see cref="WebEnv.GetLogoURL"/> with the same alignment and alt text.</item>
/// <item><c>WebUtil.createClosePopupButton(ctx)</c> is not ported in <see cref="WebUtil"/>; <see cref="AddPopupClose"/>
/// reproduces the Java body (the localized "Close" text from <see cref="Msg.GetMsg(IDictionary{string,object},
/// string)"/>, the button input, its id/class/title and <c>self.close();return false;</c> on-click) so the popup footer
/// keeps the complete Java layout.</item>
/// <item><c>title.equals("")</c> in <see cref="SetUp"/> dereferences the title: Java's <c>create(boolean)</c> passes a
/// <see langword="null"/> title and reaches this line only with <c>plain=false</c> + <c>javaClient=false</c>, where Java
/// throws a NullPointerException. The port keeps that with the null-forgiving marker (<c>title!</c>).</item>
/// <item>The Java <c>main(String[])</c> test harness is omitted (it only printed a sample document).</item>
/// </list>
/// </para>
/// </remarks>
public class WebDoc
{
    /// <summary>Non breaking Space.</summary>
    public static readonly string NBSP = "&nbsp;";

    /// <summary>Logging.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebDoc));

    /// <summary>ECS AlignType values used by this class (the ECS interface declares String constants).</summary>
    private static class AlignType
    {
        /// <summary>Left alignment.</summary>
        public const string LEFT = "left";

        /// <summary>Center alignment.</summary>
        public const string CENTER = "center";

        /// <summary>Right alignment.</summary>
        public const string RIGHT = "right";

        /// <summary>Middle (vertical) alignment.</summary>
        public const string MIDDLE = "middle";
    }

    /// <summary>
    /// Create styled Document with Title.
    /// </summary>
    /// <param name="plain">If true adds standard.css and standard.js.</param>
    /// <param name="title">Optional header title and h1.</param>
    /// <param name="javaClient">True if Java Client - browser otherwise.</param>
    /// <returns>Document.</returns>
    public static WebDoc Create(bool plain, string? title, bool javaClient)
    {
        var doc = new WebDoc();
        doc.SetUp(plain, javaClient, title);
        return doc;
    }   //  create

    /// <summary>
    /// Create Document.
    /// </summary>
    /// <param name="plain">If true adds stylesheet and standard js.</param>
    /// <returns>Document.</returns>
    public static WebDoc Create(bool plain)
    {
        return Create(plain, null, false);
    }   //  create

    /// <summary>
    /// Create styled popup Document with Title.
    /// </summary>
    /// <param name="title">Header title and h1.</param>
    /// <returns>Document.</returns>
    public static WebDoc CreatePopup(string title)
    {
        var doc = Create(title);
        doc.GetHead().AddElement(new Script(null, "/adempiere/js/window.js"));
        //doc.getHead().addElement(new script((Element)null, "/adempiere/js/Calendar-setup.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/js/calendar.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/js/table.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/lang/calendar-en.js"));
        doc.GetHead().AddElement(new Link("/adempiere/css/window.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.GetHead().AddElement(new Link("/adempiere/css/popup.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.GetHead().AddElement(new Link("/adempiere/css/table.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.GetHead().AddElement(new Link("/adempiere/css/calendar-blue.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.SetClasses("popupTable", "popupHeader");
        doc.GetTable()!.SetCellSpacing(0);

        return doc;
    }   //  createPopup

    /// <summary>
    /// Create styled window Document with Title.
    /// </summary>
    /// <param name="title">Header title and h1.</param>
    /// <returns>Document.</returns>
    public static WebDoc CreateWindow(string title)
    {
        var doc = Create(title);

        doc.GetHead().AddElement(new Script(null, "/adempiere/js/window.js"));
        //doc.getHead().addElement(new Script((Element)null, "/adempiere/js/Calendar-setup.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/js/calendar.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/js/table.js"));
        doc.GetHead().AddElement(new Script(null, "/adempiere/lang/calendar-en.js"));
        doc.GetHead().AddElement(new Link("/adempiere/css/window.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.GetHead().AddElement(new Link("/adempiere/css/calendar-blue.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.GetHead().AddElement(new Link("/adempiere/css/table.css", Link.REL_STYLESHEET, Link.TYPE_CSS));
        doc.SetClasses("windowTable", "windowHeader");
        doc.GetTable()!.SetCellSpacing(0);
        return doc;
    }   //  createWindow

    /// <summary>
    /// Create styled web Document with Title.
    /// </summary>
    /// <param name="title">Optional header title and h1.</param>
    /// <returns>Document.</returns>
    public static WebDoc Create(string title)
    {
        return Create(false, title, false);
    }   //  create

    private readonly Html m_html = new();
    private readonly Head m_head = new();
    private readonly Body m_body = new();
    private Table? m_table = null;
    private Tr? m_topRow = null;
    private Td? m_topRight = null;
    private Td? m_topLeft = null;

    /// <summary>
    /// Create new XHTML Document structure.
    /// </summary>
    private WebDoc()
    {
    }   //  WDoc

    /// <summary>
    /// Set up Document.
    /// </summary>
    /// <param name="plain">If true adds stylesheet and standard js.</param>
    /// <param name="javaClient">True if Java Client - browser otherwise.</param>
    /// <param name="title">Header title and h1.</param>
    private void SetUp(bool plain, bool javaClient, string? title)
    {
        m_html.AddElement(m_head);
        m_html.AddElement(m_body);
        m_body.AddElement(new A().SetName("top"));
        if (title is not null)
        {
            m_head.AddElement(new Title(title));
        }

        if (plain)
        {
            return;
        }

        //	css, js
        if (javaClient)
        {
            m_head.AddElement(new StoredHtmlSrc("STYLE", "org/compiere/images/standard.css"));
        }
        else
        {
            m_head.AddElement(new Link(WebEnv.GetStylesheetURL(), Link.REL_STYLESHEET, Link.TYPE_CSS));
            m_head.AddElement(new Script(null, WebEnv.GetBaseDirectory("/js/standard.js")));
        }

        m_head.AddElement(new Meta().SetHttpEquiv("Content-Type", "text/html; charset=UTF-8"));
        m_head.AddElement(new Meta().SetName("description", "ADempiere HTML UI"));

        m_table = new Table("0", "0", "0", "100%", null);	//	spacing 2
        m_topRow = new Tr();
        //	Title
        //Start Modification Rob
        m_topLeft = new Td();
        if (title is null)
        {
            m_topLeft.AddElement(NBSP);
        }
        else
        {
            m_topLeft.AddElement(new H1(title));
        }

        m_topRow.AddElement(m_topLeft);
        //	Logo
        m_topRight = new Td();
        m_topRight.SetAlign("right");

        if (javaClient)
        {
            m_topRight.AddElement(new Img("res:org/compiere/images/AD10030.png")
                .SetAlign(AlignType.RIGHT).SetAlt("ADempiere"));
        }
        else
        {
            if (title!.Length == 0)
            {
                //	WebEnv.getLogo() (not ported) reproduced inline (see the type remarks).
                m_topRight.AddElement(new Img(WebEnv.GetLogoURL())
                    .SetAlign(AlignType.RIGHT).SetAlt("&copy; Jorg Janke/adempiere"));
            }
            else
            {
                m_topRight.AddElement(new H1(title));
            }
        }

        m_topRow.AddElement(m_topRight);
        m_table.AddElement(m_topRow);
        //
        m_body.AddElement(m_table);
    }   //  setUp

    /// <summary>
    /// Set css Classes.
    /// </summary>
    /// <param name="tableClass">Optional class for table.</param>
    /// <param name="tdClass">Optional class for left/right td.</param>
    public void SetClasses(string? tableClass, string? tdClass)
    {
        if (m_table is not null && tableClass is not null)
        {
            m_table.SetClass(tableClass);
        }

        if (m_topLeft is not null && tdClass is not null)
        {
            m_topLeft.SetClass(tdClass);
        }

        if (m_topRight is not null && tdClass is not null)
        {
            m_topRight.SetClass(tdClass);
        }
    }	//	setClasses

    /// <summary>
    /// Get Body.
    /// </summary>
    /// <returns>Body.</returns>
    public Body GetBody()
    {
        return m_body;
    }   //  getBody

    /// <summary>
    /// Get Head.
    /// </summary>
    /// <returns>Header.</returns>
    public Head GetHead()
    {
        return m_head;
    }   //  getHead

    /// <summary>
    /// Get Table (no class set).
    /// </summary>
    /// <returns>Table.</returns>
    public Table? GetTable()
    {
        return m_table;
    }	//	getTable

    /// <summary>
    /// Get Table Row (no class set).
    /// </summary>
    /// <returns>Table row.</returns>
    public Tr? GetTopRow()
    {
        return m_topRow;
    }	//	getTopRow

    /// <summary>
    /// Get Table Data Left (no class set).
    /// </summary>
    /// <returns>Table data.</returns>
    public Td? GetTopLeft()
    {
        return m_topLeft;
    }	//	getTopLeft

    /// <summary>
    /// Get Table Data Right (no class set).
    /// </summary>
    /// <returns>Table data.</returns>
    public Td? GetTopRight()
    {
        return m_topRight;
    }	//	getTopRight

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>String.</returns>
    public override string ToString()
    {
        return m_html.ToString();
    }   //  toString

    /// <summary>
    /// Output Document.
    /// </summary>
    /// <param name="output">Output stream.</param>
    public void Output(Stream output)
    {
        //	Java: m_html.output(out) — the writer is left open, the caller owns the stream.
        using var writer = new StreamWriter(output, new UTF8Encoding(false), 1024, leaveOpen: true);
        m_html.Output(writer);
        writer.Flush();
    }   //  output

    /// <summary>
    /// Output Document.
    /// </summary>
    /// <param name="output">Output writer.</param>
    public void Output(TextWriter output)
    {
        m_html.Output(output);
    }   //  output

    /// <summary>
    /// Add Popup Center.
    /// </summary>
    /// <param name="nowrap">Set nowrap in td.</param>
    /// <returns>Null or center single td.</returns>
    public Td? AddPopupCenter(bool nowrap)
    {
        if (m_table is null)
        {
            return null;
        }

        //
        var center = new Td("popupCenter", AlignType.CENTER, AlignType.MIDDLE, nowrap);
        center.SetColSpan(2);
        m_table.AddElement(new Tr()
            .AddElement(center));
        return center;
    }	//	addPopupCenter

    /// <summary>
    /// Add Popup Close Footer.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Null or array with left/right td.</returns>
    public Td[]? AddPopupClose(IDictionary<string, object?>? ctx)
    {
        var button = CreateClosePopupButton(ctx);
        if (m_table is null)
        {
            m_body.AddElement(button);
            return null;
        }

        //
        var left = new Td("popupFooter", AlignType.LEFT, AlignType.MIDDLE, false, null);
        var right = new Td("popupFooter", AlignType.RIGHT, AlignType.MIDDLE, false, button);
        m_table.AddElement(new Tr()
            .AddElement(left)
            .AddElement(right));
        return new[] { left, right };
    }	//	addPopupClose

    /// <summary>
    /// Add Window Center.
    /// </summary>
    /// <param name="nowrap">Set no wrap in td.</param>
    /// <returns>Empty single center td.</returns>
    public Td? AddWindowCenter(bool nowrap)
    {
        if (m_table is null)
        {
            return null;
        }

        //
        var center = new Td("windowCenter", AlignType.CENTER, AlignType.MIDDLE, nowrap);
        center.SetColSpan(2);
        m_table.AddElement(new Tr()
            .AddElement(center));
        return center;
    }	//	addWindowCenter

    /// <summary>
    /// Add Window Footer.
    /// </summary>
    /// <returns>Null or array with empty left/right td.</returns>
    public Td[]? AddWindowFooters()
    {
        if (m_table is null)
        {
            return null;
        }

        //
        var left = new Td("windowFooter", AlignType.LEFT, AlignType.MIDDLE, false);
        var right = new Td("windowFooter", AlignType.RIGHT, AlignType.MIDDLE, false);
        m_table.AddElement(new Tr()
            .AddElement(left)
            .AddElement(right));
        return new[] { left, right };
    }	//	addWindowFooters

    /// <summary>
    /// Add Window Footer.
    /// </summary>
    /// <returns>Empty single center td.</returns>
    public Td? AddWindowFooter()
    {
        if (m_table is null)
        {
            return null;
        }

        //
        var center = new Td("windowFooter", AlignType.CENTER, AlignType.MIDDLE, false);
        m_table.AddElement(new Tr()
            .AddElement(center));
        return center;
    }	//	addWindowFooter

    /// <summary>
    /// Reproduction of <c>WebUtil.createClosePopupButton(ctx)</c> (not ported in <see cref="WebUtil"/>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The close button element.</returns>
    private static Element CreateClosePopupButton(IDictionary<string, object?>? ctx)
    {
        var text = "Close";
        if (ctx is not null)
        {
            text = Msg.GetMsg(ctx, "Close");
        }

        var close = new Input("button", text, "  " + text);
        close.SetID(text);
        close.SetClass("closebtn");
        close.SetTitle("Close PopUp");	//	Help
        //close.setOnClick ("closePopup();return false;");
        close.SetOnClick("self.close();return false;");
        return close;
    }	//	getClosePopupButton

    /**************************************************************************
     * 	The ECS element contract used by this class (the ECS library is absent)
     *************************************************************************/

    /// <summary>
    /// HTML element tree node (stand-in for <c>org.adempiere.legacy.apache.ecs.Element</c>).
    /// </summary>
    /// <remarks>
    /// Holds the lowercase tag name, the attributes in insertion order and the children (elements and raw text). The
    /// fluent setters return <see cref="Element"/>, like the ECS methods they replace, so the Java call chains are kept.
    /// </remarks>
    public class Element
    {
        private readonly string m_elementType;
        private readonly List<KeyValuePair<string, string?>> m_attributes = new();
        private readonly List<object> m_elements = new();
        private readonly bool m_needClosingTag = true;

        /// <summary>Creates an element with <paramref name="elementType"/>.</summary>
        /// <param name="elementType">Tag name.</param>
        /// <param name="needClosingTag">Whether a closing tag is written.</param>
        protected Element(string elementType, bool needClosingTag = true)
        {
            m_elementType = elementType;
            m_needClosingTag = needClosingTag;
        }

        /// <summary>Adds a child element.</summary>
        /// <param name="value">Child element (Java <c>addElement(Element)</c>).</param>
        /// <returns>This element.</returns>
        public Element AddElement(Element? value)
        {
            if (value is not null)
            {
                m_elements.Add(value);
            }

            return this;
        }

        /// <summary>Adds raw text (Java <c>addElement(String)</c>).</summary>
        /// <param name="value">Text.</param>
        /// <returns>This element.</returns>
        public Element AddElement(string? value)
        {
            if (value is not null)
            {
                m_elements.Add(value);
            }

            return this;
        }

        /// <summary>Sets the <c>class</c> attribute.</summary>
        /// <param name="value">Class name.</param>
        /// <returns>This element.</returns>
        public Element SetClass(string? value)
        {
            AddAttribute("class", value);
            return this;
        }

        /// <summary>Sets the <c>id</c> attribute.</summary>
        /// <param name="value">Id.</param>
        /// <returns>This element.</returns>
        public Element SetID(string? value)
        {
            AddAttribute("id", value);
            return this;
        }

        /// <summary>Sets the <c>title</c> attribute.</summary>
        /// <param name="value">Title.</param>
        /// <returns>This element.</returns>
        public Element SetTitle(string? value)
        {
            AddAttribute("title", value);
            return this;
        }

        /// <summary>Sets the <c>align</c> attribute.</summary>
        /// <param name="value">Alignment.</param>
        /// <returns>This element.</returns>
        public Element SetAlign(string? value)
        {
            AddAttribute("align", value);
            return this;
        }

        /// <summary>Sets the <c>valign</c> attribute.</summary>
        /// <param name="value">Vertical alignment.</param>
        /// <returns>This element.</returns>
        public Element SetVAlign(string? value)
        {
            AddAttribute("valign", value);
            return this;
        }

        /// <summary>Sets the <c>nowrap</c> attribute.</summary>
        /// <param name="nowrap">No wrap.</param>
        /// <returns>This element.</returns>
        public Element SetNoWrap(bool nowrap)
        {
            if (nowrap)
            {
                AddAttribute("nowrap", "nowrap");
            }

            return this;
        }

        /// <summary>Sets the <c>colspan</c> attribute.</summary>
        /// <param name="colspan">Column span.</param>
        /// <returns>This element.</returns>
        public Element SetColSpan(int colspan)
        {
            AddAttribute("colspan", colspan.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return this;
        }

        /// <summary>Sets the <c>name</c> attribute.</summary>
        /// <param name="value">Name.</param>
        /// <returns>This element.</returns>
        public Element SetName(string? value)
        {
            AddAttribute("name", value);
            return this;
        }

        /// <summary>Sets the <c>alt</c> attribute.</summary>
        /// <param name="value">Alternate text.</param>
        /// <returns>This element.</returns>
        public Element SetAlt(string? value)
        {
            AddAttribute("alt", value);
            return this;
        }

        /// <summary>Sets the <c>onclick</c> attribute.</summary>
        /// <param name="value">Script.</param>
        /// <returns>This element.</returns>
        public Element SetOnClick(string? value)
        {
            AddAttribute("onclick", value);
            return this;
        }

        /// <summary>Sets an attribute (later values replace earlier ones, as ECS does).</summary>
        /// <param name="name">Attribute name.</param>
        /// <param name="value">Attribute value.</param>
        /// <returns>This element.</returns>
        protected Element AddAttribute(string name, string? value)
        {
            for (var i = 0; i < m_attributes.Count; i++)
            {
                if (m_attributes[i].Key.Equals(name, StringComparison.Ordinal))
                {
                    m_attributes[i] = new KeyValuePair<string, string?>(name, value);
                    return this;
                }
            }

            m_attributes.Add(new KeyValuePair<string, string?>(name, value));
            return this;
        }

        /// <summary>Writes the element and its children.</summary>
        /// <param name="output">Output writer.</param>
        public virtual void Output(TextWriter output)
        {
            output.Write('<');
            output.Write(m_elementType);
            foreach (var attribute in m_attributes)
            {
                output.Write(' ');
                output.Write(attribute.Key);
                output.Write("=\"");
                output.Write(EscapeAttribute(attribute.Value));
                output.Write('"');
            }

            output.Write('>');
            if (!m_needClosingTag)
            {
                return;
            }

            foreach (var element in m_elements)
            {
                if (element is Element child)
                {
                    child.Output(output);
                }
                else
                {
                    output.Write(element);
                }
            }

            output.Write("</");
            output.Write(m_elementType);
            output.Write('>');
        }   //  output

        /// <inheritdoc />
        public override string ToString()
        {
            using var writer = new StringWriter();
            Output(writer);
            return writer.ToString();
        }

        /// <summary>Escapes an attribute value for output.</summary>
        /// <param name="value">Value.</param>
        /// <returns>Escaped value.</returns>
        private static string EscapeAttribute(string? value)
        {
            if (value is null)
            {
                return "";
            }

            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"':
                        sb.Append("&quot;");
                        break;
                    case '&':
                        sb.Append("&amp;");
                        break;
                    case '<':
                        sb.Append("&lt;");
                        break;
                    case '>':
                        sb.Append("&gt;");
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }

            return sb.ToString();
        }
    }

    /// <summary>Text-only element (Java ECS <c>StringElement</c>) for <c>title</c>/<c>h1</c>.</summary>
    private class TextElement : Element
    {
        /// <summary>Creates the element from <paramref name="elementType"/> and its text.</summary>
        /// <param name="elementType">Tag name.</param>
        /// <param name="text">Tag text.</param>
        public TextElement(string elementType, string? text)
            : base(elementType)
        {
            AddElement(text);
        }
    }

    /// <summary>Single-part element (Java ECS <c>SinglePartElement</c>): no closing tag.</summary>
    private class SinglePartElement : Element
    {
        /// <summary>Creates the element.</summary>
        /// <param name="elementType">Tag name.</param>
        public SinglePartElement(string elementType)
            : base(elementType, needClosingTag: false)
        {
        }
    }

    /// <summary>The document element (Java ECS <c>html</c>).</summary>
    private sealed class Html : Element
    {
        /// <summary>Creates the document element.</summary>
        public Html()
            : base("html")
        {
            AddAttribute("xmlns", "http://www.w3.org/1999/xhtml");
        }
    }

    /// <summary>The document head.</summary>
    public sealed class Head : Element
    {
        /// <summary>Creates the head element.</summary>
        public Head()
            : base("head")
        {
        }
    }

    /// <summary>The document body.</summary>
    public sealed class Body : Element
    {
        /// <summary>Creates the body element.</summary>
        public Body()
            : base("body")
        {
        }
    }

    /// <summary>The document title element.</summary>
    private sealed class Title : TextElement
    {
        /// <summary>Creates the title.</summary>
        /// <param name="title">Title text.</param>
        public Title(string? title)
            : base("title", title)
        {
        }
    }

    /// <summary>The <c>h1</c> element.</summary>
    private sealed class H1 : TextElement
    {
        /// <summary>Creates the heading.</summary>
        /// <param name="text">Heading text.</param>
        public H1(string? text)
            : base("h1", text)
        {
        }
    }

    /// <summary>The <c>a</c> element.</summary>
    private sealed class A : Element
    {
        /// <summary>Creates the anchor.</summary>
        public A()
            : base("a")
        {
        }
    }

    /// <summary>The <c>link</c> element.</summary>
    private sealed class Link : SinglePartElement
    {
        /// <summary>Stylesheet relation.</summary>
        public const string REL_STYLESHEET = "stylesheet";

        /// <summary>CSS type.</summary>
        public const string TYPE_CSS = "text/css";

        /// <summary>Creates the link.</summary>
        /// <param name="href">Target.</param>
        /// <param name="rel">Relation.</param>
        /// <param name="type">Type.</param>
        public Link(string? href, string? rel, string? type)
            : base("link")
        {
            AddAttribute("href", href);
            AddAttribute("rel", rel);
            AddAttribute("type", type);
        }
    }

    /// <summary>The <c>script</c> element.</summary>
    private sealed class Script : Element
    {
        /// <summary>Creates the script.</summary>
        /// <param name="element">Optional content.</param>
        /// <param name="src">Source URL.</param>
        public Script(Element? element, string? src)
            : base("script")
        {
            if (element is not null)
            {
                AddElement(element);
            }

            AddAttribute("src", src);
        }
    }

    /// <summary>The <c>meta</c> element.</summary>
    private sealed class Meta : SinglePartElement
    {
        /// <summary>Creates the meta element.</summary>
        public Meta()
            : base("meta")
        {
        }

        /// <summary>Sets <c>http-equiv</c> and <c>content</c>.</summary>
        /// <param name="httpEquiv">HTTP equivalent.</param>
        /// <param name="content">Content.</param>
        /// <returns>This element.</returns>
        public Element SetHttpEquiv(string? httpEquiv, string? content)
        {
            AddAttribute("http-equiv", httpEquiv);
            AddAttribute("content", content);
            return this;
        }

        /// <summary>Sets <c>name</c> and <c>content</c>.</summary>
        /// <param name="name">Name.</param>
        /// <param name="content">Content.</param>
        /// <returns>This element.</returns>
        public Element SetName(string? name, string? content)
        {
            AddAttribute("name", name);
            AddAttribute("content", content);
            return this;
        }
    }

    /// <summary>The <c>img</c> element.</summary>
    private sealed class Img : SinglePartElement
    {
        /// <summary>Creates the image.</summary>
        /// <param name="src">Source URL.</param>
        public Img(string? src)
            : base("img")
        {
            AddAttribute("src", src);
        }
    }

    /// <summary>The <c>table</c> element.</summary>
    public sealed class Table : Element
    {
        /// <summary>Creates the table (Java ECS 5-argument constructor).</summary>
        /// <param name="border">Border.</param>
        /// <param name="cellSpacing">Cell spacing.</param>
        /// <param name="cellPadding">Cell padding.</param>
        /// <param name="width">Width.</param>
        /// <param name="className">Optional class name.</param>
        public Table(string? border, string? cellSpacing, string? cellPadding, string? width, string? className)
            : base("table")
        {
            AddAttribute("border", border);
            AddAttribute("cellspacing", cellSpacing);
            AddAttribute("cellpadding", cellPadding);
            if (width is not null)
            {
                AddAttribute("width", width);
            }
            if (className is not null)
            {
                AddAttribute("class", className);
            }
        }

        /// <summary>Sets the <c>cellspacing</c> attribute.</summary>
        /// <param name="cellSpacing">Cell spacing.</param>
        /// <returns>This element.</returns>
        public Element SetCellSpacing(int cellSpacing)
        {
            AddAttribute("cellspacing", cellSpacing.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return this;
        }
    }

    /// <summary>The <c>tr</c> element.</summary>
    public sealed class Tr : Element
    {
        /// <summary>Creates the table row.</summary>
        public Tr()
            : base("tr")
        {
        }
    }

    /// <summary>The <c>td</c> element.</summary>
    public sealed class Td : Element
    {
        /// <summary>Creates the table data cell.</summary>
        public Td()
            : base("td")
        {
        }

        /// <summary>Creates the table data cell (Java ECS 4-argument constructor).</summary>
        /// <param name="className">Class name.</param>
        /// <param name="hAlign">Horizontal alignment.</param>
        /// <param name="vAlign">Vertical alignment.</param>
        /// <param name="nowrap">No wrap.</param>
        public Td(string? className, string? hAlign, string? vAlign, bool nowrap)
            : this()
        {
            if (className is not null)
            {
                AddAttribute("class", className);
            }

            if (hAlign is not null)
            {
                AddAttribute("align", hAlign);
            }

            if (vAlign is not null)
            {
                SetVAlign(vAlign);
            }

            SetNoWrap(nowrap);
        }

        /// <summary>Creates the table data cell with content (Java ECS 5-argument constructor).</summary>
        /// <param name="className">Class name.</param>
        /// <param name="hAlign">Horizontal alignment.</param>
        /// <param name="vAlign">Vertical alignment.</param>
        /// <param name="nowrap">No wrap.</param>
        /// <param name="value">Optional content; a null value becomes the non-breaking space, as in Java.</param>
        public Td(string? className, string? hAlign, string? vAlign, bool nowrap, Element? value)
            : this(className, hAlign, vAlign, nowrap)
        {
            if (value is null)
            {
                AddElement(NBSP);
            }
            else
            {
                AddElement(value);
            }
        }
    }

    /// <summary>
    /// The <c>input</c> element.
    /// </summary>
    private sealed class Input : SinglePartElement
    {
        /// <summary>Creates the input (Java ECS <c>input(String, String, String)</c>).</summary>
        /// <param name="type">Type.</param>
        /// <param name="name">Name.</param>
        /// <param name="value">Value.</param>
        public Input(string? type, string? name, string? value)
            : base("input")
        {
            AddAttribute("type", type);
            AddAttribute("name", name);
            AddAttribute("value", value);
        }
    }

    /// <summary>
    /// Stand-in for <c>org.compiere.util.StoredHtmlSrc</c>: an element whose tag text is a stored resource.
    /// </summary>
    /// <remarks>
    /// Java reads the resource from the classpath; no classpath/resource loader is ported, so the same
    /// "failed to load html-src" warning is logged and the tag text stays empty (Java's behaviour when the resource is
    /// missing).
    /// </remarks>
    private sealed class StoredHtmlSrc : Element
    {
        /// <summary>Creates the element.</summary>
        /// <param name="elementType">Tag name (e.g. STYLE).</param>
        /// <param name="srcLocation">Resource path.</param>
        public StoredHtmlSrc(string elementType, string srcLocation)
            : base(elementType.ToLowerInvariant())
        {
            Log.Warning("failed to load html-src: " + srcLocation);
        }
    }
}   //  WDoc

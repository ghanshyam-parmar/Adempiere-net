using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.report;

    /// <summary>Port of <c>org.adempiere.webui.report.HTMLExtension</c> (141 J): the HTML report extension (the ECS element
    /// layer it decorates is not ported; the Core <see cref="Compiere.Print.IHTMLExtension"/> contract is implemented).</summary>
    public class HTMLExtension : Compiere.Print.IHTMLExtension
    {
        /// <summary>The context path.</summary>
        public string? contextPath { get; }

        /// <summary>The class prefix.</summary>
        public string? classPrefix { get; }

        /// <summary>The component id.</summary>
        public string? componentId { get; }

        /// <summary>Java ctor.</summary>
        public HTMLExtension(string? contextPath, string? classPrefix, string? componentId)
        {
            this.contextPath = contextPath;
            this.classPrefix = classPrefix;
            this.componentId = componentId;
        }

        /// <summary>Java <c>getClassPrefix()</c>.</summary>
        public string? getClassPrefix() => classPrefix;

        /// <summary>Java <c>getScriptURL()</c>.</summary>
        public string? getScriptURL() => contextPath is null ? null : contextPath + "/js/report.js";

        /// <summary>Java <c>getStyleURL()</c>.</summary>
        public string? getStyleURL() => contextPath is null ? null : contextPath + "/css/report.css";

        /// <summary>Java <c>getComponentId()</c>.</summary>
        public string? getComponentId() => componentId;

        /// <summary>Java <c>extendIDColumn(int row, ConcreteElement columnElement, a href, PrintDataElement dataElement,
        /// MPrintFormatItem pfi, int AD_PInstance_ID)</c>: builds the column menu (window / report / process entries).
        /// The ECS element tree (ConcreteElement/a/div/img) is not ported - the report HTML exporter writes plain strings
        /// - so the element decoration is a documented gap here and the signature keeps the element arguments as objects.</summary>
        public void extendIDColumn(int row, object? columnElement, object? href, Compiere.Print.PrintDataElement dataElement,
            Compiere.Print.MPrintFormatItem? pfi, int AD_PInstance_ID)
        {
            _ = row;
            _ = columnElement;
            _ = href;
            _ = dataElement;
            _ = pfi;
            _ = AD_PInstance_ID;
        }

        /// <summary>Java <c>extendRowElement(ConcreteElement row, PrintData printData)</c>: adds the drill-across double
        /// click on the row key. The ECS row element is not ported (see <see cref="extendIDColumn"/>).</summary>
        public void extendRowElement(object? row, Compiere.Print.PrintData printData)
        {
            _ = row;
            _ = printData;
        }

        /// <inheritdoc />
        public string? GetClassPrefix() => getClassPrefix();

        /// <inheritdoc />
        public string? GetStyleURL() => getStyleURL();

        /// <inheritdoc />
        public string? GetScriptURL() => getScriptURL();

        /// <inheritdoc />
        public string GetComponentId() => componentId ?? string.Empty;

        /// <inheritdoc />
        public void ExtendRowElement(object row, Compiere.Print.PrintData printData) => extendRowElement(row, printData);

        /// <inheritdoc />
        public void ExtendIDColumn(int row, object columnElement, object href, Compiere.Print.PrintDataElement dataElement,
            Compiere.Print.MPrintFormatItem pfi, int AD_PInstace_ID)
            => extendIDColumn(row, columnElement, href, dataElement, pfi, AD_PInstace_ID);
    }

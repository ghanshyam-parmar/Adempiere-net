using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.report;

    /// <summary>Port of <c>org.adempiere.webui.report.HTMLExtension</c> (141 J, partial): the HTML report extension.</summary>
    public class HTMLExtension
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
        public string? getScriptURL() => null;

        /// <summary>Java <c>getStyleURL()</c>.</summary>
        public string? getStyleURL() => null;

        /// <summary>Java <c>getComponentId()</c>.</summary>
        public string? getComponentId() => componentId;
    }

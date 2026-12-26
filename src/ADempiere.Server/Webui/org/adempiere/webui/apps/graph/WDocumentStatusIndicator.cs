using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WDocumentStatusIndicator</c> (124 J, partial): the document-status indicator.</summary>
    public class WDocumentStatusIndicator
    {
        /// <summary>The document status (Java getDocumentStatus).</summary>
        public object? documentStatus { get; }

        /// <summary>Java ctor.</summary>
        public WDocumentStatusIndicator(object? documentStatus) => this.documentStatus = documentStatus;

        /// <summary>The status count (Java statusCount).</summary>
        public int statusCount { get; private set; }

        /// <summary>The status label (Java Label statusLabel).</summary>
        public Component.Label? statusLabel { get; private set; }

        /// <summary>Java <c>getDocumentStatus()</c>.</summary>
        public object? getDocumentStatus() => documentStatus;

        /// <summary>Java <c>init()</c>: the label + name button (ZK Hbox build-up substituted).</summary>
        private void init()
        {
            statusLabel = new Component.Label();
            if (documentStatus is IDocumentStatus status)
            {
                _ = new Component.ToolBarButton(status.GetName() ?? string.Empty);
            }
        }

        /// <summary>Java <c>refresh()</c>: statusCount = MDocumentStatus.evaluate(documentStatus).</summary>
        public void refresh()
        {
            if (documentStatus is IDocumentStatus status)
            {
                statusCount = MDocumentStatus.evaluate(status);
            }
        }

        /// <summary>Java <c>updateUI()</c>: statusLabel.setText(statusCount).</summary>
        public void updateUI() => statusLabel?.setText(statusCount.ToString());

    
    /// <summary>Java <c>onEvent(Event event)</c>: opens the document status detail (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }
}


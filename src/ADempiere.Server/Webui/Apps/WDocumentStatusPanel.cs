using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.graph;

    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WDocumentStatusPanel</c> (120 J, partial): the document-status panel.</summary>
    public class WDocumentStatusPanel
    {
        /// <summary>Java static <c>get()</c>.</summary>
        public static WDocumentStatusPanel get() => new(Array.Empty<IDocumentStatus>());

        /// <summary>The indicators (Java indicatorList).</summary>
        public List<WDocumentStatusIndicator> indicatorList { get; } = [];

        /// <summary>Java private ctor <c>WDocumentStatusPanel(IDocumentStatus[] indicators)</c>: init() builds the indicators.</summary>
        private WDocumentStatusPanel(IEnumerable<IDocumentStatus> indicators)
        {
            foreach (var status in indicators)
            {
                indicatorList.Add(new WDocumentStatusIndicator(status));
            }
        }

        /// <summary>Java <c>refresh()</c>: refresh every indicator.</summary>
        public void refresh()
        {
            foreach (var indicator in indicatorList)
            {
                indicator.refresh();
            }
        }

        /// <summary>Java <c>updateUI()</c>: update every indicator.</summary>
        public void updateUI()
        {
            foreach (var indicator in indicatorList)
            {
                indicator.updateUI();
            }
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }


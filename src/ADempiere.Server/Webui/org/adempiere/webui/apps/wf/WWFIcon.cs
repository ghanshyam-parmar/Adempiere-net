using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.wf;

    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WWFIcon</c> (112 J, partial): the workflow action icon.</summary>
    public class WWFIcon
    {
        /// <summary>The action name.</summary>
        public string? Action { get; }

        /// <summary>Java ctor.</summary>
        public WWFIcon(string? action) => Action = action;

        /// <summary>Java <c>getIconWidth()</c>.</summary>
        public int getIconWidth() => 16;

        /// <summary>Java <c>getIconHeight()</c>.</summary>
        public int getIconHeight() => 16;
    
    /// <summary>Java <c>paintIcon(Component c, Graphics g, int x, int y)</c>: draws the workflow icon (the Java2D paint is not
    /// ported).</summary>
    public void paintIcon(object? c, object? g, int x, int y)
    {
    }
}

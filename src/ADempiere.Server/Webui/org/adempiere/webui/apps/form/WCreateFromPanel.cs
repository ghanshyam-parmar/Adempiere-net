using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromPanel</c> (240 J, partial): the create-from panel.</summary>
    public class WCreateFromPanel
    {
        /// <summary>SelectAll.</summary>
        public const string SELECT_ALL = "SelectAll";

        /// <summary>The create-from controller (Java ICreateFrom).</summary>
        public object? createFrom { get; }

        /// <summary>Java ctor.</summary>
        public WCreateFromPanel(object? createFrom) => this.createFrom = createFrom;

        /// <summary>Java <c>run(String trxName)</c>.</summary>
        public void run(string? trxName)
        {
        }

        /// <summary>Java <c>save(String trxName)</c>.</summary>
        public bool save(string? trxName) => true;

        /// <summary>Java <c>info()</c>: counts the selected rows (boolean first column) and updates the status line.</summary>
        public void info()
        {
            var model = dataTable.getModel() as Component.ListModelTable<object?>;
            var rows = model?.getRowCount() ?? 0;
            var count = 0;
            for (var i = 0; i < rows; i++)
            {
                if (model!.getValueAt(i, 0) is bool selected && selected)
                {
                    count++;
                }
            }

            setStatusLine(count, null);
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
    /// <summary>Java parameterPanel (Panel).</summary>
    public Component.Panel parameterPanel { get; } = new();

    /// <summary>Java confirmPanel (ConfirmPanel with Ok/Cancel).</summary>
    public Component.ConfirmPanel confirmPanel { get; } = new(true);

    /// <summary>Java statusBar (StatusBarPanel).</summary>
    public org.adempiere.webui.panel.StatusBarPanel statusBar { get; } = new();

    /// <summary>Java dataTable (WListbox).</summary>
    public Component.WListbox dataTable { get; } = new();

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c> on the panel; Java WCreateFromPanel extends
    /// Panel, the ported partial panel is a plain stand-in so the width is only recorded).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>: records the width (the ZK client render is not ported).</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c> on the panel; the ported partial panel is a
    /// plain stand-in so the height is only recorded).</summary>
    public string? Height { get; private set; }

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Java ZK <c>setHeight(String)</c>: records the height (the ZK client render is not ported).</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java <c>getWListbox()</c>.</summary>
    public Component.WListbox getWListbox() => dataTable;

    /// <summary>Java <c>getParameterPanel()</c>.</summary>
    public Component.Panel getParameterPanel() => parameterPanel;

    /// <summary>Java <c>getConfirmPanel()</c>.</summary>
    public Component.ConfirmPanel getConfirmPanel() => confirmPanel;

    /// <summary>Java <c>setStatusLine(int selectedRowCount, String text)</c>: "count - text" on the status bar and
    /// enables the OK button when rows are selected.</summary>
    public void setStatusLine(int selectedRowCount, string? text)
    {
        var sb = new System.Text.StringBuilder(selectedRowCount.ToString());
        if (!string.IsNullOrWhiteSpace(text))
        {
            sb.Append(" - ").Append(text);
        }

        statusBar.setStatusLine(sb.ToString());
        confirmPanel.getOKButton()?.setEnabled(selectedRowCount > 0);
    }

    /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: refreshes the info line.</summary>
    public void tableChanged(object? e) => info();

    /// <summary>Java <c>zkInit()</c>: sets the status DB empty and refreshes the info line.</summary>
    public void zkInit()
    {
        statusBar.setStatusDB("");
        tableChanged(null);
    }
}

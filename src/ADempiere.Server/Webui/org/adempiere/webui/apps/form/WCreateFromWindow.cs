using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromWindow</c> (224 J, partial): the create-from window.</summary>
    public class WCreateFromWindow : Component.Window
    {
        /// <summary>SelectAll.</summary>
        public const string SELECT_ALL = "SelectAll";

        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>Java ctor.</summary>
        public WCreateFromWindow(object? createFrom, int windowNo)
        {
            this.windowNo = windowNo;
        }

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

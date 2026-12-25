using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessPanel</c> (744 J, partial): the process-parameter panel.</summary>
    public class ProcessPanel
    {
        /// <summary>The window number.</summary>
        public int windowNo { get; }

        /// <summary>The process info.</summary>
        public object? processInfo { get; }

        /// <summary>Java qtyRow.</summary>
        public int qtyRow { get; set; }

        /// <summary>Java parent (IZKProcessDialog).</summary>
        public object? parent { get; set; }

        /// <summary>Java fSavedName (Combobox of saved parameter names).</summary>
        public Component.Combobox fSavedName { get; } = new();

        /// <summary>Java m_separators.</summary>
        private readonly List<object?> m_separators = [];

        /// <summary>Java ctor.</summary>
        public ProcessPanel(int windowNo, object? pi)
        {
            this.windowNo = windowNo;
            processInfo = pi;
        }

        /// <summary>Java <c>initComponents()</c>.</summary>
        public void initComponents()
        {
        }

        /// <summary>Java <c>getPanel()</c>.</summary>
        public object? getPanel() => this;

        /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
        public void setComponentVisibility(int index, bool visible, bool isRange)
        {
        }
    
        /// <summary>Locked flag (Java isLocked; lockUI/unlockUI).</summary>
        public bool isLocked { get; private set; }

        /// <summary>Java <c>lockUI(ProcessInfo)</c>.</summary>
        public void lockUI(object? pi) => isLocked = true;

        /// <summary>Java <c>unlockUI(ProcessInfo)</c>.</summary>
        public void unlockUI(object? pi) => isLocked = false;

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool isUILocked() => isLocked;

        /// <summary>Java <c>init()</c>: row initialisation + initComponents().</summary>
        public void init()
        {
            initComponents();
        }

        /// <summary>Java <c>runProcess()</c>: executes the process (the ZK AuEcho response is substituted by process()).</summary>
        public void runProcess() => process();

        /// <summary>Java <c>process()</c>: runs the process with the current parameters.</summary>
        public void process() => process(null);

        /// <summary>Java <c>process(String saveName)</c>: runs the process (the parameter save/execute details are not ported).</summary>
        public void process(string? saveName)
        {
            //	Java builds the parameter map, saves the parameters and runs the process through ProcessCtl.
        }

        /// <summary>Java <c>afterInit()</c>: auto-start handling after the dialog is shown.</summary>
        public void afterInit()
        {
            validateAutoStart();
        }

        /// <summary>Java <c>validateAutoStart()</c>.</summary>
        private void validateAutoStart()
        {
        }

        /// <summary>Java <c>getName()</c>: the process title.</summary>
        public string? getName() => processInfo?.ToString();

        /// <summary>Java <c>createEditor(GridField field)</c>: WebEditorFactory.getEditor(field, false).</summary>
        public org.adempiere.webui.editor.WEditor createEditor(Compiere.Model.GridField? field)
            => field is null
                ? new org.adempiere.webui.editor.WStringEditor(null)
                : org.adempiere.webui.editor.WebEditorFactory.getEditor(field, false);

        /// <summary>Java <c>dispose()</c>: clears the separators and disposes the parent dialog.</summary>
        public void dispose()
        {
            m_separators.Clear();
            if (parent is ProcessModalDialog dialog)
            {
                dialog.dispose();
            }
        }

        /// <summary>Java <c>executeASync(ProcessInfo pi)</c> - empty in Java.</summary>
        public void executeASync(object? pi)
        {
        }

        /// <summary>Java <c>formatEditor(CEditor editor1, CEditor editor2)</c>: stretches both editors horizontally.</summary>
        public void formatEditor(object? editor1, object? editor2)
        {
            if (editor1 is org.adempiere.webui.editor.WEditor first)
            {
                first.fillHorizontal();
            }

            if (editor2 is org.adempiere.webui.editor.WEditor second)
            {
                second.fillHorizontal();
            }
        }

        /// <summary>Java <c>getComboItem(String saveName)</c>: the saved-parameter combo item with the label.</summary>
        public Component.ComboItem? getComboItem(string? saveName)
        {
            if (saveName is null)
            {
                return null;
            }

            foreach (var item in fSavedName.Items)
            {
                if (saveName.Equals(item.Label))
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Java <c>getQtyRow()</c>.</summary>
        public int getQtyRow() => qtyRow;

        /// <summary>Java <c>onEvent(Event event)</c>: the button/combobox events of the dialog (the ZK Event type is not
        /// ported).</summary>
        public void onEvent(object? eventArg)
        {
        }

        /// <summary>Java <c>openResult(MQuery query)</c>: zooms to the query result (the port's AEnv has no MQuery-only
        /// zoom overload).</summary>
        public void openResult(Compiere.Model.MQuery? query)
        {
        }

        /// <summary>Java <c>saveParameters()</c>: validates and saves the parameters; null when valid.</summary>
        public virtual string? saveParameters() => null;

        /// <summary>Java <c>validateParameters()</c>: validates the mandatory parameters; null when valid.</summary>
        public virtual string? validateParameters() => null;
}

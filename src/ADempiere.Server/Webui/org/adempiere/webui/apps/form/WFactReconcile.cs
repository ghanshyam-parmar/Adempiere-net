using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WFactReconcile</c> (861 J, partial): the fact-reconcile form.</summary>
    public class WFactReconcile
    {
        /// <summary>Java m_isLocked.</summary>
        private bool m_isLocked;

        /// <summary>Java loading.</summary>
        public bool loading { get; set; }

        /// <summary>Java miniTable (WListbox).</summary>
        public Component.WListbox miniTable { get; } = new();

        /// <summary>Java statusBar (StatusBarPanel).</summary>
        public org.adempiere.webui.panel.StatusBarPanel statusBar { get; } = new();
        /// <summary>Java <c>initForm()</c>.</summary>
        public void initForm()
        {
        }

        /// <summary>Java <c>calculateSelection()</c>.</summary>
        public void calculateSelection()
        {
        }

        /// <summary>Java <c>lockUI(processInfo)</c>.</summary>
        public void lockUI(object? pi) => m_isLocked = true;

        /// <summary>Java <c>unlockUI(processInfo)</c>.</summary>
        public void unlockUI(object? pi) => m_isLocked = false;

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool isUILocked() => m_isLocked;

        /// <summary>Java <c>executeASync(ProcessInfo pi)</c> - logs only.</summary>
        public void executeASync(object? pi)
        {
        }

        /// <summary>Java <c>getForm()</c> - this form acts as the ADForm.</summary>
        public object getForm() => this;

        /// <summary>Java <c>tableChanged(WTableModelEvent event)</c>: recalculates the selection unless loading.</summary>
        public void tableChanged(object? eventArg)
        {
            if (!loading)
            {
                calculateSelection();
            }
        }

        /// <summary>Java <c>setStatusLine(String text, boolean error)</c>.</summary>
        public void setStatusLine(string? text, bool error) => statusBar.setStatusLine(text, error);

        /// <summary>Java <c>setStatusDB(String text)</c>.</summary>
        public void setStatusDB(string? text) => statusBar.setStatusDB(text);

        /// <summary>Java <c>dispose()</c>: clears the mini table and closes the active desktop window.</summary>
        public void dispose()
        {
            miniTable.clear();
            if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }

        /// <summary>Java <c>getSelectedRowKeys()</c>: the record ids of the selected rows' key IDColumn.</summary>
        protected List<int> getSelectedRowKeys()
        {
            var selectedDataList = new List<int>();
            if (miniTable.getKeyColumnIndex() == -1)
            {
                return selectedDataList;
            }

            foreach (var row in miniTable.getSelectedIndices())
            {
                var data = miniTable.getValueAt(row, miniTable.getKeyColumnIndex());
                if (data is Compiere.Util.IDColumn dataColumn && dataColumn.GetRecord_ID() is int recordId)
                {
                    selectedDataList.Add(recordId);
                }
            }

            return selectedDataList;
        }

        /// <summary>Java <c>zoom()</c>: zooms to the selected fact (window 270).</summary>
        protected void zoom()
        {
            var factId = miniTable.getSelectedRowKey();
            if (factId is not null)
            {
                org.adempiere.webui.apps.AEnv.zoom(270, factId.Value);
            }
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }

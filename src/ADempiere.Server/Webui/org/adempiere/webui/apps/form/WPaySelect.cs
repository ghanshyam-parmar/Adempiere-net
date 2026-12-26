using org.adempiere.webui.@event;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPaySelect</c> (636 J, partial): the payment-select form.</summary>
    public class WPaySelect
    {
        /// <summary>Java m_isLock.</summary>
        private bool m_isLock;

        /// <summary>Java m_pi.</summary>
        private object? m_pi;
        /// <summary>Java <c>calculateSelection()</c>.</summary>
        public void calculateSelection()
        {
        }

        /// <summary>Java <c>lockUI(ProcessInfo pi)</c>.</summary>
        public void lockUI(object? pi)
        {
            if (m_isLock)
            {
                return;
            }

            m_isLock = true;
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    
        /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
        public void dispose()
        {
            if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }

        /// <summary>Java <c>tableChanged(WTableModelEvent e)</c>: recalculates the selection for column 0 changes.</summary>
        public void tableChanged(object? e) => calculateSelection();

        /// <summary>Java <c>unlockUI(ProcessInfo pi)</c>.</summary>
        public void unlockUI(object? pi)
        {
            if (!m_isLock)
            {
                return;
            }

            m_isLock = false;
            m_pi = pi;
        }

        /// <summary>Java <c>executeASync(ProcessInfo pi)</c> - empty in Java.</summary>
        public void executeASync(object? pi)
        {
        }

        /// <summary>Java <c>isUILocked()</c>.</summary>
        public bool isUILocked() => m_isLock;

        /// <summary>Java <c>getForm()</c> - this form acts as the ADForm.</summary>
        public object getForm() => this;

        /// <summary>Java <c>setFieldOldValues()</c>.</summary>
        public void setFieldOldValues()
        {
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: refreshes the dialog data for the changed editor (the
        /// ZK dialog refresh is not ported).</summary>
        public void valueChange(ValueChangeEvent evt)
        {
        }
}

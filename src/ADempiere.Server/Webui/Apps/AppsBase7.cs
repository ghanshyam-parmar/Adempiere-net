using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Apps.Form
{
    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromStatementUI</c> (332 J, partial): the create-from-statement form.</summary>
    public class WCreateFromStatementUI
    {
        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; private set; }

        /// <summary>The window number.</summary>
        public int WindowNo { get; private set; }

        /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
        public void SetProcessInfo(object? pi) => ProcessInfo = pi;

        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool DynInit() => true;

        /// <summary>Java <c>info()</c>.</summary>
        public bool Info() => true;

        /// <summary>Java <c>getWindowNo()</c>.</summary>
        public int GetWindowNo() => WindowNo;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WDeleteEntity</c> (394 J, partial): the delete-entity form.</summary>
    public class WDeleteEntity
    {
        /// <summary>The tree (ZK Tree; object).</summary>
        public object? Tree { get; set; }

        /// <summary>The tree columns.</summary>
        public object? TreeCols { get; set; }

        /// <summary>The dry-run checkbox.</summary>
        public Component.Checkbox? DryRun { get; set; }

        /// <summary>The is-table-based checkbox.</summary>
        public Component.Checkbox? IsTableBased { get; set; }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WTreeMaintenance</c> (415 J, partial): the tree-maintenance form.</summary>
    public class WTreeMaintenance
    {
        /// <summary>Java <c>dispose()</c>.</summary>
        public void Dispose()
        {
        }

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WQuickEntrySheet</c> (420 J, partial): the quick-entry sheet window.</summary>
    public class WQuickEntrySheet : Component.Window
    {
        /// <summary>^q^#enter.</summary>
        public const string CNTRL_KEYS = "^q^#enter";

        /// <summary>The transaction (Java Trx trx).</summary>
        public object? Trx { get; set; }

        /// <summary>Java ctor.</summary>
        public WQuickEntrySheet(object? grid, object? gTab, object? tPanel, object? abstractWindowPanel)
        {
        }

        /// <summary>Java <c>initForm()</c>.</summary>
        public void InitForm()
        {
        }

        /// <summary>Java <c>dataStatusChanged(DataStatusEvent)</c>.</summary>
        public void DataStatusChanged(object? e)
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}

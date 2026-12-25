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

        /// <summary>Java <c>info()</c>.</summary>
        public void info()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }

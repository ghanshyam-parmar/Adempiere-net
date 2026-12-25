namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromPanel</c> (240 J, partial): the create-from panel.</summary>
    public class WCreateFromPanel
    {
        /// <summary>SelectAll.</summary>
        public const string SELECT_ALL = "SelectAll";

        /// <summary>The create-from controller (Java ICreateFrom).</summary>
        public object? CreateFrom { get; }

        /// <summary>Java ctor.</summary>
        public WCreateFromPanel(object? createFrom) => CreateFrom = createFrom;

        /// <summary>Java <c>run(String trxName)</c>.</summary>
        public void Run(string? trxName)
        {
        }

        /// <summary>Java <c>save(String trxName)</c>.</summary>
        public bool Save(string? trxName) => true;

        /// <summary>Java <c>info()</c>.</summary>
        public void Info()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromWindow</c> (224 J, partial): the create-from window.</summary>
    public class WCreateFromWindow : Component.Window
    {
        /// <summary>SelectAll.</summary>
        public const string SELECT_ALL = "SelectAll";

        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>Java ctor.</summary>
        public WCreateFromWindow(object? createFrom, int windowNo)
        {
            WindowNo = windowNo;
        }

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

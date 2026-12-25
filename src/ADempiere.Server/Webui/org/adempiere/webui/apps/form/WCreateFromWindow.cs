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

        /// <summary>Java <c>info()</c>.</summary>
        public void info()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? e)
        {
        }
    }

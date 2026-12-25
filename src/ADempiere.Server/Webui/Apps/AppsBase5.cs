using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Apps.Graph
{
    /// <summary>Port of <c>org.adempiere.webui.apps.graph.WPerformanceIndicator</c> (206 J, partial): the goal performance indicator.</summary>
    public class WPerformanceIndicator
    {
        /// <summary>The goal (Java getGoal).</summary>
        public MGoal? Goal { get; }

        /// <summary>Java ctor.</summary>
        public WPerformanceIndicator(MGoal? goal) => Goal = goal;

        /// <summary>Java <c>getGoal()</c>.</summary>
        public MGoal? GetGoal() => Goal;

        /// <summary>Java <c>updateDisplay()</c>.</summary>
        public void UpdateDisplay()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Apps.Form
{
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

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WInvoiceGen</c> (225 J, partial): the invoice-generate form.</summary>
    public class WInvoiceGen
    {
        /// <summary>Java <c>dynInit()</c>.</summary>
        public void DynInit()
        {
        }

        /// <summary>Java <c>executeQuery()</c>.</summary>
        public void ExecuteQuery()
        {
        }

        /// <summary>Java <c>validate()</c>.</summary>
        public void Validate()
        {
        }

        /// <summary>Java <c>generate()</c>.</summary>
        public string? Generate() => null;

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromRMAUI</c> (231 J, partial): the create-from-RMA form.</summary>
    public class WCreateFromRMAUI
    {
        /// <summary>Java <c>dynInit()</c>.</summary>
        public bool DynInit() => true;

        /// <summary>Java <c>setProcessInfo</c>.</summary>
        public void SetProcessInfo(object? pi)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WInvoiceGenFromShipment</c> (233 J, partial).</summary>
    public class WInvoiceGenFromShipment
    {
        /// <summary>Java <c>dynInit()</c>.</summary>
        public void DynInit()
        {
        }

        /// <summary>Java <c>executeQuery()</c>.</summary>
        public void ExecuteQuery()
        {
        }

        /// <summary>Java <c>validate()</c>.</summary>
        public void Validate()
        {
        }

        /// <summary>Java <c>generate()</c>.</summary>
        public string? Generate() => null;

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;
    }
}

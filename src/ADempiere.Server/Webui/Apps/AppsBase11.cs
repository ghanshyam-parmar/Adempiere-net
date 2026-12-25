using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Apps
{
    /// <summary>Port of <c>org.adempiere.webui.apps.AEnv</c> (793 J, partial): the static window/show/zoom/exit helpers.</summary>
    public static class AEnv
    {
        /// <summary>#Locale.</summary>
        public const string LOCALE = "#Locale";

        /// <summary>Java <c>showCenterScreen(Window)</c>.</summary>
        public static void ShowCenterScreen(object? window)
        {
        }

        /// <summary>Java <c>positionCenterScreen(Window)</c>.</summary>
        public static void PositionCenterScreen(object? window)
        {
        }

        /// <summary>Java <c>showScreen(Window, String)</c>.</summary>
        public static void ShowScreen(object? window, string? position)
        {
        }

        /// <summary>Java <c>getMnemonic(String)</c>.</summary>
        public static char GetMnemonic(string? text) => text is { Length: > 0 } ? text[0] : '\0';

        /// <summary>Java <c>zoom(int AD_Table_ID, int Record_ID)</c>.</summary>
        public static void Zoom(int adTableId, int recordId)
        {
        }

        /// <summary>Java <c>exit(int status)</c>.</summary>
        public static void Exit(int status)
        {
        }

        /// <summary>Java <c>logout()</c>.</summary>
        public static void Logout()
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.ProcessPanel</c> (744 J, partial): the process-parameter panel.</summary>
    public class ProcessPanel
    {
        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>The process info.</summary>
        public object? ProcessInfo { get; }

        /// <summary>Java ctor.</summary>
        public ProcessPanel(int windowNo, object? pi)
        {
            WindowNo = windowNo;
            ProcessInfo = pi;
        }

        /// <summary>Java <c>initComponents()</c>.</summary>
        public void InitComponents()
        {
        }

        /// <summary>Java <c>getPanel()</c>.</summary>
        public object? GetPanel() => this;

        /// <summary>Java <c>setComponentVisibility(int, Boolean, Boolean)</c>.</summary>
        public void SetComponentVisibility(int index, bool visible, bool isRange)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Apps.Form
{
    /// <summary>Port of <c>org.adempiere.webui.apps.form.WFactReconcile</c> (861 J, partial): the fact-reconcile form.</summary>
    public class WFactReconcile
    {
        /// <summary>Java <c>initForm()</c>.</summary>
        public void InitForm()
        {
        }

        /// <summary>Java <c>calculateSelection()</c>.</summary>
        public void CalculateSelection()
        {
        }

        /// <summary>Java <c>lockUI(ProcessInfo)</c>.</summary>
        public void LockUI(object? pi)
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WPayment</c> (1106 J, partial): the payment dialog.</summary>
    public class WPayment : Component.Window
    {
        /// <summary>The window number.</summary>
        public int WindowNo { get; }

        /// <summary>Init OK (Java isInitOK).</summary>
        public bool InitOK { get; private set; }

        /// <summary>Java ctor.</summary>
        public WPayment(int windowNo, object? mTab, object? button)
        {
            WindowNo = windowNo;
            InitOK = true;
        }

        /// <summary>Java <c>isInitOK()</c>.</summary>
        public bool IsInitOK() => InitOK;

        /// <summary>Java <c>getPaymentRule()</c>.</summary>
        public string? GetPaymentRule() => null;

        /// <summary>Java <c>getBankAccount(String paymentRule)</c>.</summary>
        public int GetBankAccount(string? paymentRule) => 0;

        /// <summary>Java <c>needSave()</c>.</summary>
        public bool NeedSave() => false;

        /// <summary>Java <c>runProcessOnline()</c>.</summary>
        public void RunProcessOnline()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WTrialBalance</c> (740 J, partial): the trial-balance form.</summary>
    public class WTrialBalance
    {
        /// <summary>Java <c>dynInit()</c>.</summary>
        public void DynInit()
        {
        }

        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
        public void ValueChange(object? e)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Apps.Wf
{
    /// <summary>Port of <c>org.adempiere.webui.apps.wf.WWFActivity</c> (719 J, partial): the workflow-activity form.</summary>
    public class WWFActivity
    {
        /// <summary>Java <c>initForm()</c>.</summary>
        public void InitForm()
        {
        }

        /// <summary>Java <c>getActivitiesCount()</c>.</summary>
        public int GetActivitiesCount() => 0;

        /// <summary>Java <c>loadActivities()</c>.</summary>
        public int LoadActivities() => 0;

        /// <summary>Java <c>display(int index)</c>.</summary>
        public void Display(int index)
        {
        }

        /// <summary>Java <c>onOK()</c>.</summary>
        public void OnOK()
        {
        }

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}

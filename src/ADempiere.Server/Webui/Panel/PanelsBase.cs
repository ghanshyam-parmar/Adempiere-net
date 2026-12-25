using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.IFormLauncher</c> (6 J).</summary>
public interface IFormLauncher
{
    /// <summary>Java <c>init()</c>.</summary>
    void Init();
}

/// <summary>Port of <c>org.adempiere.webui.panel.IFormController</c> (11 J).</summary>
public interface IFormController
{
    /// <summary>Java <c>getForm()</c>.</summary>
    ADForm? GetForm();
}

/// <summary>Port of <c>org.adempiere.webui.panel.ITabOnCloseHandler</c> (25 J).</summary>
public interface ITabOnCloseHandler
{
    /// <summary>Java <c>onClose(Tabpanel)</c>.</summary>
    void OnClose(object? tabPanel);
}

/// <summary>Port of <c>org.adempiere.webui.panel.InfoPanelFactory</c> (26 J).</summary>
public interface InfoPanelFactory
{
    /// <summary>Java <c>create(WindowNo, modal, tableName, keyColumn, record_id, value, multipleSelection, saveResults, whereClause)</c>.</summary>
    InfoPanel? Create(int windowNo, bool modal, string? tableName, string? keyColumn, int recordId, string? value,
        bool multipleSelection, bool saveResults, string? whereClause);
}

/// <summary>
/// Port of <c>org.adempiere.webui.panel.InfoPanel</c> (2122 J, partial): the abstract info-window base with the static
/// create/showXxx entry points. The ZK UI build-up is not ported; the static helpers return null.
/// </summary>
public abstract class InfoPanel : Component.Window
{
    /// <summary>The window number (Java protected int m_WindowNo).</summary>
    protected int m_WindowNo;

    /// <summary>Java ctor.</summary>
    protected InfoPanel()
    {
    }

    /// <summary>Java static <c>create(int WindowNo, ...)</c>.</summary>
    public static InfoPanel? Create(int windowNo, bool modal, string? tableName, string? keyColumn, int recordId,
        string? value, bool multipleSelection, bool saveResults, string? whereClause) => null;

    /// <summary>Java static <c>showBPartner(int)</c>.</summary>
    public static void ShowBPartner(int windowNo) { }

    /// <summary>Java static <c>showAsset(int)</c>.</summary>
    public static void ShowAsset(int windowNo) { }

    /// <summary>Java static <c>showProduct(int)</c>.</summary>
    public static void ShowProduct(int windowNo) { }

    /// <summary>Java static <c>showOrder(int, String)</c>.</summary>
    public static void ShowOrder(int windowNo, string? value) { }

    /// <summary>Java static <c>showInvoice(int, String)</c>.</summary>
    public static void ShowInvoice(int windowNo, string? value) { }

    /// <summary>Java static <c>showInOut(int, String)</c>.</summary>
    public static void ShowInOut(int windowNo, string? value) { }

    /// <summary>Java static <c>showPayment(int, String)</c>.</summary>
    public static void ShowPayment(int windowNo, string? value) { }

    /// <summary>Java static <c>showCashLine(int, String)</c>.</summary>
    public static void ShowCashLine(int windowNo, string? value) { }

    /// <summary>Java static <c>showAssignment(int, String)</c>.</summary>
    public static void ShowAssignment(int windowNo, string? value) { }

    /// <summary>Java <c>init()</c>.</summary>
    protected void Init()
    {
    }

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void OnSelect()
    {
    }

}

/// <summary>Port of <c>org.adempiere.webui.panel.ADForm</c> (411 J, partial): the abstract form window base.</summary>
public abstract class ADForm : Component.Window
{
    /// <summary>The window number (Java protected int m_WindowNo).</summary>
    protected int m_WindowNo;

    /// <summary>The form id.</summary>
    protected int m_AD_Form_ID;

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>Java <c>getAdFormId()</c>.</summary>
    protected int GetAdFormId() => m_AD_Form_ID;

    /// <summary>Java <c>init(int adFormId, String name)</c>.</summary>
    protected void Init(int adFormId, string? name)
    {
        m_AD_Form_ID = adFormId;
        Title = name;
    }

    /// <summary>Java <c>getFormName()</c>.</summary>
    public string? GetFormName() => Title;

    /// <summary>Java <c>initForm()</c>.</summary>
    protected virtual void InitForm()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.CustomForm</c> (12 J): ADForm subclass with an empty initForm.</summary>
public class CustomForm : ADForm
{
    /// <inheritdoc />
    protected override void InitForm()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.RequestNoticePanel</c> (39 J).</summary>
public class RequestNoticePanel : Component.Panel
{
    /// <summary>Java ctor.</summary>
    public RequestNoticePanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.ConfigurationPanel</c> (39 J).</summary>
public class ConfigurationPanel : Component.Panel
{
    /// <summary>Java ctor.</summary>
    public ConfigurationPanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.ChatPanel</c> (39 J).</summary>
public class ChatPanel : Component.Panel
{
    /// <summary>Java ctor.</summary>
    public ChatPanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.LogoPanel</c> (49 J, partial).</summary>
public class LogoPanel : Component.Panel
{
    /// <summary>Java ctor.</summary>
    public LogoPanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.SidePanel</c> (53 J, partial): the side menu panel.</summary>
public class SidePanel : Component.Panel
{
    /// <summary>The menu panel (Java MenuPanel pnlMenu).</summary>
    public object? MenuPanel { get; private set; }

    /// <summary>Java ctor.</summary>
    public SidePanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.FooterPanel</c> (59 J, partial).</summary>
public class FooterPanel : Component.Window
{
    /// <summary>Java ctor.</summary>
    public FooterPanel()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.LogoutPanel</c> (62 J, partial).</summary>
public class LogoutPanel : Component.Panel
{
    /// <summary>The logout button (Java Button btnLogOut).</summary>
    public Component.Button? Button { get; private set; }

    /// <summary>Java ctor.</summary>
    public LogoutPanel()
    {
        Button = new Component.Button();
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

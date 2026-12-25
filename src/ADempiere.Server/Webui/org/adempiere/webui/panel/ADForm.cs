using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.ADForm</c> (411 J, partial): the abstract form window base.</summary>
public abstract class ADForm : Component.Window
{
    /// <summary>The window number (Java protected int m_WindowNo).</summary>
    protected int m_WindowNo;

    /// <summary>The form id.</summary>
    protected int m_AD_Form_ID;

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => m_WindowNo;

    /// <summary>Java <c>getAdFormId()</c>.</summary>
    protected int getAdFormId() => m_AD_Form_ID;

    /// <summary>Java <c>init(int adFormId, String name)</c>.</summary>
    protected void init(int adFormId, string? name)
    {
        m_AD_Form_ID = adFormId;
        Title = name;
    }

    /// <summary>Java <c>getFormName()</c>.</summary>
    public string? getFormName() => Title;

    /// <summary>Java <c>initForm()</c>.</summary>
    protected virtual void initForm()
    {
    }

    /// <summary>The process info (Java getProcessInfo).</summary>
    protected object? m_processInfo;

    /// <summary>Java <c>getProcessInfo()</c>.</summary>
    public object? getProcessInfo() => m_processInfo;

    /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
    public void setProcessInfo(object? processInfo) => m_processInfo = processInfo;

    /// <summary>Java <c>dispose()</c>: close the form.</summary>
    public new virtual void dispose()
    {
    }
}

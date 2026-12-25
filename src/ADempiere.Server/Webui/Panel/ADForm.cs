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
}

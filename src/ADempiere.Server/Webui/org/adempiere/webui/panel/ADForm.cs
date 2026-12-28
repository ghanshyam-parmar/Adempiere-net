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
        initForm();
    }

    /// <summary>Java <c>getFormName()</c>.</summary>
    public string? getFormName() => Title;

    /// <summary>The ZK children of the form (Java ZK <c>getChildren()</c>); used by the ZK form layout ports.</summary>
    private readonly List<object?> children = [];

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public new List<object?> getChildren() => children;

    /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
    public new void appendChild(object? child) => children.Add(child);

    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public new string? Width { get; private set; }

    /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
    public new string? Height { get; private set; }

    /// <summary>Border (Java ZK <c>setBorder(String)</c>).</summary>
    public new string? Border { get; private set; }

    /// <summary>Visible (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>).</summary>
    public new bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public new void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public new void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>setBorder(String)</c>.</summary>
    public new void setBorder(string? border) => Border = border;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public new void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public new bool isVisible() => Visible;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public new void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public new string? getStyle() => Style;

    /// <summary>The form style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public new string? Style { get; private set; }

    /// <summary>Java <c>initForm()</c>.</summary>
    protected virtual void initForm()
    {
    }

    /// <summary>The process info (Java getProcessInfo).</summary>
    protected object? m_processInfo;

    /// <summary>Java <c>getProcessInfo()</c>.</summary>
    public virtual object? getProcessInfo() => m_processInfo;

    /// <summary>Java <c>setProcessInfo(ProcessInfo)</c>.</summary>
    public virtual void setProcessInfo(object? processInfo) => m_processInfo = processInfo;

    /// <summary>Java <c>dispose()</c>: close the form.</summary>
    public new virtual void dispose()
    {
    }

    /// <summary>Java IFormController m_customForm.</summary>
    private object? m_customForm;

    /// <summary>Java <c>getICustomForm()</c>.</summary>
    public object? getICustomForm() => m_customForm;

    /// <summary>Java <c>setICustomForm(IFormController customForm)</c>.</summary>
    public void setICustomForm(object? customForm) => m_customForm = customForm;

    /// <summary>Java <c>onEvent(Event arg0)</c> - empty in Java.</summary>
    public virtual void onEvent(object? arg0)
    {
    }

    /// <summary>Java <c>openForm(int adFormID)</c>: instantiates the ADForm class registered on the AD_Form record
    /// (Classname) and initialises it; null when the class cannot be loaded.</summary>
    public static ADForm? openForm(int adFormId)
    {
        var className = Compiere.Util.DB.GetSQLValueStringEx(null,
            "SELECT Classname FROM AD_Form WHERE AD_Form_ID=? AND IsActive='Y'", adFormId);
        if (string.IsNullOrEmpty(className))
        {
            return null;
        }

        var name = Compiere.Util.DB.GetSQLValueStringEx(null, "SELECT Name FROM AD_Form WHERE AD_Form_ID=?", adFormId);
        Type? type = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            type = assembly.GetType(className);
            if (type is not null)
            {
                break;
            }
        }

        if (type is null || !typeof(ADForm).IsAssignableFrom(type))
        {
            return null;
        }

        if (Activator.CreateInstance(type) is not ADForm form)
        {
            return null;
        }

        form.setICustomForm(form);
        form.init(adFormId, name);
        return form;
    }
}

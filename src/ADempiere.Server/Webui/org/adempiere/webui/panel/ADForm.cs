using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.desktop;
using org.adempiere.webui.exception;
using org.adempiere.webui.session;
using org.adempiere.webui.util;
using ApplicationException = org.adempiere.webui.exception.ApplicationException;
using Component = org.adempiere.webui.component;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.ADForm</c> (Java 377 lines): the abstract form window base. A form registers
/// itself on the application desktop when constructed (receiving its window number), fills the whole window with the
/// "adform-content" content class, is initialised with the AD_Form id/name (rejecting ids &lt;= 0), and is opened by
/// <see cref="openForm"/> which translates the rich-client class name of the AD_Form record to its web-UI form class
/// (static <see cref="ADClassNameMap"/> first, then the dynamic package/prefix translation) and instantiates either an
/// <see cref="ADForm"/> or an <see cref="IFormController"/> whose <see cref="IFormController.GetForm"/> is the form.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>SessionManager.getAppDesktop().registerWindow(this)</c> → the ported
/// <see cref="SessionManager.getAppDesktop"/> / <see cref="IDesktop.registerWindow(object?)"/> when a desktop is
/// registered, otherwise window number 0.</item>
/// <item><c>ClassLoader.loadClass(name)</c> → loading the type of that name from the loaded assemblies
/// (<see cref="LoadFormClass"/>); <c>isZkFormClass</c> accepts <see cref="IFormController"/> or
/// <see cref="Component.Window"/> subclasses (the ported ZK component base).</item>
/// <item><c>org.compiere.model.MForm.get_Translation(MForm.COLUMNNAME_Name)</c> →
/// <see cref="PO.Get_Translation(string?, string?)"/> with the context language
/// (<see cref="Env.GetAD_Language"/>); <c>getClassname()</c> → <see cref="X_AD_Form.Classname"/>.</item>
/// <item><c>ApplicationException</c> → the ported <see cref="ApplicationException"/> in
/// <c>org.adempiere.webui.exception</c>; <c>logger.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception)"/>.</item>
/// <item><c>setContentSclass("adform-content")</c> → the ported <see cref="Component.Window.setContentSclass"/>.</item>
/// <item>The Java no-argument constructor sets the width/height/style/content class; the port keeps the existing
/// PascalCase property aliases (<see cref="Width"/>, <see cref="Height"/>, <see cref="Style"/>, <see cref="Visible"/>,
/// <see cref="Border"/>) used by the ported form subclasses.</item>
/// </list>
/// </remarks>
public abstract class ADForm : Component.Window
{
    /// <summary>The class logger (Java <c>protected static final CLogger logger</c>).</summary>
    protected static readonly CLogger logger = CLogger.GetCLogger(typeof(ADForm));

    /// <summary>The identifying number of the window in which the form is housed (Java <c>protected int m_WindowNo</c>).</summary>
    protected int m_WindowNo;

    /// <summary>The form id (Java <c>private int m_adFormId</c>; the port keeps the existing field name).</summary>
    protected int m_AD_Form_ID;

    /// <summary>The form name (Java <c>private String m_name</c>).</summary>
    private string? m_name;

    /// <summary>Java <c>protected ADForm()</c>: registers the form on the application desktop and fills the window.</summary>
    protected ADForm()
    {
        m_WindowNo = SessionManager.getAppDesktop() is IDesktop desktop ? desktop.registerWindow(this) : 0;

        setWidth("100%");
        setHeight("100%");
        setStyle("position:absolute");
        setContentSclass("adform-content");
    }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => m_WindowNo;

    /// <summary>Java <c>getAdFormId()</c>.</summary>
    protected int getAdFormId() => m_AD_Form_ID;

    /// <summary>
    /// Java <c>init(int adFormId, String name)</c>: initialises the form (rejects ids &lt;= 0 with
    /// <see cref="ArgumentException"/>), sets the window title/name and calls <see cref="initForm"/>.
    /// </summary>
    protected void init(int adFormId, string? name)
    {
        if (adFormId <= 0)
        {
            throw new ArgumentException("Form Id is invalid");
        }

        m_AD_Form_ID = adFormId;
        //  window title
        setTitle(name);
        m_name = name;

        initForm();
    }

    /// <summary>Java <c>getFormName()</c>.</summary>
    public string? getFormName() => m_name ?? Title;

    /// <summary>
    /// Java private static <c>translateFormClassName(String originalName)</c>: converts a rich-client form class name
    /// to its web-UI equivalent — replacing the <c>org.compiere.</c>/<c>org.adempiere.</c>/<c>org.eevolution.</c>
    /// package prefix with <c>org.adempiere.webui.</c>, trying the same tail, then the tail with a
    /// <c>V</c>→<c>W</c> class-name prefix, then with a <c>W</c> prefix; if those fail, changing only the class name
    /// (V→W, then W prefix, then the same name). A candidate is accepted only when it is a form class
    /// (<see cref="IFormController"/> or <see cref="Component.Window"/>).
    /// </summary>
    private static string? translateFormClassName(string originalName)
    {
        string? zkName = null;
        //  replacement string to translate class paths to the form "org.adempiere.webui.apps.form.<classname>"
        const string zkPackage = "org.adempiere.webui.";
        //  replacement string to translate custom form class name from "V<name>" to "W<name>"
        const string zkPrefix = "W";
        const string swingPrefix = "V";

        string? tail = null;
        //  first, try replace package
        if (originalName.StartsWith("org.compiere.", StringComparison.Ordinal))
        {
            tail = originalName.Substring("org.compiere.".Length);
        }
        else if (originalName.StartsWith("org.adempiere.", StringComparison.Ordinal))
        {
            tail = originalName.Substring("org.adempiere.".Length);
        }
        else if (originalName.StartsWith("org.eevolution.", StringComparison.Ordinal))
        {
            tail = originalName.Substring("org.eevolution.".Length);
        }

        if (tail != null)
        {
            zkName = zkPackage + tail;

            if (!IsZkFormClass(LoadFormClass(zkName)))
            {
                zkName = null;
            }

            //  try replace package and add W prefix to class name
            if (zkName == null)
            {
                var packageName = zkPackage;
                var lastdot = tail.LastIndexOf(".", StringComparison.Ordinal);
                string className;
                if (lastdot >= 0)
                {
                    if (lastdot > 0)
                    {
                        packageName = packageName + tail.Substring(0, lastdot + 1);
                    }

                    className = tail.Substring(lastdot + 1);
                }
                else
                {
                    className = tail;
                }

                //  try convert V* to W*
                if (className.StartsWith(swingPrefix, StringComparison.Ordinal))
                {
                    zkName = packageName + zkPrefix + className.Substring(1);
                    if (!IsZkFormClass(LoadFormClass(zkName)))
                    {
                        zkName = null;
                    }
                }

                //  try append W prefix to original class name
                if (zkName == null)
                {
                    zkName = packageName + zkPrefix + className;
                    if (!IsZkFormClass(LoadFormClass(zkName)))
                    {
                        zkName = null;
                    }
                }
            }
        }

        //  not found, try changing only the class name
        if (zkName == null)
        {
            var lastdot = originalName.LastIndexOf(".", StringComparison.Ordinal);
            var packageName = originalName.Substring(0, lastdot);
            var className = originalName.Substring(lastdot + 1);
            //  try convert V* to W*
            if (className.StartsWith(swingPrefix, StringComparison.Ordinal))
            {
                var zkClassName = zkPrefix + className.Substring(1);
                zkName = packageName + "." + zkClassName;
                if (!IsZkFormClass(LoadFormClass(zkName)))
                {
                    zkName = null;
                }
            }

            //  try just append W to the original class name
            if (zkName == null)
            {
                var zkClassName = zkPrefix + className;
                zkName = packageName + "." + zkClassName;
                if (!IsZkFormClass(LoadFormClass(zkName)))
                {
                    zkName = null;
                }
            }

            if (zkName == null)
            {
                //  finally try whether same name is used for zk
                zkName = originalName;
                if (!IsZkFormClass(LoadFormClass(zkName)))
                {
                    zkName = null;
                }
            }
        }

        return zkName;
    }

    /// <summary>Loads the ported type of a Java class name from the loaded assemblies (replaces
    /// <c>ClassLoader.loadClass</c>); null when it cannot be loaded.</summary>
    private static Type? LoadFormClass(string? className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return null;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(className!);
            if (type is not null)
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Java private static <c>isZkFormClass(Class&lt;?&gt; clazz)</c>: whether the class is an
    /// <see cref="IFormController"/> or a <see cref="Component.Window"/>.</summary>
    private static bool IsZkFormClass(Type? clazz)
    {
        return clazz is not null
            && (typeof(IFormController).IsAssignableFrom(clazz) || typeof(Component.Window).IsAssignableFrom(clazz));
    }

    /// <summary>
    /// Java <c>openForm(int adFormID)</c>: loads the AD_Form record (class name + translated name), resolves the web-UI
    /// class name (static <see cref="ADClassNameMap"/> lookup, then <see cref="translateFormClassName"/>), instantiates
    /// it and initialises either the <see cref="ADForm"/> itself or the form of an <see cref="IFormController"/>
    /// (registered as the custom form). Throws <see cref="ApplicationException"/> for a missing form, a missing web
    /// implementation, an inaccessible class or a class that is neither an ADForm nor an IFormController.
    /// </summary>
    public static ADForm openForm(int adFormID)
    {
        Object obj;
        ADForm form;
        var mform = new MForm(Env.GetCtx(), adFormID, null);
        var richClassName = mform.Classname;
        var name = mform.Get_Translation("Name", Env.GetAD_Language(Env.GetCtx()));

        if (mform.GetID() == 0 || richClassName == null)
        {
            throw new ApplicationException("There is no form associated with the specified selection");
        }

        logger.Info("AD_Form_ID=" + adFormID + " - Class=" + richClassName);

        //  static lookup
        var webClassName = ADClassNameMap.get(richClassName);
        //  fallback to dynamic translation
        if (webClassName == null || webClassName.Trim().Length == 0)
        {
            webClassName = translateFormClassName(richClassName);
        }

        if (webClassName == null)
        {
            throw new ApplicationException("Web UI form not implemented for the swing form " + richClassName);
        }

        try
        {
            //  Create instance w/o parameters
            var type = LoadFormClass(webClassName);
            if (type is null)
            {
                throw new TypeLoadException("Form class not found: " + webClassName);
            }

            obj = Activator.CreateInstance(type)!;
        }
        catch (Exception e)
        {
            throw new ApplicationException("The selected web user interface custom form '" +
                webClassName +
                "' is not accessible.", e);
        }

        try
        {
            if (obj is ADForm adForm)
            {
                form = adForm;
                form.init(adFormID, name);
                return form;
            }
            else if (obj is IFormController customForm)
            {
                var o = customForm.GetForm();
                if (o is ADForm controllerForm)
                {
                    form = controllerForm;
                    form.setICustomForm(customForm);
                    form.init(adFormID, name);
                    return form;
                }
                else
                {
                    throw new ApplicationException("The web user interface custom form '" +
                        webClassName +
                        "' cannot be displayed in the web user interface.");
                }
            }
            else
            {
                throw new ApplicationException("The web user interface custom form '" +
                    webClassName +
                    "' cannot be displayed in the web user interface.");
            }
        }
        catch (Exception ex)
        {
            logger.Log(LogLevel.Severe, "Class=" + webClassName + ", AD_Form_ID=" + adFormID, ex);
            throw new ApplicationException("The web user interface custom form '" +
                webClassName +
                "' failed to initialise:" + ex);
        }
    }  //  openForm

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
}

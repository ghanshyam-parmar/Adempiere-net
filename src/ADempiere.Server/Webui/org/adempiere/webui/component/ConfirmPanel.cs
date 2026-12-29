using Compiere.Util;
using org.adempiere.webui;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ConfirmPanel</c> (Java 541 lines): the application confirm panel (an Hbox with
/// a left button panel, a center panel and a right button panel inside full-width left/right Hboxes). It creates the
/// translated/icon buttons (image-only "action-button" with tooltip, or text "action-text-button" when withText is set),
/// keeps the button map, adds buttons/components to the left/right/center panels (including a combobox in the center),
/// and exposes visibility/enabled/listener helpers.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Hbox</c>/<c>Panel</c>/<c>Button</c>/<c>Combobox</c> → the ported component stand-ins; the class now extends
/// <see cref="Hbox"/> as in Java, so <c>Width</c>/<c>Sclass</c>/<c>Style</c>/<c>Id</c>/children/visibility come from
/// the ported component base (the previous partial port's duplicate declarations were removed).</item>
/// <item><c>Msg.translate(Env.getCtx(), name)</c> → <see cref="Msg.Translate"/>; <c>AdempiereIdGenerator.ZK_COMPONENT_PREFIX_ATTRIBUTE</c>
/// → the ported constant; <c>LayoutUtils.addSclass</c> → the ported helper.</item>
/// <item><c>Messagebox.show("No "+btnName+" button available")</c> (static ZK show throwing) → the ported
/// <see cref="Messagebox.showDialog"/> with OK/INFORMATION (the ported Messagebox has no static single-argument
/// <c>show</c>); the method still returns false.</item>
/// <item><c>addActionListener(event, listener)</c> attaches to the left/right/center panel children as in Java; as a
/// port-compatibility superset it also attaches to any buttons created directly on this panel that have not been added
/// to a panel yet (the previous partial port attached to every created button).</item>
/// <item>The port keeps <see cref="Buttons"/>, <see cref="Left"/>, <see cref="Right"/>, <see cref="Center"/> and
/// <see cref="LeftComponents"/> as port-only trackers alongside the Java panels; the Java three-argument and
/// two-argument constructors (withText / withImage) are ported as the 7- and 9-boolean overloads.</item>
/// </list>
/// </remarks>
public class ConfirmPanel : Hbox
{
    private bool m_withText = false;

    private readonly Dictionary<string, Button> buttonMap = [];

    private bool m_withImage = true;

    /// <summary>Ok.</summary>
    public const string A_OK = "Ok";

    /// <summary>Cancel.</summary>
    public const string A_CANCEL = "Cancel";

    /// <summary>Refresh.</summary>
    public const string A_REFRESH = "Refresh";

    /// <summary>Reset.</summary>
    public const string A_RESET = "Reset";

    /// <summary>Customize.</summary>
    public const string A_CUSTOMIZE = "Customize";

    /// <summary>History.</summary>
    public const string A_HISTORY = "History";

    /// <summary>Zoom.</summary>
    public const string A_ZOOM = "Zoom";

    /// <summary>Process.</summary>
    public const string A_PROCESS = "Process";

    /// <summary>Print.</summary>
    public const string A_PRINT = "Print";

    /// <summary>Export.</summary>
    public const string A_EXPORT = "Export";

    /// <summary>Help.</summary>
    public const string A_HELP = "Help";

    /// <summary>Delete.</summary>
    public const string A_DELETE = "Delete";

    /// <summary>PAttribute.</summary>
    public const string A_PATTRIBUTE = "PAttribute";

    /// <summary>New.</summary>
    public const string A_NEW = "New";

    /// <summary>Save.</summary>
    public const string A_SAVE = "Save";

    /// <summary>SaveColumnWidth.</summary>
    public const string A_SAVE_COLUMN_WIDTH = "SaveColumnWidth";

    /// <summary>Ignore.</summary>
    public const string A_IGNORE = "Ignore";

    private Hbox? hboxBtnLeft;

    private Hbox? hboxBtnRight;

    private Panel? pnlBtnRight;

    private Panel? pnlBtnLeft;

    private Panel? pnlBtnCenter;

    /// <summary>All created buttons (port-only tracker).</summary>
    public List<Button> Buttons { get; } = [];

    /// <summary>Left buttons (port-only tracker, mirrors the left panel's button children).</summary>
    public List<Button> Left { get; } = [];

    /// <summary>Center buttons (port-only tracker).</summary>
    public List<Button> Center { get; } = [];

    /// <summary>Right buttons (port-only tracker).</summary>
    public List<Button> Right { get; } = [];

    /// <summary>The contents of the left button panel in order, including non-button components inserted with
    /// <see cref="addComponentLeftBefore"/> (port-only tracker).</summary>
    public List<object?> LeftComponents { get; } = [];

    /// <summary>Java ctor (9 booleans): stores withText/withImage, initialises the panels, sets the Cancel visibility and
    /// creates the requested buttons (Cancel/OK right; Refresh/Reset/Customize/History/Zoom left).</summary>
    public ConfirmPanel(bool withCancelButton, bool withRefreshButton, bool withResetButton, bool withCustomizeButton,
        bool withHistoryButton, bool withZoomButton, bool withText, bool withImage)
    {
        m_withText = withText;
        m_withImage = withImage;

        init();

        setVisible(A_CANCEL, withCancelButton);
        if (withCancelButton)
        {
            addComponentsRight(createButton(A_CANCEL));
        }

        addComponentsRight(createButton(A_OK));

        if (withRefreshButton)
        {
            addComponentsLeft(createButton(A_REFRESH));
        }

        if (withResetButton)
        {
            addComponentsLeft(createButton(A_RESET));
        }

        if (withCustomizeButton)
        {
            addComponentsLeft(createButton(A_CUSTOMIZE));
        }

        if (withHistoryButton)
        {
            addComponentsLeft(createButton(A_HISTORY));
        }

        if (withZoomButton)
        {
            addComponentsLeft(createButton(A_ZOOM));
        }
    }

    /// <summary>Java ctor (7 booleans: ... withText): delegates with image true.</summary>
    public ConfirmPanel(bool withCancelButton, bool withRefreshButton, bool withResetButton, bool withCustomizeButton,
        bool withHistoryButton, bool withZoomButton, bool withText)
        : this(withCancelButton, withRefreshButton, withResetButton, withCustomizeButton, withHistoryButton,
            withZoomButton, withText, true)
    {
    }

    /// <summary>Java ctor (6 booleans: ... withZoomButton): delegates with text false and image true.</summary>
    public ConfirmPanel(bool withCancelButton, bool withRefreshButton, bool withResetButton, bool withCustomizeButton,
        bool withHistoryButton, bool withZoomButton)
        : this(withCancelButton, withRefreshButton, withResetButton, withCustomizeButton, withHistoryButton,
            withZoomButton, false)
    {
    }

    /// <summary>Java <c>ConfirmPanel()</c>: Ok button only.</summary>
    public ConfirmPanel() : this(false, false, false, false, false, false)
    {
    }

    /// <summary>Java <c>ConfirmPanel(boolean withCancel)</c>: Ok and optional Cancel.</summary>
    public ConfirmPanel(bool withCancel) : this(withCancel, false, false, false, false, false)
    {
    }

    /// <summary>Java private <c>init()</c>: the left/right/center panels inside full-width left/right Hboxes appended to
    /// the panel (left Hbox, center panel, right Hbox) and width 100%.</summary>
    private void init()
    {
        pnlBtnLeft = new Panel();
        pnlBtnLeft.setAlign("left");

        pnlBtnRight = new Panel();
        pnlBtnRight.setAlign("right");

        pnlBtnCenter = new Panel();
        pnlBtnCenter.setAlign("center");

        hboxBtnRight = new Hbox();
        hboxBtnRight.appendChild(pnlBtnRight);
        hboxBtnRight.setWidth("100%");
        hboxBtnRight.setStyle("text-align:right");

        hboxBtnLeft = new Hbox();
        hboxBtnLeft.appendChild(pnlBtnLeft);
        hboxBtnLeft.setWidth("100%");
        hboxBtnLeft.setStyle("text-align:left");

        this.appendChild(hboxBtnLeft);
        this.appendChild(pnlBtnCenter);
        this.appendChild(hboxBtnRight);
        this.setWidth("100%");
    }

    /// <summary>Java <c>createButton(String name)</c>: creates the button with name "btn"+name, id = name, the
    /// ZK_COMPONENT_PREFIX attribute, the translated text (with '&amp;' removed; null when untranslated), the image
    /// "images/"+name+"16.png", and either the text layout ("action-text-button", label, optional image) when withText
    /// and a translation exist, or the icon layout ("action-button", tooltip when translated); registers it in the map.
    /// </summary>
    public Button createButton(string name)
    {
        var button = new Button();
        button.setName("btn" + name);
        button.setId(name);
        button.setAttribute(AdempiereIdGenerator.ZK_COMPONENT_PREFIX_ATTRIBUTE, button.getId());

        var text = Msg.Translate(Env.GetCtx(), name);
        if (!name.Equals(text))
        {
            text = text?.Replace("&", string.Empty);
        }
        else
        {
            text = null;
        }

        if (m_withText && text != null)
        {
            if (m_withImage)
            {
                button.setImage("images/" + name + "16.png");
            }

            button.setLabel(text);
            LayoutUtils.addSclass("action-text-button", button);
        }
        else
        {
            button.setImage("images/" + name + "16.png");
            if (text != null)
            {
                button.setTooltiptext(text);
            }

            LayoutUtils.addSclass("action-button", button);
        }

        buttonMap[name] = button;
        Buttons.Add(button);

        return button;
    }

    /// <summary>Java <c>addProcessButton(String btName, String imgName)</c>: creates the button (replacing the image
    /// with "images/"+imgName when images are enabled and the name is non-empty), adds it to the center panel and
    /// returns it.</summary>
    public Button addProcessButton(string btName, string? imgName)
    {
        var btProcess = createButton(btName);
        //  replace default image with image set at info process
        if (m_withImage && !Util.IsEmpty(imgName, true))
        {
            btProcess.setImage("images/" + imgName);
        }

        addComponentsCenter(btProcess);
        return btProcess;
    }

    /// <summary>Java <c>addComponentsLeft(Button button)</c>: registers the button in the map and appends it to the
    /// left panel.</summary>
    public void addComponentsLeft(Button button)
    {
        if (button.getId() is string id && !buttonMap.ContainsKey(id))
        {
            buttonMap[id] = button;
        }

        pnlBtnLeft!.appendChild(button);
        Left.Add(button);
        LeftComponents.Add(button);
    }

    /// <summary>Java <c>addComponentLeftBefore(Component comp, Button button)</c>: registers the button in the map and
    /// inserts the component before it in the left panel.</summary>
    public void addComponentLeftBefore(object? comp, Button button)
    {
        if (button.getId() is string id && !buttonMap.ContainsKey(id))
        {
            buttonMap[id] = button;
        }

        var index = pnlBtnLeft!.Children.IndexOf(button);
        if (index >= 0)
        {
            pnlBtnLeft.Children.Insert(index, comp);
        }
        else
        {
            pnlBtnLeft.appendChild(comp);
        }

        var componentIndex = LeftComponents.IndexOf(button);
        if (componentIndex >= 0)
        {
            LeftComponents.Insert(componentIndex, comp);
        }
        else
        {
            LeftComponents.Add(comp);
        }

        if (comp is Button compButton)
        {
            var leftIndex = Left.IndexOf(button);
            if (leftIndex >= 0)
            {
                Left.Insert(leftIndex, compButton);
            }
            else
            {
                Left.Add(compButton);
            }
        }
    }

    /// <summary>Java <c>addComponentsRight(Button button)</c>: registers the button in the map and appends it to the
    /// right panel.</summary>
    public void addComponentsRight(Button button)
    {
        if (button.getId() is string id && !buttonMap.ContainsKey(id))
        {
            buttonMap[id] = button;
        }

        pnlBtnRight!.appendChild(button);
        Right.Add(button);
    }

    /// <summary>Java <c>addComponentsCenter(Button button)</c>: registers the button in the map and appends it to the
    /// center panel.</summary>
    public void addComponentsCenter(Button button)
    {
        if (button.getId() is string id && !buttonMap.ContainsKey(id))
        {
            buttonMap[id] = button;
        }

        pnlBtnCenter!.appendChild(button);
        Center.Add(button);
    }

    /// <summary>Java <c>addComponentsCenter(Combobox cbb)</c>: appends the combobox to the center panel.</summary>
    public void addComponentsCenter(Combobox cbb)
    {
        pnlBtnCenter!.appendChild(cbb);
    }

    /// <summary>Java <c>getButton(String id)</c>: the button of the map (null when not found).</summary>
    public Button? getButton(string? id) => id is not null && buttonMap.TryGetValue(id, out var button) ? button : null;

    /// <summary>Java <c>setVisible(String id, boolean visible)</c>.</summary>
    public void setVisible(string? id, bool visible)
    {
        var btn = getButton(id);
        if (btn != null)
        {
            btn.setVisible(visible);
        }
    }

    /// <summary>Java <c>isVisible(String btnName)</c>: the button visibility, or false (with the "No ... button
    /// available" message) when the button is missing.</summary>
    public bool isVisible(string? btnName)
    {
        var btn = getButton(btnName);
        if (btn != null)
        {
            return btn.isVisible();
        }
        else
        {
            try
            {
                _ = Messagebox.showDialog("No " + btnName + " button available", "", Messagebox.OK,
                    Messagebox.INFORMATION);
            }
            catch (Exception)
            {
                //  Java prints the stack trace; the port ignores the dialog failure.
            }

            return false;
        }
    }

    /// <summary>Java <c>setEnabled(String id, boolean enabled)</c>.</summary>
    public void setEnabled(string? id, bool enabled)
    {
        var button = getButton(id);
        if (button != null)
        {
            button.setEnabled(enabled);
        }
    }

    /// <summary>Java <c>setEnabledAll(boolean enabled)</c>: enables/disables every button child of the left, right and
    /// center panels.</summary>
    public void setEnabledAll(bool enabled)
    {
        foreach (var child in pnlBtnLeft!.Children)
        {
            if (child is Button button)
            {
                button.setEnabled(enabled);
            }
        }

        foreach (var child in pnlBtnRight!.Children)
        {
            if (child is Button button)
            {
                button.setEnabled(enabled);
            }
        }

        foreach (var child in pnlBtnCenter!.Children)
        {
            if (child is Button button)
            {
                button.setEnabled(enabled);
            }
        }
    }

    /// <summary>Java <c>addActionListener(String event, EventListener listener)</c>: adds the listener to every button
    /// child of the left, right and center panels (plus any created button not yet in a panel, as the previous partial
    /// port did).</summary>
    public void addActionListener(string? evt, object? listener)
    {
        var attached = new HashSet<Button>();
        foreach (var child in pnlBtnLeft!.Children)
        {
            if (child is Button button && attached.Add(button))
            {
                button.addEventListener(evt, listener);
            }
        }

        foreach (var child in pnlBtnRight!.Children)
        {
            if (child is Button button && attached.Add(button))
            {
                button.addEventListener(evt, listener);
            }
        }

        foreach (var child in pnlBtnCenter!.Children)
        {
            if (child is Button button && attached.Add(button))
            {
                button.addEventListener(evt, listener);
            }
        }

        foreach (var button in Buttons)
        {
            if (attached.Add(button))
            {
                button.addEventListener(evt, listener);
            }
        }
    }

    /// <summary>Java <c>addActionListener(EventListener listener)</c>: alias for the onClick event.</summary>
    public void addActionListener(object? listener) => addActionListener("onClick", listener);

    /// <summary>Java <c>addButton(Button button)</c>: alias for addComponentsLeft.</summary>
    public void addButton(Button button) => addComponentsLeft(button);

    /// <summary>Java <c>getOKButton()</c>: alias for getButton("Ok").</summary>
    public Button? getOKButton() => getButton(A_OK);
}

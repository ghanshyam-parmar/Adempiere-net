using org.adempiere.webui;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ConfirmPanel</c> (574 J, partial): the button-name constants, CreateButton and the
/// left/center/right button collections of the dialog button bar.
/// </summary>
public class ConfirmPanel : ISclassComponent
{
    /// <summary>The CSS class (Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>; ISclassComponent).</summary>
    public string? Sclass { get; private set; }

    /// <inheritdoc />
    public string? getSclass() => Sclass;

    /// <inheritdoc />
    public void setSclass(string? sclass) => Sclass = sclass;

    /// <summary>The width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>The component id (Java getId(); the port uses the action command as id).</summary>
    public string? Id { get; set; }

    /// <summary>The style (Java ZK getStyle/setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>Java <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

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

    /// <summary>All created buttons.</summary>
    public List<Button> Buttons { get; } = [];

    /// <summary>Java buttonMap (id -> button).</summary>
    private readonly Dictionary<string, Button> buttonMap = [];

    /// <summary>Left buttons.</summary>
    public List<Button> Left { get; } = [];

    /// <summary>Center buttons.</summary>
    public List<Button> Center { get; } = [];

    /// <summary>Right buttons.</summary>
    public List<Button> Right { get; } = [];

    /// <summary>The contents of the left button panel in order, including non-button components inserted with
    /// <see cref="addComponentLeftBefore"/> (Java <c>pnlBtnLeft</c>).</summary>
    public List<object?> LeftComponents { get; } = [];

    /// <summary>Java <c>ConfirmPanel(boolean withCancel)</c>: delegates to the six-argument constructor.</summary>
    public ConfirmPanel(bool withCancel) : this(withCancel, false, false, false, false, false)
    {
    }

    /// <summary>Java <c>ConfirmPanel(boolean withCancelButton, boolean withRefreshButton, boolean withResetButton,
    /// boolean withCustomizeButton, boolean withHistoryButton, boolean withZoomButton)</c>: Cancel and OK on the
    /// right, Refresh/Reset/Customize/History/Zoom on the left.</summary>
    public ConfirmPanel(bool withCancelButton, bool withRefreshButton, bool withResetButton, bool withCustomizeButton,
        bool withHistoryButton, bool withZoomButton)
    {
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

    /// <summary>Java <c>ConfirmPanel()</c>.</summary>
    public ConfirmPanel() : this(false)
    {
    }

    /// <summary>Java <c>createButton(String name)</c>.</summary>
    public Button createButton(string name)
    {
        var button = new Button(name) { Name = name };
        Buttons.Add(button);
        buttonMap[name] = button;
        return button;
    }

    /// <summary>Java <c>addComponentsLeft</c>.</summary>
    public void addComponentsLeft(Button button)
    {
        if (!buttonMap.ContainsKey(button.getId() ?? string.Empty))
        {
            buttonMap[button.getId() ?? string.Empty] = button;
        }

        Left.Add(button);
        LeftComponents.Add(button);
    }

    /// <summary>Java <c>addComponentsRight</c>.</summary>
    public void addComponentsRight(Button button) => Right.Add(button);

    /// <summary>Java <c>addComponentsCenter</c>.</summary>
    public void addComponentsCenter(Button button) => Center.Add(button);

    /// <summary>Java <c>getButton(String id)</c>.</summary>
    public Button? getButton(string? id) => id is not null && buttonMap.TryGetValue(id, out var button) ? button : null;

    /// <summary>Java <c>getOKButton()</c>: alias for getButton("Ok").</summary>
    public Button? getOKButton() => getButton(A_OK);

    /// <summary>Java <c>addActionListener(String event, EventListener listener)</c>: adds the listener to the left, right
    /// and center buttons.</summary>
    public void addActionListener(string? evt, object? listener)
    {
        foreach (var button in Left)
        {
            button.addEventListener(evt, listener);
        }

        foreach (var button in Right)
        {
            button.addEventListener(evt, listener);
        }

        foreach (var button in Center)
        {
            button.addEventListener(evt, listener);
        }
    }

    /// <summary>Java <c>addActionListener(EventListener listener)</c>: alias for the onClick listener. The port's default
    /// constructor does not add its buttons to the left/right/center lists, so the created buttons are used directly.</summary>
    public void addActionListener(object? listener)
    {
        foreach (var button in Buttons)
        {
            button.addEventListener("onClick", listener);
        }
    }

    /// <summary>Java <c>addButton(Button)</c>: alias for addComponentsLeft.</summary>
    public void addButton(Button button) => addComponentsLeft(button);

    /// <summary>Java <c>addComponentLeftBefore(Component comp, Button button)</c>: registers the button and puts the
    /// component before it in the left list.</summary>
    public void addComponentLeftBefore(object? comp, Button button)
    {
        if (button.getId() is string id && !buttonMap.ContainsKey(id))
        {
            buttonMap[id] = button;
        }

        var index = Left.IndexOf(button);
        if (comp is Button compButton)
        {
            if (index >= 0)
            {
                Left.Insert(index, compButton);
            }
            else
            {
                Left.Add(compButton);
            }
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
    }

    /// <summary>Java <c>addProcessButton(String btName, String imgName)</c>: creates the button, adds it to the center
    /// buttons and returns it.</summary>
    public Button addProcessButton(string btName, string? imgName)
    {
        var btProcess = createButton(btName);
        addComponentsCenter(btProcess);
        if (!string.IsNullOrEmpty(imgName))
        {
            btProcess.Image = "images/" + imgName;
        }

        return btProcess;
    }

    /// <summary>Java <c>setVisible(String id, boolean visible)</c>.</summary>
    public void setVisible(string? id, bool visible)
    {
        var button = getButton(id);
        if (button is not null)
        {
            button.setVisible(visible);
        }
    }

    /// <summary>Java <c>isVisible(String btnName)</c>: the button visibility; false when the button is missing.</summary>
    public bool isVisible(string? btnName)
    {
        var button = getButton(btnName);
        return button?.isVisible() ?? false;
    }

    /// <summary>Java <c>setEnabled(String id, boolean enabled)</c>.</summary>
    public void setEnabled(string? id, bool enabled)
    {
        var button = getButton(id);
        if (button is not null)
        {
            button.setEnabled(enabled);
        }
    }

    /// <summary>Java <c>setEnabledAll(boolean enabled)</c>: enables/disables all left, right and center buttons.</summary>
    public void setEnabledAll(bool enabled)
    {
        foreach (var button in Left)
        {
            button.setEnabled(enabled);
        }

        foreach (var button in Right)
        {
            button.setEnabled(enabled);
        }

        foreach (var button in Center)
        {
            button.setEnabled(enabled);
        }
    }
}

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ConfirmPanel</c> (574 J, partial): the button-name constants, CreateButton and the
/// left/center/right button collections of the dialog button bar.
/// </summary>
public class ConfirmPanel
{
    /// <summary>The component id (Java getId(); the port uses the action command as id).</summary>
    public string? Id { get; set; }

    /// <summary>Java <c>getId()</c>.</summary>
    public string? getId() => Id;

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

    /// <summary>Left buttons.</summary>
    public List<Button> Left { get; } = [];

    /// <summary>Center buttons.</summary>
    public List<Button> Center { get; } = [];

    /// <summary>Right buttons.</summary>
    public List<Button> Right { get; } = [];

    /// <summary>Java <c>ConfirmPanel(boolean withCancel)</c>.</summary>
    public ConfirmPanel(bool withCancel)
    {
        _ = createButton(A_OK);
        if (withCancel)
        {
            _ = createButton(A_CANCEL);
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
        return button;
    }

    /// <summary>Java <c>addComponentsLeft</c>.</summary>
    public void addComponentsLeft(Button button) => Left.Add(button);

    /// <summary>Java <c>addComponentsRight</c>.</summary>
    public void addComponentsRight(Button button) => Right.Add(button);

    /// <summary>Java <c>addComponentsCenter</c>.</summary>
    public void addComponentsCenter(Button button) => Center.Add(button);
}

namespace Adempiere.Server.Webui.Component;

/// <summary>Common surface of the component package's EditorBox subclasses (Text + the setText of the String constructors).</summary>
public abstract class EditorBox
{
    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>Java <c>setText(String)</c>.</summary>
    public void SetText(string? text) => Text = text;
}

/// <summary>Port of <c>org.adempiere.webui.component.FWindow</c> (38 J, ZK Window subclass with the default constructor).</summary>
public class FWindow : Window
{
    /// <summary>Java <c>FWindow()</c>.</summary>
    public FWindow()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.FToolbar</c> (39 J): getName() returns getId().</summary>
public class FToolbar
{
    /// <summary>The id (Java getId).</summary>
    public string? Id { get; set; }

    /// <summary>Java <c>getName()</c> - the id.</summary>
    public string? GetName() => Id;
}

/// <summary>Port of <c>org.adempiere.webui.component.Urlbox</c> (39 J): EditorBox with the url text.</summary>
public class Urlbox : EditorBox
{
    /// <summary>Java <c>Urlbox()</c>.</summary>
    public Urlbox()
    {
    }

    /// <summary>Java <c>Urlbox(String url)</c>.</summary>
    public Urlbox(string url) => Text = url;
}

/// <summary>Port of <c>org.adempiere.webui.component.FilenameBox</c> (40 J): EditorBox with the file name text.</summary>
public class FilenameBox : EditorBox
{
    /// <summary>Java <c>FilenameBox()</c>.</summary>
    public FilenameBox()
    {
    }

    /// <summary>Java <c>FilenameBox(String fileName)</c>.</summary>
    public FilenameBox(string fileName) => Text = fileName;
}

/// <summary>Port of <c>org.adempiere.webui.component.Bandbox</c> (42 J): the enabled flag (setDisabled(!enabled)).</summary>
public class Bandbox
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;
}

/// <summary>Port of <c>org.adempiere.webui.component.Combinationbox</c> (41 J): EditorBox with the url text.</summary>
public class Combinationbox : EditorBox
{
    /// <summary>Java <c>Combinationbox()</c>.</summary>
    public Combinationbox()
    {
    }

    /// <summary>Java <c>Combinationbox(String url)</c>.</summary>
    public Combinationbox(string url) => Text = url;
}

/// <summary>Port of <c>org.adempiere.webui.component.PAttributebox</c> (44 J): EditorBox with the description text.</summary>
public class PAttributebox : EditorBox
{
    /// <summary>Java <c>PAttributebox()</c>.</summary>
    public PAttributebox()
    {
    }

    /// <summary>Java <c>PAttributebox(String description)</c>.</summary>
    public PAttributebox(string description) => Text = description;
}

/// <summary>Port of <c>org.adempiere.webui.component.Window</c> (65 J): ZK Window with the MODE/INSERT constants and dispose.</summary>
public class Window
{
    /// <summary>modal.</summary>
    public const string MODE_MODAL = "modal";

    /// <summary>popup.</summary>
    public const string MODE_POPUP = "popup";

    /// <summary>overlapped.</summary>
    public const string MODE_OVERLAPPED = "overlapped";

    /// <summary>embedded.</summary>
    public const string MODE_EMBEDDED = "embedded";

    /// <summary>highlighted.</summary>
    public const string MODE_HIGHLIGHTED = "highlighted";

    /// <summary>mode.</summary>
    public const string MODE_KEY = "mode";

    /// <summary>insertPosition.</summary>
    public const string INSERT_POSITION_KEY = "insertPosition";

    /// <summary>insertEnd.</summary>
    public const string INSERT_END = "insertEnd";

    /// <summary>insertNext.</summary>
    public const string INSERT_NEXT = "insertNext";

    /// <summary>The title (Java getTitle/setTitle).</summary>
    public string? Title { get; set; }

    /// <summary>The id (Java getId).</summary>
    public string? Id { get; set; }

    /// <summary>Shadow (Java setShadow(false) in the ctor).</summary>
    public bool Shadow { get; set; }

    /// <summary>Java <c>Window()</c>: setShadow(false).</summary>
    public Window()
    {
        Shadow = false;
    }

    /// <summary>Java <c>dispose()</c>: detaches the window.</summary>
    public void Dispose()
    {
        Disposed = true;
    }

    /// <summary>Whether Dispose was called.</summary>
    public bool Disposed { get; private set; }
}

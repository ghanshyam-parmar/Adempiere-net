namespace org.adempiere.webui.component;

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

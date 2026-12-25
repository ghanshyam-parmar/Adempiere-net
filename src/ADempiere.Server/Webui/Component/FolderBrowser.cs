namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.FolderBrowser</c> (187 J, partial): the folder browser window (showDirOnly, GetPath).
/// The ZK tree/listbox UI + the onEvent navigation are not ported yet.
/// </summary>
public class FolderBrowser : Window
{
    /// <summary>Show only directories (Java ctor arg).</summary>
    public bool showDirOnly { get; }

    /// <summary>The selected path (Java getPath).</summary>
    public string? path { get; private set; }

    /// <summary>Java <c>FolderBrowser()</c>.</summary>
    public FolderBrowser() : this(false)
    {
    }

    /// <summary>Java <c>FolderBrowser(boolean showDirOnly)</c>.</summary>
    public FolderBrowser(bool showDirOnly)
    {
        this.showDirOnly = showDirOnly;
        Title = "Folder Browser";
    }

    /// <summary>Java <c>getPath()</c>.</summary>
    public string? GetPath() => path;

    /// <summary>Sets the selected path (the Java path field).</summary>
    public void setPath(string? path) => this.path = path;
}

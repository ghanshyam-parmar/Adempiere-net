namespace org.adempiere.webui.component;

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

namespace org.adempiere.webui.component;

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

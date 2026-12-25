namespace org.adempiere.webui.component;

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

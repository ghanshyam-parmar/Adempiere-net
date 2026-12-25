namespace org.adempiere.webui.component;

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

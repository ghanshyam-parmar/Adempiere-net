using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WProcessAction</c> (110 J, partial): the process menu action.</summary>
public class WProcessAction
{
    /// <summary>The parent window panel (Java AbstractADWindowPanel).</summary>
    public object? Parent { get; }

    /// <summary>Java ctor.</summary>
    public WProcessAction(object? parent) => Parent = parent;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>openOption(Component invoker)</c>.</summary>
    public void OpenOption(object? invoker)
    {
    }
}

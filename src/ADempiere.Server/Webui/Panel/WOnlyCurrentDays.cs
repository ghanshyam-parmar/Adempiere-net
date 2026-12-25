using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WOnlyCurrentDays</c> (153 J, partial): the current-days dialog.</summary>
public class WOnlyCurrentDays : Component.Window
{
    /// <summary>The current days (Java getCurrentDays).</summary>
    public int CurrentDays { get; private set; }

    /// <summary>Java ctor.</summary>
    public WOnlyCurrentDays()
    {
    }

    /// <summary>Java <c>getCurrentDays()</c>.</summary>
    public int GetCurrentDays() => CurrentDays;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

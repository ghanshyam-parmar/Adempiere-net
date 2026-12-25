using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WLocationDialog</c> (748 J, partial): the location dialog.</summary>
public class WLocationDialog : Component.Window
{
    /// <summary>The location (Java getValue).</summary>
    public MLocation? Value { get; private set; }

    /// <summary>Changed (Java isChanged).</summary>
    public bool Changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WLocationDialog(string? title, MLocation? location)
    {
        Title = title;
        Value = location;
    }

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool IsChanged() => Changed;

    /// <summary>Java <c>getValue()</c>.</summary>
    public MLocation? GetValue() => Value;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

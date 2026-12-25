using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WLocatorDialog</c> (562 J, partial): the locator dialog.</summary>
public class WLocatorDialog : Component.Window
{
    /// <summary>The value (Java getValue).</summary>
    public int? Value { get; private set; }

    /// <summary>changed (Java isChanged).</summary>
    public bool changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WLocatorDialog(string? title, object? locatorLookup)
    {
        Title = title;
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public int? getValue() => Value;

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool isChanged() => changed;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}

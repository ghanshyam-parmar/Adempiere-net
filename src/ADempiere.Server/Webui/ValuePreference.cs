using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.ValuePreference</c> (540 J, partial): the value-preference window.</summary>
public class ValuePreference : Component.Window
{
    /// <summary>ValuePreference name.</summary>
    public const string NAME = "ValuePreference";

    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public ValuePreference(int windowNo)
    {
        this.windowNo = windowNo;
    }

    /// <summary>Java static <c>start(GridField, Object)</c>.</summary>
    public static ValuePreference start(Compiere.Model.GridField? mField, object? aValue) => new(0);

    /// <summary>Java static <c>start(GridField, Object, String)</c>.</summary>
    public static ValuePreference start(Compiere.Model.GridField? mField, object? aValue, string? displayValue) => new(0);

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>delete()</c>.</summary>
    public int delete() => 0;

    /// <summary>Java <c>insert()</c>.</summary>
    public void insert()
    {
    }
}

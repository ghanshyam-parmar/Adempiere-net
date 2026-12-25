using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WAssignmentEditor</c> (166 J, partial): resource assignment editor.</summary>
public class WAssignmentEditor : WEditor
{
    private object? value = null;

    /// <summary>The EditorBox component (Java getComponent).</summary>
    public Component.EditorBox? Component { get; } = null;

    /// <summary>Java ctor.</summary>
    public WAssignmentEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] GetEvents() => [];

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.EditorBox? GetComponent() => Component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WUrlEditor</c> (173 J, partial): URL editor.</summary>
public class WUrlEditor : WEditor
{
    private object? value = null;

    /// <summary>The Urlbox component (Java getComponent).</summary>
    public Component.Urlbox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WUrlEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Urlbox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Urlbox? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WImageEditor</c> (174 J, partial): image editor.</summary>
public class WImageEditor : WEditor
{
    private object? value = null;

    /// <summary>The image component (Java Image; no Image component class in the port - object).</summary>
    public object? Component { get; private set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WImageEditor(GridField gridField) : base(gridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? GetComponent() => Component;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void SetMandatory(bool mandatory) => Mandatory = mandatory;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WFilenameEditor</c> (184 J, partial): file name editor.</summary>
public class WFilenameEditor : WEditor
{
    private object? value = null;

    /// <summary>The FilenameBox component (Java getComponent).</summary>
    public Component.FilenameBox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WFilenameEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.FilenameBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.FilenameBox? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WFileDirectoryEditor</c> (122 J, partial): file directory editor.</summary>
public class WFileDirectoryEditor : WEditor
{
    private object? value = null;

    /// <summary>The FilenameBox component (Java getComponent).</summary>
    public Component.FilenameBox? Component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WFileDirectoryEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.FilenameBox();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void SetValue(object? newValue) => value = newValue;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.FilenameBox? GetComponent() => Component;
}

/// <summary>Port of <c>org.adempiere.webui.editor.WBinaryEditor</c> (144 J, partial): binary field editor.</summary>
public class WBinaryEditor : WEditor
{
    private object? value = null;

    /// <summary>The button component (Java getComponent).</summary>
    public Component.Button? Component { get; private set; }

    /// <summary>Mandatory (Java isMandatory/setMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>Java ctor.</summary>
    public WBinaryEditor(GridField gridField) : base(gridField)
    {
        Component = new Component.Button();
    }

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string GetDisplay() => GetValue()?.ToString() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>.</summary>
    public object? GetValue() => value;

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>.</summary>
    public void SetMandatory(bool mandatory) => Mandatory = mandatory;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Button? GetComponent() => Component;
}


using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WRecordInfo</c> (218 J, partial): the record-info window.</summary>
public class WRecordInfo
{
    /// <summary>The title.</summary>
    public string? Title { get; }

    /// <summary>The grid field (Java ctor arg).</summary>
    public GridField? GridField { get; }

    /// <summary>Java ctor (title, DataStatusEvent, GridField).</summary>
    public WRecordInfo(string? title, object? dataStatusEvent, GridField? gridField)
    {
        Title = title;
        GridField = gridField;
    }

    /// <summary>Java ctor (title, DataStatusEvent).</summary>
    public WRecordInfo(string? title, object? dataStatusEvent) : this(title, dataStatusEvent, null)
    {
    }

    /// <summary>Java ctor (GridField).</summary>
    public WRecordInfo(GridField? gridField) : this(null, null, gridField)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java static <c>start(GridField)</c>.</summary>
    public static void Start(GridField gridField)
    {
        _ = new WRecordInfo(null, null, gridField);
    }

    /// <summary>Java static <c>addMenu(WEditorPopupMenu)</c>.</summary>
    public static void AddMenu(org.adempiere.webui.editor.WEditorPopupMenu? popupMenu)
    {
    }
}

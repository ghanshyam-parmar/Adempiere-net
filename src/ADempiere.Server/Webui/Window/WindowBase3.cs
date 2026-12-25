using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.WChat</c> (185 J, partial): the record-chat window.</summary>
public class WChat : Component.Window
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>CM_Chat_ID.</summary>
    public int CM_Chat_ID { get; }

    /// <summary>Java ctor (WindowNo, CM_Chat_ID, ...).</summary>
    public WChat(int windowNo, int cmChatId)
    {
        WindowNo = windowNo;
        CM_Chat_ID = cmChatId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WTask</c> (203 J, partial): the task window.</summary>
public class WTask : Component.Window
{
    /// <summary>The task.</summary>
    public MTask? Task { get; }

    /// <summary>Java ctor.</summary>
    public WTask(string? title, MTask task)
    {
        Title = title;
        Task = task;
    }

    /// <summary>Java static <c>start(String title, MTask task)</c>.</summary>
    public static void Start(string? title, MTask task)
    {
        _ = new WTask(title, task);
    }

    /// <summary>Java <c>executeTask()</c>.</summary>
    public void ExecuteTask()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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


using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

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

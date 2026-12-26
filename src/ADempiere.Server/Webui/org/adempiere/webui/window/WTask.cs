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
    public static void start(string? title, MTask task)
    {
        _ = new WTask(title, task);
    }

    /// <summary>Java <c>executeTask()</c>.</summary>
    public void executeTask()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>run()</c>: runs the task.</summary>
    public void run() => executeTask();
}

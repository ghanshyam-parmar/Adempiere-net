using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Apps;

/// <summary>Port of <c>org.adempiere.webui.apps.IZKProcessDialog</c> (33 J): the process dialog contract.</summary>
public interface IZKProcessDialog
{
    /// <summary>Java <c>runProcess()</c>.</summary>
    void RunProcess();
}

/// <summary>Port of <c>org.adempiere.webui.apps.BusyDialog</c> (47 J, partial): the "processing" busy dialog.</summary>
public class BusyDialog : Component.Window
{
    /// <summary>Java <c>BusyDialog()</c>.</summary>
    public BusyDialog()
    {
        Shadow = false;
    }
}

/// <summary>Port of <c>org.adempiere.webui.apps.DesktopRunnable</c> (56 J, partial): a Runnable bound to a desktop (WeakReference).</summary>
public class DesktopRunnable
{
    private readonly object? runnable;
    private readonly WeakReference? desktopWeakRef;

    /// <summary>Java ctor (Runnable, Desktop).</summary>
    public DesktopRunnable(object? runnable, object? desktop)
    {
        this.runnable = runnable;
        desktopWeakRef = desktop is null ? null : new WeakReference(desktop);
    }

    /// <summary>Java <c>run()</c> - the ported Runnable.</summary>
    public void Run()
    {
        if (runnable is Action action)
        {
            action();
        }
        else if (runnable is System.Threading.Tasks.Task task)
        {
            task.Wait();
        }
    }

    /// <summary>The desktop if still alive (Java desktopWeakRef.get()).</summary>
    public object? GetDesktop() => desktopWeakRef?.Target;
}

/// <summary>Port of <c>org.adempiere.webui.apps.graph.WViewPI</c> (18 J, partial): the performance-indicator view.</summary>
public class WViewPI
{
    /// <summary>Java <c>initForm()</c>.</summary>
    public void InitForm()
    {
    }
}

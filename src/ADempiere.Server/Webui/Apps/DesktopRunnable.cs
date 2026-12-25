using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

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

using org.adempiere.webui.panel;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WMergeUI</c> (Java 41 lines): the merge form wrapper — a
/// <see cref="CustomForm"/> that delegates the background echo events <c>runProcess</c>/<c>onAfterProcess</c> to the
/// <see cref="WMerge"/> controller.
/// </summary>
public class WMergeUI : CustomForm
{
    private readonly WMerge? m_merge;

    /// <summary>Java <c>WMergeUI(WMerge merge)</c>.</summary>
    public WMergeUI(WMerge? merge)
    {
        m_merge = merge;
    }

    /// <summary>Java <c>runProcess()</c>: runs the merge from the echoed event.</summary>
    public void runProcess()
    {
        m_merge?.runProcess();
    }

    /// <summary>Java <c>onAfterProcess()</c>: finishes the merge from the echoed event.</summary>
    public void onAfterProcess()
    {
        m_merge?.onAfterProcess();
    }
}

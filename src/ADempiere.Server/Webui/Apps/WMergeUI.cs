using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WMergeUI</c> (41 J, partial): the merge form wrapper.</summary>
    public class WMergeUI
    {
        private readonly WMerge? merge;

        /// <summary>Java ctor.</summary>
        public WMergeUI(WMerge merge) => this.merge = merge;

        /// <summary>Java <c>runProcess()</c>.</summary>
        public void RunProcess() => merge?.RunProcess();

        /// <summary>Java <c>onAfterProcess()</c>.</summary>
        public void OnAfterProcess() => merge?.OnAfterProcess();
    }

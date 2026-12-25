using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WDeleteEntity</c> (394 J, partial): the delete-entity form.</summary>
    public class WDeleteEntity
    {
        /// <summary>The tree (ZK Tree; object).</summary>
        public object? Tree { get; set; }

        /// <summary>The tree columns.</summary>
        public object? treeCols { get; set; }

        /// <summary>The dry-run checkbox.</summary>
        public Component.Checkbox? dryRun { get; set; }

        /// <summary>The is-table-based checkbox.</summary>
        public Component.Checkbox? isTableBased { get; set; }
    }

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

        /// <summary>Java form (CustomForm; this controller acts as the form).</summary>
        public object form { get; } = new object();

        /// <summary>Java confirmPanel (ConfirmPanel with Ok/Cancel).</summary>
        public Component.ConfirmPanel confirmPanel { get; } = new(true);

        /// <summary>Java clientLabel.</summary>
        public Component.Label clientLabel { get; } = new();

        /// <summary>Java tableLabel.</summary>
        public Component.Label tableLabel { get; } = new();

        /// <summary>Java definitionLabel.</summary>
        public Component.Label definitionLabel { get; } = new();

        /// <summary>Java clientPick (Combobox).</summary>
        public Component.Combobox clientPick { get; } = new();

        /// <summary>Java tablePick (Combobox).</summary>
        public Component.Combobox tablePick { get; } = new();

        /// <summary>Java definitionPick (Combobox).</summary>
        public Component.Combobox definitionPick { get; } = new();

        /// <summary>Java <c>dynInit()</c>: sets the filter labels; the client/table/definition items are database lookups
        /// that the port does not fill here.</summary>
        public void dynInit()
        {
            var ctx = Compiere.Util.Env.GetCtx();
            clientLabel.setText(Compiere.Util.Msg.GetMsg(ctx, "AD_Client_ID"));
            tableLabel.setText(Compiere.Util.Msg.GetMsg(ctx, "AD_Table_ID"));
            definitionLabel.setText(Compiere.Util.Msg.GetMsg(ctx, "AD_CleanDefinition_ID"));
            definitionLabel.setVisible(false);
            definitionPick.setVisible(false);
        }

        /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
        public void dispose()
        {
            if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }

        /// <summary>Java <c>getForm()</c> - this controller acts as the form.</summary>
        public object getForm() => form;

        /// <summary>Java <c>onEvent(Event e)</c>: toggles the table/definition pickers on the isTableBased checkbox and disposes
        /// on Cancel. The event target is passed as the control id string (the ZK Event type is not ported).</summary>
        public void onEvent(object? e)
        {
            if (e is not string id || isTableBased is null)
            {
                return;
            }

            if (id == "isTableBased")
            {
                definitionPick.setVisible(!isTableBased.isChecked());
                definitionLabel.setVisible(!isTableBased.isChecked());
                tablePick.setVisible(isTableBased.isChecked());
                tableLabel.setVisible(isTableBased.isChecked());
            }
            else if (id == Component.ConfirmPanel.A_CANCEL)
            {
                dispose();
            }
        }

        /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> - empty in Java.</summary>
        public void valueChange(object? evt)
        {
        }

        /// <summary>Java <c>addToNode(DeleteEntitiesModel data, Object rootNode)</c>: adds a tree item (the ZK tree item is
        /// not ported).</summary>
        public void addToNode(object? data, object? rootNode)
        {
        }
    }

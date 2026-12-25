using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

/// <summary>Port of <c>org.adempiere.webui.apps.BusyDialog</c> (47 J, partial): the "processing" busy dialog.</summary>
public class BusyDialog : Component.Window
{
    /// <summary>Java <c>BusyDialog()</c>.</summary>
    public BusyDialog()
    {
        Shadow = false;
    }
}

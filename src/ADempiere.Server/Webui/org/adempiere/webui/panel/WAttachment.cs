using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WAttachment</c> (587 J, partial): the attachment window.</summary>
public class WAttachment : Component.Window
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>AD_Attachment_ID.</summary>
    public int AD_Attachment_ID { get; }

    /// <summary>Java ctor.</summary>
    public WAttachment(int windowNo, int adAttachmentId)
    {
        this.windowNo = windowNo;
        AD_Attachment_ID = adAttachmentId;
    }

    /// <summary>Java <c>displaySelected()</c>.</summary>
    public void displaySelected()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>dispose()</c>: closes the attachment dialog.</summary>
    public new void dispose()
    {
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }
}

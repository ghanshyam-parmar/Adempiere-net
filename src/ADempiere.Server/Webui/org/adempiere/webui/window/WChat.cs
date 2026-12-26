using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WChat</c> (185 J, partial): the record-chat window.</summary>
public class WChat : Component.Window
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>CM_Chat_ID.</summary>
    public int CM_Chat_ID { get; }

    /// <summary>Java ctor (windowNo, CM_Chat_ID, ...).</summary>
    public WChat(int windowNo, int cmChatId)
    {
        this.windowNo = windowNo;
        CM_Chat_ID = cmChatId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>actionPerformed(Event e)</c>: saves the chat entry on OK and closes the window (the chat model is not
    /// ported).</summary>
    public void actionPerformed(object? e)
    {
        if (e is string id && id == Component.ConfirmPanel.A_OK)
        {
            dispose();
        }
    }
}

namespace org.adempiere.webui.util;

/// <summary>Port of <c>org.adempiere.webui.util.IServerPushCallback</c>: the server-push UI update callback.</summary>
public interface IServerPushCallback
{
    /// <summary>Java <c>updateUI()</c>: performs the UI update (must be fast).</summary>
    void updateUI();
}

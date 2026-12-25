using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoGeneralPanel</c> (506 J, partial): the generic info panel.</summary>
public class InfoGeneralPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The query value.</summary>
    public string? QueryValue { get; }

    /// <summary>The table name.</summary>
    public string? TableName { get; }

    /// <summary>Java ctor.</summary>
    public InfoGeneralPanel(string? queryValue, int windowNo, string? tableName)
    {
        QueryValue = queryValue;
        WindowNo = windowNo;
        TableName = tableName;
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}

/// <summary>Port of <c>org.adempiere.webui.panel.RolePanel</c> (555 J, partial): the role-selection panel.</summary>
public class RolePanel : Component.Window
{
    /// <summary>The user name.</summary>
    public string? UserName { get; }

    /// <summary>Java ctor (ctx, loginWindow, userName, password).</summary>
    public RolePanel(IDictionary<string, object?> ctx, object? loginWindow, string? userName, string? password)
    {
        UserName = userName;
    }

    /// <summary>Java <c>validateRoles()</c>.</summary>
    public void ValidateRoles()
    {
    }

    /// <summary>Java <c>changeRole(Properties ctx)</c>.</summary>
    public void ChangeRole(IDictionary<string, object?> ctx)
    {
    }

    /// <summary>Java <c>cleanup()</c>.</summary>
    public void Cleanup()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.LoginPanel</c> (574 J, partial): the login panel.</summary>
public class LoginPanel : Component.Window
{
    /// <summary>The typed password (Java getTypedPassword/setTypedPassword).</summary>
    public string? TypedPassword { get; private set; }

    /// <summary>Java ctor.</summary>
    public LoginPanel(IDictionary<string, object?> ctx, object? loginWindow)
    {
    }

    /// <summary>Java <c>validateLogin()</c>.</summary>
    public void ValidateLogin()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void SetTypedPassword(string? password) => TypedPassword = password;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.InfoOrderPanel</c> (575 J, partial): the order info panel.</summary>
public class InfoOrderPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoOrderPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initComponents()</c>.</summary>
    public void InitComponents()
    {
    }

    /// <summary>Java <c>statInit()</c>.</summary>
    public void StatInit()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}

/// <summary>Port of <c>org.adempiere.webui.panel.WAttachment</c> (587 J, partial): the attachment window.</summary>
public class WAttachment : Component.Window
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>AD_Attachment_ID.</summary>
    public int AD_Attachment_ID { get; }

    /// <summary>Java ctor.</summary>
    public WAttachment(int windowNo, int adAttachmentId)
    {
        WindowNo = windowNo;
        AD_Attachment_ID = adAttachmentId;
    }

    /// <summary>Java <c>displaySelected()</c>.</summary>
    public void DisplaySelected()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.panel.InfoPaymentPanel</c> (601 J, partial): the payment info panel.</summary>
public class InfoPaymentPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoPaymentPanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}

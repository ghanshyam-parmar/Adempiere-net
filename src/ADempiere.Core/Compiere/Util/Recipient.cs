namespace Compiere.Util;

/// <summary>A message recipient (user, account and message type).</summary>
/// <remarks>Port of <c>org.compiere.util.Recipient</c>.</remarks>
public class Recipient
{
    private readonly int userId;
    private readonly string? accountName;
    private readonly string? messageType;

    /// <summary>Creates a recipient.</summary>
    public Recipient(int userId, string? accountName, string? messageType)
    {
        this.userId = userId;
        this.accountName = accountName;
        this.messageType = messageType;
    }

    /// <summary>The user id.</summary>
    public int GetUserId() => userId;

    /// <summary>The account name.</summary>
    public string? GetAccountName() => accountName;

    /// <summary>The message type.</summary>
    public string? GetMessageType() => messageType;
}

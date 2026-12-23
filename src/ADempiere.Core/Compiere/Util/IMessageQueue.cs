namespace Compiere.Util;

/// <summary>
/// A message in a queue: text, a file, or an input stream.
/// Port of <c>org.compiere.util.IMessageQueue</c>.
/// </summary>
public interface IMessageQueue
{
    /// <summary>Message type: text.</summary>
    public const int TEXT = 0;

    /// <summary>Message type: file.</summary>
    public const int FILE = 1;

    /// <summary>The message type (Java's <c>getType()</c>; renamed because <see cref="object.GetType()"/> exists).</summary>
    int GetMessageType();

    /// <summary>The message object.</summary>
    object? GetMessage();

    /// <summary>The message as text.</summary>
    string? GetMessageAsText();

    /// <summary>The message as an input stream.</summary>
    Stream? GetMessageAsInputStream();

    /// <summary>The file name.</summary>
    string? GetFileName();
}

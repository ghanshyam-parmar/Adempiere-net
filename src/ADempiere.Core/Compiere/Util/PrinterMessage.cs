using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// A file-queue message used for printing.
/// Port of <c>org.compiere.print.PrinterMessage</c>.
/// </summary>
public class PrinterMessage : IMessageQueue
{
    private readonly Stream? stream;
    private readonly string? fileName;

    /// <summary>Creates a printer message for a file.</summary>
    public PrinterMessage(FileInfo? fileToPrint)
    {
        // Validate null file.
        if (fileToPrint is null)
        {
            throw new global::Adempiere.Exceptions.AdempiereException("@File@ @NotFound@");
        }

        // Convert file.
        try
        {
            stream = fileToPrint.OpenRead();
            fileName = fileToPrint.Name;
        }
        catch (Exception ex)
        {
            throw new global::Adempiere.Exceptions.AdempiereException(ex);
        }
    }

    /// <summary>The message type (file).</summary>
    public int GetMessageType() => IMessageQueue.FILE;

    /// <summary>The message object (none).</summary>
    public object? GetMessage() => null;

    /// <summary>The message as text (none).</summary>
    public string? GetMessageAsText() => null;

    /// <summary>The message stream.</summary>
    public Stream? GetMessageAsInputStream() => stream;

    /// <summary>The file name.</summary>
    public string? GetFileName() => fileName;
}

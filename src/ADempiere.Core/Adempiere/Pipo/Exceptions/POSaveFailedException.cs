namespace Adempiere.Pipo.Exceptions;

/// <summary>
/// Thrown when a persistent object could not be saved during a pack-in operation.
/// Port of <c>org.adempiere.pipo.exception.POSaveFailedException</c>.
/// </summary>
public class POSaveFailedException : Exception
{
    /// <summary>Creates the exception without a message.</summary>
    public POSaveFailedException()
    {
    }

    /// <summary>Creates the exception with a message and an inner cause.</summary>
    public POSaveFailedException(string message, Exception? cause)
        : base(message, cause)
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public POSaveFailedException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception from an inner cause, using its message.</summary>
    public POSaveFailedException(Exception cause)
        : base(cause?.Message, cause)
    {
    }
}

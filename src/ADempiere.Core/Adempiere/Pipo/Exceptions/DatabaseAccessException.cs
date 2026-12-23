namespace Adempiere.Pipo.Exceptions;

/// <summary>
/// Thrown when the database could not be accessed during a pack-in/pack-out operation.
/// Port of <c>org.adempiere.pipo.exception.DatabaseAccessException</c>.
/// </summary>
public class DatabaseAccessException : Exception
{
    /// <summary>Creates the exception without a message.</summary>
    public DatabaseAccessException()
    {
    }

    /// <summary>Creates the exception with a message and an inner cause.</summary>
    public DatabaseAccessException(string message, Exception? cause)
        : base(message, cause)
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public DatabaseAccessException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception from an inner cause, using its message.</summary>
    public DatabaseAccessException(Exception cause)
        : base(cause?.Message, cause)
    {
    }
}

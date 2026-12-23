namespace Adempiere.Util.Exceptions;

/// <summary>
/// Thrown when a service cannot be instantiated through <see cref="Adempiere.Util.Services"/>.
/// Port of <c>org.adempiere.util.exceptions.ServicesException</c>.
/// </summary>
public class ServicesException : Exception
{
    /// <summary>Creates the exception with a message and an inner cause.</summary>
    public ServicesException(string message, Exception? cause)
        : base(message, cause)
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public ServicesException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception from an inner cause, using its message.</summary>
    public ServicesException(Exception cause)
        : base(cause?.Message, cause)
    {
    }
}

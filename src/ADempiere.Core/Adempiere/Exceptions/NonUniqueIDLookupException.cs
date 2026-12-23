namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when an id lookup matched more than one record.
/// Port of <c>org.compiere.model.NonUniqueIDLookupException</c>.
/// </summary>
public class NonUniqueIDLookupException : Exception
{
    /// <summary>Creates the exception for the given lookup key.</summary>
    public NonUniqueIDLookupException(string? what)
        : base("Non Unique ID Lookup found for " + what)
    {
    }
}

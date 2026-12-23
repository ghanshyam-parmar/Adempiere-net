namespace Adempiere.Exceptions;

/// <summary>
/// Thrown when a query expected a single record but found several.
/// Port of <c>org.compiere.util.DBMoreThenOneRecordsFoundException</c>.
/// </summary>
public class DBMoreThenOneRecordsFoundException : Exception
{
    private const string AD_Message = "QueryMoreThanOneRecordsFound";

    /// <summary>Creates the exception with a detail message.</summary>
    public DBMoreThenOneRecordsFoundException(string? detailMessage)
        : base("@" + AD_Message + "@ (" + detailMessage + ")")
    {
    }
}

using System.Globalization;

namespace Adempiere.Util;

/// <summary>
/// Date helpers.
/// Port of <c>org.adempiere.util.DateUtil</c>.
/// </summary>
public static class DateUtil
{
    /// <summary>Returns the current date as <c>yyMMdd</c>.</summary>
    /// <remarks>
    /// The Java original builds the string from <c>Calendar</c> fields and takes the last two year digits;
    /// that is exactly the invariant <c>yyMMdd</c> format.
    /// </remarks>
    public static string GetDateString()
        => DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
}

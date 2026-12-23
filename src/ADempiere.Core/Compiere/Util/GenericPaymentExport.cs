using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Generic Payment Export.
/// Sample implementation of the Payment Export interface - brought here from <c>MPaySelectionCheck</c>.
/// Port of <c>org.compiere.util.GenericPaymentExport</c> (247 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port of the sample payment export.
/// <c>AbstractPaymentExport</c> does not exist anywhere in this tree: the Java base of this class is
/// <c>PaymentExportList</c>, which is already ported (<see cref="PaymentExportList"/>), so nothing had to be inlined.
/// </para>
/// <para>Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>: <c>isDirectory()</c> → <see cref="Directory.Exists(string)"/>,
/// <c>exists()</c> → <see cref="FileInfo.Exists"/>, <c>delete()</c> → <see cref="FileInfo.Delete"/>,
/// <c>getAbsolutePath()</c> → <see cref="FileSystemInfo.FullName"/>; <c>java.io.FileWriter</c> →
/// <see cref="StreamWriter"/> (<c>write</c>/<c>flush</c>/<c>close</c> → <see cref="TextWriter.Write(string)"/>/
/// <see cref="TextWriter.Flush"/>/<see cref="TextWriter.Close"/>), with the same default encoding handling already
/// documented by <see cref="PaymentExportList"/>.</item>
/// <item><c>List&lt;MPaySelectionCheck&gt;</c> → the abstract base's <see cref="IReadOnlyList{T}"/> of the generated
/// <see cref="X_C_PaySelectionCheck"/> row: C# overrides cannot narrow the parameter type, and the Java generic is
/// erased to that row type in the port, so each element is used as the ported <see cref="MPaySelectionCheck"/> (and
/// re-materialized by id when a caller passes a plain generated row, which is what the Java generic guarantees at
/// compile time).</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> and the ADO.NET
/// <see cref="System.Data.Common.DbDataReader"/> read through <see cref="JdbcRead"/> (JDBC NULL semantics: a NULL
/// string is <see langword="null"/>). Java's <c>pstmt.setInt(1, partnerId)</c> becomes the bound parameter list.</item>
/// <item><c>java.util.logging.Level.SEVERE</c>/<c>WARNING</c> → <see cref="LogLevel"/>.</item>
/// <item>Java appends the <c>Timestamp</c>/<c>BigDecimal</c> objects, so a null value printed <c>"null"</c> (Java's
/// <c>StringBuilder.append(Object)</c>); the port keeps that text explicitly (<see cref="FormatTimestamp"/>,
/// <see cref="FormatAmount"/> and <see cref="Text"/>). The timestamp keeps Java's <c>Timestamp.toString()</c> shape
/// (<c>yyyy-MM-dd HH:mm:ss.f</c>, as <c>ImportPriceList</c> documents for the same conversion) and amounts are formatted
/// with the invariant culture so the decimal separator stays Java's <c>'.'</c>.</item>
/// <item>Java catches <c>SQLException</c>/<c>Exception</c>; C# has no checked exceptions, so those blocks catch
/// <see cref="Exception"/> — the same values the Java code produces (0, -1, <see langword="null"/> or a logged
/// error).</item>
/// <item><c>Env.NL</c> is the port's <c>Env.NL</c> (the Java line separator).</item>
/// </list>
/// </remarks>
public class GenericPaymentExport : PaymentExportList
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(GenericPaymentExport));

    /// <summary>BPartner Info Index for Value.</summary>
    private const int BP_VALUE = 0;

    /// <summary>BPartner Info Index for Name.</summary>
    private const int BP_NAME = 1;

    /// <summary>BPartner Info Index for Contact Name.</summary>
    private const int BP_CONTACT = 2;

    /// <summary>BPartner Info Index for Address 1.</summary>
    private const int BP_ADDR1 = 3;

    /// <summary>BPartner Info Index for Address 2.</summary>
    private const int BP_ADDR2 = 4;

    /// <summary>BPartner Info Index for City.</summary>
    private const int BP_CITY = 5;

    /// <summary>BPartner Info Index for Region.</summary>
    private const int BP_REGION = 6;

    /// <summary>BPartner Info Index for Postal Code.</summary>
    private const int BP_POSTAL = 7;

    /// <summary>BPartner Info Index for Country.</summary>
    private const int BP_COUNTRY = 8;

    /// <summary>BPartner Info Index for Reference No.</summary>
    private const int BP_REFNO = 9;

    /**************************************************************************
     *  Export to File
     *  @param paySelectionChecks array of checks
     *  @param file file to export checks
     *  @return number of lines
     *************************************************************************/

    /// <summary>
    /// Export to File.
    /// </summary>
    /// <param name="paySelectionChecks">List of checks.</param>
    /// <param name="file">File to export checks.</param>
    /// <param name="error">Error buffer.</param>
    /// <returns>Number of lines.</returns>
    public override int ExportToFile(IReadOnlyList<X_C_PaySelectionCheck> paySelectionChecks, FileInfo? file,
        StringBuilder? error)
    {
        if (paySelectionChecks is null || paySelectionChecks.Count == 0)
        {
            return 0;
        }

        //	Java dereferences these arguments (a NullPointerException).
        var exportFile = file!;
        var errorBuffer = error!;
        //	Must be a file
        if (Directory.Exists(exportFile.FullName))
        {
            errorBuffer.Append("No se puede escribir, el archivo seleccionado es un directorio - "
                               + exportFile.FullName);
            s_log.Log(LogLevel.Severe, errorBuffer.ToString());
            return -1;
        }

        //	delete if exists
        try
        {
            if (exportFile.Exists)
            {
                exportFile.Delete();
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Warning, "Could not delete - " + exportFile.FullName, e);
        }

        const char x = '"';      //  ease
        var noLines = 0;
        StringBuilder? line = null;
        try
        {
            var fw = new StreamWriter(exportFile.FullName);

            //	write header
            line = new StringBuilder();
            line.Append(x).Append("Value").Append(x).Append(',')
                .Append(x).Append("Name").Append(x).Append(',')
                .Append(x).Append("Contact").Append(x).Append(',')
                .Append(x).Append("Addr1").Append(x).Append(',')
                .Append(x).Append("Addr2").Append(x).Append(',')
                .Append(x).Append("City").Append(x).Append(',')
                .Append(x).Append("State").Append(x).Append(',')
                .Append(x).Append("ZIP").Append(x).Append(',')
                .Append(x).Append("Country").Append(x).Append(',')
                .Append(x).Append("ReferenceNo").Append(x).Append(',')
                .Append(x).Append("DocumentNo").Append(x).Append(',')
                .Append(x).Append("PayDate").Append(x).Append(',')
                .Append(x).Append("Currency").Append(x).Append(',')
                .Append(x).Append("PayAmount").Append(x).Append(',')
                .Append(x).Append("Comment").Append(x)
                .Append(Env.NL);
            fw.Write(line.ToString());
            noLines++;

            //	write lines
            foreach (var check in paySelectionChecks)
            {
                if (check is null)
                {
                    continue;
                }

                //	Java's List<MPaySelectionCheck>; the port base carries the generated row type.
                var paySelectionCheck = check as MPaySelectionCheck
                    ?? new MPaySelectionCheck(check.GetCtx(), check.C_PaySelectionCheck_ID, check.Get_TrxName());
                //	BPartner Info
                var bp = GetBPartnerInfo(paySelectionCheck.C_BPartner_ID);

                //	Comment - list of invoice document no
                var comment = new StringBuilder();
                var paySelectionLines = paySelectionCheck.GetPaySelectionLinesAsList(false);
                foreach (var paySelectionLine in paySelectionLines)
                {
                    if (paySelectionLine.GetID() == paySelectionLines[0].GetID())
                    {
                        comment.Append(", ");
                    }

                    comment.Append(paySelectionLine.GetInvoice().DocumentNo);
                }

                line = new StringBuilder();
                line.Append(x).Append(Text(bp[BP_VALUE])).Append(x).Append(',')   // Value
                    .Append(x).Append(Text(bp[BP_NAME])).Append(x).Append(',')    // Name
                    .Append(x).Append(Text(bp[BP_CONTACT])).Append(x).Append(',') // Contact
                    .Append(x).Append(Text(bp[BP_ADDR1])).Append(x).Append(',')   // Addr1
                    .Append(x).Append(Text(bp[BP_ADDR2])).Append(x).Append(',')   // Addr2
                    .Append(x).Append(Text(bp[BP_CITY])).Append(x).Append(',')    // City
                    .Append(x).Append(Text(bp[BP_REGION])).Append(x).Append(',')  // State
                    .Append(x).Append(Text(bp[BP_POSTAL])).Append(x).Append(',')  // ZIP
                    .Append(x).Append(Text(bp[BP_COUNTRY])).Append(x).Append(',') // Country
                    .Append(x).Append(Text(bp[BP_REFNO])).Append(x).Append(',')   // ReferenceNo
                    //  Payment Info
                    .Append(x).Append(Text(paySelectionCheck.DocumentNo)).Append(x).Append(',')    // DocumentNo
                    .Append(FormatTimestamp(paySelectionCheck.GetParent().PayDate)).Append(',')    // PayDate
                    .Append(x)
                    .Append(Text(MCurrency.GetISO_Code(Env.GetCtx(), paySelectionCheck.GetParent().GetC_Currency_ID())))
                    .Append(x).Append(',')    // Currency
                    .Append(FormatAmount(paySelectionCheck.PayAmt)).Append(',')                // PayAmount
                    .Append(x).Append(comment.ToString()).Append(x)     // Comment
                    .Append(Env.NL);
                fw.Write(line.ToString());
                noLines++;
            }   //  write line

            fw.Flush();
            fw.Close();
        }
        catch (Exception e)
        {
            errorBuffer.Append(e.ToString());
            s_log.Log(LogLevel.Severe, "", e);
            return -1;
        }

        return noLines;
    }   //  exportToFile

    /// <summary>
    /// Get Customer/Vendor Info.
    /// <para>Based on BP_ static variables.</para>
    /// </summary>
    /// <param name="partnerId">BPartner.</param>
    /// <returns>Info array.</returns>
    private static string?[] GetBPartnerInfo(int partnerId)
    {
        var bp = new string?[10];

        var sql = "SELECT bp.Value, bp.Name, c.Name AS Contact, "
            + "a.Address1, a.Address2, a.City, r.Name AS Region, a.Postal, "
            + "cc.Name AS Country, bp.ReferenceNo "
            + "FROM C_BPartner bp, AD_User c, C_BPartner_Location l, C_Location a, C_Region r, C_Country cc "
            + "WHERE bp.C_BPartner_ID=?"        // #1
            + " AND bp.C_BPartner_ID=c.C_BPartner_ID(+)"
            + " AND bp.C_BPartner_ID=l.C_BPartner_ID"
            + " AND l.C_Location_ID=a.C_Location_ID"
            + " AND a.C_Region_ID=r.C_Region_ID(+)"
            + " AND a.C_Country_ID=cc.C_Country_ID "
            + "ORDER BY l.IsBillTo DESC";
        try
        {
            //	Java: DB.prepareStatement(sql, null) + pstmt.setInt(1, partnerId)
            using var pstmt = DB.PrepareStatement(sql, new object?[] { partnerId }, trxName: null);
            using var rs = pstmt.ExecuteReader();
            //
            if (rs.Read())
            {
                bp[BP_VALUE] = JdbcRead.GetString(rs, BP_VALUE);
                if (bp[BP_VALUE] is null)
                {
                    bp[BP_VALUE] = "";
                }

                bp[BP_NAME] = JdbcRead.GetString(rs, BP_NAME);
                if (bp[BP_NAME] is null)
                {
                    bp[BP_NAME] = "";
                }

                bp[BP_CONTACT] = JdbcRead.GetString(rs, BP_CONTACT);
                if (bp[BP_CONTACT] is null)
                {
                    bp[BP_CONTACT] = "";
                }

                bp[BP_ADDR1] = JdbcRead.GetString(rs, BP_ADDR1);
                if (bp[BP_ADDR1] is null)
                {
                    bp[BP_ADDR1] = "";
                }

                bp[BP_ADDR2] = JdbcRead.GetString(rs, BP_ADDR2);
                if (bp[BP_ADDR2] is null)
                {
                    bp[BP_ADDR2] = "";
                }

                bp[BP_CITY] = JdbcRead.GetString(rs, BP_CITY);
                if (bp[BP_CITY] is null)
                {
                    bp[BP_CITY] = "";
                }

                bp[BP_REGION] = JdbcRead.GetString(rs, BP_REGION);
                if (bp[BP_REGION] is null)
                {
                    bp[BP_REGION] = "";
                }

                bp[BP_POSTAL] = JdbcRead.GetString(rs, BP_POSTAL);
                if (bp[BP_POSTAL] is null)
                {
                    bp[BP_POSTAL] = "";
                }

                bp[BP_COUNTRY] = JdbcRead.GetString(rs, BP_COUNTRY);
                if (bp[BP_COUNTRY] is null)
                {
                    bp[BP_COUNTRY] = "";
                }

                bp[BP_REFNO] = JdbcRead.GetString(rs, BP_REFNO);
                if (bp[BP_REFNO] is null)
                {
                    bp[BP_REFNO] = "";
                }
            }
            //	Java closes rs and pstmt explicitly; the using declarations do the same on every path.
        }
        catch (Exception e)	//	Java: SQLException
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return bp;
    }   //  getBPartnerInfo

    /// <summary>
    /// Java <c>StringBuilder.append(String)</c> with <see langword="null"/> writes <c>"null"</c>.
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>The text Java would append.</returns>
    private static string Text(string? value)
    {
        return value ?? "null";
    }

    /// <summary>
    /// Java <c>StringBuilder.append(Timestamp)</c>: <c>Timestamp.toString()</c>, or <c>"null"</c> for a null value.
    /// </summary>
    /// <param name="timestamp">Timestamp.</param>
    /// <returns>The text Java would append.</returns>
    private static string FormatTimestamp(DateTime? timestamp)
    {
        if (timestamp is DateTime value)
        {
            return value.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture);
        }

        return "null";
    }

    /// <summary>
    /// Java <c>StringBuilder.append(BigDecimal)</c>: <c>BigDecimal.toString()</c>, or <c>"null"</c> for a null value.
    /// </summary>
    /// <param name="amount">Amount.</param>
    /// <returns>The text Java would append.</returns>
    private static string FormatAmount(decimal? amount)
    {
        if (amount is decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        return "null";
    }
}	//	PaymentExport

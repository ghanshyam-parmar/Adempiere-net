namespace Compiere.Print;

/// <summary>
/// Archive Engine.
/// Based on Settings on Client Level.
/// Keys set for
/// - Menu Reports - AD_Report_ID
/// - Win Report - AD_Table_ID
/// - Documents - AD_Table_ID &amp; Record_ID &amp; C_Customer_ID
/// Port of <c>org.compiere.print.ArchiveEngine</c>.
/// </summary>
/// <remarks>
/// Gaps (documented, not stubbed): Java's <c>archive(LayoutEngine, PrintInfo)</c> and
/// <c>isValid(LayoutEngine)</c> are omitted because both need the unported layout/PDF engine:
/// <list type="bullet">
/// <item><c>archive</c> renders the document with <c>org.adempiere.pdf.ITextDocument</c> from
/// <c>layout.getPageable(false)</c> and stores the bytes through <c>MArchive</c>; it also decides from
/// <c>MClient.getAutoArchive()</c>/<c>MClient.AUTOARCHIVE_*</c> whether archiving is enabled.</item>
/// <item><c>isValid</c> asks <c>ITextDocument.isValid(Pageable)</c> and <c>layout.getNumberOfPages()</c>.</item>
/// </list>
/// <c>LayoutEngine</c> (2,117 Java lines), <c>ITextDocument</c>, <c>MArchive</c> (and its attachment/archive-path
/// wiring) are not ported in this batch, so neither body is invented here. What remains is the singleton Java exposes.
/// <para>Java's <c>CLogger</c> field is omitted because it is never used in the Java class either; a private unused
/// field is a compiler warning in C#. Java's commented-out <c>m_document</c> field is likewise not carried over.</para>
/// </remarks>
public class ArchiveEngine
{
    /// <summary>Singleton.</summary>
    private static ArchiveEngine? s_engine;

    //	Create Archiver
    static ArchiveEngine()
    {
        s_engine = new ArchiveEngine();
    }

    /// <summary>
    /// Get Archive Engine.
    /// </summary>
    /// <returns>engine.</returns>
    public static ArchiveEngine Get()
    {
        if (s_engine is null)
        {
            s_engine = new ArchiveEngine();
        }

        return s_engine;
    }   //	get

    /// <summary>
    /// ArchiveEngine.
    /// </summary>
    private ArchiveEngine()
    {
        if (s_engine is null)
        {
            s_engine = this;
        }
    }   //	ArchiveEngine
}   //	ArchiveEngine

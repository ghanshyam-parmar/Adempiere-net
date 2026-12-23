using System.Text;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Posts the unposted, processed documents of a client session in ascending <c>ProcessedOn</c> order, each document
/// in its own transaction.
/// Port of <c>org.compiere.acct.SessionPoster</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>; <c>Properties context</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>Stream&lt;BigDecimal&gt;</c> →
/// <see cref="IEnumerable{T}"/> of <c>decimal?</c>; <c>List&lt;BigDecimal&gt;</c> → <see cref="List{T}"/>.</item>
/// <item>Java's <c>requireNonNull</c> → <see cref="ArgumentNullException"/>;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</item>
/// <item>Java leaves <c>counts</c>, <c>countErrors</c>, <c>documentTableIds</c> and <c>documentTableNames</c> at
/// their default <see langword="null"/> until they are initialized. The port initializes them to empty arrays
/// (<see href="https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions">collection
/// expressions</see>) so the nullable-enabled build has no uninitialized reference-type fields;
/// <see cref="Post"/> always calls <see cref="SetDocumentNamesAndIds"/> before the arrays are read, so the empty
/// arrays are never observed by Java-equivalent code paths.</item>
/// <item>Java's <c>innerTrx = null</c> statements only drop a local reference for the garbage collector and are
/// omitted; the <see cref="Trx"/> local simply falls out of scope.</item>
/// <item>The Java test seams (<c>Doc.post</c> is final and hard to mock with mockito 3.6.0) are kept:
/// <see cref="PostDoc"/> / <see cref="GetDoc"/> / <see cref="SavePostedStatus"/> remain overridable-styled
/// package members (<c>internal</c>) as in Java.</item>
/// <item>The <c>Doc</c> collaborators are the parallel <c>Compiere.Acct</c> ports, used with their Java-faithful
/// signatures: <c>Doc.STATUS_NotPosted</c> (const string), <c>Doc.Get(MAcctSchema[], int, int, string?)</c>,
/// <c>Doc.GetListOfUnpostedProcessedOnDates(IDictionary&lt;string,object?&gt;, string[], decimal?, string?)</c>
/// returning a <see cref="List{T}"/> of <c>decimal?</c>, <c>Doc.StreamUnpostedRecordIdsForTableOnDate(
/// IDictionary&lt;string,object?&gt;, string, decimal?, string?)</c> returning <see cref="IEnumerable{T}"/> of
/// <see cref="int"/>, <c>Doc.SavePostedStatus(Doc, string?, string?)</c>,
/// <c>Doc.GetDocumentsTableID()</c>, <c>Doc.GetDocumentsTableName()</c>, and the instance members
/// <c>doc.Post(bool, bool)</c>, <c>doc.GetPostStatus()</c>, <c>doc.Get_TableName()</c>.</item>
/// </list>
/// </remarks>
public class SessionPoster
{
    /// <summary>Repost is not forced.</summary>
    private const bool NOT_FORCED = false;

    /// <summary>The documents are not reposted.</summary>
    private const bool NOT_REPOSTED = false;

    /// <summary>Table identifier.</summary>
    private int tableId;

    /// <summary>Posted document counts per table.</summary>
    private int[] counts = [];

    /// <summary>Posting error counts per table.</summary>
    private int[] countErrors = [];

    /// <summary>Table identifiers of the documents to post.</summary>
    private int[] documentTableIds = [];

    /// <summary>Table names of the documents to post.</summary>
    private string[] documentTableNames = [];

    /// <summary>Transaction name.</summary>
    private string? trxName;

    /// <summary>Context, taken from the first accounting schema.</summary>
    private IDictionary<string, object?>? context;

    /// <summary>Accounting schemas.</summary>
    private MAcctSchema[]? accountingSchema;

    /// <summary>Logger.</summary>
    /// <remarks>Java initializes this with <c>CLogger.getCLogger(getClass())</c>; a C# field initializer cannot call
    /// the instance method <see cref="object.GetType"/>, so the declaring type is used.</remarks>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(SessionPoster));

    /// <summary>Checks that posting can run.</summary>
    private void CheckRequirements()
    {
        RequireNonNullAndNonEmpty(accountingSchema);
    }

    /// <summary>Creates the one-line posting summary.</summary>
    /// <returns>Summary such as <c>C_Invoice=2(Errors=1)-M_InOut=3</c>, or an empty string.</returns>
    private string CreateLogSummary()
    {
        var lastSummary = new StringBuilder();
        for (var i = 0; i < GetDocumentTableNames().Length; i++)
        {
            var tableName = GetDocumentTableNames()[i];
            var tableUpdateLog = "";
            if (counts[i] > 0)
            {
                tableUpdateLog = tableName + "=" + counts[i];
                if (countErrors[i] > 0)
                {
                    tableUpdateLog += "(Errors=" + countErrors[i] + ")";
                }

                log.Finer("SessionPoster: " + tableUpdateLog);
            }
            else
            {
                log.Finer("SessionPoster: " + tableName + " - no work");
            }

            if (tableUpdateLog.Length > 0)
            {
                if (lastSummary.Length > 0)
                {
                    lastSummary.Append('-');
                }

                lastSummary.Append(tableUpdateLog);
            }
        }

        return lastSummary.ToString();
    }

    /// <summary>Finds the name of a table in parallel id/name arrays.</summary>
    /// <param name="tableIdToFind">Table id to find.</param>
    /// <param name="ids">Known table ids.</param>
    /// <param name="names">Known table names.</param>
    /// <returns>The matching name, or <see langword="null"/>.</returns>
    private string? FindTableName(int tableIdToFind, int[] ids, string[] names)
    {
        string? specificTableName;
        string? matchingName = null;
        for (var i = 0; i < ids.Length; i++)
        {
            if (tableIdToFind == ids[i])
            {
                matchingName = names[i];
            }
        }

        specificTableName = matchingName;
        return specificTableName;
    }

    /// <summary>Sets the accounting schemas used for posting.</summary>
    /// <param name="acctSchema">Accounting schemas; at least one is required.</param>
    /// <returns>This poster.</returns>
    public SessionPoster WithAccountingSchemas(MAcctSchema[] acctSchema)
    {
        var schemas = RequireNonNullAndNonEmpty(acctSchema);
        this.accountingSchema = schemas;
        this.context = schemas[0].GetCtx();
        return this;
    }

    /// <summary>Restricts posting to a single document table.</summary>
    /// <param name="tableId">Table id, or 0 for every document table.</param>
    /// <returns>This poster.</returns>
    public SessionPoster WithTableId(int tableId)
    {
        this.tableId = tableId;
        return this;
    }

    /// <summary>Sets the transaction name.</summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>This poster.</returns>
    public SessionPoster WithTransactionName(string? trxName)
    {
        this.trxName = trxName;
        return this;
    }

    /// <summary>Posts every unposted document, oldest <c>ProcessedOn</c> first.</summary>
    /// <returns>The posting summary.</returns>
    public string Post()
    {
        CheckRequirements();

        foreach (var processedOn in GetSortedListOfUnpostedProcessedOnDates())
        {
            PostDocumentsOnDate(processedOn);
        }

        return CreateLogSummary();
    }

    /// <summary>Returns the distinct, ascending <c>ProcessedOn</c> values of the unposted documents.</summary>
    /// <returns>The <c>ProcessedOn</c> values.</returns>
    internal IEnumerable<decimal?> GetSortedListOfUnpostedProcessedOnDates()
    {
        SetDocumentNamesAndIds();
        var tableNames = GetDocumentTableNames();

        // first pass, collect all ts (FR 2962094 - required for weighted
        // average costing)
        var listProcessedOn = Doc.GetListOfUnpostedProcessedOnDates(context!, tableNames,
            null, trxName);

        listProcessedOn.Sort();
        return listProcessedOn;
    }

    /// <summary>Posts every unposted document of every document table on one <c>ProcessedOn</c> date.</summary>
    /// <param name="processedOn">The <c>ProcessedOn</c> value.</param>
    internal void PostDocumentsOnDate(decimal? processedOn)
    {
        for (var i = 0; i < GetDocumentTableIds().Length; i++)
        {
            var docTableId = GetDocumentTableIds()[i];
            var tableName = GetDocumentTableNames()[i];

            var countIndex = i;
            foreach (var recordId in Doc.StreamUnpostedRecordIdsForTableOnDate(context!,
                         tableName, processedOn, trxName))
            {
                counts[countIndex]++;
                if (!PostDocumentInItsOwnTransaction(docTableId, recordId))
                {
                    countErrors[countIndex]++;
                }
            }
        }
    }

    /// <summary>Posts one document inside a transaction of its own.</summary>
    /// <param name="tableId">Table id of the document.</param>
    /// <param name="recordId">Record id of the document.</param>
    /// <returns><see langword="true"/> when the document posted and committed.</returns>
    internal bool PostDocumentInItsOwnTransaction(int tableId, int recordId)
    {
        var ok = true;
        string? errorTrxName = null;
        var perDocTrxName = Trx.CreateTrxName("CAP");
        var innerTrx = Trx.Get(perDocTrxName, true)
                       ?? throw new InvalidOperationException("Could not create transaction " + perDocTrxName);
        string? postStatus = Doc.STATUS_NotPosted;
        var doc = GetDoc(tableId, recordId, perDocTrxName);
        if (doc is null)
        {
            log.Log(LogLevel.Severe, "Unable to find doc with tableId=" + tableId
                                     + " and recordId=" + recordId);
            innerTrx.Close();
            return false;
        }

        try
        {
            var error = PostDoc(doc);
            ok = error is null;
            postStatus = doc.GetPostStatus();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, doc.Get_TableName() + " "
                                     + doc, e);
            ok = false;
        }
        finally
        {
            if (ok)
            {
                innerTrx.Commit();
            }
            else
            {
                innerTrx.Rollback();
                SavePostedStatus(doc, postStatus, errorTrxName);
            }

            innerTrx.Close();
        }

        return ok;
    }

    /// <summary>Saves the posting status of a document that could not be posted.</summary>
    /// <param name="doc">The document.</param>
    /// <param name="postStatus">The posting status to save.</param>
    /// <param name="errorTrxName">Transaction name to use.</param>
    internal void SavePostedStatus(Doc doc, string? postStatus, string? errorTrxName)
    {
        Doc.SavePostedStatus(doc, postStatus, errorTrxName);
    }

    /// <summary>Loads the posting document for a record.</summary>
    /// <param name="tableId">Table id.</param>
    /// <param name="recordId">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The document, or <see langword="null"/>.</returns>
    internal Doc? GetDoc(int tableId, int recordId, string? trxName)
    {
        var schemas = accountingSchema;
        if (schemas is null)
        {
            //	Java passes the null array to Doc.get, whose factory returns null in that case.
            return null;
        }

        return Doc.Get(schemas, tableId, recordId, trxName);
    }

    /// <summary>Posts a document.</summary>
    /// <param name="doc">The document.</param>
    /// <returns><see langword="null"/> on success, or the error message.</returns>
    internal string? PostDoc(Doc doc)
    {
        // Extracted as method since Doc.post() is
        // final and difficult to mock with mockito 3.6.0
        // Can be moved back in-line when mockito supports
        // mocks on final methods by default.
        return doc.Post(NOT_FORCED, NOT_REPOSTED);
    }

    /// <summary>Returns the table ids of the documents to post.</summary>
    /// <returns>Table ids.</returns>
    internal int[] GetDocumentTableIds()
    {
        return documentTableIds;
    }

    /// <summary>Returns the table names of the documents to post.</summary>
    /// <returns>Table names.</returns>
    internal string[] GetDocumentTableNames()
    {
        return documentTableNames;
    }

    /// <summary>Resolves the document table ids and names, then resets the counters.</summary>
    internal void SetDocumentNamesAndIds()
    {
        var specificTableId = tableId;
        string? specificTableName;
        var allIds = Doc.GetDocumentsTableID();
        var allNames = Doc.GetDocumentsTableName();

        if (specificTableId > 0)
        {
            specificTableName = FindTableName(specificTableId,
                allIds, allNames);
            if (specificTableName is not null)
            {
                documentTableIds = [specificTableId];
                documentTableNames = [specificTableName];
            }
            else
            {
                documentTableIds = [];
                documentTableNames = [];
            }
        }
        else
        {
            documentTableIds = allIds;
            documentTableNames = allNames;
        }

        InitializeCounts();
    }

    /// <summary>Resets the posted and error counters.</summary>
    internal void InitializeCounts()
    {
        var arraySize = GetDocumentTableIds().Length;
        counts = new int[arraySize];
        countErrors = new int[arraySize];
        for (var i = 0; i < counts.Length; i++)
        {
            counts[i] = 0;
            countErrors[i] = 0;
        }
    }

    /// <summary>Validates an accounting schema array.</summary>
    /// <param name="acctSchema">Accounting schemas.</param>
    /// <returns>The validated array.</returns>
    internal MAcctSchema[] RequireNonNullAndNonEmpty(MAcctSchema[]? acctSchema)
    {
        const string errMsg = "The accounting schema array was null or empty. "
                              + "At least one accounting Schema is required";
        var schemas = acctSchema ?? throw new ArgumentNullException(nameof(acctSchema), errMsg);
        if (schemas.Length == 0)
        {
            throw new ArgumentException(errMsg);
        }

        return schemas;
    }
}

using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;

namespace Compiere.Model;

/// <summary>
/// Dunning Run Model.
/// Line-for-line port of <c>org.compiere.model.MDunningRun</c> (221 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file into the compiled <c>Compiere/Model</c> folder at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/> (the <c>DunningDate</c> column has no time semantics in Java,
/// <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>); flags stay the <c>"Y"</c>/<c>"N"</c>
/// strings (<c>setProcessed(false)</c> → <c>"N"</c>, <c>isActive()</c> → <c>IsActive == "Y"</c> inside
/// <see cref="Query.SetOnlyActiveRecords"/>); the inherited Java <c>log</c> field is not used by this class (no Java member
/// of it logs), so no C# logger is declared; <c>get_TrxName()</c> → <see cref="PO.Get_TrxName"/>.</para>
/// <para><b>Query API</b>: Java <c>new Query(ctx, table, where, trx)</c> +
/// <c>setOnlyActiveRecords</c>/<c>setParameters</c>/<c>setOrderBy</c>/<c>list</c> maps to the ported
/// <see cref="Query"/> chain (<c>SetOnlyActiveRecords</c>/<c>SetParameters</c>/<c>SetOrderBy</c>/<c>List{T}</c>); Java's
/// <c>.&lt;MDunningRunEntry&gt;list().stream().forEach(...)</c> → <c>foreach</c> over the same <c>List&lt;T&gt;</c>.
/// <c>setClient_ID()</c> → <see cref="Query.SetClient_ID"/>.</para>
/// <para><b>Generated-base substitution</b>: Java's generated <c>X_C_DunningRunEntry.setC_DunningLevel_ID</c> exists, but
/// the C# generator emits <c>C_DunningLevel_ID</c> as getter-only, so the assignment in <see cref="GetEntry"/> is written
/// through <see cref="PO.Set_ValueOfColumn(string,object?)"/> (the same substitution documented on the ported
/// <c>MDunningRunEntry</c> for <c>C_DunningRun_ID</c>). All other generated accessors used here are the generated
/// properties (<c>DunningDate</c>, <c>Processed</c>, <c>C_Dunning_ID</c>, <c>C_DunningLevel_ID</c>,
/// <c>C_DunningRun_ID</c>).</para>
/// <para><b>Ported dependencies</b>: <c>MDunningRunEntry</c> and <c>MDunningLevel</c> are ported (they live in the
/// compiled <c>Compiere/Model</c> folder), so Java's real types are used; the parent/entry relation is exactly Java's —
/// the ported <c>MDunningRunEntry(X_C_DunningRun)</c> constructor takes this instance (<c>this</c>) as its parent.
/// <c>MBPartner</c> is ported (<see cref="Compiere.Model.Documents.MBPartner"/>). <c>serialVersionUID</c> is omitted (no
/// Java serialization).</para>
/// <para><b>Java quirks reproduced, not corrected</b> (all are the source's own behaviour):</para>
/// <list type="bullet">
/// <item><description><see cref="GetEntries(bool,bool)"/> with <c>requery = true</c> does <b>not</b> clear
/// <c>runEntries</c> before appending the query result — Java appends to the field list, so a requery duplicates the rows
/// already cached (Java lines 131-150). The port keeps that append.</description></item>
/// <item><description>The <c>onlyInvoices</c> filter is inverted in Java: <c>if (!(onlyInvoices &amp;&amp;
/// entry.hasInvoices())) runEntries.add(entry)</c> keeps every entry when <c>onlyInvoices</c> is false and keeps only the
/// entries <b>without</b> invoices when it is true (Java lines 144-148). Kept verbatim.</description></item>
/// <item><description>Because <see cref="GetEntries(bool,bool)"/> never clears the cache, the second
/// <c>getEntries(true)</c> in <see cref="DeleteEntries"/> still returns the stale (already deleted) entries, so
/// <c>size() == 0</c> is false whenever the run had entries and <see cref="DeleteEntries"/> returns
/// <see langword="false"/> after deleting them (Java lines 176-185). Kept verbatim; <c>entry.deleteEx(force)</c> maps to
/// the ported <see cref="PO.DeleteEx(bool,string?)"/> with the entry's own transaction (Java's single-argument
/// <c>deleteEx</c> does the same internally).</description></item>
/// </list>
/// <para><b>Rebase note</b>: the compiled <c>MDunningRunEntry</c> still documents <c>MDunningRun</c> as an absent
/// dependency (its parent constructor takes the generated <c>X_C_DunningRun</c>); that constructor also accepts this real
/// subclass, so no call site needs to change when the files are integrated. The compiled files were not edited here.</para>
/// </remarks>
public class MDunningRun : X_C_DunningRun
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_DunningRun_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRun(IDictionary<string, object?> ctx, int C_DunningRun_ID, string? trxName)
        : base(ctx, C_DunningRun_ID, trxName)
    {
        if (C_DunningRun_ID == 0)
        {
            //	setC_DunningLevel_ID (0);
            DunningDate = DateTime.Now; //	setDunningDate (new Timestamp(System.currentTimeMillis()))
            Processed = "N"; //	setProcessed (false)
        }
    }	//	MDunningRun

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MDunningRun(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MDunningRun

    /// <summary>Run entries (Java <c>runEntries</c>).</summary>
    private List<MDunningRunEntry> runEntries = new();

    /// <summary>Dunning levels (Java <c>levels</c>).</summary>
    private List<MDunningLevel> levels = new();

    /// <summary>
    /// Get Dunning Levels.
    /// </summary>
    /// <returns>array of level.</returns>
    public List<MDunningLevel> GetLevels()
    {
        if (levels is not null
            && levels.Count > 0)
        {
            return levels;
        }

        if (C_DunningLevel_ID > 0)
        {
            // just one level
            levels = new Query(
                    GetCtx(),
                    I_C_DunningLevel.Table_Name,
                    "C_Dunning_ID=? AND C_DunningLevel_ID=?",
                    Get_TrxName())
                .SetOnlyActiveRecords(true)
                .SetParameters(C_Dunning_ID, C_DunningLevel_ID)
                .SetOrderBy("DaysAfterDue DESC, C_DunningLevel_ID")
                .List<MDunningLevel>();
        }
        else
        {
            // all levels of the dun
            levels = new Query(
                    GetCtx(),
                    MDunningLevel.Table_Name,
                    "C_Dunning_ID=?",
                    Get_TrxName())
                .SetOnlyActiveRecords(true)
                .SetParameters(C_Dunning_ID)
                .SetOrderBy("DaysAfterDue DESC, C_DunningLevel_ID")
                .List<MDunningLevel>();
        }

        //	Return levels list
        return levels;
    }

    /// <summary>
    /// Get Entries.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <returns>entries.</returns>
    public List<MDunningRunEntry> GetEntries(bool requery)
        => GetEntries(requery, false);

    /// <summary>
    /// Get Entries.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <param name="onlyInvoices">only invoices.</param>
    /// <returns>entries.</returns>
    /// <remarks>
    /// Java appends the query result to the cached list without clearing it and inverts the <paramref name="onlyInvoices"/>
    /// test — both quirks are reproduced (see the type remarks).
    /// </remarks>
    public List<MDunningRunEntry> GetEntries(bool requery, bool onlyInvoices)
    {
        if (runEntries is not null
            && runEntries.Count > 0
            && !requery)
        {
            return runEntries;
        }

        //	Search Dunning Run Entry
        foreach (var entry in new Query(
                     GetCtx(),
                     I_C_DunningRunEntry.Table_Name,
                     "C_DunningRun_ID=?",
                     Get_TrxName())
                 .SetOnlyActiveRecords(true)
                 .SetParameters(C_DunningRun_ID)
                 .SetOrderBy("C_DunningLevel_ID, C_DunningRunEntry_ID")
                 .List<MDunningRunEntry>())
        {
            if (!(onlyInvoices && entry.HasInvoices()))
            {
                runEntries!.Add(entry);
            }
        }

        return runEntries!;
    }	//	getEntries

    /// <summary>
    /// Get dunning run.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="onlyUnprocessed">unprocessed dunning.</param>
    /// <returns>dunning runs.</returns>
    public static List<MDunningRun> GetDunningRunList(IDictionary<string, object?> ctx, bool onlyUnprocessed)
    {
        //	Search Dunning Run Entry
        return new Query(
                ctx,
                I_C_DunningRun.Table_Name,
                onlyUnprocessed ? "Processed = 'N'" : "",
                null)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .SetOrderBy(I_C_DunningRun.COLUMNNAME_DunningDate)
            .List<MDunningRun>();
    }	//	getDunningRunList

    /// <summary>
    /// Delete all Entries.
    /// </summary>
    /// <param name="force">delete also processed records.</param>
    /// <returns><see langword="true"/> if deleted.</returns>
    public bool DeleteEntries(bool force)
    {
        GetEntries(true);
        foreach (var entry in runEntries)
        {
            entry.DeleteEx(force, entry.Get_TrxName());
        }

        var ok = GetEntries(true).Count == 0;
        if (ok)
        {
            runEntries = new List<MDunningRunEntry>();
        }

        return ok;
    }	//	deleteEntries

    /// <summary>
    /// Get/Create Entry for BPartner.
    /// </summary>
    /// <param name="bPartnerId">business partner.</param>
    /// <param name="currencyId">currency.</param>
    /// <param name="salesRepId">sales rep.</param>
    /// <param name="dunningLevelId">dunning level.</param>
    /// <returns>entry.</returns>
    public MDunningRunEntry GetEntry(int bPartnerId, int currencyId, int salesRepId, int dunningLevelId)
    {
        // TODO: Related BP
        var bPartnerRelatedId = bPartnerId;
        //
        GetEntries(false);
        foreach (var entry in runEntries)
        {
            if (entry.C_BPartner_ID == bPartnerRelatedId
                && entry.C_DunningLevel_ID == dunningLevelId)
            {
                return entry;
            }
        }

        //	New Entry
        var newEntry = new MDunningRunEntry(this);
        var bp = new MBPartner(GetCtx(), bPartnerRelatedId, Get_TrxName());
        newEntry.SetBPartner(bp, true); //	AR hardcoded
        //
        if (newEntry.SalesRep_ID == 0)
        {
            newEntry.SalesRep_ID = salesRepId;
        }

        newEntry.C_Currency_ID = currencyId;
        //	Java: setC_DunningLevel_ID(dunningLevelId); the generated C# property is getter-only.
        newEntry.Set_ValueOfColumn(MDunningRunEntry.COLUMNNAME_C_DunningLevel_ID, dunningLevelId);
        //
        runEntries = new List<MDunningRunEntry>();
        return newEntry;
    }	//	getEntry
}	//	MDunningRun

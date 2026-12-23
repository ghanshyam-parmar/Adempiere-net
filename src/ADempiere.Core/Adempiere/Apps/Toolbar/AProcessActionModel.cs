using System.Text;
using Adempiere.Ad.Services.Impl;
using Adempiere.Core.Domains.Models;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Apps.Toolbar;

/// <summary>
/// Process Action model: the list of processes that can be started from a window tab, plus their display name/tooltip.
/// Line-for-line port of <c>org.adempiere.apps.toolbar.AProcessActionModel</c> (274 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// <b>General substitutions (house rules).</b> <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>java.util.Map</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>MProcess.get_Translation(String)</c> (login language) →
/// <see cref="PO.Get_Translation(string?, string?)"/> with <see cref="Env.GetAD_Language(IDictionary{string,object}?)"/>,
/// which is the language Java's single-argument overload resolves internally; generated
/// <c>getX()</c>/<c>isX()</c> accessors are the properties of the generated rows
/// (<c>AD_Process_ID</c>, <c>Classname</c>, <c>Value</c>).
/// </para>
/// <para>
/// <b>Absent class — <c>org.adempiere.ad.services.IDeveloperModeBL</c> (developer-mode suffix of
/// <c>getDisplayName</c>/<c>getDescription</c>).</b> The interface is not ported; only its implementation
/// <see cref="DeveloperModeBL"/> exists (as a singleton, which is exactly what the Java service registry returns for this
/// interface). Java's <c>Services.get(IDeveloperModeBL.class)</c> is therefore written as
/// <see cref="DeveloperModeBL.Instance"/>; the <c>isEnabled()</c> test and both suffix bodies are ported unchanged. This
/// is a documented substitution, not an invented class: when <c>IDeveloperModeBL</c> lands, the two locals become
/// <c>Services.Get&lt;IDeveloperModeBL&gt;()</c> with no other change. Consequence: the developer-mode text appears when
/// the singleton reports it enabled (there is no other registered implementation to consult).
/// </para>
/// <para>
/// <b>Absent class — <c>org.adempiere.ad.process.ISvrProcessPrecondition</c> (precondition filter).</b> Neither the
/// interface nor any implementation of it is ported, so the class-loading half of
/// <see cref="IsPreconditionApplicable"/> (Java lines 176-208: context class loader, <c>loadClass</c>,
/// <c>isAssignableFrom</c>, reflective <c>newInstance</c>, <c>isPreconditionApplicable(gridTab)</c>) cannot be ported.
/// The two string tests that Java performs before the class lookup are ported verbatim; after them the method reports the
/// gap and returns <see langword="true"/> (the value Java returns for every process that is not a precondition
/// implementation). Consequence: a process whose Java class implements the precondition interface is no longer removed
/// when its precondition fails, and a process whose Java class cannot be loaded is no longer removed either — both are
/// the documented price of the missing interface. The <c>gridTab</c> parameter is kept for signature parity with Java
/// (it is only consumed by the omitted reflection half).
/// </para>
/// <para>
/// <b>Unported helper — <c>DB.buildSqlList(List, List)</c>.</b> The ported <see cref="DB"/> has no
/// <c>buildSqlList</c>. The private <see cref="BuildSqlList"/> below is a behaviour-verbatim substitute (same
/// <c>"(-1)"</c> empty-list literal, same <c>"(?,?,...)"</c> output, same parameter accumulation); it is documented here
/// so it can be deleted when <see cref="DB"/> gains the member — the same treatment the ported <c>MChartDatasource</c>
/// gives the unported <c>Env</c> helpers.
/// </para>
/// <para>
/// <b>Collection handling.</b> Java's <c>Collections.unmodifiableList(new ArrayList&lt;MProcess&gt;())</c> becomes a fresh
/// empty <see cref="List{T}"/>: <c>List&lt;T&gt;</c> has no read-only subtype assignable to it in the .NET type system,
/// and the only observable property of that Java value is that it is empty. Java's forward <c>Iterator.remove()</c> loop is
/// a backwards indexed loop here, which visits the same elements and produces the same result list without an iterator
/// object. <c>Arrays.stream(...).filter(...).collect(...)</c> is LINQ <c>Where(...).ToList()</c>, and
/// <c>Optional.map(...).orElse(true)</c> is the pattern <c>maybeGridFieldProcess is { } field ? ... : true</c>.
/// </para>
/// <para><b>No Java member is omitted.</b> <c>serialVersionUID</c> does not exist in the Java source.</para>
/// </remarks>
public class AProcessActionModel
{
    /// <summary>Action name ("Process").</summary>
    private const string ACTION_Name = "Process";

    /// <summary>Logger (Java <c>CLogger.getCLogger(getClass())</c>).</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(AProcessActionModel));

    /// <summary>Gets the action name. Port of <c>getActionName</c> (Java lines 62-65).</summary>
    /// <returns><c>"Process"</c>.</returns>
    public string GetActionName()
    {
        return ACTION_Name;
    }

    /// <summary>
    /// Fetches the processes that apply to a grid tab. Port of <c>fetchProcesses</c> (Java lines 67-120).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="gridTab">The tab, or <see langword="null"/> for an empty result.</param>
    /// <returns>The processes the current role may start on the tab. The result is never <see langword="null"/>.</returns>
    public List<MProcess> FetchProcesses(IDictionary<string, object?> ctx, GridTab? gridTab)
    {
        var emptyList = new List<MProcess>();
        if (gridTab is null)
        {
            return emptyList;
        }

        // get fields the button type that are displayed
        var gridFieldProcess = gridTab.GetFields()
            .Where(field => field.GetAD_Process_ID() > 0 && field.IsDisplayed())
            .ToList();
        var role = MRole.GetDefault(ctx, false);
        Check.AssumeNotNull(role, "No role found for {0}", ctx);
        var list = FetchProcessesForTab(ctx, gridTab);

        // Java's Iterator.remove() loop, rewritten as a backwards indexed loop (same elements, same result).
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var process = list[i];
            //Validate if process is displayed based on display rule
            var maybeGridFieldProcess = gridFieldProcess
                .FirstOrDefault(field => field.GetAD_Process_ID() == process.AD_Process_ID);
            var isDisplay = maybeGridFieldProcess is { } gridField ? gridField.IsDisplayed(true) : true;
            if (!isDisplay)
            {
                list.RemoveAt(i);
                continue;
            }

            // Filter out processes on which we don't have access
            var accessRW = role.CheckProcessAccess(process.AD_Process_ID);
            if (accessRW is null)
            {
                logger.Log(LogLevel.Fine, "Removing process " + process + " because user has no access at all to it");
                list.RemoveAt(i);
                continue;
            }

            if (accessRW is false)
            {
                logger.Log(LogLevel.Fine, "Removing process " + process + " because user has only readonly access to it");
                list.RemoveAt(i);
                continue;
            }

            // Filter out processes which have preconditions which don't apply
            if (!IsPreconditionApplicable(process, gridTab))
            {
                logger.Log(LogLevel.Fine, "Removing process " + process + " because preconditions were not met");
                list.RemoveAt(i);
                continue;
            }
        }

        return list;
    }

    /// <summary>
    /// Gets display name to be used in Gear. Port of <c>getDisplayName</c> (Java lines 128-137).
    /// </summary>
    /// <param name="process">The process.</param>
    /// <returns>Process display name.</returns>
    public string? GetDisplayName(MProcess process)
    {
        var name = process.Get_Translation(I_AD_Process.COLUMNNAME_Name, Env.GetAD_Language(process.GetCtx()));

        var developerModeBL = DeveloperModeBL.Instance;
        if (developerModeBL is not null && developerModeBL.IsEnabled())
        {
            name += "/" + process.Value;
        }

        return name;
    }

    /// <summary>
    /// Gets description/tooltip to be used in Gear. Port of <c>getDescription</c> (Java lines 145-163).
    /// </summary>
    /// <param name="process">The process.</param>
    /// <returns>Description/tooltip.</returns>
    public string? GetDescription(MProcess process)
    {
        var description = process.Get_Translation(I_AD_Process.COLUMNNAME_Description, Env.GetAD_Language(process.GetCtx()));

        var developerModeBL = DeveloperModeBL.Instance;
        if (developerModeBL is not null && developerModeBL.IsEnabled())
        {
            if (description is null)
            {
                description = "";
            }
            else
            {
                description += "\n - ";
            }

            description += "Classname:" + process.Classname + ", ID=" + process.AD_Process_ID;
        }

        return description;
    }

    /// <summary>
    /// Whether the process preconditions apply. Port of <c>isPreconditionApplicable</c> (Java lines 165-209).
    /// </summary>
    /// <param name="process">The process.</param>
    /// <param name="gridTab">The tab (only the omitted reflection half of Java consumes it; kept for parity).</param>
    /// <returns><see langword="true"/> when the process may be listed.</returns>
    /// <remarks>
    /// Java lines 176-208 are a documented gap: they load <c>process.getClassname()</c> through the thread context class
    /// loader and, when the class implements <c>org.adempiere.ad.process.ISvrProcessPrecondition</c>, instantiate it and
    /// ask <c>isPreconditionApplicable(gridTab)</c>; the interface is not ported (see the type remarks), so this half is
    /// not reproduced and the method returns <see langword="true"/> after the two checks Java performs first.
    /// </remarks>
    private bool IsPreconditionApplicable(MProcess process, GridTab gridTab)
    {
        if (Check.IsEmpty(process.Classname, true))
        {
            return true;
        }

        if (process.Classname is not null && process.Classname.Contains("@script:", StringComparison.Ordinal))
        {
            return true;
        }

        //	Documented gap: the ISvrProcessPrecondition class-load/instantiate/query half (Java lines 176-208) cannot be
        //	ported because the interface is absent. Java returns true for every non-precondition class, which is the
        //	value used here for all classes.
        return true;
    }

    /// <summary>
    /// Loads the candidate processes of a tab. Port of <c>fetchProcessesForTab</c> (Java lines 211-245).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="gridTab">The tab.</param>
    /// <returns>The active processes, ordered by name.</returns>
    private List<MProcess> FetchProcessesForTab(IDictionary<string, object?> ctx, GridTab gridTab)
    {
        List<int>? processIds = null;
        if (staticRegisteredProcesses.TryGetValue(gridTab.GetAD_Table_ID(), out var registeredIds))
        {
            processIds = registeredIds;
        }

        var parameters = new List<object?>();
        parameters.Add(gridTab.GetAD_Table_ID());
        var whereClause =
            // AD_Process_ID present in AD_Table_Process table
            "EXISTS("
            + " SELECT 1 "
            + " FROM " + I_AD_Table_Process.Table_Name + " tp"
            + " WHERE tp." + I_AD_Table_Process.COLUMNNAME_AD_Table_ID + "=?"
            + "	AND tp." + I_AD_Table_Process.COLUMNNAME_IsActive + "='Y'"
            + " AND tp." + I_AD_Table_Process.COLUMNNAME_AD_Process_ID + "="
            + MProcess.Table_Name + "." + MProcess.COLUMNNAME_AD_Process_ID
            + ")"
            + " OR EXISTS("
            + "			SELECT 1 "
            + "			FROM AD_Field f "
            + "			INNER JOIN AD_Column c ON(c.AD_Column_ID = f.AD_Column_ID) "
            + "			WHERE f.AD_Tab_ID = " + gridTab.GetAD_Tab_ID() + " "
            + "			AND c.AD_Process_ID = AD_Process.AD_Process_ID "
            + "			AND c.IsActive = 'Y' AND f.IsActive = 'Y' AND f.IsDisplayed = 'Y'"
            + ")"
            // ... or AD_Process_ID was statically registered
            + " OR " + MProcess.COLUMNNAME_AD_Process_ID + " IN " + BuildSqlList(processIds, parameters);

        var list = new Query(ctx, MProcess.Table_Name, whereClause, Trx.TRXNAME_None)
            .SetParameters(parameters.ToArray())
            .SetOnlyActiveRecords(true)
            .SetOrderBy(MProcess.COLUMNNAME_Name)
            .List<MProcess>();

        return list;
    }

    /// <summary>
    /// Map: AD_Table_ID to list of AD_Process_ID (Java's <c>staticRegisteredProcesses</c>, Java lines 247-250).
    /// </summary>
    private static readonly Dictionary<int, List<int>> staticRegisteredProcesses = new();

    /// <summary>
    /// Registers a process for a certain table without the need of an <c>AD_Table_Process</c> record in the database.
    /// Port of <c>registerProcess</c> (Java lines 258-273).
    /// </summary>
    /// <param name="adTableId">Table id (must be positive).</param>
    /// <param name="adProcessId">Process id (must be positive).</param>
    public static void RegisterProcess(int adTableId, int adProcessId)
    {
        Check.Assume(adTableId > 0, "adTableId > 0");
        Check.Assume(adProcessId > 0, "adProcessId > 0");

        if (!staticRegisteredProcesses.TryGetValue(adTableId, out var processIds))
        {
            processIds = [];
            staticRegisteredProcesses[adTableId] = processIds;
        }

        if (!processIds.Contains(adProcessId))
        {
            processIds.Add(adProcessId);
        }
    }

    /// <summary>Java's <c>DB.SQL_EmptyList</c>.</summary>
    private const string SQL_EmptyList = "(-1)";

    /// <summary>
    /// Substitute for the unported <c>DB.buildSqlList(List, List)</c> (Java <c>org.compiere.util.DB</c>, Java lines
    /// 2519-2541).
    /// </summary>
    /// <param name="paramsIn">The values to turn into placeholders, or <see langword="null"/>.</param>
    /// <param name="paramsOut">The SQL parameter list the values are appended to.</param>
    /// <returns><c>"(?,?,...)"</c>, or <c>"(-1)"</c> when there is nothing to list.</returns>
    /// <remarks>
    /// Behaviour-verbatim copy: a null/empty input yields <c>"(-1)"</c> (Java <c>SQL_EmptyList</c>), the values are
    /// appended to <paramref name="paramsOut"/> in order, and the placeholder list is wrapped in parentheses. Delete this
    /// helper when <c>DB.buildSqlList</c> is ported.
    /// </remarks>
    private static string BuildSqlList(IReadOnlyList<int>? paramsIn, List<object?> paramsOut)
    {
        Check.AssumeNotNull(paramsOut, "paramsOut not null");

        if (paramsIn is null || paramsIn.Count == 0)
        {
            return SQL_EmptyList;
        }

        var sql = new StringBuilder("?");
        var len = paramsIn.Count;
        for (var i = 1; i < len; i++)
        {
            sql.Append(",?");
        }

        foreach (var value in paramsIn)
        {
            paramsOut.Add(value);
        }

        return sql.Insert(0, '(').Append(')').ToString();
    }
}

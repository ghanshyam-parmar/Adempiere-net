using Adempiere.Core.Domains.Models;
using Compiere.Impexp;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank Statement Matcher Algorithm.
/// Line-for-line port of <c>org.compiere.model.MBankStatementMatcher</c> (186 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>java.util.List</c> → <see cref="List{T}"/>;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>Boolean</c> wrapper → <see cref="bool"/>?; the
/// <c>CCache</c> constructors map to <see cref="CCache{K,V}"/> (<c>(name, capacity)</c> and
/// <c>(name, capacity, expireMinutes)</c>).</para>
/// <para>Interface dependency: <c>org.compiere.impexp.BankStatementMatcherInterface</c> is ported as
/// <see cref="BankStatementMatcherInterface"/>, so <see cref="GetMatcher"/> returns the typed contract and the Java cast
/// <c>(BankStatementMatcherInterface)matcherClass.newInstance()</c> is the same cast on the reflector result here (a class
/// that does not implement the interface fails as Java's <c>ClassCastException</c> does). The class-name resolution
/// follows the port's usual <c>Class.forName</c> substitution: <see cref="Type.GetType(string)"/> first, then this class's
/// assembly.</para>
/// <para>Java <c>Boolean.booleanValue()</c> in <c>isMatcherValid</c> throws when <c>getMatcher</c> returned early for an
/// empty class name (leaving <c>m_matcherValid</c> null); the port returns <see langword="false"/> for that state
/// instead of raising <see cref="NullReferenceException"/> (documented deviation, same visible answer for a matcher with
/// no class name: not valid).</para>
/// <para>Callers that can now be rebased: this real class replaces the "MBankStatementMatcher is not ported" notes in the
/// bank-statement matching code; the persisted columns do not change. <see cref="GetMatchers"/> returns
/// <see langword="null"/> only in the Java-identical path where the list itself is <see langword="null"/> (the ported
/// <see cref="Query"/> always returns a list).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MBankStatementMatcher : X_C_BankStatementMatcher
{
    /// <summary>Cache (5 minutes).</summary>
    private static readonly CCache<string, List<MBankStatementMatcher>> cache =
        new(Table_Name, 40, 5);

    /// <summary>Static Cache.</summary>
    private static readonly CCache<int, MBankStatementMatcher> matchersCacheIds =
        new(Table_Name, 30);

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBankStatementMatcher));

    /// <summary>Get Bank Statement Matcher Algorithms.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>matchers, or <see langword="null"/>.</returns>
    public static MBankStatementMatcher[]? GetMatchers(IDictionary<string, object?> ctx, string? trxName)
    {
        var list = GetMatchersList(ctx, 0);
        if (list is not null)
        {
            return list.ToArray();
        }

        //
        return null;
    }

    /// <summary>Get Matchers from bank.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="bankId">bank id, 0 for all.</param>
    /// <returns>matchers.</returns>
    public static List<MBankStatementMatcher> GetMatchersList(IDictionary<string, object?> ctx, int bankId)
    {
        var key = Env.GetAD_Client_ID(ctx) + "|" + bankId;
        var matcherList = cache.Get(key);
        if (matcherList is null)
        {
            s_log.Fine("Not from cache");
            var whereClause = new System.Text.StringBuilder();
            if (bankId > 0)
            {
                whereClause.Append("EXISTS(SELECT 1 FROM C_BankMatcher bm WHERE bm.C_Bank_ID = ")
                    .Append(bankId).Append(" AND bm.C_BankStatementMatcher_ID = C_BankStatementMatcher.C_BankStatementMatcher_ID)");
            }

            //
            matcherList = new Query(ctx, Table_Name, whereClause.ToString(), null)
                .SetOrderBy(COLUMNNAME_SeqNo)
                .SetClient_ID()
                .SetOnlyActiveRecords(true)
                .List<MBankStatementMatcher>();
            //	Set
            if (matcherList is not null)
            {
                cache.Put(key, matcherList);
            }
        }

        //
        return matcherList!;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_BankStatementMatcher_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementMatcher(IDictionary<string, object?> ctx, int C_BankStatementMatcher_ID, string? trxName)
        : base(ctx, C_BankStatementMatcher_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementMatcher(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Matcher instance (Java <c>BankStatementMatcherInterface</c>).</summary>
    private BankStatementMatcherInterface? m_matcher;

    /// <summary>Matcher valid flag.</summary>
    private bool? m_matcherValid;

    /// <summary>Is Matcher Valid.</summary>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsMatcherValid()
    {
        if (m_matcherValid is null)
        {
            GetMatcher();
        }

        return m_matcherValid == true;
    }

    /// <summary>Get Matcher.</summary>
    /// <returns>Matcher Instance.</returns>
    public BankStatementMatcherInterface? GetMatcher()
    {
        if (m_matcher is not null
            || m_matcherValid == true)
        {
            return m_matcher;
        }

        var className = Classname;
        if (className is null || className.Length == 0)
        {
            return null;
        }

        try
        {
            //	The dictionary stores the Java class name; JavaClassNameMapper maps org.compiere.* to the port's Compiere.* namespace.
            var matcherClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className, typeof(MBankStatementMatcher).Assembly)
                               ?? throw new TypeLoadException("Class not found: " + className);
            m_matcher = (BankStatementMatcherInterface)(Activator.CreateInstance(matcherClass)
                                                        ?? throw new TypeLoadException(
                                                            "No instance for " + matcherClass.FullName));
            m_matcherValid = true;
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, className, e);
            m_matcher = null;
            m_matcherValid = false;
        }

        return m_matcher;
    }

    /// <summary>Get/Load Matcher [CACHED].</summary>
    /// <param name="ctx">context.</param>
    /// <param name="matcherId">matcher id.</param>
    /// <returns>matcher or <see langword="null"/>.</returns>
    public static MBankStatementMatcher? GetById(IDictionary<string, object?> ctx, int matcherId)
    {
        if (matcherId <= 0)
        {
            return null;
        }

        var matcher = matchersCacheIds.Get(matcherId);
        if (matcher is not null && matcher.GetID() > 0)
        {
            return matcher;
        }

        matcher = new Query(ctx, Table_Name, COLUMNNAME_C_BankStatementMatcher_ID + "=?", null)
            .SetClient_ID()
            .SetParameters(matcherId)
            .First<MBankStatementMatcher>();
        if (matcher is not null && matcher.GetID() > 0)
        {
            matchersCacheIds.Put(matcher.GetID(), matcher);
        }

        return matcher;
    }
}

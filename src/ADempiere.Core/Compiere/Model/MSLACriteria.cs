using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Service Level Agreement Criteria Model.
/// Line-for-line port of <c>org.compiere.model.MSLACriteria</c> (153 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (compile-isolated until integration); the lead
/// relocates it to <c>Compiere\Model\MSLACriteria.cs</c>.</para>
/// <para><b>Base class</b>: Java extends the generated <c>X_PA_SLA_Criteria</c>; the ported generated row
/// <see cref="X_PA_SLA_Criteria"/> is the base, so <c>Table_Name</c> and the <c>COLUMNNAME_*</c> constants are inherited
/// unchanged. The Java generated getters used by the class become the generated properties: <c>getClassname()</c> →
/// <see cref="X_PA_SLA_Criteria.Classname"/>, <c>getPA_SLA_Criteria_ID()</c> → <see cref="X_PA_SLA_Criteria.PA_SLA_Criteria_ID"/>
/// and <c>get_ID()</c> → <see cref="PO.GetID"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): the cached <c>get</c> (39-62), the cache field (64-65), the standard
/// constructor (68-77), the load constructor (79-88), <c>getGoals</c> (90-128) and <c>newInstance</c> (131-151).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.util.ArrayList</c> → <see cref="List{T}"/> (<c>list.toArray(...)</c> →
/// <see cref="List{T}.CopyTo(T[])"/>); <c>CCache.get/put</c> → <see cref="CCache{K,V}.Get"/>/<see cref="CCache{K,V}.Put"/>
/// (the ported cache exposes methods, not a map); <c>Integer.valueOf(int)</c> → the key int itself (the cache is
/// <c>CCache&lt;int, ...&gt;</c>); <c>DB.prepareStatement</c>/<c>setInt</c>/<c>executeQuery</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with a positional parameter and
/// <see cref="SqlStatement.ExecuteReader"/> (the explicit <c>close</c> calls — including Java's second, empty cleanup
/// block — become disposal by the <c>using</c> declarations); <c>log.log(Level.SEVERE, ...)</c> → the private static
/// <see cref="CLogger"/> (the ported <see cref="PO"/> has no instance logger); <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b><c>newInstance</c> — <c>Class.forName</c> substitution</b>: Java resolves and instantiates the configured
/// class name reflectively; the port follows the established reflection rule (see <c>SvrProcess</c>,
/// <c>MBankStatementMatcher</c>): <see cref="Type.GetType(string)"/> first, then a lookup in this assembly
/// (<see cref="System.Reflection.Assembly.GetType(string)"/>), then <see cref="Activator.CreateInstance(Type)"/>, with the
/// same <see cref="AdempiereSystemError"/> wrapping as Java. The returned type is the ported
/// <see cref="Compiere.Process.SLACriteria"/> (Java's <c>org.compiere.sla.SLACriteria</c>).</para>
/// <para><b>Omitted Java members</b>: only <c>serialVersionUID</c>; no member is dropped.</para>
/// </remarks>
public class MSLACriteria : X_PA_SLA_Criteria
{
    /// <summary>Get MSLACriteria from Cache (Java <c>get</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_SLA_Criteria_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>the cached or newly loaded criteria.</returns>
    public static MSLACriteria Get(IDictionary<string, object?> ctx, int PA_SLA_Criteria_ID, string? trxName)
    {
        var key = PA_SLA_Criteria_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
            return retValue;
        retValue = new MSLACriteria(ctx, PA_SLA_Criteria_ID, trxName);
        if (retValue.GetID() != 0)
            s_cache.Put(key, retValue);
        return retValue;
    } //	get

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MSLACriteria> s_cache = new("PA_SLA_Criteria", 20);

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSLACriteria));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_SLA_Criteria_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MSLACriteria(IDictionary<string, object?> ctx, int PA_SLA_Criteria_ID, string? trxName)
        : base(ctx, PA_SLA_Criteria_ID, trxName)
    {
    } //	MSLACriteria

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MSLACriteria(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MSLACriteria

    /// <summary>Get Goals of Criteria (Java <c>getGoals</c>).</summary>
    /// <returns>array of goals.</returns>
    public MSLAGoal[] GetGoals()
    {
        var sql = "SELECT * FROM PA_SLA_Goal "
                  + "WHERE PA_SLA_Criteria_ID=?";
        var list = new List<MSLAGoal>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { PA_SLA_Criteria_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
                list.Add(new MSLAGoal(GetCtx(), rs, Get_TrxName()));
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
        //	Java's second try/close block only re-closes the (already closed) statement and is a no-op; the using
        //	declarations above dispose both resources, so it is not emitted (no behaviour change).
        var retValue = new MSLAGoal[list.Count];
        list.CopyTo(retValue);
        return retValue;
    } //	getGoals

    /// <summary>Create New Instance of SLA Criteria (Java <c>newInstance</c>).</summary>
    /// <returns>instantiated class.</returns>
    /// <exception cref="AdempiereSystemError">when the class name is empty or the class cannot be created.</exception>
    public SLACriteria NewInstance()
    {
        var className = Classname;
        if (className is null || className.Length == 0)
            throw new AdempiereSystemError("No SLA Criteria Classname");

        try
        {
            //	The dictionary stores the Java class name; JavaClassNameMapper maps org.compiere.* to the port's Compiere.* namespace.
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className, typeof(MSLACriteria).Assembly)
                        ?? throw new TypeLoadException("Class not found: " + className);
            var retValue = (SLACriteria)(Activator.CreateInstance(clazz)
                                         ?? throw new TypeLoadException("No instance for " + clazz.FullName));
            return retValue;
        }
        catch (Exception e)
        {
            throw new AdempiereSystemError("Could not intsnciate SLA Criteria", e);
        }
    } //	newInstance
} //	MSLACriteria

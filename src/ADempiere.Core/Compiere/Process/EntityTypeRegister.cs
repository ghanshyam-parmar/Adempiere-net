using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Register Entity Type.
/// Port of <c>org.compiere.process.EntityTypeRegister</c> (60 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/> on the inherited process logger;
/// <c>new MEntityType(...)</c> and <c>isSystemMaintained()</c> -&gt; the ported <see cref="MEntityType"/> constructor
/// and <see cref="MEntityType.IsSystemMaintained"/>.</item>
/// <item><c>AdempiereUserError</c> / <c>AdempiereSystemError</c> are not ported as separate types (project
/// convention); the failures are thrown as <see cref="AdempiereException"/> with the same messages. The Java
/// '// return "Not Supported Yet";' dead statement is gone, so the second <c>throw</c> is the method's terminal
/// statement exactly as in Java.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class EntityTypeRegister : SvrProcess
{
    /// <summary>Register Entity Type.</summary>
    protected int p_AD_EntityType_ID;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        p_AD_EntityType_ID = GetRecord_ID();
    }

    /// <summary>Process.</summary>
    /// <returns>Summary.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_EntityType_ID=" + p_AD_EntityType_ID);
        var et = new MEntityType(GetCtx(), p_AD_EntityType_ID, Get_TrxName());
        if (et.IsSystemMaintained())
        {
            throw new AdempiereException("You cannot register a System maintained entity");
        }

        throw new AdempiereException("To register an Entity Type, contact Adempiere directly");
    }
}   //	EntityTypeRegister

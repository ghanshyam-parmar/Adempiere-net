using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Validate Counter Document.
/// Port of <c>org.compiere.process.DocTypeCounterValidate</c> (61 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/> on the inherited process logger;
/// <c>new MDocTypeCounter(...)</c>, <c>get_ID()</c>, <c>validate()</c> and <c>saveEx()</c> -&gt; the ported
/// <see cref="MDocTypeCounter"/> constructor, <see cref="PO.GetID"/>, <see cref="MDocTypeCounter.Validate"/> and
/// <see cref="PO.SaveEx()"/>.</item>
/// <item>Java's <c>IllegalArgumentException</c> is the .NET <see cref="ArgumentException"/> with the same message;
/// Java's checked <c>Exception</c> is thrown as <see cref="Exception"/> with the validated error text.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class DocTypeCounterValidate : SvrProcess
{
    /// <summary>Counter Document.</summary>
    private int p_C_DocTypeCounter_ID;

    /// <summary>Document Relationship.</summary>
    private MDocTypeCounter m_counter = null!;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        p_C_DocTypeCounter_ID = GetRecord_ID();
    }

    /// <summary>Do It.</summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_DocTypeCounter_ID=" + p_C_DocTypeCounter_ID);
        m_counter = new MDocTypeCounter(GetCtx(), p_C_DocTypeCounter_ID, Get_TrxName());
        if (m_counter is null || m_counter.GetID() == 0)
        {
            throw new ArgumentException("Not found C_DocTypeCounter_ID=" + p_C_DocTypeCounter_ID);
        }

        //
        var error = m_counter.Validate();
        m_counter.SaveEx();
        if (error is not null)
        {
            throw new Exception(error);
        }

        return "OK";
    }
}   //	DocTypeCounterValidate

using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Util;

/// <summary>
/// Queue handler: loads and caches one <see cref="QueueManager"/> per queue type.
/// Port of <c>org.spin.queue.util.QueueLoader</c> (190 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.queue.util</c> → C# namespace <see cref="Adempiere.Spin.Queue.Util"/>. The ported
/// <see cref="QueueManager"/>, <see cref="MADQueueType"/> and the queue models this class uses already exist.</para>
/// <para><b>Documented omissions</b>:</para>
/// <list type="bullet">
/// <item>Java's <c>public static void main(String[] args)</c> manual test harness is omitted. It bootstraps
/// <c>org.compiere.Adempiere.startup(true)</c> and <c>Env.setContext(..., "#AD_Client_ID", 11)</c>, enqueues 300 records
/// with <c>IntStream.range(0, 300).forEach(...)</c> inside <c>Trx.run(transactionName -&gt; ...)</c>, and then runs
/// <c>org.eevolution.services.dsl.ProcessBuilder.create(ctx).process(FlushSystemQueue.getProcessId())</c> with
/// <c>FlushSystemQueue.BATCHSTOPROCESS</c>/<c>RECORDSBYBATCH</c>/<c>ISDELETEAFTERPROCESS</c>. None of
/// <c>Adempiere.startup</c>, the <c>ProcessBuilder</c> DSL or <c>FlushSystemQueue</c> is ported, and no test entry point is
/// added to library code (the same omission the ported <c>ASPUtil</c> documents). The harness also uses
/// <c>MADQueueType.QUEUETYPE_QueueTestLoader</c>, a generated reference-list constant the port's generator does not emit.
/// The production members below are ported completely.</item>
/// </list>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Reflection gap (precise)</b>: Java resolves managers with <c>Class.forName(className)</c> using the Java
/// fully-qualified class name stored in <c>AD_QueueType.Classname</c>. The port's type names are .NET names, so
/// <see cref="Type.GetType(string)"/> can only resolve .NET full names (e.g.
/// <c>Adempiere.Spin.Queue.Util.QueueManager</c>); a database row still holding a Java FQN does not resolve. That failure
/// follows Java's own path: the type load error is logged at SEVERE and <see cref="LoadClass"/> wraps it in
/// <see cref="AdempiereException"/>. <c>QueueManager.class.getName()</c> → <see cref="Type.FullName"/>,
/// <c>QueueManager.class.isAssignableFrom(clazz)</c> → <see cref="Type.IsAssignableFrom(Type)"/>,
/// <c>clazz.getSuperclass()</c> → <see cref="Type.BaseType"/>.</item>
/// <item><c>clazz.getDeclaredConstructor().newInstance()</c> → <see cref="Activator.CreateInstance(Type)"/>: both require
/// a parameterless constructor, and a non-public one fails in Java's <c>newInstance</c> as well
/// (<c>IllegalAccessException</c>), so the observed behaviour is the same. Java's intermediate
/// <c>QueueManager generator = null;</c> only exists to satisfy the compiler before the assignment and is folded into the
/// initialisation.</item>
/// <item><c>java.util.Map&lt;Integer, QueueManager&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/>/<see cref="QueueManager"/> (<c>containsKey</c>/<c>get</c>/<c>put</c> → <c>ContainsKey</c>/indexer).
/// <c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; <c>CLogger.getCLogger(QueueLoader.class)</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>. <c>Util.isEmpty</c> → <c>Compiere.Util.Util.IsEmpty</c>.</item>
/// <item><c>throw new AdempiereException(e)</c> → <see cref="AdempiereException(Exception)"/>;</item>
/// <item>The singleton is lazy and not thread-safe, exactly as in Java (no lock is added).</item>
/// </list>
/// </remarks>
public class QueueLoader
{
    /// <summary>Singleton instance.</summary>
    private static QueueLoader? queueLoader = null;

    /// <summary>Instance per queue type (Java's <c>Map&lt;Integer, QueueManager&gt;</c>).</summary>
    /// <remarks>Java initialises the field to <see langword="null"/> and assigns it in the constructor; the port uses the
    /// <c>SvrProcess</c> convention of a non-nullable field with a <c>null!</c> initializer so the assigned state is kept
    /// without nullable-dereference noise.</remarks>
    private Dictionary<int, QueueManager> queueMap = null!;

    /// <summary>Logger.</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(QueueLoader));

    /// <summary>
    /// Gets the singleton.
    /// </summary>
    /// <returns>The loader instance.</returns>
    public static QueueLoader GetInstance()
    {
        if (queueLoader == null)
        {
            queueLoader = new QueueLoader();
        }

        return queueLoader;
    }

    /// <summary>
    /// Instance hash map.
    /// </summary>
    private QueueLoader()
    {
        queueMap = new Dictionary<int, QueueManager>();
    }

    /// <summary>
    /// Gets the queue manager of a queue type value.
    /// </summary>
    /// <param name="queueType">Queue type value.</param>
    /// <returns>The queue manager.</returns>
    public QueueManager GetQueueManager(string queueType)
    {
        MADQueueType? type = MADQueueType.GetByQueueType(Env.GetCtx(), queueType, null);
        if (type == null)
        {
            throw new AdempiereException("@AD_QueueType_ID@ @NotFound@");
        }

        //	
        return GetQueueManager(type.AD_QueueType_ID);
    }

    /// <summary>
    /// Gets the queue manager of a queue type id.
    /// </summary>
    /// <param name="queueTypeId">Queue type id.</param>
    /// <returns>The queue manager.</returns>
    public QueueManager GetQueueManager(int queueTypeId)
    {
        if (!queueMap.ContainsKey(queueTypeId))
        {
            LoadClass(queueTypeId);
        }

        //  Default return
        var manager = queueMap[queueTypeId];
        manager.Clear().WithQueueTypeId(queueTypeId);
        return manager;
    }

    /// <summary>
    /// Gets the class name for the instance.
    /// </summary>
    /// <param name="queueTypeId">Queue type id.</param>
    /// <returns>The class name, or <see langword="null"/> when the queue type does not exist.</returns>
    private string? GetClassname(int queueTypeId)
    {
        MADQueueType? definition = MADQueueType.GetById(Env.GetCtx(), queueTypeId, null);
        if (definition == null)
        {
            return null;
        }

        //	Default
        return definition.Classname;
    }

    /// <summary>
    /// Gets the handler class from the queue type.
    /// </summary>
    /// <param name="queueTypeId">Queue type id.</param>
    /// <returns>The class, or <see langword="null"/> when it cannot be loaded or is not a queue manager.</returns>
    private Type? GetHandlerClass(int queueTypeId)
    {
        var className = GetClassname(queueTypeId);
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(className))
        {
            className = typeof(QueueManager).FullName;
        }

        try
        {
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!);
            if (typeof(QueueManager).IsAssignableFrom(clazz))
            {
                return clazz;
            }

            //	Make sure that it is a PO class
            var superClazz = clazz!.BaseType;
            //	Validate super class
            while (superClazz != null)
            {
                if (superClazz == typeof(QueueManager))
                {
                    logger.Log(LogLevel.Severe, "Error loading class, Use: " + className);
                    return clazz;
                }

                //	Get Super Class
                superClazz = superClazz.BaseType;
            }
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, "Loading class Error" + e.Message);
        }

        //
        logger.Log(LogLevel.Severe, "Not found Class: " + className);
        return null;
    }	//	getHandlerClass

    /// <summary>
    /// Loads the manager class of a queue type.
    /// </summary>
    /// <param name="queueTypeId">Queue type id.</param>
    private void LoadClass(int queueTypeId)
    {
        try
        {
            //	Load it
            //	Get class from parent
            var clazz = GetHandlerClass(queueTypeId);
            //	new instance
            var generator = (QueueManager)Activator.CreateInstance(clazz!)!;
            generator.WithQueueTypeId(queueTypeId);
            queueMap[queueTypeId] = generator;
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }
    }
}

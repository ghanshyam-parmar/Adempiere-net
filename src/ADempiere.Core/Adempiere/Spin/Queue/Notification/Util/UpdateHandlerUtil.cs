using Adempiere.Exceptions;
using Adempiere.Spin.Queue.Notification.Model;
using Adempiere.Spin.Queue.Notification.Support;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Notification.Util;

/// <summary>
/// Singleton registry of <see cref="IUpdateHandler"/> implementations: resolves the handler classname stored in
/// <c>AD_NotificationQueue.ResponseHandler</c>, instantiates it once and runs it for notification updates.
/// Port of <c>org.spin.queue.notification.util.UpdateHandlerUtil</c> (155 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.HashMap&lt;String, IUpdateHandler&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>; the singleton
/// lazy initialisation is kept (<see cref="GetInstance"/>).</item>
/// <item><b>Reflection</b>: <c>Class.forName</c> → <see cref="Type.GetType(string)"/>;
/// <c>IUpdateHandler.class.isAssignableFrom</c> → <see cref="Type.IsAssignableFrom(Type)"/>;
/// <c>clazz.getDeclaredConstructor().newInstance()</c> → <see cref="Activator.CreateInstance(Type)"/>, the same
/// substitution already used by the ported <see cref="Adempiere.Apps.AppSupportHandler"/>. As with that class, a
/// handler value must therefore hold a .NET type name resolvable by <see cref="Type.GetType(string)"/> (namespace
/// qualified, or assembly qualified for types outside <c>ADempiere.Core</c>).</item>
/// <item>Java's superclass walk (<c>while (superClazz != null) { if (superClazz == IUpdateHandler.class) … }</c>) is
/// omitted: an interface can never be a superclass, so Java's loop can never match either and both versions fall
/// through to "Not found Class". The assignability check above it is kept unchanged.</item>
/// <item><c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>; <c>Util.isEmpty</c> →
/// <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified, as the port's naming rule requires);
/// <c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/> and the Java
/// <c>logger.log(Level.SEVERE, …)</c>/<c>logger.severe(…)</c> calls → <see cref="CLogger.Severe(string)"/>.</item>
/// <item><c>java.util.logging.Level</c> is only used for those log calls and has no separate counterpart;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/> (the port's convention for non-Adempiere
/// exceptions).</item>
/// <item><b>Notification relation</b>: Java casts <c>update.getAD_NotificationQueue()</c> (the generated relation
/// getter, which returns the base generated PO) to <c>MADNotificationQueue</c>. The generated C# classes do not emit
/// relation getters, so the queue is loaded from <c>AD_NotificationQueue_ID</c> through the
/// <see cref="MADNotificationQueue"/> constructor — the record the Java getter aims at. (The Java cast would actually
/// fail for the same reason: the generated getter returns an <c>X_AD_NotificationQueue</c>, not a
/// <c>MADNotificationQueue</c>.) When an update has no queue id, Java dereferences the null relation (the generated
/// getter returns <see langword="null"/> for id 0) and throws; the port loads an empty record instead, whose null
/// <c>ResponseHandler</c> means that no handler runs. That is the only behavioural difference in this class.</item>
/// <item>Java's null argument check in <c>runHandler</c> is kept by declaring the parameter nullable.</item>
/// </list>
/// </remarks>
public class UpdateHandlerUtil
{
    /// <summary>The singleton.</summary>
    private static UpdateHandlerUtil? appSupportHandler;

    /// <summary>Update handler cache, keyed by the classname stored in the queue record.</summary>
    private readonly Dictionary<string, IUpdateHandler?> updateHandlerGeneratorMap;

    /// <summary>Static logger.</summary>
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(UpdateHandlerUtil));

    /// <summary>Returns the singleton handler registry.</summary>
    /// <returns>The singleton instance.</returns>
    public static UpdateHandlerUtil GetInstance()
    {
        appSupportHandler ??= new UpdateHandlerUtil();
        return appSupportHandler;
    }

    /// <summary>Creates the instance hash map (Java constructor).</summary>
    private UpdateHandlerUtil()
    {
        updateHandlerGeneratorMap = [];
    }

    /// <summary>Runs the handler configured for the notification queue of an update.</summary>
    /// <param name="update">Notification update, or <see langword="null"/> (ignored, as in Java).</param>
    public void RunHandler(MADNotificationUpdates? update)
    {
        if (update is null)
        {
            return;
        }

        var queue = new MADNotificationQueue(update.GetCtx(), update.AD_NotificationQueue_ID, update.Get_TrxName());
        IUpdateHandler? handler = GetHandler(queue.ResponseHandler);
        if (handler is not null)
        {
            handler.Run(update);
        }
    }

    /// <summary>Gets the handler for a classname, loading it on first use.</summary>
    /// <param name="handler">Handler classname.</param>
    /// <returns>The handler, or <see langword="null"/> when it cannot be resolved.</returns>
    private IUpdateHandler? GetHandler(string? handler)
    {
        if (handler is null)
        {
            return null;
        }

        if (!updateHandlerGeneratorMap.ContainsKey(handler))
        {
            LoadClass(handler);
            return updateHandlerGeneratorMap.GetValueOrDefault(handler);
        }

        //	Default return
        return updateHandlerGeneratorMap.GetValueOrDefault(handler);
    }

    /// <summary>Resolves the handler class from its classname.</summary>
    /// <param name="handler">Handler classname.</param>
    /// <returns>The type, or <see langword="null"/> when it is empty or does not implement
    /// <see cref="IUpdateHandler"/>.</returns>
    private static Type? GetHandlerClass(string? handler)
    {
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(handler))
        {
            return null;
        }

        try
        {
            var clazz = Type.GetType(handler!);
            if (clazz is not null && typeof(IUpdateHandler).IsAssignableFrom(clazz))
            {
                return clazz;
            }

            //	Java then walks the superclass chain looking for IUpdateHandler; an interface can never be a
            //	superclass, so the walk can never match and is omitted (the outcome is identical).
        }
        catch (Exception e)
        {
            logger.Severe("Loading class Error" + e.Message);
        }

        //	
        logger.Severe("Not found Class: " + handler);
        return null;
    } //	getHandlerClass

    /// <summary>Loads the handler class into the cache.</summary>
    /// <param name="handler">Handler classname.</param>
    private void LoadClass(string handler)
    {
        //	Load it
        //	Get class from parent
        try
        {
            var clazz = GetHandlerClass(handler);
            //	Not yet implemented
            if (clazz is null)
            {
                logger.Severe("Class not found, Using Standard Class");
                return;
            }

            var generator = (IUpdateHandler?)Activator.CreateInstance(clazz);
            if (generator is null)
            {
                return;
            }

            //	new instance
            updateHandlerGeneratorMap[handler] = generator;
        }
        catch (Exception e)
        {
            throw new AdempiereException(e.Message);
        }
    }
}

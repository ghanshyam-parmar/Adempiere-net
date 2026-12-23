using Adempiere.Apps;
using Adempiere.Spin.Util.Support;
using Compiere.Util;

namespace Adempiere.Spin.Util.Support.Mq;

/// <summary>
/// Base class of a message-queue support implementation: the publish/subscribe/connect/disconnect contract plus the
/// application-registration event-listener registry.
/// Port of <c>org.spin.util.support.mq.AbstractMessageQueue</c> (96 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package
/// <c>org.spin.util.support.mq</c> → C# namespace <see cref="Adempiere.Spin.Util.Support.Mq"/> (the namespace the ported
/// <c>ActiveMQ</c> already uses), so it belongs in
/// <c>Adempiere\Spin\Util\Support\Mq\AbstractMessageQueue.cs</c> after the lead relocates it.</para>
/// <para><b>Line-for-line port; no member omitted.</b> Documented substitutions:</para>
/// <list type="bullet">
/// <item><c>org.spin.util.support.IAppSupport</c> → <see cref="IAppSupport"/> (the port publishes it in
/// <c>Adempiere.Apps</c>); <c>org.spin.util.support.AppRegistrationEvent</c>/<c>AppRegistrationEventListener</c> →
/// <see cref="AppRegistrationEvent"/>/<see cref="AppRegistrationEventListener"/> (already ported, still in
/// <c>Adempiere.Spin.Util.Support</c>).</item>
/// <item><c>org.compiere.util.IMessageQueue</c> → <see cref="IMessageQueue"/> (the port renames Java's
/// <c>getType()</c> to <c>GetMessageType()</c> because <see cref="object.GetType"/> exists; same constants).</item>
/// <item><c>java.util.ArrayList&lt;AppRegistrationEventListener&gt;</c> → <see cref="List{T}"/>; the Java
/// <c>Iterator</c> loop of <c>fireDeviceEvent</c> → <c>foreach</c> (same iteration order, same
/// <c>ConcurrentModificationException</c>-equivalent behaviour is not reproduced: .NET's <c>List</c> enumerator also
/// throws <see cref="InvalidOperationException"/> when the list is modified during iteration, which is the same
/// fail-fast contract). The Java <c>(AppRegistrationEventListener)</c> cast on the iterator element is unnecessary
/// because the list is generic and is dropped.</item>
/// <item><c>synchronized</c> methods: Java synchronizes on the instance monitor (<c>this</c>); the port synchronizes
/// on the listener list instance, which all three members share, giving the same mutual exclusion between
/// add/remove/fire without locking a publicly reachable object. The `listeners` list itself stays a plain
/// <see cref="List{T}"/>, exactly as in Java.</item>
/// <item><c>throws Exception</c> on the four abstract methods is not declared: C# has no checked exceptions. The
/// implementations can still throw, and Java's implementations do (see <c>ActiveMQ</c>).</item>
/// <item>The three <see cref="IAppSupport"/> members (<c>TestConnection</c>, <c>SetAppRegistrationId</c>,
/// <c>GetAppRegistrationId</c>) are deliberately not implemented here: Java's class is abstract and leaves them to the
/// concrete support class, and so does the port.</item>
/// </list>
/// <para><b>Rebase note for <c>ActiveMQ</c>.</b> The ported <c>Adempiere.Spin.Util.Support.Mq.ActiveMQ</c> currently
/// carries this contract inline - it implements <see cref="IAppSupport"/> directly and declares
/// <c>Publish</c>/<c>Subscribe</c>/<c>Connect</c>/<c>Disconnect</c> itself, documenting this class as the missing base
/// (same workaround as the ported <c>DefaultNotifier</c>). It can now derive from this class with no behavioural change:
/// change its declaration to <c>public class ActiveMQ : AbstractMessageQueue</c> (the <see cref="IAppSupport"/>
/// implementation is inherited from here, so the interface clause is dropped) and add <c>override</c> to
/// <see cref="Publish"/>, <see cref="Subscribe"/>, <see cref="Connect"/> and <see cref="Disconnect"/>; the signatures
/// are already identical (<c>Publish(string, IMessageQueue)</c>, <c>Subscribe(string)</c>, <c>Connect()</c>,
/// <c>Disconnect()</c>). Nothing else is needed: ActiveMQ keeps implementing the three <see cref="IAppSupport"/> members
/// itself, and it can additionally use <see cref="FireDeviceEvent"/> and the listener registry, which it never used in
/// Java either. This file does not modify <c>ActiveMQ.cs</c> (it lives outside the staging folder).</para>
/// </remarks>
public abstract class AbstractMessageQueue : IAppSupport
{
    /// <summary>Application registration id (Java <c>m_AD_AppRegistration_ID</c>).</summary>
    private int appRegistrationId;

    /// <inheritdoc />
    public abstract string? TestConnection();

    /// <inheritdoc />
    public void SetAppRegistrationId(int registrationId) => appRegistrationId = registrationId;

    /// <inheritdoc />
    public int GetAppRegistrationId() => appRegistrationId;

    /// <summary>Event listeners (Java <c>listeners</c>).</summary>
    private readonly List<AppRegistrationEventListener> listeners = [];

    /// <summary>
    /// Publish a message.
    /// </summary>
    /// <param name="channel">Channel (queue/topic) name.</param>
    /// <param name="payload">Message payload.</param>
    public abstract void Publish(string channel, IMessageQueue payload);

    /// <summary>
    /// Subscribe to a channel.
    /// </summary>
    /// <param name="channel">Channel (queue/topic) name.</param>
    public abstract void Subscribe(string channel);

    /// <summary>
    /// Connect.
    /// </summary>
    public abstract void Connect();

    /// <summary>
    /// Disconnect.
    /// </summary>
    public abstract void Disconnect();

    /// <summary>
    /// Add a listener (Java <c>addDeviceListener</c>).
    /// </summary>
    /// <param name="listener">Listener to add.</param>
    public void AddDeviceListener(AppRegistrationEventListener listener)
    {
        lock (listeners)
        {
            listeners.Add(listener);
        }
    }

    /// <summary>
    /// Remove a listener (Java <c>removeDeviceListener</c>).
    /// </summary>
    /// <param name="listener">Listener to remove.</param>
    public void RemoveDeviceListener(AppRegistrationEventListener listener)
    {
        lock (listeners)
        {
            listeners.Remove(listener);
        }
    }

    /// <summary>
    /// Fire a device event (Java <c>fireDeviceEvent</c>).
    /// </summary>
    /// <param name="eventType">Event type (for example <see cref="AppRegistrationEvent.READ_DATA"/>).</param>
    protected void FireDeviceEvent(int eventType)
    {
        lock (listeners)
        {
            var ev = new AppRegistrationEvent(this, eventType);
            //	Get Iterator
            //	Iterate
            foreach (var listener in listeners)
            {
                listener.RegisterEvent(ev);
            }
        }
    }
}

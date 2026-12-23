using Compiere.Model;

namespace Compiere.Apps.Forms;

/// <summary>
/// Contract between the form host (<see cref="FormFrame"/>) and the form panel it displays. Port of
/// <c>org.compiere.apps.form.FormPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java is an interface with one default method (<c>autoQuery</c>, added for the Java 8 default-auto-query change); the
/// port keeps the default implementation as a C# default interface method so a panel that does not care about it needs no
/// code, exactly as in Java.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>init(int, FormFrame)</c> → <see cref="Init"/>; the Java frame argument is the ported <see cref="FormFrame"/>.</item>
/// <item><c>dispose()</c> → <see cref="Dispose"/>: the name collides with <see cref="System.ComponentModel.Component.Dispose"/>
/// for the panels that derive from <see cref="System.Windows.Forms.Control"/> (all of them), so implementers provide it
/// through an explicit interface implementation — the same convention the port's <see cref="ICreateFrom"/> uses.</item>
/// <item><c>MSysConfig.getValue(...)</c> → <see cref="MSysConfig.GetValue(string,string?,int)"/> with the client id from
/// <see cref="Compiere.Util.Env.GetAD_Client_ID"/>; the Java default compares the value to <c>"Y"</c>, which a
/// <see langword="null"/> configuration value also does not satisfy (the Java call could return <see langword="null"/>).</item>
/// </list>
/// <para>The interface has one constant in Java (<c>SYSCONFIG_INFO_AUTO_QUERY</c>), kept as
/// <see cref="SYSCONFIG_INFO_AUTO_QUERY"/>.</para>
/// </remarks>
public interface FormPanel
{
    /// <summary>Message key of the automatic-query system configuration (Java <c>SYSCONFIG_INFO_AUTO_QUERY</c>).</summary>
    public const string SYSCONFIG_INFO_AUTO_QUERY = "INFO_AUTO_QUERY";

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the parent form frame.</param>
    void Init(int windowNo, FormFrame frame);

    /// <summary>
    /// Frees the resources of the panel (Java <c>dispose</c>; explicit interface implementation because of
    /// <see cref="System.ComponentModel.Component.Dispose"/>).
    /// </summary>
    void Dispose();

    /// <summary>
    /// Whether the panel should query automatically (Java default method <c>autoQuery</c>): the
    /// <c>INFO_AUTO_QUERY</c> system configuration must be <c>Y</c>.
    /// </summary>
    /// <returns><see langword="true"/> when the configuration value is <c>Y</c>.</returns>
    bool AutoQuery()
        => MSysConfig.GetValue(SYSCONFIG_INFO_AUTO_QUERY, "Y", Compiere.Util.Env.GetAD_Client_ID(Compiere.Util.Env.GetCtx())) == "Y";
}

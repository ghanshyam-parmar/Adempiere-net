using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Install;

/// <summary>
/// Language translation maintenance process: deletes and/or re-creates the translations of an <c>AD_Language</c> record and
/// reports the number of deleted and inserted rows. Port of <c>org.compiere.install.LanguageMaintenance</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>SvrProcess</c>, reads the <c>MaintenanceMode</c> parameter and the language from the record id, and
/// uses <c>MLanguage.maintain(boolean)</c> to delete or add the translation rows. The port keeps the two constants, both
/// fields, <c>prepare</c> and <c>doIt</c> with the same logic and the same message.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>prepare()</c>/<c>doIt()</c> → <see cref="Prepare"/>/<see cref="DoIt"/> (the ported
/// <see cref="SvrProcess"/> contract, which spells them PascalCase).</item>
/// <item><c>getParameter()</c>/<c>getRecord_ID()</c>/<c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetParameter"/>/<see cref="SvrProcess.GetRecord_ID"/>/<see cref="SvrProcess.GetCtx"/>/
/// <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>ProcessInfoParameter.getParameterName()/getParameter()</c> →
/// <see cref="ProcessInfoParameter.GetParameterName"/>/<see cref="ProcessInfoParameter.GetParameter"/>.</item>
/// <item><c>MLanguage.isActive()/isSystemLanguage()</c> (the generated boolean helpers of the Java model) are the
/// <see cref="string"/> column values in the port, so they are compared to <c>"Y"</c>; <c>setIsSystemLanguage(false)</c> writes
/// <c>"N"</c>; <c>maintain(boolean)</c>/<c>saveEx()</c> → <see cref="MLanguage.Maintain(bool)"/>/
/// <see cref="PO.SaveEx()"/>; <c>isBaseLanguage()</c> → <see cref="Language.IsBaseLanguage"/>, since the ported
/// <see cref="MLanguage"/> does not declare the helper.</item>
/// <item><c>throws Exception</c> → the ported <see cref="DoIt"/> returns the message and the two Java failures are thrown as
/// <see cref="Exception"/> with the same texts (the process framework reports them exactly like Java's).</item>
/// <item>The Java class declares no <c>serialVersionUID</c> (a <c>SvrProcess</c>), so none is ported.</item>
/// </list>
/// </remarks>
public class LanguageMaintenance : SvrProcess
{
    /// <summary>Maintenance mode: add (Java <c>MAINTENANCEMODE_Add</c>).</summary>
    public const string MAINTENANCEMODE_Add = "A";

    /// <summary>Maintenance mode: delete (Java <c>MAINTENANCEMODE_Delete</c>).</summary>
    public const string MAINTENANCEMODE_Delete = "D";

    /// <summary>Maintenance mode: re-create (Java <c>MAINTENANCEMODE_ReCreate</c>).</summary>
    public const string MAINTENANCEMODE_ReCreate = "R";

    /// <summary>The language id (Java <c>p_AD_Language_ID</c>).</summary>
    private int p_AD_Language_ID;

    /// <summary>The maintenance mode (Java <c>p_MaintenanceMode</c>).</summary>
    private string? p_MaintenanceMode;

    /// <summary>The language (Java <c>m_language</c>).</summary>
    private MLanguage? m_language;

    /// <summary>
    /// Prepare — reads the <c>MaintenanceMode</c> parameter and the language from the record id (Java <c>prepare</c>).
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        foreach (var parameter in para)
        {
            var name = parameter.GetParameterName();
            if (parameter.GetParameter() is null)
            {
                //	Nothing to do (Java's empty statement).
            }
            else if (name == "MaintenanceMode")
            {
                p_MaintenanceMode = parameter.GetParameter() as string;
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_AD_Language_ID = GetRecord_ID();
    }

    /// <summary>
    /// Performs the process (Java <c>doIt</c>).
    /// </summary>
    /// <returns>the message, with the deleted and inserted row counts.</returns>
    /// <exception cref="Exception">when the language is the base language, or not an active system language.</exception>
    protected override string? DoIt()
    {
        m_language = new MLanguage(GetCtx(), p_AD_Language_ID, Get_TrxName());
        log.Info("Mode=" + p_MaintenanceMode + ", ID=" + p_AD_Language_ID
            + " - " + m_language);

        if (Language.IsBaseLanguage(m_language.AD_Language))
        {
            throw new Exception("Base Language has no Translations");
        }

        var deleteNo = 0;
        var insertNo = 0;

        //	Delete
        if (MAINTENANCEMODE_Delete.Equals(p_MaintenanceMode, StringComparison.Ordinal)
            || MAINTENANCEMODE_ReCreate.Equals(p_MaintenanceMode, StringComparison.Ordinal))
        {
            deleteNo = m_language.Maintain(false);
        }

        //	Add
        if (MAINTENANCEMODE_Add.Equals(p_MaintenanceMode, StringComparison.Ordinal)
            || MAINTENANCEMODE_ReCreate.Equals(p_MaintenanceMode, StringComparison.Ordinal))
        {
            if (string.Equals(m_language.IsActive, "Y", StringComparison.Ordinal)
                && string.Equals(m_language.IsSystemLanguage, "Y", StringComparison.Ordinal))
            {
                insertNo = m_language.Maintain(true);
            }
            else
            {
                throw new Exception("Language not active System Language");
            }
        }

        //	Delete
        if (MAINTENANCEMODE_Delete.Equals(p_MaintenanceMode, StringComparison.Ordinal))
        {
            if (string.Equals(m_language.IsSystemLanguage, "Y", StringComparison.Ordinal))
            {
                m_language.IsSystemLanguage = "N";
                m_language.SaveEx();
            }
        }

        return "@Deleted@=" + deleteNo + " - @Inserted@=" + insertNo;
    }
}

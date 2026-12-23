using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Support;
using Compiere.Util;

namespace Adempiere.Spin.Model;

/// <summary>
/// Callout Mail Template.
/// Line-for-line port of <c>org.spin.model.MRNoticeTemplate</c> (226 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Stage6</c>; the <c>Stage*</c> folders are excluded from
/// compilation, so this file is staged rather than built. Java package <c>org.spin.model</c> → C# namespace
/// <see cref="Adempiere.Spin.Model"/> (the namespace of the already-ported <c>MCBankMatcher</c> from the same Java
/// package, which also lives in <c>Stage6</c>).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>CCache</c>/<c>CLogger</c> are the ported
/// <see cref="Compiere.Util"/> types; <c>Query.setParameters/setOnlyActiveRecords/setOrderBy/first/list</c> →
/// <see cref="Query.SetParameters"/>/<see cref="Query.SetOnlyActiveRecords"/>/<see cref="Query.SetOrderBy"/>/
/// <see cref="Query.First{T}"/>/<see cref="Query.List{T}"/>, with the generic argument supplied explicitly because the
/// ported <c>Query</c> is generic only on the terminal call; <c>Util.isEmpty(x, true)</c> →
/// <c>global::Compiere.Util.Util.IsEmpty(x, true)</c> (fully qualified: the bare <c>Util</c> token is the namespace);
/// <c>Env.getAD_Client_ID</c> → <see cref="Env.GetAD_Client_ID(IDictionary{string,object?}?)"/>;
/// <c>get_ID()</c> → <see cref="PO.GetID"/>; <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="PO.GetCtx"/>/
/// <see cref="PO.Get_TrxName"/>; <c>getR_NoticeTemplate_ID()</c>/<c>getR_MailText_ID()</c> → the generated
/// <see cref="X_R_NoticeTemplate.R_NoticeTemplate_ID"/>/<see cref="X_R_MailText.R_MailText_ID"/> properties;
/// <c>MMailText.clear()</c> → <see cref="MMailText.Clear"/> (the class is ported in
/// <c>Compiere.Model.Support</c>).</para>
/// <para><b>Substituted members</b>:</para>
/// <list type="bullet">
/// <item><description><c>MRNoticeTemplateEvent.EVENTTYPE_AD_Reference_ID</c>: the generated C# row class emits only
/// the <c>COLUMNNAME_*</c> constants, not the Java reference-list constants, so the value used by the Java source
/// (<c>54119</c>) is redeclared privately with the identical Java value - the same substitution the ported
/// <c>MWorkflow</c> documents for its reference lists.</description></item>
/// <item><description><c>mailText.setName/setMailHeader/setMailText/setIsHtml(true)</c>: the generated setters are the
/// PO properties; the Java <c>boolean</c> <c>IsHtml</c> accessor maps to the Y/N string column (house rule), so
/// <c>true</c> becomes <c>"Y"</c>.</description></item>
/// <item><description><c>noticeEvent.setR_NoticeTemplate_ID/setEventType</c>: the generated properties are read-only
/// in the port (only the ID column would be a generated setter in Java), so the public
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> setter is used with the generated column-name constants (never
/// the cross-instance <c>Set_ValueNoCheck</c>).</description></item>
/// <item><description><c>translation.set_ValueOfColumn(...)</c> is already the public PO setter and maps one-to-one;
/// <c>translation.get_ValueAsString("AD_Language")</c> → <see cref="PO.Get_ValueAsString(string?)"/>.</description></item>
/// <item><description><c>reference.get_Translation(columnName, language)</c> → <see cref="PO.Get_Translation(string?,string?)"/>
/// inherited by the ported <see cref="MRefList"/>.</description></item>
/// <item><description>Java's <c>List.forEach(lambda)</c> stays <see cref="List{T}.ForEach(Action{T})"/> with the same
/// body; Java's <c>String.indexOf</c>/<c>substring</c> become ordinal
/// <see cref="string.IndexOf(string,StringComparison)"/> and a range indexer.</description></item>
/// </list>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization); <c>throws</c> declarations have no C#
/// counterpart except the virtual <see cref="PO.AfterSave(bool,bool)"/> signature.</para>
/// </remarks>
public class MRNoticeTemplate : X_R_NoticeTemplate
{
    /// <summary>Loads a notice template by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="requestTemplateId">Notice template id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MRNoticeTemplate(IDictionary<string, object?> ctx, int requestTemplateId, string? trxName = null)
        : base(ctx, requestTemplateId, trxName)
    {
    }

    /// <summary>Creates a notice template from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MRNoticeTemplate(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Java reference-list constant <c>X_R_NoticeTemplateEvent.EVENTTYPE_AD_Reference_ID</c> (54119); the generated C#
    /// row class emits no reference-list constants, so it is redeclared here with the Java value.
    /// </summary>
    private const int EVENTTYPE_AD_Reference_ID = 54119;

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MRNoticeTemplate> cache = new(Table_Name, 100);

    /// <summary>Cache by Value.</summary>
    private static readonly CCache<string, MRNoticeTemplate> cacheValue = new(Table_Name + "_Value", 100);

    /// <summary>Cache for Mail Text.</summary>
    private static readonly CCache<string, MMailText> cacheMailTextValue = new(I_R_MailText.Table_Name + "_Template", 100);

    /// <summary>
    /// Get Template by ID.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="requestTemplateId">Notice template id.</param>
    /// <returns>The template, or <see langword="null"/>.</returns>
    public static MRNoticeTemplate? GetById(IDictionary<string, object?> ctx, int requestTemplateId)
    {
        if (requestTemplateId <= 0)
        {
            return null;
        }

        //
        var requestTemplate = cache.Get(requestTemplateId);
        if (requestTemplate is not null)
        {
            return requestTemplate;
        }

        //
        requestTemplate = new MRNoticeTemplate(ctx, requestTemplateId, null);
        if (requestTemplate.GetID() == requestTemplateId)
        {
            cache.Put(requestTemplateId, requestTemplate);
        }
        else
        {
            requestTemplate = null;
        }

        return requestTemplate;
    }

    /// <summary>
    /// Get Concept by Value.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="templateType">Template type.</param>
    /// <returns>The template, or <see langword="null"/>.</returns>
    public static MRNoticeTemplate? GetByType(IDictionary<string, object?> ctx, string? templateType)
    {
        if (global::Compiere.Util.Util.IsEmpty(templateType, true))
        {
            return null;
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "#" + templateType;
        var requestTemplate = cacheValue.Get(key);
        if (requestTemplate is not null)
        {
            return requestTemplate;
        }

        const string whereClause = COLUMNNAME_TemplateType + "=? AND AD_Client_ID IN (?,?)";
        requestTemplate = new Query(ctx, Table_Name, whereClause, null)
            .SetParameters(templateType, 0, clientId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("AD_Client_ID DESC")
            .First<MRNoticeTemplate>();
        if (requestTemplate is not null)
        {
            cacheValue.Put(key, requestTemplate);
            cache.Put(requestTemplate.GetID(), requestTemplate);
        }

        return requestTemplate;
    }

    /// <summary>
    /// Get Mail Template from: (Client + Template Type + Event Type).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="templateType">Template type.</param>
    /// <param name="eventType">Event type.</param>
    /// <returns>The mail text, or <see langword="null"/>.</returns>
    public static MMailText? GetMailTemplate(IDictionary<string, object?> ctx, string? templateType,
        string? eventType)
    {
        if (global::Compiere.Util.Util.IsEmpty(templateType, true)
            || global::Compiere.Util.Util.IsEmpty(eventType, true))
        {
            return null;
        }

        var clientId = Env.GetAD_Client_ID(ctx);
        var key = clientId + "|" + templateType + "|" + eventType;
        var mailTemplate = cacheMailTextValue.Get(key);
        if (mailTemplate is not null)
        {
            mailTemplate.Clear();
            return mailTemplate;
        }

        var whereClause = COLUMNNAME_AD_Client_ID + " IN(?,?) "
            + "AND EXISTS(SELECT 1 FROM R_NoticeTemplate rt "
            + "INNER JOIN R_NoticeTemplateEvent rte ON(rte.R_NoticeTemplate_ID = rt.R_NoticeTemplate_ID) "
            + "WHERE rte.R_MailText_ID = R_MailText.R_MailText_ID "
            + "AND rte.EventType = ? "
            + "AND rt.TemplateType = ? "
            + "AND rt.IsActive = 'Y')";
        mailTemplate = new Query(ctx, I_R_MailText.Table_Name, whereClause, null)
            .SetParameters(0, clientId, eventType, templateType)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("AD_Client_ID DESC")
            .First<MMailText>();
        if (mailTemplate is not null)
        {
            cacheMailTextValue.Put(key, mailTemplate);
        }

        //	Mail Template
        return mailTemplate;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord)
        {
            new Query(GetCtx(), I_AD_Ref_List.Table_Name, I_AD_Ref_List.COLUMNNAME_AD_Reference_ID + " = ?",
                    Get_TrxName())
                .SetParameters(EVENTTYPE_AD_Reference_ID)
                .SetOnlyActiveRecords(true)
                .SetOrderBy(I_AD_Ref_List.COLUMNNAME_Value)
                .List<MRefList>()
                .ForEach(reference =>
                {
                    var mailText = new MMailText(GetCtx(), 0, Get_TrxName());
                    mailText.Name = reference.Name;
                    var referenceName = reference.Name ?? "";
                    var index = referenceName.IndexOf(":", StringComparison.Ordinal);
                    if (index > 0
                        && index < referenceName.Length)
                    {
                        mailText.MailHeader = "@DocumentNo@ - @Subject@ " + referenceName[(index + 1)..];
                    }

                    mailText.MailText = reference.Description;
                    mailText.IsHtml = "Y";
                    mailText.SaveEx();
                    //	Update Translation
                    UpdateTranslations(mailText.R_MailText_ID, reference);
                    //	Create Template for Event
                    var noticeEvent = new MRNoticeTemplateEvent(GetCtx(), 0, Get_TrxName());
                    noticeEvent.Set_ValueOfColumn(X_R_NoticeTemplateEvent.COLUMNNAME_R_NoticeTemplate_ID,
                        R_NoticeTemplate_ID);
                    noticeEvent.Set_ValueOfColumn(X_R_NoticeTemplateEvent.COLUMNNAME_EventType, reference.Value);
                    noticeEvent.R_MailText_ID = mailText.R_MailText_ID;
                    noticeEvent.SaveEx();
                });
        }

        //	
        return true;
    }

    /// <summary>
    /// Update Mail translation.
    /// </summary>
    /// <param name="mailTextId">Mail text id.</param>
    /// <param name="reference">Reference list entry.</param>
    private void UpdateTranslations(int mailTextId, MRefList reference)
    {
        var tableName = I_R_MailText.Table_Name + "_Trl";
        //
        List<PO> translationList = new Query(GetCtx(), tableName,
                I_R_MailText.COLUMNNAME_R_MailText_ID + " = ?", Get_TrxName())
            .SetParameters(mailTextId)
            .List<PO>();

        if (translationList is null
            || translationList.Count == 0)
        {
            return;
        }

        //	Set Values
        foreach (var translation in translationList)
        {
            var language = translation.Get_ValueAsString("AD_Language");
            var name = reference.Get_Translation(I_R_MailText.COLUMNNAME_Name, language);
            var description = reference.Get_Translation(I_AD_Ref_List.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(name)
                || global::Compiere.Util.Util.IsEmpty(description))
            {
                continue;
            }

            translation.Set_ValueOfColumn(I_R_MailText.COLUMNNAME_Name, name);
            var index = name!.IndexOf(":", StringComparison.Ordinal);
            if (index > 0
                && index < name.Length)
            {
                translation.Set_ValueOfColumn(I_R_MailText.COLUMNNAME_MailHeader,
                    "@DocumentNo@ - @Subject@ " + name[(index + 1)..]);
            }

            translation.Set_ValueOfColumn(I_R_MailText.COLUMNNAME_MailText, description);
            translation.SaveEx();
        }
    }   //	updateTranslations
}

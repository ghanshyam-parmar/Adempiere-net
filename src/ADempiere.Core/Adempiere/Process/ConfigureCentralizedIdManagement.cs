using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Configure Centralized ID Management.
/// Line-for-line port of <c>org.adempiere.process.ConfigureCentralizedIdManagement</c> (95 Java lines); Java package
/// <c>org.adempiere.process</c> → C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Stage5</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Stage5\**\*.cs</c> from compilation, so this file is staged rather than built. Its generated
/// base class <see cref="ConfigureCentralizedIdManagementAbstract"/> is staged in the same folder (the Java class
/// extends it; no other port declares it).</para>
/// <para>Line-for-line port: same five <c>DICTIONARY_ID_*</c> name constants, the same <c>prepare()</c> pass-through,
/// the same five <c>MSysConfig</c> reads/writes and the same "Changed ..." log lines, in the same order (including the
/// Java quirk that the <c>webSite</c> row is saved <i>before</i> its <c>is_ValueChanged</c> test).</para>
/// <para><b>Absent class - <c>org.compiere.model.MSysConfig</c> (instance side)</b>: the port's
/// <see cref="MSysConfig"/> is a static configuration cache only. Its type remarks state that Java's instance side
/// (the class extends the generated <c>X_AD_SysConfig</c>) "is not ported yet". The Java calls in this class are the
/// instance API - <c>MSysConfig.get(ctx, name, trxName)</c>, <c>setValue</c>, <c>saveEx</c>,
/// <c>is_ValueChanged</c>, <c>get_ValueOld</c> - so they are expressed with the generated
/// <see cref="X_AD_SysConfig"/> row of the same table plus a <see cref="Query"/> that reproduces
/// <c>MSysConfig.get</c> exactly (same <c>Name=?</c> where-clause, same <c>setClient_ID()</c> client filter, same
/// <c>first()</c>). Nothing is invented: the helper loads the row the Java factory loads.</para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>MSysConfig</c> instance → <see cref="X_AD_SysConfig"/>;
/// <c>MSysConfig.COLUMNNAME_Value</c> → <see cref="X_AD_SysConfig.COLUMNNAME_Value"/> (the ported static
/// <see cref="MSysConfig"/> only carries <c>COLUMNNAME_Name</c>); <c>setValue(String)</c> →
/// <see cref="X_AD_SysConfig.Value"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>Trx.run(trxName -&gt; ...)</c> → <see cref="Trx.Run(Action{string})"/>; the lambda body is unchanged and
/// still runs in its own transaction, as in Java.</item>
/// <item><c>addLog(String)</c> → <see cref="SvrProcess.AddLog(string?)"/>; Java's non-static mutable
/// <c>private String</c> fields are constant strings that the Java class never mutates, so they become
/// <c>private const string</c>.</item>
/// <item>Java's <c>String</c> concatenation prints <c>"null"</c> for a null operand while C# prints nothing; the
/// <c>get_ValueOld</c> operands are nullable, so a row whose old <c>Value</c> is null logs slightly differently (the
/// saved value is identical).</item>
/// <item><c>get(ctx, name, trxName)</c> can return <see langword="null"/> in Java, and the Java code immediately
/// dereferences the result (a missing row throws <c>NullPointerException</c>); the helper keeps that behaviour with
/// the null-forgiving operator, so a missing row fails at the same statement.</item>
/// </list>
/// </remarks>
public class ConfigureCentralizedIdManagement : ConfigureCentralizedIdManagementAbstract
{
    // System Confurator
    private const string DICTIONARY_ID_WEBSITE = "DICTIONARY_ID_WEBSITE";
    private const string DICTIONARY_ID_USER = "DICTIONARY_ID_USER";
    private const string DICTIONARY_ID_PASSWORD = "DICTIONARY_ID_PASSWORD";
    private const string DICTIONARY_ID_COMMENTS = "DICTIONARY_ID_COMMENTS";
    private const string DICTIONARY_ID_USE_CENTRALIZED_ID = "DICTIONARY_ID_USE_CENTRALIZED_ID";

    /// <inheritdoc cref="ConfigureCentralizedIdManagementAbstract.Prepare"/>
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        Trx.Run((string transactionName) =>
        {
            // set web site
            X_AD_SysConfig webSite = Get(GetCtx(), DICTIONARY_ID_WEBSITE, transactionName);
            webSite.Value = GetDictionaryWebsite();
            webSite.SaveEx();
            if (webSite.Is_ValueChanged(X_AD_SysConfig.COLUMNNAME_Value))
            {
                AddLog("Changed Website " + webSite.Get_ValueOld(X_AD_SysConfig.COLUMNNAME_Value) + " to "
                       + GetDictionaryWebsite());
            }

            // set user
            X_AD_SysConfig user = Get(GetCtx(), DICTIONARY_ID_USER, transactionName);
            user.Value = GetDictionaryUser();
            if (user.Is_ValueChanged(X_AD_SysConfig.COLUMNNAME_Value))
            {
                AddLog("Changed uuser " + user.Get_ValueOld(X_AD_SysConfig.COLUMNNAME_Value) + " to "
                       + GetDictionaryUser());
            }

            user.SaveEx();

            // set password
            X_AD_SysConfig password = Get(GetCtx(), DICTIONARY_ID_PASSWORD, transactionName);
            password.Value = GetDictionaryPassword();
            if (password.Is_ValueChanged(X_AD_SysConfig.COLUMNNAME_Value))
            {
                AddLog("Changed password " + password.Get_ValueOld(X_AD_SysConfig.COLUMNNAME_Value) + " to "
                       + GetDictionaryPassword());
            }

            password.SaveEx();

            // migration script comments
            X_AD_SysConfig comments = Get(GetCtx(), DICTIONARY_ID_COMMENTS, transactionName);
            comments.Value = GetDictionaryComments();
            if (comments.Is_ValueChanged(X_AD_SysConfig.COLUMNNAME_Value))
            {
                AddLog("Changed comments " + comments.Get_ValueOld(X_AD_SysConfig.COLUMNNAME_Value) + " to "
                       + GetDictionaryComments());
            }

            comments.SaveEx();

            // use centralized id
            X_AD_SysConfig useCentralized = Get(GetCtx(), DICTIONARY_ID_USE_CENTRALIZED_ID, transactionName);
            string isUseCentralized = IsDictionaryUseCentralizedID() ? "Y" : "N";
            useCentralized.Value = isUseCentralized;
            if (useCentralized.Is_ValueChanged(X_AD_SysConfig.COLUMNNAME_Value))
            {
                AddLog("Changed use centralized " + useCentralized.Get_ValueOld(X_AD_SysConfig.COLUMNNAME_Value)
                       + " to " + isUseCentralized);
            }

            useCentralized.SaveEx();
        });

        return "";
    }

    /// <summary>
    /// Gets the <c>AD_SysConfig</c> row of a name.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="name">Configuration name.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The configuration row. A name that is not configured yields <see langword="null"/>, which the caller
    /// dereferences exactly like Java (a <see cref="NullReferenceException"/> where Java throws
    /// <c>NullPointerException</c>).</returns>
    /// <remarks>
    /// Replacement for the absent instance factory <c>org.compiere.model.MSysConfig.get(ctx, name, trxName)</c>: the
    /// same <c>Name=?</c> query, the same client filter and the same <c>first()</c> result, expressed over the
    /// generated <see cref="X_AD_SysConfig"/> row. The Java log line "Changed uuser " (double "u") is reproduced
    /// byte-for-byte.
    /// </remarks>
    private static X_AD_SysConfig Get(IDictionary<string, object?> ctx, string name, string? trxName)
        => new Query(ctx, X_AD_SysConfig.Table_Name, X_AD_SysConfig.COLUMNNAME_Name + "=?", trxName)
            .SetClient_ID()
            .SetParameters(name)
            .First<X_AD_SysConfig>()!;
}

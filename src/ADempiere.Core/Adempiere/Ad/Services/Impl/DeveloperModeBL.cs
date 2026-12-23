using System.Diagnostics;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Ad.Services.Impl;

/// <summary>
/// Developer Mode business logic (creates the AD_Message / AD_Element rows a developer references from user mode).
/// Line-for-line port of <c>org.adempiere.ad.services.impl.DeveloperModeBL</c> (304 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Type substitutions (house rules): <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.
/// </para>
/// <para><b>Absent dependencies (documented gaps):</b></para>
/// <list type="bullet">
/// <item><description><c>org.adempiere.ad.services.IDeveloperModeBL</c> is not ported, so this class does not implement it
/// and Java's four <c>@Override</c> markers have no counterpart. The interface only declares the four public methods and
/// the nested <c>ContextRunnable</c>; those members are ported here unchanged. Java's
/// <c>IDeveloperModeBL extends ISingletonService</c>, and that marker <em>is</em> ported, so the class implements
/// <see cref="ISingletonService"/> directly; when <c>IDeveloperModeBL</c> lands the declaration becomes
/// <c>: IDeveloperModeBL</c> without other changes.</description></item>
/// <item><description>Java's nested interface <c>IDeveloperModeBL.ContextRunnable</c> (a single-method interface) becomes
/// the nested delegate <see cref="ContextRunnable"/>: it is the same SAM contract, and a delegate is the C# construct
/// that a lambda can bind to (the one caller builds the runnable as an anonymous inner class in Java and as a lambda
/// here).</description></item>
/// <item><description><c>X_AD_Message.MSGTYPE_Information</c> is a reference-list constant of Java's generated
/// <c>X_AD_Message</c>; the C# generator does not emit those constants, so the value <c>"I"</c> is declared here with the
/// Java name (same approach as <c>MMeasureCalc</c>).</description></item>
/// <item><description><c>Env.setContext(ctx, key, value)</c> has no ported counterpart (the ported <see cref="Env"/> is a
/// read-only context accessor), so the four context values are plain dictionary assignments — the substitution already
/// used by <c>PackOut</c> and <c>MRelationType</c>.</description></item>
/// <item><description><c>CacheMgt.get().reset(MMessage.Table_Name)</c> (reset one table's cache) is not exposed by the
/// ported <see cref="CacheMgt"/>; it only resets the whole registered cache layer, which is what is called here. The
/// effect Java relies on — the AD_Message cache being cleared so <c>Msg</c> re-reads the row — is preserved (superset:
/// every cache is cleared).</description></item>
/// <item><description>Java's <c>new Properties(ctx)</c> builds a properties table whose <em>defaults</em> are the parent
/// context; the port's context is a dictionary, so the parent entries are copied into the system context (a snapshot
/// rather than a live fallback chain). The parent context object itself is stored under
/// <see cref="CTX_ParentContext"/>, exactly as Java stores it with <c>put</c>.</description></item>
/// <item><description><c>Thread.currentThread().getStackTrace()</c> → <see cref="StackTrace"/> /
/// <see cref="StackFrame.GetMethod"/> and <c>StackTraceElement.getClassName()</c> →
/// <c>MethodBase.DeclaringType.FullName</c>. Java skips the JDK frames (<c>java.lang.*</c>, <c>sun.*</c>); the CLR
/// equivalents skipped here are <c>System.*</c> and <c>Microsoft.*</c>. Java's <c>getClass().getName()</c> frame filter
/// becomes the <see cref="Type.FullName"/> prefix of this class. Note the mechanical port cannot change the fact that
/// C# namespaces (<c>Compiere.Model</c>, …) never equal the dictionary <c>ModelPackage</c> values (which keep their Java
/// package names, <c>org.compiere.model</c>, …), so the package lookup falls through to the same
/// <c>#EntityType</c>/<c>"U"</c> fallback Java uses when no entity type matches.</description></item>
/// <item><description>Java's <c>final boolean[] retValue = new boolean[] { false }</c> holder exists only because an
/// anonymous inner class cannot assign a captured local; the lambda here assigns a plain local, so the one-element array
/// is not carried.</description></item>
/// </list>
/// <para>
/// The class keeps Java's member order, names and bodies: <c>isEnabled</c>, <c>createMessageOrElement</c>,
/// <c>createMessageOrElement0</c>, <c>checkInsertTrl</c>, <c>isValidColumnName</c>, <c>isValidMessageValue</c>,
/// <c>isJailedSysContext</c>, <c>createSysContext</c>, <c>getEntityType</c>, <c>executeAsSystem</c>,
/// <c>hasTranslation</c> — renamed to Pascal case. The Java fields become <see cref="Instance"/>,
/// <see cref="SYSCONFIG_DeveloperMode"/>, <see cref="CTX_SysContextMarker"/>, <see cref="CTX_ParentContext"/> and the
/// per-class logger.
/// </para>
/// <para>Omitted Java members: <c>serialVersionUID</c> does not exist (no Java serialization in the port).</para>
/// </remarks>
public class DeveloperModeBL : ISingletonService
{
    /// <summary>Singleton instance (Java <c>public static final DeveloperModeBL instance</c>).</summary>
    public static readonly DeveloperModeBL Instance = new();

    /// <summary>SysConfig key of the developer-mode switch (Java <c>SYSCONFIG_DeveloperMode</c>).</summary>
    public const string SYSCONFIG_DeveloperMode = "de.metas.adempiere.debug";

    /// <summary>
    /// Context key marking a jailed system context (Java <c>CTX_SysContextMarker</c>, built from
    /// <c>DeveloperModeBL.class.getName()</c> + <c>".SysContext"</c>).
    /// </summary>
    public static readonly string CTX_SysContextMarker = typeof(DeveloperModeBL).FullName + ".SysContext";

    /// <summary>
    /// Context key holding the parent context (Java <c>CTX_ParentContext</c>, built from
    /// <c>DeveloperModeBL.class.getName()</c> + <c>".ParentContext"</c>).
    /// </summary>
    public static readonly string CTX_ParentContext = typeof(DeveloperModeBL).FullName + ".ParentContext";

    /// <summary>Java <c>X_AD_Message.MSGTYPE_Information</c>.</summary>
    private const string MSGTYPE_Information = "I";

    /// <summary>Logger (Java <c>CLogger.getCLogger(getClass())</c>).</summary>
    private readonly CLogger logger = CLogger.GetCLogger(typeof(DeveloperModeBL));

    /// <summary>Standard constructor (Java's <c>protected DeveloperModeBL()</c>).</summary>
    protected DeveloperModeBL()
    {
        // Java calls super(); the base constructor is the implicit one.
    }

    /// <summary>
    /// Callback executed with a system context (Java's nested <c>IDeveloperModeBL.ContextRunnable</c>).
    /// </summary>
    /// <param name="sysCtx">The jailed system context.</param>
    public delegate void ContextRunnable(IDictionary<string, object?> sysCtx);

    /// <summary>Returns whether developer mode is enabled.</summary>
    /// <returns><see langword="true"/> if developer mode is enabled.</returns>
    public bool IsEnabled()
    {
        return MSysConfig.GetBooleanValue(SYSCONFIG_DeveloperMode, false);
    }

    /// <summary>
    /// Creates the AD_Message or AD_Element row for <paramref name="text"/> when it is missing and valid.
    /// </summary>
    /// <param name="adLanguage">The language the translation is checked in.</param>
    /// <param name="text">The message value / column name.</param>
    /// <param name="checkMessage">Try creating a message (if valid).</param>
    /// <param name="checkElement">Try creating an element (if valid).</param>
    /// <returns><see langword="true"/> if created or updated.</returns>
    public bool CreateMessageOrElement(string? adLanguage, string? text, bool checkMessage, bool checkElement)
    {
        var retValue = false;
        try
        {
            ExecuteAsSystem(sysCtx =>
                retValue = CreateMessageOrElement0(sysCtx, adLanguage, text, checkMessage, checkElement));
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, e.Message, e);
            return false;
        }

        return retValue;
    }

    /// <summary>
    /// Creates the AD_Message / AD_Element row in the given system context (Java <c>createMessageOrElement0</c>).
    /// </summary>
    /// <param name="ctx">The jailed system context.</param>
    /// <param name="adLanguage">The language the translation is checked in.</param>
    /// <param name="text">The message value / column name.</param>
    /// <param name="checkMessage">Try creating a message (if valid).</param>
    /// <param name="checkElement">Try creating an element (if valid).</param>
    /// <returns><see langword="true"/> if a row was created.</returns>
    private bool CreateMessageOrElement0(IDictionary<string, object?> ctx, string? adLanguage, string? text,
        bool checkMessage, bool checkElement)
    {
        string? trxName = null;

        var message = checkMessage ? MMessage.Get(ctx, text) : null;
        if (message is not null)
        {
            return CheckInsertTrl(message, adLanguage);
        }

        var element = checkElement ? M_Element.Get(ctx, text) : null;
        if (element is not null)
        {
            return CheckInsertTrl(element, adLanguage);
        }

        var createMessage = checkMessage && IsValidMessageValue(text);
        var createElement = checkElement && IsValidColumnName(text);

        if (!createElement && !createMessage)
        {
            return false;
        }

        if (createElement && createMessage)
        {
            // TODO: ask developer what to do
            createMessage = true;
            createElement = false;
        }

        if (createMessage)
        {
            var messageNew = new MMessage(ctx, 0, trxName);
            messageNew.Value = text;
            messageNew.MsgType = MSGTYPE_Information;
            messageNew.MsgText = text;
            messageNew.EntityType = GetEntityType(ctx);
            // The save will trigger a CCache reset for "AD_Message" which will clear the message from the Msg class.
            messageNew.SaveEx();
            logger.Log(LogLevel.Warning,
                "Created: " + messageNew + ", Value=" + messageNew.Value + ", EntityType=" + messageNew.EntityType,
                new Exception());
        }
        if (createElement)
        {
            var elementNew = new M_Element(ctx, 0, trxName);
            elementNew.ColumnName = text;
            elementNew.Name = text;
            elementNew.PrintName = text;
            elementNew.EntityType = GetEntityType(ctx);
            elementNew.SaveEx();
            // Java logs the local "element" here; it is always null at this point (a non-null element returns above),
            // so the Java message text is kept verbatim.
            logger.Log(LogLevel.Warning,
                "Created: " + element + ", ColumnName=" + elementNew.ColumnName
                + ", EntityType=" + elementNew.EntityType,
                new Exception());
        }
        return createMessage || createElement;
    }

    /// <summary>
    /// Checks and inserts the translation rows when they do not exist.
    /// </summary>
    /// <param name="po">The record to translate.</param>
    /// <param name="adLanguage">The language to check.</param>
    /// <returns><see langword="true"/> if the translations were inserted or are already available.</returns>
    private bool CheckInsertTrl(PO po, string? adLanguage)
    {
        if (HasTranslation(po, adLanguage))
        {
            return true;
        }

        var changed = po.InsertTranslations();
        if (changed)
        {
            // Trigger the org.compiere.util.Msg cache reset.
            CacheMgt.Get().Reset();
        }
        return changed;
    }

    /// <summary>Returns whether <paramref name="columnName"/> is a valid column name.</summary>
    /// <param name="columnName">The candidate column name.</param>
    /// <returns><see langword="true"/> if it contains none of the rejected characters.</returns>
    private bool IsValidColumnName(string? columnName)
    {
        return !Check.IsEmpty(columnName, true)
               && columnName!.IndexOf(' ') == -1
               && columnName!.IndexOf('.') == -1
               && columnName!.IndexOf('?') == -1
               && columnName!.IndexOf('{') == -1
               && columnName!.IndexOf('}') == -1;
    }

    /// <summary>Returns whether <paramref name="adMessage"/> is a valid message value.</summary>
    /// <param name="adMessage">The candidate message value.</param>
    /// <returns><see langword="true"/> if it contains no space.</returns>
    private bool IsValidMessageValue(string? adMessage)
    {
        return !Check.IsEmpty(adMessage, true)
               && adMessage!.IndexOf(' ') == -1;
    }

    /// <summary>
    /// Returns whether the given context is just a jailed sysadm context used to generate system entries from user mode.
    /// </summary>
    /// <param name="ctx">The context to test.</param>
    /// <returns><see langword="true"/> when the system-context marker is set to <c>"Y"</c>.</returns>
    public bool IsJailedSysContext(IDictionary<string, object?>? ctx)
    {
        return ctx is not null
               && ctx.TryGetValue(CTX_SysContextMarker, out var marker)
               && "Y".Equals(marker?.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Builds the jailed system context (Java <c>createSysContext</c>).</summary>
    /// <returns>The new system context.</returns>
    private IDictionary<string, object?> CreateSysContext()
    {
        var ctx = Env.GetCtx();

        // Java: new Properties(ctx) — a properties table whose defaults are the parent context. The port's context is a
        // dictionary, so the parent entries are copied (see the type remarks).
        var sysCtx = new Dictionary<string, object?>(ctx, StringComparer.Ordinal);
        sysCtx[CTX_SysContextMarker] = "Y";
        sysCtx[CTX_ParentContext] = ctx;
        // Java: Env.setContext(sysCtx, key, 0) — the ported Env has no setter, so the values are assigned directly.
        sysCtx["#AD_Client_ID"] = 0;
        sysCtx["#AD_Org_ID"] = 0;
        sysCtx["#AD_Role_ID"] = 0;
        sysCtx["#AD_User_ID"] = 0;

        return sysCtx;
    }

    /// <summary>
    /// Resolves the entity type of the calling package (Java <c>getEntityType</c>).
    /// </summary>
    /// <param name="ctx">The system context (used for the fallback).</param>
    /// <returns>The entity type, or the <c>#EntityType</c> context value, or <c>"U"</c>.</returns>
    private string? GetEntityType(IDictionary<string, object?> ctx)
    {
        var stackTrace = new StackTrace();
        var skipStackTraceElement = true;
        var ownClassName = GetType().FullName;
        foreach (var frame in stackTrace.GetFrames() ?? [])
        {
            var classnameFQ = frame.GetMethod()?.DeclaringType?.FullName;
            if (classnameFQ is null)
            {
                continue;
            }

            if (ownClassName is not null && classnameFQ.StartsWith(ownClassName, StringComparison.Ordinal))
            {
                skipStackTraceElement = false;
                continue;
            }
            if (skipStackTraceElement
                || classnameFQ.StartsWith("System.", StringComparison.Ordinal)
                || classnameFQ.StartsWith("Microsoft.", StringComparison.Ordinal))
            {
                continue;
            }

            var idx = classnameFQ.LastIndexOf('.');
            if (idx <= 0)
            {
                continue;
            }

            var packageName = classnameFQ.Substring(0, idx);

            //
            // Get EntityType by PackageName
            var entityTypes = MEntityType.GetEntityTypes(Env.GetCtx());
            MEntityType? entityType = null;
            foreach (var et in entityTypes)
            {
                var modelPackage = et.ModelPackage;
                if (Check.IsEmpty(modelPackage, true)
                    || "org.compiere.model".Equals(modelPackage)
                    || "org.adempiere.model".Equals(modelPackage))
                {
                    continue;
                }
                if (modelPackage!.EndsWith(".model", StringComparison.Ordinal))
                {
                    modelPackage = modelPackage.Substring(0, modelPackage.Length - ".model".Length);
                }
                if (packageName.Equals(modelPackage, StringComparison.Ordinal)
                    || packageName.StartsWith(modelPackage + ".", StringComparison.Ordinal))
                {
                    entityType = et;
                    break;
                }
            }

            if (entityType is not null)
            {
                return entityType.EntityType;
            }
        }

        var entityTypeValue = Env.GetContext(ctx, "#EntityType");
        if (Check.IsEmpty(entityTypeValue))
        {
            entityTypeValue = "U";
        }
        return entityTypeValue;
    }

    /// <summary>
    /// Executes the <paramref name="runnable"/> in a SysAdm context (Java <c>executeAsSystem</c>).
    /// </summary>
    /// <param name="runnable">The block to execute.</param>
    public void ExecuteAsSystem(ContextRunnable runnable)
    {
        var sysCtx = CreateSysContext();

        var logMigrationScriptsOld = Ini.GetProperty(Ini.P_LOGMIGRATIONSCRIPT);
        try
        {
            Ini.SetProperty(Ini.P_LOGMIGRATIONSCRIPT, true);

            runnable(sysCtx);
        }
        finally
        {
            Ini.SetProperty(Ini.P_LOGMIGRATIONSCRIPT, logMigrationScriptsOld);
        }
    }

    /// <summary>Returns whether the translation row for <paramref name="adLanguage"/> exists.</summary>
    /// <param name="po">The record to check.</param>
    /// <param name="adLanguage">The language to check.</param>
    /// <returns><see langword="true"/> when the base language is used or exactly one translation row exists.</returns>
    private bool HasTranslation(PO po, string? adLanguage)
    {
        if (Language.IsBaseLanguage(adLanguage))
        {
            return true;
        }

        string? trxName = null;
        var tableName = po.Get_TableName();
        var recordId = po.GetID();
        var sql = "SELECT COUNT(*) FROM " + tableName + "_Trl WHERE " + tableName + "_ID=? AND AD_Language=?";

        var count = DB.GetSQLValueEx(trxName, sql, recordId, adLanguage);
        return count == 1;
    }
}

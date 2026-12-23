using System.Reflection;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Model Validation Engine.
/// Port of <c>org.compiere.model.ModelValidationEngine</c> (797 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Public surface (Java method → C# method)</b>:
/// <c>get()</c> → <see cref="Get"/>,
/// <c>loginComplete(...)</c> → <see cref="LoginComplete"/>,
/// <c>addModelChange</c>/<c>removeModelChange</c>/<c>fireModelChange</c> → <see cref="AddModelChange"/>/
/// <see cref="RemoveModelChange"/>/<see cref="FireModelChange"/>,
/// <c>addDocValidate</c>/<c>removeDocValidate</c>/<c>fireDocValidate</c> → <see cref="AddDocValidate"/>/
/// <see cref="RemoveDocValidate"/>/<see cref="FireDocValidate"/>,
/// <c>addImportValidate</c>/<c>fireImportValidate</c> → <see cref="AddImportValidate"/>/
/// <see cref="FireImportValidate"/>,
/// <c>toString</c> → <see cref="ToString"/>,
/// <c>getInfoDetail</c> → <see cref="GetInfoDetail"/>,
/// <c>afterLoadPreferences</c> → <see cref="AfterLoadPreferences"/>,
/// <c>beforeSaveProperties</c> → <see cref="BeforeSaveProperties"/>.
/// The Java-private <c>initialize</c>, <c>loadValidatorClass</c>, <c>loadValidatorClasses</c>,
/// <c>existValidatorClass</c> and the private <c>fire*</c> overloads are private here as well.</para>
/// <para><b>Documented deviations / substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Class.forName(name)</c> + <c>newInstance()</c> → <see cref="Type.GetType(string, bool)"/> on the
/// name, then <c>typeof(ModelValidationEngine).Assembly.GetType(..., false)</c> (the convention already used by the
/// ported <c>GridTab.ProcessCallout</c>), then <see cref="Activator.CreateInstance(Type)"/> with a cast to
/// <see cref="Compiere.Util.ModelValidator"/>. A missing class or a class that is not a validator raises the same
/// exception the Java reflective failure does, and the message is collected in
/// <c>missingModelValidationMessage</c> exactly as in Java.</description></item>
/// <item><description><c>ModelValidator.tableEventValidators</c>/<c>documentEventValidators</c>: Java declares these as
/// <c>public static String[]</c>; a C# interface can only declare instance members, and the ported
/// <see cref="Compiere.Util.ModelValidator"/> exposes them as instance properties. The engine therefore declares the
/// same tables privately here, built from the Java values of the <c>EVENTMODELVALIDATOR_*</c> constants that the port
/// declares on the interface.</description></item>
/// <item><description><c>MSystem.get(ctx).isFailOnMissingModelValidator()</c> is replaced by reading the single
/// <c>AD_System</c> row through <see cref="Query"/> + the generated <see cref="X_AD_System"/> row (<c>MSystem</c> is not
/// ported). Java would throw an NPE when the row is missing; the port treats a missing row as "do not fail".</description></item>
/// <item><description><b>Facts validators are omitted</b>: <c>addFactsValidate</c>, <c>removeFactsValidate</c> and
/// <c>fireFactsValidate</c> require <c>org.compiere.model.FactsValidator</c>, which is not ported (only
/// <c>org.compiere.acct.Fact</c> and <c>MAcctSchema</c> exist). No listener type can be declared, so the three members
/// and their <c>factsValidateListeners</c> table are not ported.</description></item>
/// <item><description><b>JSR-223 script validators</b>: the login, table and document rule branches keep Java's rule
/// lookup and its type/event filtering, but the script itself cannot be evaluated — <c>MRule.getScriptEngine()</c> and
/// <c>MRule.setContext(ScriptEngine, …)</c> need <c>javax.script</c> and are documented gaps of the ported
/// <see cref="MRule"/>. Where Java evaluates the script and throws <see cref="AdempiereException"/> on an error result,
/// the port logs the non-executable rule and continues.</description></item>
/// <item><description><c>java.util.Hashtable</c> → <see cref="Dictionary{TKey,TValue}"/> with ordinal string keys;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>StringTokenizer</c> → <see cref="JavaStringTokenizer"/>;
/// <c>BigDecimal</c> → no use here; <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>.</description></item>
/// <item><description>Java's <c>Optional.ofNullable(...).ifPresent(stream)</c> blocks are ported as plain loops that keep
/// the same client/global filters and short-circuit returns. <c>e.getLocalizedMessage()</c> → <c>e.Message</c> (a .NET
/// message is never <see langword="null"/>, so Java's <c>e.toString()</c> fallback is unreachable).</description></item>
/// </list>
/// </remarks>
public class ModelValidationEngine
{
    /// <summary>The single instance.</summary>
    private static ModelValidationEngine? modelValidatorEngine;

    /// <summary>Guards <see cref="Get"/> (Java's <c>synchronized</c>).</summary>
    private static readonly object SingletonLock = new();

    /// <summary>Flag/message collecting the classes that could not be loaded (Java field of the same name).</summary>
    private static string? missingModelValidationMessage;

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ModelValidationEngine));

    /// <summary>
    /// Correlation between the <see cref="Compiere.Util.ModelValidator"/> change-type constants and the
    /// <c>AD_Table_ScriptValidator.EventModelValidator</c> codes (Java <c>ModelValidator.tableEventValidators</c>).
    /// </summary>
    private static readonly string[] TableEventValidators =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew, // TYPE_BEFORE_NEW = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange, // TYPE_BEFORE_CHANGE = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete, // TYPE_BEFORE_DELETE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew, // TYPE_AFTER_NEW = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange, // TYPE_AFTER_CHANGE = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete, // TYPE_AFTER_DELETE = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication, // TYPE_AFTER_NEW_REPLICATION = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication, // TYPE_AFTER_CHANGE_REPLICATION = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDeleteReplication, // TYPE_BEFORE_DELETE_REPLICATION = 9
    ];

    /// <summary>
    /// Correlation between the <see cref="Compiere.Util.ModelValidator"/> document-timing constants and the
    /// <c>AD_Table_ScriptValidator.EventModelValidator</c> codes (Java <c>ModelValidator.documentEventValidators</c>).
    /// Java's entry for <c>TIMING_PREPAREPOST = 17</c> is commented out there too, so the table ends at index 16.
    /// </summary>
    private static readonly string[] DocumentEventValidators =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare, // TIMING_BEFORE_PREPARE = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeVoid, // TIMING_BEFORE_VOID = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeClose, // TIMING_BEFORE_CLOSE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReactivate, // TIMING_BEFORE_REACTIVATE = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect, // TIMING_BEFORE_REVERSECORRECT = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual, // TIMING_BEFORE_REVERSEACCRUAL = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeComplete, // TIMING_BEFORE_COMPLETE = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPrepare, // TIMING_AFTER_PREPARE = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterComplete, // TIMING_AFTER_COMPLETE = 9
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterVoid, // TIMING_AFTER_VOID = 10
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterClose, // TIMING_AFTER_CLOSE = 11
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReactivate, // TIMING_AFTER_REACTIVATE = 12
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseCorrect, // TIMING_AFTER_REVERSECORRECT = 13
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseAccrual, // TIMING_AFTER_REVERSEACCRUAL = 14
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePost, // TIMING_BEFORE_POST = 15
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost, // TIMING_AFTER_POST = 16
    ];

    /// <summary>Verifies that a validator class has not been loaded yet (Java <c>validatorClasses</c>).</summary>
    private readonly List<string> validatorClasses = [];

    /// <summary>All validators, global and per client (Java <c>validators</c>).</summary>
    private readonly List<Compiere.Util.ModelValidator> validators = [];

    /// <summary>Model-change listeners by <c>tableName + ("*" | clientId)</c> (Java <c>modelChangeListeners</c>).</summary>
    private readonly Dictionary<string, List<Compiere.Util.ModelValidator>> modelChangeListeners =
        new(StringComparer.Ordinal);

    /// <summary>Document-validation listeners by key (Java <c>documentValidateListeners</c>).</summary>
    private readonly Dictionary<string, List<Compiere.Util.ModelValidator>> documentValidateListeners =
        new(StringComparer.Ordinal);

    /// <summary>Data-import listeners by <c>importTableName + "*"</c> (Java <c>importValidateListeners</c>).</summary>
    private readonly Dictionary<string, List<ImportValidator>> importValidateListeners =
        new(StringComparer.Ordinal);

    /// <summary>The client-independent validators (Java <c>globalValidators</c>).</summary>
    private readonly List<Compiere.Util.ModelValidator> globalValidators = [];

    /// <summary>
    /// The model validators of the dictionary that could not be loaded (port-only accessor for the diagnostics; Java keeps the same
    /// information in the private <c>missingModelValidationMessage</c> and only shows it in the log).
    /// </summary>
    /// <returns>the collected failures, or an empty string.</returns>
    public static string GetMissingModelValidationMessage() => missingModelValidationMessage ?? string.Empty;

    /// <summary>
    /// Gets the singleton (Java <c>public synchronized static ModelValidationEngine get()</c>).
    /// </summary>
    /// <returns>The engine.</returns>
    public static ModelValidationEngine Get()

    {
        lock (SingletonLock)
        {
            return modelValidatorEngine ??= new ModelValidationEngine();
        }
    }

    /// <summary>
    /// Constructor. Creates the model validators.
    /// </summary>
    /// <remarks>
    /// Logging to the database would initialise the engine again, so load failures are only collected in
    /// <see cref="missingModelValidationMessage"/> — as in Java.
    /// </remarks>
    private ModelValidationEngine()
    {
        // Load global validators.
        try
        {
            var entityTypes = new Query(Env.GetCtx(), I_AD_ModelValidator.Table_Name, null, null)
                .SetOnlyActiveRecords(true)
                .SetOrderBy(I_AD_ModelValidator.COLUMNNAME_SeqNo)
                .List<X_AD_ModelValidator>();
            foreach (var validator in entityTypes)
            {
                if (!global::Compiere.Util.Util.IsEmpty(validator.ModelValidationClass))
                {
                    LoadValidatorClass(
                        validator.AD_Client_ID == 0 ? null : MClient.Get(Env.GetCtx(), validator.AD_Client_ID),
                        validator.ModelValidationClass!);
                }
            }
        }
        catch (Exception e)
        {
            // logging to db will try to init ModelValidationEngine again!
            missingModelValidationMessage = missingModelValidationMessage + e + " global" + '\n';
        }

        // Go through all Clients and start Validators.
        var clientList = MClient.GetAll(Env.GetCtx());
        foreach (var client in clientList)
        {
            if (client.ModelValidationClasses is { Length: > 0 } classNames)
            {
                LoadValidatorClasses(client, classNames);
            }
        }
    }

    /// <summary>Loads the validators of one client, separated by <c>;</c>.</summary>
    /// <param name="client">Client.</param>
    /// <param name="classNames">Semicolon separated class names.</param>
    private void LoadValidatorClasses(MClient client, string classNames)
    {
        var st = new JavaStringTokenizer(classNames, ";", false);
        while (st.HasMoreTokens())
        {
            // Java re-reads and re-trims the token inside the try; NextToken never returns null.
            var className = st.NextToken();
            try
            {
                className = className.Trim();
                if (className.Length == 0)
                {
                    continue;
                }

                LoadValidatorClass(client, className);
            }
            catch (Exception e)
            {
                // logging to db will try to init ModelValidationEngine again!
                missingModelValidationMessage = missingModelValidationMessage + e + " on client " + client.Name + '\n';
            }
        }
    }

    /// <summary>Loads one validator class and initialises it.</summary>
    /// <param name="client">Client, or <see langword="null"/> for a global validator.</param>
    /// <param name="className">Class name.</param>
    private void LoadValidatorClass(MClient? client, string className)
    {
        if (ExistValidatorClass(className))
        {
            Log.Warning((client is not null ? "client " + client.Name : " global") + " already exists for class: "
                        + className);
            return;
        }

        try
        {
            // Java: Class<?> clazz = Class.forName(className)
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
                        ?? typeof(ModelValidationEngine).Assembly.GetType(className, throwOnError: false);
            if (clazz is null)
            {
                throw new InvalidOperationException("Class not found: " + className);
            }

            // Java: ModelValidator validator = (ModelValidator)clazz.newInstance()
            if (Activator.CreateInstance(clazz) is not Compiere.Util.ModelValidator validator)
            {
                throw new InvalidOperationException("Not a ModelValidator: " + className);
            }

            Initialize(validator, client);
        }
        catch (Exception e)
        {
            // logging to db will try to init ModelValidationEngine again!
            missingModelValidationMessage = missingModelValidationMessage + e
                + (client is not null ? " on client " + client.Name : " global") + '\n';
        }
    }

    /// <summary>Initialises and adds a validator.</summary>
    /// <param name="validator">Validator.</param>
    /// <param name="client">Client, or <see langword="null"/> for a global validator.</param>
    /// <remarks>
    /// The Java parameter type of <c>ModelValidator.initialize</c> is the engine itself; the ported
    /// <see cref="Compiere.Util.ModelValidator.Initialize"/> declares it as <see cref="object"/> because the engine was
    /// not in the tree when the interface was written, so <see langword="this"/> is passed unchanged.
    /// </remarks>
    private void Initialize(Compiere.Util.ModelValidator validator, MClient? client)
    {
        if (client is null)
        {
            globalValidators.Add(validator);
        }

        validators.Add(validator);
        validator.Initialize(this, client);
    }

    /// <summary>Verifies whether a validator class was already registered, registering it when it is new.</summary>
    /// <param name="validatorClass">Class name.</param>
    /// <returns><see langword="true"/> when the class already existed (an empty name always counts as existing).</returns>
    private bool ExistValidatorClass(string? validatorClass)
    {
        if (global::Compiere.Util.Util.IsEmpty(validatorClass))
        {
            return true;
        }

        var alreadyExist = validatorClasses.Contains(validatorClass!);
        if (!alreadyExist)
        {
            validatorClasses.Add(validatorClass!);
        }

        return alreadyExist;
    }

    /// <summary>
    /// Called when login is complete (Java <c>loginComplete(int clientId, int orgId, int roleId, int userId)</c>).
    /// </summary>
    /// <param name="clientId">Client.</param>
    /// <param name="orgId">Organization.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="userId">User.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    /// <exception cref="AdempiereException">A validator rejected the login.</exception>
    public string? LoginComplete(int clientId, int orgId, int roleId, int userId)
    {
        foreach (var modelValidator in validators)
        {
            if (modelValidator.GetAD_Client_ID() == clientId || globalValidators.Contains(modelValidator))
            {
                var error = modelValidator.Login(orgId, roleId, userId);
                if (!string.IsNullOrEmpty(error))
                {
                    throw new AdempiereException(error);
                }
            }
        }

        // now process the script model validator login
        foreach (var loginRule in MRule.GetModelValidatorLoginRules(Env.GetCtx()))
        {
            if (MRule.RULETYPE_JSR223ScriptingAPIs.Equals(loginRule.RuleType)
                && MRule.EVENTTYPE_ModelValidatorLoginEvent.Equals(loginRule.EventType))
            {
                // Documented gap: Java runs the login rule in its JSR-223 ScriptEngine (MRule.getScriptEngine /
                // MRule.setContext) and throws AdempiereException when the script returns an error. The scripting API
                // is a documented gap of the ported MRule, so the rule cannot be evaluated.
                Log.Warning("Login rule not executable in the port: " + loginRule);
            }
        }

        if (userId == 0 && roleId == 0)
        {
            // don't validate for user system on role system
        }
        else if (missingModelValidationMessage is not null)
        {
            // Java: MSystem system = MSystem.get(Env.getCtx());
            var system = new Query(Env.GetCtx(), X_AD_System.Table_Name, null, null)
                .SetOrderBy(X_AD_System.COLUMNNAME_AD_System_ID)
                .First<X_AD_System>();
            if (system?.IsFailOnMissingModelValidator == "Y")
            {
                return missingModelValidationMessage;
            }
        }

        return null;
    }

    /// <summary>Adds a model change listener (Java <c>addModelChange</c>).</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="listener">Listener.</param>
    public void AddModelChange(string? tableName, Compiere.Util.ModelValidator? listener)
    {
        if (tableName is null || listener is null)
        {
            return;
        }

        var propertyName = globalValidators.Contains(listener)
            ? tableName + "*"
            : tableName + listener.GetAD_Client_ID();
        if (!modelChangeListeners.TryGetValue(propertyName, out var modelValidators))
        {
            modelValidators = [];
            modelValidators.Add(listener);
            modelChangeListeners[propertyName] = modelValidators;
        }
        else
        {
            modelValidators.Add(listener);
        }
    }

    /// <summary>Removes a model change listener (Java <c>removeModelChange</c>).</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="listener">Listener.</param>
    public void RemoveModelChange(string? tableName, Compiere.Util.ModelValidator? listener)
    {
        if (tableName is null || listener is null)
        {
            return;
        }

        var propertyName = globalValidators.Contains(listener)
            ? tableName + "*"
            : tableName + listener.GetAD_Client_ID();
        if (!modelChangeListeners.TryGetValue(propertyName, out var modelValidators))
        {
            return;
        }

        modelValidators.Remove(listener);
        if (modelValidators.Count == 0)
        {
            modelChangeListeners.Remove(propertyName);
        }
    }

    /// <summary>
    /// Fires a model change: calls <c>modelChange</c> of the added validators (Java <c>fireModelChange</c>).
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="changeType"><c>TYPE_*</c> constant of <see cref="Compiere.Util.ModelValidator"/>.</param>
    /// <returns>Error message, or <see langword="null"/> for no veto.</returns>
    public string? FireModelChange(PO? po, int changeType)
    {
        if (po is null || modelChangeListeners.Count == 0)
        {
            return null;
        }

        var propertyName = po.Get_TableName() + "*";
        if (modelChangeListeners.TryGetValue(propertyName, out var modelValidators))
        {
            // ad_entitytype.modelvalidationclasses
            var error = FireModelChange(po, changeType, modelValidators);
            if (!string.IsNullOrEmpty(error))
            {
                return error;
            }
        }

        propertyName = po.Get_TableName() + po.GetAD_Client_ID();
        if (modelChangeListeners.TryGetValue(propertyName, out modelValidators))
        {
            // ad_client.modelvalidationclasses
            var error = FireModelChange(po, changeType, modelValidators);
            if (!string.IsNullOrEmpty(error))
            {
                return error;
            }
        }

        // now process the script model validator for this event
        var tableScriptValidators = MTableScriptValidator.GetModelValidatorRules(
            po.GetCtx(), po.Get_Table_ID(), TableEventValidators[changeType]);
        foreach (var tableScriptValidator in tableScriptValidators)
        {
            var rule = MRule.Get(po.GetCtx(), tableScriptValidator.AD_Rule_ID);
            // currently just JSR 223 supported
            if (rule is not null
                && rule.IsActive == "Y"
                && MRule.RULETYPE_JSR223ScriptingAPIs.Equals(rule.RuleType)
                && MRule.EVENTTYPE_ModelValidatorTableEvent.Equals(rule.EventType))
            {
                // Documented gap: Java evaluates the rule with the JSR-223 ScriptEngine and throws AdempiereException
                // when it returns an error; see the type remarks.
                Log.Warning("Table script validator not executable in the port: " + rule
                            + ", event=" + TableEventValidators[changeType]);
            }
        }

        return null;
    }

    /// <summary>Fires the model change for one listener list, applying Java's client/global filter.</summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="changeType">Change type.</param>
    /// <param name="modelValidators">Listeners.</param>
    /// <returns>Always <see langword="null"/>; errors are thrown.</returns>
    /// <exception cref="AdempiereException">A validator vetoed the change.</exception>
    private string? FireModelChange(PO po, int changeType, List<Compiere.Util.ModelValidator> modelValidators)
    {
        foreach (var modelValidator in modelValidators)
        {
            if (modelValidator.GetAD_Client_ID() != po.GetAD_Client_ID()
                && !globalValidators.Contains(modelValidator))
            {
                continue;
            }

            try
            {
                var error = modelValidator.ModelChange(po, changeType);
                if (!string.IsNullOrEmpty(error))
                {
                    if (CLogMgt.IsEnabled(LogLevel.Fine))
                    {
                        Log.Log(LogLevel.Fine,
                            "po=" + po + " validator=" + modelValidator + " changeType=" + changeType);
                    }

                    throw new AdempiereException(error);
                }
            }
            catch (Exception e)
            {
                // log the exception
                Log.Log(LogLevel.Severe, e.Message, e);
                // Java: String error = e.getLocalizedMessage(); if (error == null) error = e.toString();
                // a .NET message is never null, so the fallback cannot trigger.
                throw new AdempiereException(e.Message);
            }
        }

        return null;
    }

    /// <summary>Adds a document validation listener (Java <c>addDocValidate</c>).</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="listener">Listener.</param>
    public void AddDocValidate(string? tableName, Compiere.Util.ModelValidator? listener)
    {
        if (tableName is null || listener is null)
        {
            return;
        }

        var propertyName = globalValidators.Contains(listener)
            ? tableName + "*"
            : tableName + listener.GetAD_Client_ID();
        if (!documentValidateListeners.TryGetValue(propertyName, out var modelValidators))
        {
            modelValidators = [];
            modelValidators.Add(listener);
            documentValidateListeners[propertyName] = modelValidators;
        }
        else if (!modelValidators.Contains(listener))
        {
            modelValidators.Add(listener);
        }
    }

    /// <summary>Removes a document validation listener (Java <c>removeDocValidate</c>).</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="listener">Listener.</param>
    public void RemoveDocValidate(string? tableName, Compiere.Util.ModelValidator? listener)
    {
        if (tableName is null || listener is null)
        {
            return;
        }

        var propertyName = globalValidators.Contains(listener)
            ? tableName + "*"
            : tableName + listener.GetAD_Client_ID();
        if (!documentValidateListeners.TryGetValue(propertyName, out var modelValidators))
        {
            return;
        }

        modelValidators.Remove(listener);
        if (modelValidators.Count == 0)
        {
            documentValidateListeners.Remove(propertyName);
        }
    }

    /// <summary>
    /// Fires the document validation: calls <c>docValidate</c> of the added validators
    /// (Java <c>fireDocValidate</c>).
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="docTiming"><c>TIMING_*</c> constant of <see cref="Compiere.Util.ModelValidator"/>.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    public string? FireDocValidate(PO? po, int docTiming)
    {
        if (po is null || documentValidateListeners.Count == 0)
        {
            return null;
        }

        var propertyName = po.Get_TableName() + "*";
        if (documentValidateListeners.TryGetValue(propertyName, out var modelValidators))
        {
            // ad_entitytype.modelvalidationclasses
            var error = FireDocValidate(po, docTiming, modelValidators);
            if (!string.IsNullOrEmpty(error))
            {
                return error;
            }
        }

        propertyName = po.Get_TableName() + po.GetAD_Client_ID();
        if (documentValidateListeners.TryGetValue(propertyName, out modelValidators))
        {
            // ad_client.modelvalidationclasses
            var error = FireDocValidate(po, docTiming, modelValidators);
            if (!string.IsNullOrEmpty(error))
            {
                return error;
            }
        }

        // now process the script model validator for this event
        var tableScriptValidators = MTableScriptValidator.GetModelValidatorRules(
            po.GetCtx(), po.Get_Table_ID(), DocumentEventValidators[docTiming]);
        foreach (var tableScriptValidator in tableScriptValidators)
        {
            var rule = MRule.Get(po.GetCtx(), tableScriptValidator.AD_Rule_ID);
            // currently just JSR 223 supported
            if (rule is not null
                && rule.IsActive == "Y"
                && MRule.RULETYPE_JSR223ScriptingAPIs.Equals(rule.RuleType)
                && MRule.EVENTTYPE_ModelValidatorDocumentEvent.Equals(rule.EventType))
            {
                // Documented gap: see the type remarks (javax.script is not ported).
                Log.Warning("Document script validator not executable in the port: " + rule
                            + ", event=" + DocumentEventValidators[docTiming]);
            }
        }

        return null;
    }

    /// <summary>Fires the document validation for one listener list, applying Java's client/global filter.</summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="docTiming">Document timing.</param>
    /// <param name="modelValidators">Listeners.</param>
    /// <returns>Always <see langword="null"/>; errors are thrown.</returns>
    /// <exception cref="AdempiereException">A validator vetoed the document action.</exception>
    private string? FireDocValidate(PO po, int docTiming, List<Compiere.Util.ModelValidator> modelValidators)
    {
        foreach (var modelValidator in modelValidators)
        {
            if (modelValidator.GetAD_Client_ID() != po.GetAD_Client_ID()
                && !globalValidators.Contains(modelValidator))
            {
                continue;
            }

            try
            {
                var error = modelValidator.DocValidate(po, docTiming);
                if (!string.IsNullOrEmpty(error))
                {
                    if (CLogMgt.IsEnabled(LogLevel.Fine))
                    {
                        Log.Log(LogLevel.Fine,
                            "po=" + po + " validator=" + modelValidator + " timing=" + docTiming);
                    }

                    throw new AdempiereException(error);
                }
            }
            catch (Exception e)
            {
                // log the stack trace
                Log.Log(LogLevel.Severe, e.Message, e);
                // Exceptions are errors and should stop the document processing - teo_sarca [ 1679692 ]
                // Java: String error = e.getLocalizedMessage(); if (error == null) error = e.toString();
                throw new AdempiereException(e.Message);
            }
        }

        return null;
    }

    /// <summary>Adds a data-import validation listener (Java <c>addImportValidate</c>).</summary>
    /// <param name="importTableName">Import table name.</param>
    /// <param name="listener">Listener.</param>
    public void AddImportValidate(string importTableName, ImportValidator listener)
    {
        var propertyName = importTableName + "*";
        if (!importValidateListeners.TryGetValue(propertyName, out var importValidators))
        {
            importValidators = [];
            importValidators.Add(listener);
            importValidateListeners[propertyName] = importValidators;
        }
        else
        {
            importValidators.Add(listener);
        }
    }

    /// <summary>
    /// Fires the data-import validation: calls
    /// <see cref="ImportValidator.Validate"/> of the registered validators (Java <c>fireImportValidate</c>).
    /// </summary>
    /// <param name="process">Import process.</param>
    /// <param name="importModel">Import record (e.g. <c>X_I_BPartner</c>).</param>
    /// <param name="targetModel">Target model (e.g. <c>MBPartner</c>).</param>
    /// <param name="timing"><c>TIMING_*</c> constants of <see cref="ImportValidator"/>.</param>
    public void FireImportValidate(ImportProcess process, PO? importModel, PO? targetModel, int timing)
    {
        // Java: process.getImportTableName() + "*"; a null table name cannot occur for a real import process.
        var propertyName = (process.GetImportTableName() ?? "") + "*";
        if (!importValidateListeners.TryGetValue(propertyName, out var importValidators))
        {
            return;
        }

        foreach (var importValidator in importValidators)
        {
            importValidator.Validate(process, importModel, targetModel, timing);
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("ModelValidationEngine[");
        sb.Append("Validators=#").Append(validators.Count)
            .Append(", ModelChange=#").Append(modelChangeListeners.Count)
            .Append(", DocValidate=#").Append(documentValidateListeners.Count)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Creates the model validators info (Java <c>getInfoDetail(StringBuffer, Properties)</c>).
    /// </summary>
    /// <param name="sb">Optional buffer; a new one is created when <see langword="null"/>.</param>
    /// <param name="ctx">Context. Java declares it and does not use it; kept for API fidelity.</param>
    /// <returns>The info.</returns>
    public StringBuilder GetInfoDetail(StringBuilder? sb, IDictionary<string, object?> ctx)
    {
        sb ??= new StringBuilder();
        sb.Append("=== ModelValidationEngine ===").Append(Env.NL);
        sb.Append("Validators #").Append(validators.Count).Append(Env.NL);
        foreach (var modelValidator in validators)
        {
            sb.Append(modelValidator.ToString()).Append(Env.NL);
        }

        sb.Append(Env.NL).Append(Env.NL);
        //
        sb.Append("ModelChange #").Append(modelChangeListeners.Count).Append(Env.NL);
        foreach (var key in modelChangeListeners.Keys)
        {
            foreach (var modelValidator in modelChangeListeners[key])
            {
                sb.Append(key).Append(": ").Append(modelValidator.ToString()).Append(Env.NL);
            }
        }

        sb.Append(Env.NL).Append(Env.NL);
        //
        sb.Append("DocValidate #").Append(documentValidateListeners.Count).Append(Env.NL);
        foreach (var key in documentValidateListeners.Keys)
        {
            foreach (var modelValidator in documentValidateListeners[key])
            {
                sb.Append(key).Append(": ").Append(modelValidator.ToString()).Append(Env.NL);
            }
        }

        sb.Append(Env.NL).Append(Env.NL);
        //
        return sb;
    }

    /// <summary>
    /// Called after the preferences of the selected client were loaded into the context
    /// (Java <c>afterLoadPreferences</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <remarks>
    /// Java invokes the validator's optional <c>afterLoadPreferences(Properties)</c> method by reflection; the port
    /// looks for the PascalCase name first (convention for every ported member) and falls back to the Java name.
    /// </remarks>
    public void AfterLoadPreferences(IDictionary<string, object?> ctx)
    {
        var clientId = Env.GetAD_Client_ID(ctx);
        foreach (var modelValidator in validators)
        {
            if (modelValidator.GetAD_Client_ID() != clientId && !globalValidators.Contains(modelValidator))
            {
                continue;
            }

            MethodInfo? method = null;
            try
            {
                method = modelValidator.GetType()
                             .GetMethod("AfterLoadPreferences", [typeof(IDictionary<string, object?>)])
                         ?? modelValidator.GetType()
                             .GetMethod("afterLoadPreferences", [typeof(IDictionary<string, object?>)]);
            }
            catch (Exception)
            {
                // Java: catch (NoSuchMethodException e) - ignore
            }

            try
            {
                method?.Invoke(modelValidator, [ctx]);
            }
            catch (Exception e)
            {
                Log.Warning("" + modelValidator + ": " + e.Message);
            }
        }
    }

    /// <summary>
    /// Called before the properties of the selected client are saved (Java <c>beforeSaveProperties</c>).
    /// </summary>
    /// <remarks>Same reflective lookup as <see cref="AfterLoadPreferences"/>, without arguments.</remarks>
    public void BeforeSaveProperties()
    {
        var clientId = Env.GetAD_Client_ID(Env.GetCtx());
        foreach (var modelValidator in validators)
        {
            if (modelValidator.GetAD_Client_ID() != clientId && !globalValidators.Contains(modelValidator))
            {
                continue;
            }

            MethodInfo? method = null;
            try
            {
                method = modelValidator.GetType().GetMethod("BeforeSaveProperties", Type.EmptyTypes)
                         ?? modelValidator.GetType().GetMethod("beforeSaveProperties", Type.EmptyTypes);
            }
            catch (Exception)
            {
                // Java: catch (NoSuchMethodException e) - ignore
            }

            try
            {
                method?.Invoke(modelValidator, null);
            }
            catch (Exception e)
            {
                Log.Warning("" + modelValidator + ": " + e.Message);
            }
        }
    }
}

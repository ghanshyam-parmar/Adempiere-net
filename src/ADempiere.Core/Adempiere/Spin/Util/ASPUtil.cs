using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Handles Application Support (ASP) customisations as a wrapper for standard processes, windows and smart browses.
/// Port of <c>org.spin.util.ASPUtil</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>ArrayList</c> → <see cref="List{T}"/>; <c>CACHE_KEY</c> stays a constant.</item>
/// <item><c>AdempiereException</c> → <see cref="AdempiereException"/>; <c>CLogger</c> is not needed by this class in
/// Java either (no logger field).</item>
/// <item><b>Absent custom models</b>: <c>MWindowCustom</c>, <c>MTabCustom</c>, <c>MFieldCustom</c>,
/// <c>MProcessCustom</c>, <c>MProcessParaCustom</c>, <c>MBrowseCustom</c> and <c>MBrowseFieldCustom</c> are not ported.
/// Their <c>X_AD_*Custom</c> rows are used instead: <c>MWindowCustom</c> → <see cref="X_AD_WindowCustom"/>,
/// <c>MTabCustom</c> → <see cref="X_AD_TabCustom"/>, <c>MFieldCustom</c> → <see cref="X_AD_FieldCustom"/>,
/// <c>MProcessCustom</c> → <see cref="X_AD_ProcessCustom"/>, <c>MProcessParaCustom</c> →
/// <see cref="X_AD_ProcessParaCustom"/>, <c>MBrowseCustom</c> → <see cref="X_AD_BrowseCustom"/>,
/// <c>MBrowseFieldCustom</c> → <see cref="X_AD_BrowseFieldCustom"/>. The column getters are identical; the absent
/// model methods are replaced by the private helpers <see cref="GetCustomTabs"/>, <see cref="GetCustomParameters"/> and
/// <see cref="GetCustomFields"/>, which issue the same queries as the Java models.</item>
/// <item><b>Absent browse models</b>: <c>MBrowse</c> and <c>MBrowseField</c> (Java package
/// <c>org.adempiere.model</c>) are not ported. The browse subsystem is therefore expressed over the generated
/// <see cref="X_AD_Browse"/> / <see cref="X_AD_Browse_Field"/> rows, read through generic <see cref="Query"/>
/// calls: <c>MBrowse.get(ctx, id)</c> → <see cref="GetBrowseRow"/> (query by <c>AD_Browse_ID</c>),
/// <c>MBrowse.getFields()</c> → <see cref="GetBrowseRows"/>, <c>MBrowse.getDuplicated()</c>/<c>MBrowseField.getDuplicated()</c>
/// → <see cref="PO.ShallowClone"/> with the row cast back to its generated type, and <c>MBrowseField</c>'s boolean
/// getters (<c>isActive</c>, <c>isQueryCriteria</c>, <c>isIdentifier</c>, <c>isOrderBy</c>, <c>isDisplayed</c>,
/// <c>isKey</c>) → the <c>"Y"</c> comparisons on the row's flag columns. The public signatures return
/// <see cref="X_AD_Browse"/>/<see cref="X_AD_Browse_Field"/> instead of <c>MBrowse</c>/<c>MBrowseField</c>; they change
/// back once those models are ported.</item>
/// <item><b>Generated reference-list constants</b>: the domain generator does not emit them (see the <c>MWindow</c>
/// remarks), so <c>MWindowCustom.HIERARCHYTYPE_Overwrite</c> is declared here as
/// <see cref="HIERARCHYTYPE_Overwrite"/> with the Java value <c>"O"</c> (AD_Reference_ID 54117, shared by the window,
/// tab and process custom tables).</item>
/// <item><c>getDuplicated()</c> returns a nullable value in the port (Java's <c>clone</c> failure path). Where Java
/// dereferences the clone immediately (and therefore throws when it is null) the port uses the null-forgiving
/// operator; where Java only stores it in the cache the port keeps the store (the Java cache would hold
/// <see langword="null"/>, which reads back as "miss" in both versions).</item>
/// <item><c>List.sort(Comparator.comparing(…))</c> is in-place in Java. The port uses the stable
/// <see cref="Enumerable.OrderBy{TKey,TValue}"/> projection; the list instance is not observed by any caller, so the
/// only difference is object identity of the returned list.</item>
/// <item>The Java <c>main(String[])</c> test harness at the end of the file is omitted: it bootstraps
/// <c>Adempiere.startup</c> and prints debug output, which the port keeps out of library code.</item>
/// <item><c>Env.getCtx()</c> → <see cref="Env.GetCtx()"/>; <c>Env.getAD_Client_ID</c>/<c>getAD_Role_ID</c>/
/// <c>getAD_User_ID</c>/<c>getAD_Language</c> → the same <see cref="Env"/> members.</item>
/// </list>
/// </remarks>
public class ASPUtil
{
    /// <summary>Instance.</summary>
    private static ASPUtil? instance;

    /// <summary>Client.</summary>
    private int clientId;

    /// <summary>Role.</summary>
    private int roleId;

    /// <summary>User.</summary>
    private int userId;

    /// <summary>Language.</summary>
    private string? language;

    /// <summary>Context (assigned by <see cref="loadValues"/> from the non-null constructor argument).</summary>
    private IDictionary<string, object?> context = null!;

    private const string CACHE_KEY = "Client_Customization_";

    /// <summary>Process cache.</summary>
    private static readonly CCache<string, MProcess> processCache = new(CACHE_KEY + I_AD_Process.Table_Name, 20);

    /// <summary>Process parameter cache.</summary>
    private static readonly CCache<string, List<MProcessPara>> processParameterCache =
        new(CACHE_KEY + I_AD_Process_Para.Table_Name, 20);

    /// <summary>Browse cache.</summary>
    private static readonly CCache<string, X_AD_Browse> browseCache =
        new(CACHE_KEY + I_AD_Browse.Table_Name, 20);

    /// <summary>Browse field cache.</summary>
    private static readonly CCache<string, List<X_AD_Browse_Field>> browseFieldCache =
        new(CACHE_KEY + I_AD_Browse_Field.Table_Name, 20);

    /// <summary>Window cache.</summary>
    private static readonly CCache<string, MWindow> windowCache = new(CACHE_KEY + I_AD_Window.Table_Name, 20);

    /// <summary>Tab cache.</summary>
    private static readonly CCache<string, List<MTab>> tabCache = new(CACHE_KEY + I_AD_Tab.Table_Name, 20);

    /// <summary>Field cache.</summary>
    private static readonly CCache<string, List<MField>> fieldCache = new(CACHE_KEY + I_AD_Field.Table_Name, 20);

    /// <summary>Level: client.</summary>
    private const int CLIENT = 1;

    /// <summary>Level: role.</summary>
    private const int ROLE = 2;

    /// <summary>Level: user.</summary>
    private const int USER = 3;

    /// <summary>Overwrite hierarchy type (Java's <c>MWindowCustom.HIERARCHYTYPE_Overwrite</c>, value <c>O</c>).</summary>
    private const string HIERARCHYTYPE_Overwrite = "O";

    /// <summary>
    /// Private constructor.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="clientId">Client id.</param>
    /// <param name="roleId">Role id.</param>
    /// <param name="userId">User id.</param>
    /// <param name="language">Language.</param>
    private ASPUtil(IDictionary<string, object?>? context, int clientId, int roleId, int userId, string? language)
    {
        if (context is null)
        {
            throw new AdempiereException("@ContextIsMandatory@");
        }

        //	Load values
        loadValues(context, clientId, roleId, userId, language);
    }

    /// <summary>
    /// Load default values.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="clientId">Client id.</param>
    /// <param name="roleId">Role id.</param>
    /// <param name="userId">User id.</param>
    /// <param name="language">Language.</param>
    private void loadValues(IDictionary<string, object?> context, int clientId, int roleId, int userId,
        string? language)
    {
        this.context = context;
        this.clientId = clientId;
        this.roleId = roleId;
        this.userId = userId;
        this.language = language;
    }

    /// <summary>
    /// Get instance from context.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <returns>The singleton helper.</returns>
    public static ASPUtil GetInstance(IDictionary<string, object?> context)
        => GetInstance(context, Env.GetAD_Client_ID(context), Env.GetAD_Role_ID(context), Env.GetAD_User_ID(context),
            Env.GetAD_Language(context));

    /// <summary>
    /// Get instance for ASP.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="clientId">Client id.</param>
    /// <param name="roleId">Role id.</param>
    /// <param name="userId">User id.</param>
    /// <param name="language">Language.</param>
    /// <returns>The singleton helper.</returns>
    public static ASPUtil GetInstance(IDictionary<string, object?> context, int clientId, int roleId, int userId,
        string? language)
    {
        if (instance is null)
        {
            instance = new ASPUtil(context, clientId, roleId, userId, language);
        }
        else
        {
            instance.loadValues(context, clientId, roleId, userId, language);
        }

        //	
        return instance;
    }

    /// <summary>
    /// Get instance without context.
    /// </summary>
    /// <returns>The singleton helper.</returns>
    public static ASPUtil GetInstance() => GetInstance(Env.GetCtx());

    /// <summary>
    /// Get process for User / Role / Client / Dictionary.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The ASP-customised process.</returns>
    public MProcess GetProcess(int processId)
    {
        //	User level
        MProcess? process = processCache.Get(getUserKey(processId));
        //	Role Level
        if (process is null)
        {
            process = processCache.Get(getRoleKey(processId));
        }

        //	Client Level (ASP)
        if (process is null)
        {
            process = processCache.Get(getClientKey(processId));
        }

        //	Dictionary Level Base
        if (process is null)
        {
            process = processCache.Get(getDictionaryKey(processId));
        }

        //	Reload
        if (process is null)
        {
            process = getProcessForASP(processId);
        }

        return process;
    }

    /// <summary>
    /// Get browse for User / Role / Client / Dictionary.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The ASP-customised browse row, or <see langword="null"/>.</returns>
    /// <remarks>Java returns <c>MBrowse</c>; <c>MBrowse</c> is not ported, so the generated row is returned (see the
    /// type remarks).</remarks>
    public X_AD_Browse? GetBrowse(int browseId)
    {
        //	User level
        var browse = browseCache.Get(getUserKey(browseId));
        //	Role Level
        if (browse is null)
        {
            browse = browseCache.Get(getRoleKey(browseId));
        }

        //	Client Level (ASP)
        if (browse is null)
        {
            browse = browseCache.Get(getClientKey(browseId));
        }

        //	Dictionary Level Base
        if (browse is null)
        {
            browse = browseCache.Get(getDictionaryKey(browseId));
        }

        //	Reload
        if (browse is null)
        {
            browse = getBrowseForASP(browseId);
        }

        return browse;
    }

    /// <summary>
    /// Get browse fields.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The cached browse fields, or <see langword="null"/>.</returns>
    public List<X_AD_Browse_Field>? GetBrowseFields(int browseId)
    {
        if (browseCache.Get(getDictionaryKey(browseId)) is null)
        {
            GetBrowse(browseId);
        }

        //	User level
        if (browseCache.Get(getUserKey(browseId)) is not null)
        {
            return browseFieldCache.Get(getUserKey(browseId));
        }

        //	Role Level
        if (browseCache.Get(getRoleKey(browseId)) is not null)
        {
            return browseFieldCache.Get(getRoleKey(browseId));
        }

        //	Client Level (ASP)
        if (browseCache.Get(getClientKey(browseId)) is not null)
        {
            return browseFieldCache.Get(getClientKey(browseId));
        }

        //	Dictionary Level Base
        return browseFieldCache.Get(getDictionaryKey(browseId));
    }

    /// <summary>
    /// Get browse criteria fields.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The active query-criteria fields ordered by grid sequence, or <see langword="null"/>.</returns>
    public List<X_AD_Browse_Field>? GetBrowseCriteriaFields(int browseId)
    {
        var fields = GetBrowseFields(browseId);
        if (fields is null)
        {
            return null;
        }

        //	Filter
        return [.. fields
            .Where(field => field.IsActive == "Y" && field.IsQueryCriteria == "Y")
            .OrderBy(field => field.SeqNoGrid)];
    }

    /// <summary>
    /// Get browse identifier fields.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The active identifier fields ordered by sequence, or <see langword="null"/>.</returns>
    public List<X_AD_Browse_Field>? GetBrowseIdentifierFields(int browseId)
    {
        var fields = GetBrowseFields(browseId);
        if (fields is null)
        {
            return null;
        }

        //	Filter
        return [.. fields
            .Where(field => field.IsActive == "Y" && field.IsIdentifier == "Y")
            .OrderBy(field => field.SeqNo)];
    }

    /// <summary>
    /// Get browse order-by fields.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The active, displayed order-by fields ordered by sequence, or <see langword="null"/>.</returns>
    public List<X_AD_Browse_Field>? GetBrowseOrderByFields(int browseId)
    {
        var fields = GetBrowseFields(browseId);
        if (fields is null)
        {
            return null;
        }

        //	Filter
        return [.. fields
            .Where(field => field.IsActive == "Y" && field.IsOrderBy == "Y" && field.IsDisplayed == "Y")
            .OrderBy(field => field.SeqNo)];
    }

    /// <summary>
    /// Get browse display fields.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The displayed (or identifier) fields ordered by sequence, or <see langword="null"/>.</returns>
    public List<X_AD_Browse_Field>? GetBrowseDisplayFields(int browseId)
    {
        var fields = GetBrowseFields(browseId);
        if (fields is null)
        {
            return null;
        }

        //	Filter (Java's operator precedence: (active && displayed) || identifier)
        return [.. fields
            .Where(field => (field.IsActive == "Y" && field.IsDisplayed == "Y") || field.IsIdentifier == "Y")
            .OrderBy(field => field.SeqNo)];
    }

    /// <summary>
    /// Get browse key field.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The active key field with the lowest sequence.</returns>
    /// <exception cref="InvalidOperationException">No active key field exists (Java's
    /// <c>Optional.get()</c> would throw <c>NoSuchElementException</c>).</exception>
    public X_AD_Browse_Field? GetBrowseFieldKey(int browseId)
    {
        var fields = GetBrowseFields(browseId);
        if (fields is null)
        {
            return null;
        }

        //	Filter
        return fields
            .Where(field => field.IsActive == "Y" && field.IsKey == "Y")
            .OrderBy(field => field.SeqNo)
            .First();
    }

    /// <summary>
    /// Get window for User / Role / Client / Dictionary.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The ASP-customised window.</returns>
    public MWindow GetWindow(int windowId)
    {
        //	User level
        var window = windowCache.Get(getUserKey(windowId));
        //	Role Level
        if (window is null)
        {
            window = windowCache.Get(getRoleKey(windowId));
        }

        //	Client Level (ASP)
        if (window is null)
        {
            window = windowCache.Get(getClientKey(windowId));
        }

        //	Dictionary Level Base
        if (window is null)
        {
            window = windowCache.Get(getDictionaryKey(windowId));
        }

        //	Reload
        if (window is null)
        {
            window = getWindowForASP(windowId);
        }

        return window;
    }

    /// <summary>
    /// Get tabs of window.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The ASP-customised tabs, or <see langword="null"/>.</returns>
    public List<MTab>? GetWindowTabs(int windowId)
    {
        if (windowCache.Get(getDictionaryKey(windowId)) is null)
        {
            GetWindow(windowId);
        }

        //	User level
        if (windowCache.Get(getUserKey(windowId)) is not null)
        {
            return tabCache.Get(getUserKey(windowId));
        }

        //	Role Level
        if (windowCache.Get(getRoleKey(windowId)) is not null)
        {
            return tabCache.Get(getRoleKey(windowId));
        }

        //	Client Level (ASP)
        if (windowCache.Get(getClientKey(windowId)) is not null)
        {
            return tabCache.Get(getClientKey(windowId));
        }

        //	Dictionary Level Base
        return tabCache.Get(getDictionaryKey(windowId));
    }

    /// <summary>
    /// Get window tab from id.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <param name="tabId">Tab id.</param>
    /// <returns>The tab, or <see langword="null"/>.</returns>
    public MTab? GetWindowTab(int windowId, int tabId)
    {
        var tabs = GetWindowTabs(windowId);
        if (tabs is null
            || tabs.Count == 0)
        {
            return null;
        }

        var optionalTab = tabs.FirstOrDefault(tab => tab.AD_Tab_ID == tabId);
        if (optionalTab is not null)
        {
            return optionalTab;
        }

        return null;
    }

    /// <summary>
    /// Get fields of a tab.
    /// </summary>
    /// <param name="tabId">Tab id.</param>
    /// <returns>The ASP-customised fields, or <see langword="null"/>.</returns>
    public List<MField>? GetWindowFields(int tabId)
    {
        var tab = MTab.Get(context, tabId)!;
        var windowId = tab.AD_Window_ID;
        if (windowCache.Get(getDictionaryKey(tab.AD_Window_ID)) is null
            || fieldCache.Get(getDictionaryKey(tabId)) is null)
        {
            GetWindow(windowId);
        }

        //	User level
        if (windowCache.Get(getUserKey(windowId)) is not null)
        {
            return fieldCache.Get(getUserKey(tabId));
        }

        //	Role Level
        if (windowCache.Get(getRoleKey(windowId)) is not null)
        {
            return fieldCache.Get(getRoleKey(tabId));
        }

        //	Client Level (ASP)
        if (windowCache.Get(getClientKey(windowId)) is not null)
        {
            return fieldCache.Get(getClientKey(tabId));
        }

        //	Dictionary Level Base
        return fieldCache.Get(getDictionaryKey(tabId));
    }

    /// <summary>
    /// Get process parameters.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The ASP-customised parameters, or <see langword="null"/>.</returns>
    public List<MProcessPara>? GetProcessParameters(int processId)
    {
        if (processCache.Get(getDictionaryKey(processId)) is null)
        {
            GetProcess(processId);
        }

        //	User level
        if (processCache.Get(getUserKey(processId)) is not null)
        {
            return processParameterCache.Get(getUserKey(processId));
        }

        //	Role Level
        if (processCache.Get(getRoleKey(processId)) is not null)
        {
            return processParameterCache.Get(getRoleKey(processId));
        }

        //	Client Level (ASP)
        if (processCache.Get(getClientKey(processId)) is not null)
        {
            return processParameterCache.Get(getClientKey(processId));
        }

        //	Dictionary Level Base
        return processParameterCache.Get(getDictionaryKey(processId));
    }

    /// <summary>
    /// Get / load process for ASP.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The process.</returns>
    private MProcess getProcessForASP(int processId)
    {
        //	Java's "if (process == null) return process;" guard is dead: MProcess.get instantiates a record even for an
        //	unknown id, so the port (whose MProcess.Get is non-nullable) omits it.
        var process = MProcess.Get(context, processId);
        loadTranslation(process);
        //	Save dictionary
        processCache.Put(getDictionaryKey(processId), process.GetDuplicated()!);
        //	Old compatibility
        var newTable = MTable.Get(context, I_AD_ProcessCustom.Table_ID);
        if (newTable is null
            || global::Compiere.Util.Util.IsEmpty(newTable.GetTableName()))
        {
            loadProcessParameters(process);
            return process;
        }

        //	Merge Process for client (ASP)
        process = getClientProcess(process);
        //	Merge Process for role
        process = getRoleProcess(process);
        //	Merge Process for user
        process = getUserProcess(process);
        //	
        return process;
    }

    /// <summary>
    /// Get / load browse for ASP.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The browse row, or <see langword="null"/>.</returns>
    private X_AD_Browse? getBrowseForASP(int browseId)
    {
        var browse = GetBrowseRow(browseId);
        if (browse is null)
        {
            return browse;
        }

        //	Save dictionary
        browseCache.Put(getDictionaryKey(browseId), Duplicate(browse));
        //	Old compatibility
        var newTable = MTable.Get(context, I_AD_BrowseCustom.Table_ID);
        if (newTable is null
            || global::Compiere.Util.Util.IsEmpty(newTable.GetTableName()))
        {
            loadBrowseFields(browse);
            return browse;
        }

        //	Merge Browse for client (ASP)
        browse = getClientBrowse(browse);
        //	Merge Browse for role
        browse = getRoleBrowse(browse);
        //	Merge Browse for user
        browse = getUserBrowse(browse);
        //	
        return browse;
    }

    /// <summary>
    /// Get / load window for ASP.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The window.</returns>
    private MWindow getWindowForASP(int windowId)
    {
        var window = MWindow.Get(context, windowId);
        //	Save dictionary
        var duplicated = window.GetDuplicated();
        if (duplicated is not null)
        {
            windowCache.Put(getDictionaryKey(windowId), duplicated);
        }

        //	Old compatibility
        var newTable = MTable.Get(context, I_AD_WindowCustom.Table_Name);
        if (newTable is null
            || global::Compiere.Util.Util.IsEmpty(newTable.GetTableName()))
        {
            loadWindowTabs(window);
            return window;
        }

        //	Merge Window for client (ASP)
        window = getClientWindow(window);
        //	Merge Window for role
        window = getRoleWindow(window);
        //	Merge Window for user
        window = getUserWindow(window);
        //	
        return window;
    }

    /// <summary>
    /// Merge parameters with custom parameters.
    /// </summary>
    /// <param name="processParameters">Base parameters.</param>
    /// <param name="customProcessParameters">Custom parameters.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    /// <returns>The merged parameters ordered by sequence.</returns>
    private List<MProcessPara> mergeParameters(List<MProcessPara> processParameters,
        List<X_AD_ProcessParaCustom> customProcessParameters, bool overwrite)
    {
        List<MProcessPara> mergedParameters;
        if (overwrite)
        {
            mergedParameters = [];
            foreach (var parameter in processParameters)
            {
                var parameterToAdd = parameter.GetDuplicated()!;
                parameterToAdd.SetIsActive(false);
                mergedParameters.Add(parameterToAdd);
            }
        }
        else
        {
            mergedParameters = [.. processParameters];
        }

        //	merge all parameters
        for (var index = 0; index < mergedParameters.Count; index++)
        {
            var parameter = mergedParameters[index];
            foreach (var customParameter in customProcessParameters)
            {
                if (customParameter.AD_Process_Para_ID == parameter.AD_Process_Para_ID)
                {
                    mergeProcessParameter(parameter, customParameter, overwrite);
                }
            }

            mergedParameters[index] = parameter;
        }

        //
        return [.. mergedParameters.OrderBy(parameter => parameter.SeqNo)];
    }

    /// <summary>
    /// Merge browse fields with custom fields.
    /// </summary>
    /// <param name="browseFields">Base fields.</param>
    /// <param name="customBrowseFields">Custom fields.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    /// <returns>The merged fields ordered by sequence.</returns>
    private List<X_AD_Browse_Field> mergeBrowseFields(List<X_AD_Browse_Field> browseFields,
        List<X_AD_BrowseFieldCustom> customBrowseFields, bool overwrite)
    {
        List<X_AD_Browse_Field> mergedFields;
        if (overwrite)
        {
            mergedFields = [];
            foreach (var field in browseFields)
            {
                var fieldToAdd = Duplicate(field);
                fieldToAdd.SetIsActive(false);
                fieldToAdd.IsDisplayed = "N";
                mergedFields.Add(fieldToAdd);
            }
        }
        else
        {
            mergedFields = [.. browseFields];
        }

        //	merge all parameters
        for (var index = 0; index < mergedFields.Count; index++)
        {
            var field = mergedFields[index];
            foreach (var customField in customBrowseFields)
            {
                if (customField.AD_Browse_Field_ID == field.AD_Browse_Field_ID)
                {
                    mergeBrowseField(field, customField, overwrite);
                }
            }

            mergedFields[index] = field;
        }

        //
        return [.. mergedFields.OrderBy(field => field.SeqNo)];
    }

    /// <summary>
    /// Merge tabs with custom tabs.
    /// </summary>
    /// <param name="windowTabs">Base tabs.</param>
    /// <param name="customWindowTabs">Custom tabs.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    /// <param name="level">ASP level (<see cref="CLIENT"/>, <see cref="ROLE"/> or <see cref="USER"/>).</param>
    /// <returns>The merged tabs ordered by sequence.</returns>
    private List<MTab> mergeTabs(List<MTab> windowTabs, List<X_AD_TabCustom> customWindowTabs, bool overwrite,
        int level)
    {
        List<MTab> mergedTabs;
        if (overwrite)
        {
            mergedTabs = [];
            foreach (var parameter in windowTabs)
            {
                var tabToAdd = parameter.GetDuplicated()!;
                tabToAdd.SetIsActive(false);
                mergedTabs.Add(tabToAdd);
            }
        }
        else
        {
            mergedTabs = [.. windowTabs];
        }

        //	merge all parameters
        for (var index = 0; index < mergedTabs.Count; index++)
        {
            var tab = mergedTabs[index];
            var fields = loadFields(tab);
            if (level == CLIENT)
            {
                fields = fieldCache.Get(getClientKey(tab.AD_Tab_ID))!;
            }
            else if (level == ROLE)
            {
                //	Java reads the client key here as well (upstream quirk preserved).
                fields = fieldCache.Get(getClientKey(tab.AD_Tab_ID))!;
            }
            else if (level == USER)
            {
                //	Java reads the role key here (upstream quirk preserved).
                fields = fieldCache.Get(getRoleKey(tab.AD_Tab_ID))!;
            }

            foreach (var customTab in customWindowTabs)
            {
                if (customTab.AD_Tab_ID != tab.AD_Tab_ID)
                {
                    continue;
                }

                mergeTab(tab, customTab, overwrite, fields, level);
            }

            mergedTabs[index] = tab;
        }

        //
        return [.. mergedTabs.OrderBy(tab => tab.SeqNo)];
    }

    /// <summary>
    /// Load process parameters.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <returns>The parameters.</returns>
    private List<MProcessPara> loadProcessParameters(MProcess process)
    {
        var parameters = processParameterCache.Get(getDictionaryKey(process.AD_Process_ID));
        if (parameters is not null)
        {
            return parameters;
        }

        processParameterCache.Put(getDictionaryKey(process.AD_Process_ID), process.GetParametersAsList());
        //	ASP Client
        parameters = process.GetASPParameters();
        foreach (var parameter in parameters)
        {
            loadTranslation(parameter);
        }

        processParameterCache.Put(getClientKey(process.AD_Process_ID), parameters);
        processParameterCache.Put(getRoleKey(process.AD_Process_ID), parameters);
        processParameterCache.Put(getUserKey(process.AD_Process_ID), parameters);
        return parameters;
    }

    /// <summary>
    /// Load browse fields.
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <returns>The fields.</returns>
    private List<X_AD_Browse_Field> loadBrowseFields(X_AD_Browse browse)
    {
        var fields = browseFieldCache.Get(getDictionaryKey(browse.AD_Browse_ID));
        if (fields is not null)
        {
            return fields;
        }

        //	Java caches <c>browse.getFields()</c> twice; the model returns its one cached list, so the same list is
        //	stored at every level. The helper reads once to preserve that aliasing.
        var allFields = GetBrowseRows(browse.AD_Browse_ID);
        browseFieldCache.Put(getDictionaryKey(browse.AD_Browse_ID), allFields);
        //	ASP Client
        fields = allFields;
        browseFieldCache.Put(getClientKey(browse.AD_Browse_ID), fields);
        browseFieldCache.Put(getRoleKey(browse.AD_Browse_ID), fields);
        browseFieldCache.Put(getUserKey(browse.AD_Browse_ID), fields);
        return fields;
    }

    /// <summary>
    /// Load window tabs.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <returns>The tabs.</returns>
    private List<MTab> loadWindowTabs(MWindow window)
    {
        var tabs = tabCache.Get(getDictionaryKey(window.AD_Window_ID));
        if (tabs is not null)
        {
            return tabs;
        }

        //	Tab List (Java's <c>MWindow.getASPTabs()</c> yields <c>MTab</c>; the port yields the generated rows, so
        //	<see cref="MTab"/> instances are materialised from the same ids).
        tabs = [];
        foreach (var aspTab in window.GetASPTabs())
        {
            tabs.Add(new MTab(context, aspTab.AD_Tab_ID, null));
        }

        foreach (var tab in tabs)
        {
            loadTranslation(tab);
        }

        tabCache.Put(getDictionaryKey(window.AD_Window_ID), tabs);
        //	ASP Client
        tabCache.Put(getClientKey(window.AD_Window_ID), tabs);
        tabCache.Put(getRoleKey(window.AD_Window_ID), tabs);
        tabCache.Put(getUserKey(window.AD_Window_ID), tabs);
        //	Load fields
        foreach (var tab in tabs)
        {
            loadFields(tab);
        }

        return tabs;
    }

    /// <summary>
    /// Load fields of a tab.
    /// </summary>
    /// <param name="tab">Tab.</param>
    /// <returns>The fields.</returns>
    private List<MField> loadFields(MTab tab)
    {
        var fields = fieldCache.Get(getDictionaryKey(tab.AD_Tab_ID));
        if (fields is not null)
        {
            return fields;
        }

        //	Tab List
        fields = tab.GetASPFields();
        //	Change translation
        foreach (var field in fields)
        {
            loadTranslation(field);
        }

        fieldCache.Put(getDictionaryKey(tab.AD_Tab_ID), fields);
        //	ASP Client
        fieldCache.Put(getClientKey(tab.AD_Tab_ID), fields);
        fieldCache.Put(getRoleKey(tab.AD_Tab_ID), fields);
        fieldCache.Put(getUserKey(tab.AD_Tab_ID), fields);
        return fields;
    }

    /// <summary>
    /// Window rows for the client of ASP.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The custom window rows.</returns>
    private List<X_AD_WindowCustom> getClientWindowList(int windowId)
    {
        var whereClause = "EXISTS(SELECT 1 FROM ASP_ClientLevel cl "
                          + "WHERE cl.AD_Client_ID = ? "
                          + "AND cl.ASP_Level_ID = AD_WindowCustom.ASP_Level_ID) "
                          + "AND AD_Window_ID = ?";
        //	Get
        return new Query(context, I_AD_WindowCustom.Table_Name, whereClause, null)
            .SetParameters(clientId, windowId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_WindowCustom>();
    }

    /// <summary>
    /// Client process rows for ASP.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The custom process rows.</returns>
    private List<X_AD_ProcessCustom> getClientProcessList(int processId)
    {
        var whereClause = "EXISTS(SELECT 1 FROM ASP_ClientLevel cl "
                          + "WHERE cl.AD_Client_ID = ? "
                          + "AND cl.ASP_Level_ID = AD_ProcessCustom.ASP_Level_ID) "
                          + "AND AD_Process_ID = ?";
        //	Get
        return new Query(context, I_AD_ProcessCustom.Table_Name, whereClause, null)
            .SetParameters(clientId, processId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ProcessCustom>();
    }

    /// <summary>
    /// Client browse rows for ASP.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The custom browse rows.</returns>
    private List<X_AD_BrowseCustom> getClientBrowseList(int browseId)
    {
        var whereClause = "EXISTS(SELECT 1 FROM ASP_ClientLevel cl "
                          + "WHERE cl.AD_Client_ID = ? "
                          + "AND cl.ASP_Level_ID = AD_BrowseCustom.ASP_Level_ID) "
                          + "AND AD_Browse_ID = ?";
        //	Get
        return new Query(context, I_AD_BrowseCustom.Table_Name, whereClause, null)
            .SetParameters(clientId, browseId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_BrowseCustom>();
    }

    /// <summary>
    /// Role where clause for included roles.
    /// </summary>
    /// <returns>The WHERE fragment.</returns>
    private string getIncludedRoleWhereClause()
    {
        var inClause = new System.Text.StringBuilder("IN(").Append(roleId);
        foreach (var role in MRole.Get(context, roleId).GetIncludedRoles(true))
        {
            inClause.Append(", ").Append(role.AD_Role_ID);
        }

        //	Add last
        inClause.Append(")");
        if (MTable.Get(context, "ASP_Level_Access") is null)
        {
            return "AD_Role_ID " + inClause;
        }

        var aspAccess = new System.Text.StringBuilder("IN(0");
        foreach (var levelId in new Query(context, I_ASP_Level.Table_Name,
                     "EXISTS(SELECT 1 FROM ASP_Level_Access la WHERE la.ASP_Level_ID = ASP_Level.ASP_Level_ID AND la.AD_Role_ID "
                     + inClause + ")", null)
                     .GetIDsAsList())
        {
            aspAccess.Append(", ").Append(levelId);
        }

        aspAccess.Append(")");
        return "(AD_Role_ID " + inClause + " OR ASP_Level_ID " + aspAccess + ")";
    }

    /// <summary>
    /// Role window rows for ASP.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The custom window rows.</returns>
    private List<X_AD_WindowCustom> getRoleWindowList(int windowId)
    {
        //	Add last
        var whereClause = getIncludedRoleWhereClause() + " AND AD_Window_ID = ?";
        //	Get
        return new Query(context, I_AD_WindowCustom.Table_Name, whereClause, null)
            .SetParameters(windowId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_WindowCustom>();
    }

    /// <summary>
    /// Role process rows for ASP.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The custom process rows.</returns>
    private List<X_AD_ProcessCustom> getRoleProcessList(int processId)
    {
        var whereClause = getIncludedRoleWhereClause() + " AND AD_Process_ID = ?";
        //	Get
        return new Query(context, I_AD_ProcessCustom.Table_Name, whereClause, null)
            .SetParameters(processId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ProcessCustom>();
    }

    /// <summary>
    /// Role browse rows for ASP.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The custom browse rows.</returns>
    private List<X_AD_BrowseCustom> getRoleBrowseList(int browseId)
    {
        var whereClause = getIncludedRoleWhereClause() + " AND AD_Browse_ID = ?";
        //	Get
        return new Query(context, I_AD_BrowseCustom.Table_Name, whereClause, null)
            .SetParameters(browseId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_BrowseCustom>();
    }

    /// <summary>
    /// User process rows for ASP.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>The custom process rows.</returns>
    private List<X_AD_ProcessCustom> getUserProcessList(int processId)
    {
        var whereClause = "AD_User_ID = ? AND AD_Process_ID = ?";
        //	Get
        return new Query(context, I_AD_ProcessCustom.Table_Name, whereClause, null)
            .SetParameters(userId, processId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ProcessCustom>();
    }

    /// <summary>
    /// User browse rows for ASP.
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The custom browse rows.</returns>
    private List<X_AD_BrowseCustom> getUserBrowseList(int browseId)
    {
        var whereClause = "AD_User_ID = ? AND AD_Browse_ID = ?";
        //	Get
        return new Query(context, I_AD_BrowseCustom.Table_Name, whereClause, null)
            .SetParameters(userId, browseId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_BrowseCustom>();
    }

    /// <summary>
    /// User window rows for ASP.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>The custom window rows.</returns>
    private List<X_AD_WindowCustom> getUserWindowList(int windowId)
    {
        var whereClause = "AD_User_ID = ? AND AD_Window_ID = ?";
        //	Get
        return new Query(context, I_AD_WindowCustom.Table_Name, whereClause, null)
            .SetParameters(userId, windowId)
            .SetOnlyActiveRecords(true)
            .List<X_AD_WindowCustom>();
    }

    /// <summary>
    /// Get client window from dictionary window.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <returns>The client window.</returns>
    private MWindow getClientWindow(MWindow window)
    {
        var clientTabs = loadWindowTabs(window);
        var clientWindow = window.GetDuplicated()!;
        var customWindowList = getClientWindowList(window.AD_Window_ID);
        if (customWindowList is not null
            && customWindowList.Count > 0)
        {
            foreach (var customWindow in customWindowList)
            {
                mergeWindow(clientWindow, customWindow);
                //	Merge parameters
                clientTabs = mergeTabs(clientTabs, GetCustomTabs(customWindow),
                    customWindow.HierarchyType == HIERARCHYTYPE_Overwrite, CLIENT);
            }

            //	Save client
            windowCache.Put(getClientKey(window.AD_Window_ID), clientWindow);
            tabCache.Put(getClientKey(window.AD_Window_ID), clientTabs);
        }
        else
        {
            //	Java translates the dictionary window here, not the clone (upstream quirk preserved).
            loadTranslation(window);
        }

        //	return
        return clientWindow;
    }

    /// <summary>
    /// Get client process from dictionary process.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <returns>The client process.</returns>
    private MProcess getClientProcess(MProcess process)
    {
        var clientParameters = loadProcessParameters(process);
        var clientProcess = process.GetDuplicated()!;
        var customProcessList = getClientProcessList(process.AD_Process_ID);
        if (customProcessList is not null
            && customProcessList.Count > 0)
        {
            foreach (var customProcess in customProcessList)
            {
                mergeProcess(clientProcess, customProcess);
                //	Merge parameters
                clientParameters = mergeParameters(clientParameters, GetCustomParameters(customProcess),
                    customProcess.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save client
            processCache.Put(getClientKey(process.AD_Process_ID), clientProcess);
            processParameterCache.Put(getClientKey(process.AD_Process_ID), clientParameters);
        }

        //	return
        return clientProcess;
    }

    /// <summary>
    /// Get client browse from dictionary browse.
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <returns>The client browse row.</returns>
    private X_AD_Browse getClientBrowse(X_AD_Browse browse)
    {
        var clientBrowseFields = loadBrowseFields(browse);
        var clientBrowse = Duplicate(browse);
        var customBrowseList = getClientBrowseList(browse.AD_Browse_ID);
        if (customBrowseList is not null
            && customBrowseList.Count > 0)
        {
            foreach (var customBrowse in customBrowseList)
            {
                mergeBrowse(clientBrowse, customBrowse);
                //	Merge Fields
                clientBrowseFields = mergeBrowseFields(clientBrowseFields, GetCustomBrowseFields(customBrowse),
                    customBrowse.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save client
            browseCache.Put(getClientKey(browse.AD_Browse_ID), clientBrowse);
            browseFieldCache.Put(getClientKey(browse.AD_Browse_ID), clientBrowseFields);
        }

        //	return
        return clientBrowse;
    }

    /// <summary>
    /// Get / merge browse for role.
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <returns>The role browse row.</returns>
    private X_AD_Browse getRoleBrowse(X_AD_Browse browse)
    {
        var roleBrowse = Duplicate(browse);
        var roleFields = browseFieldCache.Get(getRoleKey(browse.AD_Browse_ID));
        var customBrowseList = getRoleBrowseList(browse.AD_Browse_ID);
        if (customBrowseList is not null
            && customBrowseList.Count > 0)
        {
            foreach (var customBrowse in customBrowseList)
            {
                mergeBrowse(roleBrowse, customBrowse);
                //	Merge Fields
                roleFields = mergeBrowseFields(roleFields!, GetCustomBrowseFields(customBrowse),
                    customBrowse.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save role
            browseCache.Put(getRoleKey(browse.AD_Browse_ID), roleBrowse);
            browseFieldCache.Put(getRoleKey(browse.AD_Browse_ID), roleFields!);
        }

        //	return
        return roleBrowse;
    }

    /// <summary>
    /// Get / merge browse for user.
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <returns>The user browse row.</returns>
    private X_AD_Browse getUserBrowse(X_AD_Browse browse)
    {
        var userFields = Duplicate(browse);
        var userBrowseFields = browseFieldCache.Get(getUserKey(browse.AD_Browse_ID));
        var customBrowseList = getUserBrowseList(browse.AD_Browse_ID);
        if (customBrowseList is not null
            && customBrowseList.Count > 0)
        {
            foreach (var customBrowse in customBrowseList)
            {
                mergeBrowse(userFields, customBrowse);
                //	Merge parameters
                userBrowseFields = mergeBrowseFields(userBrowseFields!, GetCustomBrowseFields(customBrowse),
                    customBrowse.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save user
            browseCache.Put(getUserKey(browse.AD_Browse_ID), userFields);
            browseFieldCache.Put(getUserKey(browse.AD_Browse_ID), userBrowseFields!);
        }

        //	return
        return userFields;
    }

    /// <summary>
    /// Get / merge process for role.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <returns>The role process.</returns>
    private MProcess getRoleProcess(MProcess process)
    {
        var roleProcess = process.GetDuplicated()!;
        var roleParameters = processParameterCache.Get(getRoleKey(process.AD_Process_ID));
        var customProcessList = getRoleProcessList(process.AD_Process_ID);
        if (customProcessList is not null
            && customProcessList.Count > 0)
        {
            foreach (var customProcess in customProcessList)
            {
                mergeProcess(roleProcess, customProcess);
                //	Merge parameters
                roleParameters = mergeParameters(roleParameters!, GetCustomParameters(customProcess),
                    customProcess.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save role
            processCache.Put(getRoleKey(process.AD_Process_ID), roleProcess);
            processParameterCache.Put(getRoleKey(process.AD_Process_ID), roleParameters!);
        }

        //	return
        return roleProcess;
    }

    /// <summary>
    /// Get / merge window for role.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <returns>The role window.</returns>
    private MWindow getRoleWindow(MWindow window)
    {
        var roleWindow = window.GetDuplicated()!;
        //	Java seeds the role tabs from the client key (upstream quirk preserved).
        var roleTabs = tabCache.Get(getClientKey(window.AD_Window_ID));
        var customWindowList = getRoleWindowList(window.AD_Window_ID);
        if (customWindowList is not null
            && customWindowList.Count > 0)
        {
            foreach (var customWindow in customWindowList)
            {
                mergeWindow(roleWindow, customWindow);
                //	Merge parameters (Java compares against the process hierarchy constant here; preserved)
                roleTabs = mergeTabs(roleTabs!, GetCustomTabs(customWindow),
                    customWindow.HierarchyType == HIERARCHYTYPE_Overwrite, ROLE);
            }

            //	Save role
            windowCache.Put(getRoleKey(window.AD_Window_ID), roleWindow);
            tabCache.Put(getRoleKey(window.AD_Window_ID), roleTabs!);
        }

        //	return
        return roleWindow;
    }

    /// <summary>
    /// Get / merge process for user.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <returns>The user process.</returns>
    private MProcess getUserProcess(MProcess process)
    {
        var userProcess = process.GetDuplicated()!;
        var userParameters = processParameterCache.Get(getUserKey(process.AD_Process_ID));
        var customProcessList = getUserProcessList(process.AD_Process_ID);
        if (customProcessList is not null
            && customProcessList.Count > 0)
        {
            foreach (var customProcess in customProcessList)
            {
                mergeProcess(userProcess, customProcess);
                //	Merge parameters
                userParameters = mergeParameters(userParameters!, GetCustomParameters(customProcess),
                    customProcess.HierarchyType == HIERARCHYTYPE_Overwrite);
            }

            //	Save user
            processCache.Put(getUserKey(process.AD_Process_ID), userProcess);
            processParameterCache.Put(getUserKey(process.AD_Process_ID), userParameters!);
        }

        //	return
        return userProcess;
    }

    /// <summary>
    /// Get / merge window for user.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <returns>The user window.</returns>
    private MWindow getUserWindow(MWindow window)
    {
        var userWindow = window.GetDuplicated()!;
        //	Java seeds the user tabs from the role key (upstream quirk preserved).
        var userTabs = tabCache.Get(getRoleKey(window.AD_Window_ID));
        var customProcessList = getUserWindowList(window.AD_Window_ID);
        if (customProcessList is not null
            && customProcessList.Count > 0)
        {
            foreach (var customProcess in customProcessList)
            {
                mergeWindow(userWindow, customProcess);
                //	Merge parameters
                userTabs = mergeTabs(userTabs!, GetCustomTabs(customProcess),
                    customProcess.HierarchyType == HIERARCHYTYPE_Overwrite, USER);
            }

            //	Save user
            windowCache.Put(getUserKey(window.AD_Window_ID), userWindow);
            tabCache.Put(getUserKey(window.AD_Window_ID), userTabs!);
        }

        //	return
        return userWindow;
    }

    /// <summary>
    /// Get client key from object id.
    /// </summary>
    /// <param name="objectId">Object id.</param>
    /// <returns>The cache key.</returns>
    private string getClientKey(int objectId) => objectId + "|C|" + clientId + "|" + language;

    /// <summary>
    /// Get role key from object id.
    /// </summary>
    /// <param name="objectId">Object id.</param>
    /// <returns>The cache key.</returns>
    private string getRoleKey(int objectId) => objectId + "|R|" + roleId + "|" + language;

    /// <summary>
    /// Get user key from object id.
    /// </summary>
    /// <param name="objectId">Object id.</param>
    /// <returns>The cache key.</returns>
    private string getUserKey(int objectId) => objectId + "|U|" + userId + "|" + language;

    /// <summary>
    /// Get dictionary key.
    /// </summary>
    /// <param name="objectId">Object id.</param>
    /// <returns>The cache key.</returns>
    private string getDictionaryKey(int objectId) => objectId + "|" + language;

    /// <summary>
    /// Merge process with custom process.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <param name="customProcess">Custom process.</param>
    private void mergeProcess(MProcess process, X_AD_ProcessCustom customProcess)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customProcess.Name))
        {
            process.Name = customProcess.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customProcess.Description))
        {
            process.Description = customProcess.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customProcess.Help))
        {
            process.Help = customProcess.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customProcess.Get_Translation(I_AD_Process.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = process.Get_Translation(I_AD_Process.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                process.Name = value;
            }

            //	Description
            value = customProcess.Get_Translation(I_AD_Process.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = process.Get_Translation(I_AD_Process.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                process.Description = value;
            }

            //	Help
            value = customProcess.Get_Translation(I_AD_Process.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = process.Get_Translation(I_AD_Process.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                process.Help = value;
            }
        }

        //	
        //	Show Help
        if (!global::Compiere.Util.Util.IsEmpty(customProcess.ShowHelp))
        {
            process.ShowHelp = customProcess.ShowHelp;
        }

        //	Report View
        if (customProcess.AD_ReportView_ID > 0)
        {
            process.AD_ReportView_ID = customProcess.AD_ReportView_ID;
        }

        //	Print Format
        if (customProcess.AD_PrintFormat_ID > 0)
        {
            process.AD_PrintFormat_ID = customProcess.AD_PrintFormat_ID;
        }

        //	Direct Print
        if (!global::Compiere.Util.Util.IsEmpty(customProcess.IsDirectPrint))
        {
            process.IsDirectPrint = customProcess.IsDirectPrint == "Y" ? "Y" : "N";
        }

        //	Smart Browse
        if (customProcess.AD_Browse_ID > 0)
        {
            process.AD_Browse_ID = customProcess.AD_Browse_ID;
        }

        //	Form
        if (customProcess.AD_Form_ID > 0)
        {
            process.AD_Form_ID = customProcess.AD_Form_ID;
        }

        //	Workflow
        if (customProcess.AD_Workflow_ID > 0)
        {
            process.AD_Workflow_ID = customProcess.AD_Workflow_ID;
        }
    }

    /// <summary>
    /// Merge browse with custom browse.
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <param name="customBrowse">Custom browse row.</param>
    private void mergeBrowse(X_AD_Browse browse, X_AD_BrowseCustom customBrowse)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.Name))
        {
            browse.Name = customBrowse.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.Description))
        {
            browse.Description = customBrowse.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.Help))
        {
            browse.Help = customBrowse.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customBrowse.Get_Translation(I_AD_Browse.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browse.Get_Translation(I_AD_Browse.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browse.Name = value;
            }

            //	Description
            value = customBrowse.Get_Translation(I_AD_Browse.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browse.Get_Translation(I_AD_Browse.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browse.Description = value;
            }

            //	Help
            value = customBrowse.Get_Translation(I_AD_Browse.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browse.Get_Translation(I_AD_Browse.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browse.Help = value;
            }
        }

        //	Process
        if (customBrowse.AD_Process_ID > 0)
        {
            browse.AD_Process_ID = customBrowse.AD_Process_ID;
        }

        //	Where Clause
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.WhereClause))
        {
            browse.WhereClause = customBrowse.WhereClause;
        }

        //	Window
        if (customBrowse.AD_Window_ID > 0)
        {
            browse.AD_Window_ID = customBrowse.AD_Window_ID;
        }

        //	Table
        if (customBrowse.AD_Table_ID > 0)
        {
            browse.AD_Table_ID = customBrowse.AD_Table_ID;
        }

        //	Updateable
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsUpdateable))
        {
            browse.IsUpdateable = customBrowse.IsUpdateable == "Y" ? "Y" : "N";
        }

        //	Deleteable
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsDeleteable))
        {
            browse.IsDeleteable = customBrowse.IsDeleteable == "Y" ? "Y" : "N";
        }

        //	Is Selected by Default
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsSelectedByDefault))
        {
            browse.IsSelectedByDefault = customBrowse.IsSelectedByDefault == "Y" ? "Y" : "N";
        }

        //	Is Collapsible by Default
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsCollapsibleByDefault))
        {
            browse.IsCollapsibleByDefault = customBrowse.IsCollapsibleByDefault == "Y" ? "Y" : "N";
        }

        //	Is Executed by Default
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsExecutedQueryByDefault))
        {
            browse.IsExecutedQueryByDefault = customBrowse.IsExecutedQueryByDefault == "Y" ? "Y" : "N";
        }

        //	Show Total
        if (!global::Compiere.Util.Util.IsEmpty(customBrowse.IsShowTotal))
        {
            browse.IsShowTotal = customBrowse.IsShowTotal == "Y" ? "Y" : "N";
        }
    }

    /// <summary>
    /// Merge window with custom window.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <param name="customWindow">Custom window row.</param>
    private void mergeWindow(MWindow window, X_AD_WindowCustom customWindow)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customWindow.Name))
        {
            window.Name = customWindow.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customWindow.Description))
        {
            window.Description = customWindow.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customWindow.Help))
        {
            window.Help = customWindow.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customWindow.Get_Translation(I_AD_Window.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = window.Get_Translation(I_AD_Window.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                window.Name = value;
            }

            //	Description
            value = customWindow.Get_Translation(I_AD_Window.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = window.Get_Translation(I_AD_Window.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                window.Description = value;
            }

            //	Help
            value = customWindow.Get_Translation(I_AD_Window.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = window.Get_Translation(I_AD_Window.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                window.Help = value;
            }
        }

        //	Is Read Only
        if (!global::Compiere.Util.Util.IsEmpty(customWindow.WindowType))
        {
            window.WindowType = customWindow.WindowType;
        }

        //	Context Info
        if (customWindow.AD_ContextInfo_ID > 0)
        {
            window.AD_ContextInfo_ID = customWindow.AD_ContextInfo_ID;
        }
    }

    /// <summary>
    /// Load translation for an entity.
    /// </summary>
    /// <param name="entity">Entity.</param>
    private void loadTranslation(PO entity)
    {
        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = entity.Get_Translation(I_AD_Tab.COLUMNNAME_Name, language);
            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                entity.Set_ValueOfColumn(I_AD_Tab.COLUMNNAME_Name, value);
            }

            //	Description
            value = entity.Get_Translation(I_AD_Tab.COLUMNNAME_Description, language);
            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                entity.Set_ValueOfColumn(I_AD_Tab.COLUMNNAME_Description, value);
            }

            //	Help
            value = entity.Get_Translation(I_AD_Tab.COLUMNNAME_Help, language);
            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                entity.Set_ValueOfColumn(I_AD_Tab.COLUMNNAME_Help, value);
            }
        }
    }

    /// <summary>
    /// Merge tab with custom tab.
    /// </summary>
    /// <param name="tab">Tab.</param>
    /// <param name="customTab">Custom tab row.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    /// <param name="fields">Current fields.</param>
    /// <param name="level">ASP level.</param>
    private void mergeTab(MTab tab, X_AD_TabCustom customTab, bool overwrite, List<MField> fields, int level)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customTab.Name))
        {
            tab.Name = customTab.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customTab.Description))
        {
            tab.Description = customTab.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customTab.Help))
        {
            tab.Help = customTab.Help;
        }

        //	Commit Warning
        if (!global::Compiere.Util.Util.IsEmpty(customTab.CommitWarning))
        {
            tab.CommitWarning = customTab.CommitWarning;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customTab.Get_Translation(I_AD_Tab.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = tab.Get_Translation(I_AD_Tab.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                tab.Name = value;
            }

            //	Description
            value = customTab.Get_Translation(I_AD_Tab.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = tab.Get_Translation(I_AD_Tab.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                tab.Description = value;
            }

            //	Help
            value = customTab.Get_Translation(I_AD_Tab.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = tab.Get_Translation(I_AD_Tab.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                tab.Help = value;
            }

            //	Commit Warning
            value = customTab.Get_Translation(I_AD_Tab.COLUMNNAME_CommitWarning, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = tab.Get_Translation(I_AD_Tab.COLUMNNAME_CommitWarning, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                tab.CommitWarning = value;
            }
        }

        if (overwrite)
        {
            tab.SetIsActive(customTab.IsActive == "Y");
            tab.SeqNo = customTab.SeqNo;
            //	Tab Level
            tab.TabLevel = customTab.TabLevel;
        }
        else
        {
            if (customTab.IsActive == "Y")
            {
                tab.SetIsActive(true);
            }

            if (customTab.SeqNo > 0)
            {
                tab.SeqNo = customTab.SeqNo;
            }

            //	Tab Level
            if (customTab.TabLevel > 0)
            {
                tab.TabLevel = customTab.TabLevel;
            }
        }

        //	Single-Row
        if (!global::Compiere.Util.Util.IsEmpty(customTab.IsSingleRow))
        {
            tab.IsSingleRow = customTab.IsSingleRow == "Y" ? "Y" : "N";
        }

        //	Process
        if (customTab.AD_Process_ID > 0)
        {
            tab.AD_Process_ID = customTab.AD_Process_ID;
        }

        //	Read Only
        if (!global::Compiere.Util.Util.IsEmpty(customTab.IsReadOnly))
        {
            tab.IsReadOnly = customTab.IsReadOnly == "Y" ? "Y" : "N";
        }

        //	Insert Records
        if (!global::Compiere.Util.Util.IsEmpty(customTab.IsInsertRecord))
        {
            tab.IsInsertRecord = customTab.IsInsertRecord == "Y" ? "Y" : "N";
        }

        //	Context Info
        if (customTab.AD_ContextInfo_ID > 0)
        {
            tab.AD_ContextInfo_ID = customTab.AD_ContextInfo_ID;
        }

        //	Image
        if (customTab.AD_Image_ID > 0)
        {
            tab.AD_Image_ID = customTab.AD_Image_ID;
        }

        //	Display Logic
        if (!global::Compiere.Util.Util.IsEmpty(customTab.DisplayLogic))
        {
            tab.DisplayLogic = customTab.DisplayLogic;
        }

        //	Read Only Logic
        if (!global::Compiere.Util.Util.IsEmpty(customTab.ReadOnlyLogic))
        {
            tab.ReadOnlyLogic = customTab.ReadOnlyLogic;
        }

        //	Where Clause
        if (!global::Compiere.Util.Util.IsEmpty(customTab.WhereClause))
        {
            tab.WhereClause = customTab.WhereClause;
        }

        //	Order By Clause
        if (!global::Compiere.Util.Util.IsEmpty(customTab.OrderByClause))
        {
            tab.OrderByClause = customTab.OrderByClause;
        }

        //	
        fields = mergeFields(fields, GetCustomFields(customTab), overwrite);
        //	Put here
        if (level == CLIENT)
        {
            fieldCache.Put(getClientKey(tab.AD_Tab_ID), fields);
        }
        else if (level == ROLE)
        {
            fieldCache.Put(getRoleKey(tab.AD_Tab_ID), fields);
        }
        else if (level == USER)
        {
            fieldCache.Put(getUserKey(tab.AD_Tab_ID), fields);
        }
    }

    /// <summary>
    /// Merge fields with custom fields.
    /// </summary>
    /// <param name="fields">Base fields.</param>
    /// <param name="customFields">Custom fields.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    /// <returns>The merged fields ordered by sequence.</returns>
    private List<MField> mergeFields(List<MField> fields, List<X_AD_FieldCustom> customFields, bool overwrite)
    {
        List<MField> mergedFields;
        if (overwrite)
        {
            mergedFields = [];
            foreach (var field in fields)
            {
                var fieldToAdd = field.GetDuplicated()!;
                var column = MColumn.Get(field.GetCtx(), field.AD_Column_ID);
                if (!column.IsKey()
                    && !column.IsParent())
                {
                    fieldToAdd.SetIsActive(false);
                    fieldToAdd.IsDisplayed = "N";
                    fieldToAdd.IsDisplayedGrid = "N";
                }

                mergedFields.Add(fieldToAdd);
            }
        }
        else
        {
            mergedFields = [.. fields];
        }

        //	merge all parameters
        for (var index = 0; index < mergedFields.Count; index++)
        {
            var field = mergedFields[index];
            foreach (var customField in customFields)
            {
                if (customField.AD_Field_ID == field.AD_Field_ID)
                {
                    mergeField(field, customField, overwrite);
                }
            }

            mergedFields[index] = field;
        }

        //
        return [.. mergedFields.OrderBy(field => field.SeqNo)];
    }

    /// <summary>
    /// Merge process parameter with custom process parameter.
    /// </summary>
    /// <param name="processParameter">Parameter.</param>
    /// <param name="customProcessParameter">Custom parameter row.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    private void mergeProcessParameter(MProcessPara processParameter,
        X_AD_ProcessParaCustom customProcessParameter, bool overwrite)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.Name))
        {
            processParameter.Name = customProcessParameter.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.Description))
        {
            processParameter.Description = customProcessParameter.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.Help))
        {
            processParameter.Help = customProcessParameter.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customProcessParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = processParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                processParameter.Name = value;
            }

            //	Description
            value = customProcessParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = processParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                processParameter.Description = value;
            }

            //	Help
            value = customProcessParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = processParameter.Get_Translation(I_AD_Process_Para.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                processParameter.Help = value;
            }
        }

        //	Reference
        if (customProcessParameter.AD_Reference_ID > 0)
        {
            processParameter.AD_Reference_ID = customProcessParameter.AD_Reference_ID;
        }

        //	Reference Key
        if (customProcessParameter.AD_Reference_Value_ID > 0)
        {
            processParameter.AD_Reference_Value_ID = customProcessParameter.AD_Reference_Value_ID;
        }

        //	Mandatory
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.IsMandatory))
        {
            processParameter.IsMandatory = customProcessParameter.IsMandatory == "Y" ? "Y" : "N";
        }

        //	Validation Rule
        if (customProcessParameter.AD_Val_Rule_ID > 0)
        {
            processParameter.AD_Val_Rule_ID = customProcessParameter.AD_Val_Rule_ID;
        }

        //	Merge or overwrite
        if (overwrite)
        {
            //	Sequence
            processParameter.SeqNo = customProcessParameter.SeqNo;
            //	Active
            processParameter.SetIsActive(customProcessParameter.IsActive == "Y");
        }
        else
        {
            //	Sequence
            if (customProcessParameter.SeqNo > 0)
            {
                processParameter.SeqNo = customProcessParameter.SeqNo;
            }
        }

        //	Active
        processParameter.SetIsActive(customProcessParameter.IsActive == "Y");
        //	Default Logic
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.DefaultValue))
        {
            processParameter.DefaultValue = customProcessParameter.DefaultValue;
        }

        //	Default value to
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.DefaultValue2))
        {
            processParameter.DefaultValue2 = customProcessParameter.DefaultValue2;
        }

        //	Range
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.IsRange))
        {
            processParameter.IsRange = customProcessParameter.IsRange == "Y" ? "Y" : "N";
        }

        //	Display Logic
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.DisplayLogic))
        {
            processParameter.DisplayLogic = customProcessParameter.DisplayLogic;
        }

        //	Read Only Logic
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.ReadOnlyLogic))
        {
            processParameter.ReadOnlyLogic = customProcessParameter.ReadOnlyLogic;
        }

        //	Information Only
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.IsInfoOnly))
        {
            processParameter.IsInfoOnly = customProcessParameter.IsInfoOnly == "Y" ? "Y" : "N";
        }

        //	Value Format
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.VFormat))
        {
            processParameter.VFormat = customProcessParameter.VFormat;
        }

        //	Min Value
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.ValueMin))
        {
            processParameter.ValueMin = customProcessParameter.ValueMin;
        }

        //	Max Value
        if (!global::Compiere.Util.Util.IsEmpty(customProcessParameter.ValueMax))
        {
            processParameter.ValueMax = customProcessParameter.ValueMax;
        }
    }

    /// <summary>
    /// Merge browse field with custom browse field.
    /// </summary>
    /// <param name="browseField">Field row.</param>
    /// <param name="customBrowseField">Custom field row.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    private void mergeBrowseField(X_AD_Browse_Field browseField, X_AD_BrowseFieldCustom customBrowseField,
        bool overwrite)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.Name))
        {
            browseField.Name = customBrowseField.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.Description))
        {
            browseField.Description = customBrowseField.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.Help))
        {
            browseField.Help = customBrowseField.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customBrowseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browseField.Name = value;
            }

            //	Description
            value = customBrowseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browseField.Description = value;
            }

            //	Help
            value = customBrowseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = browseField.Get_Translation(I_AD_Browse_Field.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                browseField.Help = value;
            }
        }

        //	Reference
        if (customBrowseField.AD_Reference_ID > 0)
        {
            browseField.AD_Reference_ID = customBrowseField.AD_Reference_ID;
        }

        //	Reference Key
        if (customBrowseField.AD_Reference_Value_ID > 0)
        {
            browseField.AD_Reference_Value_ID = customBrowseField.AD_Reference_Value_ID;
        }

        //	Mandatory
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.IsMandatory))
        {
            browseField.IsMandatory = customBrowseField.IsMandatory == "Y" ? "Y" : "N";
        }

        //	Validation Rule
        if (customBrowseField.AD_Val_Rule_ID > 0)
        {
            browseField.AD_Val_Rule_ID = customBrowseField.AD_Val_Rule_ID;
        }

        //	Merge or overwrite
        if (overwrite)
        {
            //	Sequence
            browseField.SeqNo = customBrowseField.SeqNo;
            browseField.SeqNoGrid = customBrowseField.SeqNoGrid;
            browseField.SetIsActive(customBrowseField.IsActive == "Y");
            browseField.IsDisplayed = customBrowseField.IsDisplayed == "Y" ? "Y" : "N";
            browseField.IsQueryCriteria = customBrowseField.IsQueryCriteria == "Y" ? "Y" : "N";
            browseField.IsOrderBy = customBrowseField.IsOrderBy == "Y" ? "Y" : "N";
            browseField.SortNo = customBrowseField.SortNo;
        }
        else
        {
            //	Sequence
            if (customBrowseField.SeqNo > 0)
            {
                browseField.SeqNo = customBrowseField.SeqNo;
                browseField.SeqNoGrid = customBrowseField.SeqNoGrid;
            }

            if (customBrowseField.SeqNoGrid > 0)
            {
                browseField.SeqNoGrid = customBrowseField.SeqNoGrid;
            }

            if (customBrowseField.IsActive == "Y")
            {
                browseField.SetIsActive(true);
            }

            if (customBrowseField.IsQueryCriteria == "Y")
            {
                browseField.IsQueryCriteria = "Y";
            }
        }

        //	Default Logic
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.DefaultValue))
        {
            browseField.DefaultValue = customBrowseField.DefaultValue;
        }

        //	Default value to
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.DefaultValue2))
        {
            browseField.DefaultValue2 = customBrowseField.DefaultValue2;
        }

        //	Range
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.IsRange))
        {
            browseField.IsRange = customBrowseField.IsRange == "Y" ? "Y" : "N";
        }

        //	Display Logic
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.DisplayLogic))
        {
            browseField.DisplayLogic = customBrowseField.DisplayLogic;
        }

        //	Read Only Logic
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.ReadOnlyLogic))
        {
            browseField.ReadOnlyLogic = customBrowseField.ReadOnlyLogic;
        }

        //	Information Only
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.IsInfoOnly))
        {
            browseField.IsInfoOnly = customBrowseField.IsInfoOnly == "Y" ? "Y" : "N";
        }

        //	Value Format
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.VFormat))
        {
            browseField.VFormat = customBrowseField.VFormat;
        }

        //	Min Value
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.ValueMin))
        {
            browseField.ValueMin = customBrowseField.ValueMin;
        }

        //	Max Value
        if (!global::Compiere.Util.Util.IsEmpty(customBrowseField.ValueMax))
        {
            browseField.ValueMax = customBrowseField.ValueMax;
        }

        //	Axis Column
        if (customBrowseField.Axis_Column_ID > 0)
        {
            browseField.Axis_Column_ID = customBrowseField.Axis_Column_ID;
        }

        //	Parent Axis Column
        if (customBrowseField.Axis_Parent_Column_ID > 0)
        {
            browseField.Axis_Parent_Column_ID = customBrowseField.Axis_Parent_Column_ID;
        }
    }

    /// <summary>
    /// Merge field with custom field.
    /// </summary>
    /// <param name="field">Field.</param>
    /// <param name="customField">Custom field row.</param>
    /// <param name="overwrite">Whether the custom values overwrite the base ones.</param>
    private void mergeField(MField field, X_AD_FieldCustom customField, bool overwrite)
    {
        //	Name
        if (!global::Compiere.Util.Util.IsEmpty(customField.Name))
        {
            field.Name = customField.Name;
        }

        //	Description
        if (!global::Compiere.Util.Util.IsEmpty(customField.Description))
        {
            field.Description = customField.Description;
        }

        //	Help
        if (!global::Compiere.Util.Util.IsEmpty(customField.Help))
        {
            field.Help = customField.Help;
        }

        //	Translation
        if (!Language.IsBaseLanguage(language))
        {
            //	Name
            var value = customField.Get_Translation(I_AD_Field.COLUMNNAME_Name, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = field.Get_Translation(I_AD_Field.COLUMNNAME_Name, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                field.Name = value;
            }

            //	Description
            value = customField.Get_Translation(I_AD_Field.COLUMNNAME_Description, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = field.Get_Translation(I_AD_Field.COLUMNNAME_Description, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                field.Description = value;
            }

            //	Help
            value = customField.Get_Translation(I_AD_Field.COLUMNNAME_Help, language);
            if (global::Compiere.Util.Util.IsEmpty(value))
            {
                value = field.Get_Translation(I_AD_Field.COLUMNNAME_Help, language);
            }

            if (!global::Compiere.Util.Util.IsEmpty(value))
            {
                field.Help = value;
            }
        }

        //	Sequence
        if (overwrite)
        {
            field.SeqNo = customField.SeqNo;
            //	Grid Sequence
            field.SeqNoGrid = customField.SeqNoGrid;
            //	Active
            field.SetIsActive(customField.IsActive == "Y");
        }
        else
        {
            if (customField.SeqNo > 0)
            {
                field.SeqNo = customField.SeqNo;
            }

            if (customField.SeqNoGrid > 0)
            {
                field.SeqNoGrid = customField.SeqNoGrid;
            }

            if (customField.IsActive == "Y")
            {
                field.SetIsActive(true);
            }
        }

        //	Is Displayed
        field.IsDisplayed = customField.IsDisplayed == "Y" ? "Y" : "N";
        //	Is Embedded
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsEmbedded))
        {
            field.IsEmbedded = customField.IsEmbedded == "Y" ? "Y" : "N";
        }

        //	Field Group
        if (customField.AD_FieldGroup_ID > 0)
        {
            field.AD_FieldGroup_ID = customField.AD_FieldGroup_ID;
        }

        //	Displayed in grid
        field.IsDisplayedGrid = customField.IsDisplayedGrid == "Y" ? "Y" : "N";
        //	Read Only
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsReadOnly))
        {
            field.IsReadOnly = customField.IsReadOnly == "Y" ? "Y" : "N";
        }

        //	Updateable
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsAllowCopy))
        {
            field.IsAllowCopy = customField.IsAllowCopy == "Y" ? "Y" : "N";
        }

        //	Display Logic
        if (!global::Compiere.Util.Util.IsEmpty(customField.DisplayLogic))
        {
            field.DisplayLogic = customField.DisplayLogic;
        }

        //	Encrypted
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsEncrypted))
        {
            field.IsEncrypted = customField.IsEncrypted == "Y" ? "Y" : "N";
        }

        //	Same Line
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsSameLine))
        {
            field.IsSameLine = customField.IsSameLine == "Y" ? "Y" : "N";
        }

        //	Record Sort No
        if (customField.SortNo > 0)
        {
            field.SortNo = customField.SortNo;
        }

        //	Obscure
        if (!global::Compiere.Util.Util.IsEmpty(customField.ObscureType))
        {
            field.ObscureType = customField.ObscureType;
        }

        //	Heading
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsHeading))
        {
            field.IsHeading = customField.IsHeading == "Y" ? "Y" : "N";
        }

        //	Field Only
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsFieldOnly))
        {
            field.IsFieldOnly = customField.IsFieldOnly == "Y" ? "Y" : "N";
        }

        //	Field Definition
        if (customField.AD_FieldDefinition_ID > 0)
        {
            field.AD_FieldDefinition_ID = customField.AD_FieldDefinition_ID;
        }

        //	Reference
        if (customField.AD_Reference_ID > 0)
        {
            field.AD_Reference_ID = customField.AD_Reference_ID;
        }

        //	Reference Key
        if (customField.AD_Reference_Value_ID > 0)
        {
            field.AD_Reference_Value_ID = customField.AD_Reference_Value_ID;
        }

        //	Validation Rule
        if (customField.AD_Val_Rule_ID > 0)
        {
            field.AD_Val_Rule_ID = customField.AD_Val_Rule_ID;
        }

        //	Mandatory
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsMandatory))
        {
            field.IsMandatory = customField.IsMandatory;
        }

        //	Image
        if (customField.AD_Image_ID > 0)
        {
            field.AD_Image_ID = customField.AD_Image_ID;
        }

        //	Default Logic
        if (!global::Compiere.Util.Util.IsEmpty(customField.DefaultValue))
        {
            field.DefaultValue = customField.DefaultValue;
        }

        //	Quick Entry
        if (!global::Compiere.Util.Util.IsEmpty(customField.IsQuickEntry))
        {
            field.IsQuickEntry = customField.IsQuickEntry == "Y" ? "Y" : "N";
        }

        //	Default Logic
        if (!global::Compiere.Util.Util.IsEmpty(customField.InfoFactoryClass))
        {
            field.InfoFactoryClass = customField.InfoFactoryClass;
        }

        //	Context Info
        if (customField.AD_ContextInfo_ID > 0)
        {
            field.AD_ContextInfo_ID = customField.AD_ContextInfo_ID;
        }
    }

    /// <summary>
    /// Reads one browse row by id (Java's <c>MBrowse.get(ctx, id)</c>).
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The row, or <see langword="null"/>.</returns>
    private X_AD_Browse? GetBrowseRow(int browseId)
        => new Query(context, I_AD_Browse.Table_Name, I_AD_Browse.COLUMNNAME_AD_Browse_ID + " = ?", null)
            .SetParameters(browseId)
            .First<X_AD_Browse>();

    /// <summary>
    /// Reads the fields of a browse (Java's <c>MBrowse.getFields()</c>).
    /// </summary>
    /// <param name="browseId">Browse id.</param>
    /// <returns>The active fields ordered by sequence.</returns>
    private List<X_AD_Browse_Field> GetBrowseRows(int browseId)
        => new Query(context, I_AD_Browse_Field.Table_Name, I_AD_Browse_Field.COLUMNNAME_AD_Browse_ID + "=?", null)
            .SetParameters(browseId)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_AD_Browse_Field.COLUMNNAME_SeqNo)
            .List<X_AD_Browse_Field>();

    /// <summary>
    /// Clones a generated browse row (Java's <c>MBrowse.getDuplicated()</c>).
    /// </summary>
    /// <param name="browse">Browse row.</param>
    /// <returns>The clone.</returns>
    private static X_AD_Browse Duplicate(X_AD_Browse browse) => (X_AD_Browse)browse.ShallowClone();

    /// <summary>
    /// Clones a generated browse-field row (Java's <c>MBrowseField.getDuplicated()</c>).
    /// </summary>
    /// <param name="field">Browse-field row.</param>
    /// <returns>The clone.</returns>
    private static X_AD_Browse_Field Duplicate(X_AD_Browse_Field field) => (X_AD_Browse_Field)field.ShallowClone();

    /// <summary>
    /// Reads the custom tabs of a custom window (Java's <c>MWindowCustom.getTabs()</c>).
    /// </summary>
    /// <param name="customWindow">Custom window row.</param>
    /// <returns>The active custom tabs.</returns>
    private List<X_AD_TabCustom> GetCustomTabs(X_AD_WindowCustom customWindow)
        => new Query(context, I_AD_TabCustom.Table_Name,
                I_AD_TabCustom.COLUMNNAME_AD_WindowCustom_ID + " = ?", null)
            .SetParameters(customWindow.AD_WindowCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_TabCustom>();

    /// <summary>
    /// Reads the custom parameters of a custom process (Java's <c>MProcessCustom.getParameters()</c>).
    /// </summary>
    /// <param name="customProcess">Custom process row.</param>
    /// <returns>The active custom parameters.</returns>
    private List<X_AD_ProcessParaCustom> GetCustomParameters(X_AD_ProcessCustom customProcess)
        => new Query(context, I_AD_ProcessParaCustom.Table_Name,
                I_AD_ProcessParaCustom.COLUMNNAME_AD_ProcessCustom_ID + " = ?", null)
            .SetParameters(customProcess.AD_ProcessCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ProcessParaCustom>();

    /// <summary>
    /// Reads the custom fields of a custom tab (Java's <c>MTabCustom.getFields()</c>).
    /// </summary>
    /// <param name="customTab">Custom tab row.</param>
    /// <returns>The active custom fields.</returns>
    private List<X_AD_FieldCustom> GetCustomFields(X_AD_TabCustom customTab)
        => new Query(context, I_AD_FieldCustom.Table_Name,
                I_AD_FieldCustom.COLUMNNAME_AD_TabCustom_ID + " = ?", null)
            .SetParameters(customTab.AD_TabCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_FieldCustom>();

    /// <summary>
    /// Reads the custom fields of a custom browse (Java's <c>MBrowseCustom.getFields()</c>).
    /// </summary>
    /// <param name="customBrowse">Custom browse row.</param>
    /// <returns>The active custom fields.</returns>
    private List<X_AD_BrowseFieldCustom> GetCustomBrowseFields(X_AD_BrowseCustom customBrowse)
        => new Query(context, I_AD_BrowseFieldCustom.Table_Name,
                I_AD_BrowseFieldCustom.COLUMNNAME_AD_BrowseCustom_ID + " = ?", null)
            .SetParameters(customBrowse.AD_BrowseCustom_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_BrowseFieldCustom>();
}

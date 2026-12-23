using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Server Process Template.
/// Port of <c>org.compiere.process.SvrProcess</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>ArrayList</c> →
/// <see cref="List{T}"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>.</item>
/// <item><c>Class.forName</c> and <c>getDeclaredConstructor().newInstance()</c> → <see cref="Type.GetType(string, bool)"/>
/// with an assembly lookup of this class as fallback, plus <see cref="Activator.CreateInstance(Type)"/>; the reflection
/// lookups are the same ones Java performs, so a class that is not on disk still fails at the same point.</item>
/// <item><c>ASPUtil</c> (<c>org.spin.util.ASPUtil</c>) is not ported: <c>ASPUtil.getProcess</c> becomes
/// <see cref="MProcess.Get"/>, and <c>ASPUtil.getProcessParameters</c> becomes
/// <see cref="MProcess.GetASPParameters"/>, which applies the same client Application Support filter and returns the
/// plain parameters when the client does not use ASP.</item>
/// <item>Java's checked <c>SQLException</c> and its <c>Throwable</c> catch have no checked-exception counterpart here;
/// the affected blocks catch <see cref="Exception"/>. <c>RuntimeException</c> → <see cref="SystemException"/>.</item>
/// <item><c>GardenWorldCleanup.class.getClassLoader()</c> (the server-side fallback of the print-document lookup) is not
/// ported; the assembly of this class is used as the loader fallback instead.</item>
/// <item><c>org.eevolution.form.VPrintDocument</c> and <c>WPrintDocument</c> (the implementations of
/// <see cref="IPrintDocument"/>) are not ported, so <see cref="GetPrintDocumentImplementation"/> resolves the port's
/// conventional names <c>Compiere.Form.VPrintDocument</c> / <c>Compiere.Form.WPrintDocument</c> and throws when neither
/// type exists. The <c>printDocument</c> overloads are kept unchanged so the gap surfaces at call time, exactly where
/// Java would report a missing class.</item>
/// </list>
/// </remarks>
public abstract class SvrProcess : ProcessCall
{
    /// <summary>Server Process. Note that the class is initiated by startProcess.</summary>
    public SvrProcess()
    {
        // Java initializes the field with CLogger.getCLogger(getClass()); a field initializer cannot use this.GetType(),
        // so the same value is produced here, which keeps subclass loggers named after the subclass.
        log = CLogger.GetCLogger(GetType());
    }

    private IDictionary<string, object?> ctx = null!;
    private ProcessInfo processInfo = null!;

    /// <summary>Logger.</summary>
    protected CLogger log;

    /// <summary>Is the Object locked.</summary>
    private bool locked;

    /// <summary>Locked Object.</summary>
    private PO? lockedObject;

    /// <summary>Process Main transaction.</summary>
    private Trx? transaction;

    /// <summary>Common Error Message.</summary>
    protected static string MESSAGE_SaveErrorRowNotFound = "@SaveErrorRowNotFound@";

    /// <summary>Common Error Message.</summary>
    protected static string MESSAGE_InvalidArguments = "@InvalidArguments@";

    /// <summary>Common Error Message.</summary>
    protected static string MESSAGE_FillMandatory = "@FillMandatory@";

    /// <summary>
    /// Start the process.
    /// Calls the abstract methods <c>process</c>.
    /// It should only return false, if the function could not be performed
    /// as this causes the process to abort.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="pi">Process Info.</param>
    /// <param name="trx">Transaction.</param>
    /// <returns><see langword="true"/> if the next process should be performed.</returns>
    /// <remarks>
    /// Java declares this method <c>final</c>, so it is not virtual here.
    /// </remarks>
    public bool StartProcess(IDictionary<string, object?> ctx, ProcessInfo pi, Trx trx)
    {
        //  Preparation
        this.ctx = ctx ?? Env.GetCtx();
        processInfo = pi;
        transaction = trx;
        //***	Trx
        var localTrx = transaction is null;
        if (localTrx)
        {
            transaction = Trx.Get(Trx.CreateTrxName("SvrProcess"), true)
                          ?? throw new SystemException("Cannot create transaction");
        }

        //
        Lock();

        var success = Process();
        //
        if (localTrx)
        {
            var mainTransaction = transaction;
            if (mainTransaction is not null)
            {
                if (success)
                {
                    try
                    {
                        mainTransaction.Commit(true);
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Severe, "Commit failed.", e);
                        processInfo.AddSummary("Commit Failed.");
                        processInfo.SetError(true);
                    }
                }
                else
                {
                    mainTransaction.Rollback();
                }

                mainTransaction.Close();
            }

            transaction = null;
        }

        Unlock();

        // outside transaction processing [ teo_sarca, 1646891 ]
        PostProcess(!processInfo.IsError());

        return !processInfo.IsError();
    }   //  startProcess

    /**************************************************************************
     *  Process
     *  @return true if success
     */
    private bool Process()
    {
        string? msg = "";  //#285
        var success = true;
        try
        {
            //	FR [ 325 ]
            //	Load Parameters
            GetParameter();
            //	FR [ 326 ]
            ValidateParameter();
            //	Prepare
            Prepare();
            msg = DoIt();
        }
        catch (Exception e)
        {
            msg = e.Message;
            if (msg is null)
            {
                msg = e.ToString();
            }

            var cause = e.InnerException;
            var logMsg = msg ?? "";
            if (cause is not null)
            {
                log.Log(LogLevel.Severe, logMsg, cause);
            }
            else
            {
                log.Log(LogLevel.Severe, logMsg, e);
            }

            success = false;
            //	throw new RuntimeException(e);
        }

        //transaction should rollback if there are error in process
        if (msg is not null && msg.Contains("@Error@", StringComparison.Ordinal)) // #285 msg could be null
        {
            success = false;
        }

        //	Parse Variables
        msg = Msg.ParseTranslation(ctx, msg);
        processInfo.SetSummary(msg, !success);

        return success;
    }   //  process

    /// <summary>
    /// Validate Parameters.
    /// </summary>
    /// <remarks>
    /// Java reads the process and its parameters through <c>ASPUtil</c>; see the type remarks for the substitution.
    /// The Java lambda over the parameter list becomes a <c>foreach</c>.
    /// </remarks>
    private void ValidateParameter()
    {
        var process = MProcess.Get(GetCtx(), processInfo.GetAD_Process_ID());
        //	No have parameter
        if (process.GetID() == 0)
        {
            return;
        }

        //
        var errorMsg = new StringBuilder();
        //	Loop over parameter, find a mandatory parameter
        foreach (var parameter in process.GetASPParameters())
        {
            if (parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsMandatory)
                && parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsActive)
                && global::Compiere.Util.Util.IsEmpty(parameter.DisplayLogic))
            {
                var columnName = parameter.ColumnName;
                ProcessInfoParameter? infoParameter = columnName is null ? null : GetInfoParameter(columnName);
                if (infoParameter is null
                    || infoParameter.GetParameter() is null
                    || (DisplayType.IsID(parameter.AD_Reference_ID)
                        && ((infoParameter.GetParameter() is string && infoParameter.GetParameterAsString() is null)
                            || (infoParameter.GetParameter() is decimal or int or long or double or float
                                && infoParameter.GetParameterAsInt() < 0)))
                    || (DisplayType.IsText(parameter.AD_Reference_ID)
                        && (infoParameter.GetParameterAsString() is null
                            || infoParameter.GetParameterAsString()!.Length == 0)))
                {
                    if (errorMsg.Length > 0)
                    {
                        errorMsg.Append(", ");
                    }

                    //
                    errorMsg.Append('@').Append(parameter.ColumnName).Append('@');
                }
            }
        }

        //	throw exception
        if (errorMsg.Length > 0)
        {
            throw new AdempiereException(MESSAGE_FillMandatory + errorMsg.ToString());
        }
    }

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// FR [ 325 ]
    /// Use custom method like
    /// <code>
    /// getParameter(String parameterName);
    /// getParameterAsBigDecimal(String parameterName);
    /// getParameterAsBoolean(String parameterName);
    /// getParameterAsInt(String parameterName);
    /// getParameterAsString(String parameterName);
    /// getParameterAsTimestamp(String parameterName);
    /// getParameterTo(String parameterName);
    /// getParameterToAsBigDecimal(String parameterName);
    /// getParameterToAsBoolean(String parameterName);
    /// getParameterToAsInt(String parameterName);
    /// getParameterToAsString(String parameterName);
    /// getParameterToAsTimestamp(String parameterName);
    /// </code>
    /// For a simple Selection based in keys
    /// <code>
    /// getSelectionKeys();
    /// </code>
    /// For Smart Browser
    /// <code>
    /// getSelection(int key, String columnName);
    /// getSelectionAsBigDecimal(int key, String columnName);
    /// getSelectionAsBoolean(int key, String columnName);
    /// getSelectionAsInt(int key, String columnName);
    /// getSelectionAsString(int key, String columnName);
    /// getSelectionAsTimestamp(int key, String columnName);
    /// </code>
    /// </summary>
    protected abstract void Prepare();

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (variables are parsed).</returns>
    /// <remarks>
    /// Java declares <c>throws Exception</c>; C# has no checked exceptions, so the implementation may throw any
    /// exception, which <see cref="Process"/> catches. Java's <c>String</c> may be <see langword="null"/> (#285), which
    /// is why the return type is nullable.
    /// </remarks>
    protected abstract string? DoIt();

    /// <summary>
    /// Post process actions (outside trx).
    /// Please note that at this point the transaction is committed so
    /// you can't rollback.
    /// This method is useful if you need to do some custom work when
    /// the process complete the work (e.g. open some windows).
    /// </summary>
    /// <param name="success">true if the process was success.</param>
    protected virtual void PostProcess(bool success)
    {
    }

    /// <summary>
    /// Commit.
    /// </summary>
    /// <remarks>Java marks this method deprecated in favour of <see cref="CommitEx"/>.</remarks>
    protected virtual void Commit()
    {
        if (transaction is not null)
        {
            transaction.Commit();
        }
    }   //	commit

    /// <summary>
    /// Commit and throw exception if error.
    /// </summary>
    /// <remarks>Java declares <c>throws SQLException</c>; the port propagates the provider exception.</remarks>
    protected virtual void CommitEx()
    {
        if (transaction is not null)
        {
            transaction.Commit(true);
        }
    }

    /// <summary>
    /// Rollback.
    /// </summary>
    protected virtual void Rollback()
    {
        if (transaction is not null)
        {
            transaction.Rollback();
        }
    }   //	rollback

    /**************************************************************************
     * 	Lock Object.
     * 	Needs to be explicitly called. Unlock is automatic.
     *	@param po object
     *	@return true if locked
     */
    protected virtual bool LockObject(PO? po)
    {
        //	Unlock existing
        if (locked || lockedObject is not null)
        {
            UnlockObject();
        }

        //	Nothing to lock
        if (po is null)
        {
            return false;
        }

        lockedObject = po;
        locked = po.Lock();
        return locked;
    }   //	lockObject

    /// <summary>
    /// Is an object Locked?
    /// </summary>
    /// <returns>true if object locked.</returns>
    protected virtual bool IsLocked() => locked;   //	isLocked

    /// <summary>
    /// Unlock Object.
    /// Is automatically called at the end of process.
    /// </summary>
    /// <returns>true if unlocked or if there was nothing to unlock.</returns>
    protected virtual bool UnlockObject()
    {
        var success = true;
        if (locked || lockedObject is not null)
        {
            // Java dereferences the object directly; the pair is only ever set together in LockObject.
            success = lockedObject!.Unlock(null);
        }

        locked = false;
        lockedObject = null;
        return success;
    }   //	unlock

    /**************************************************************************
     *  Get Process Info
     *  @return Process Info
     */
    public virtual ProcessInfo GetProcessInfo() => processInfo;   //  getProcessInfo

    /// <summary>
    /// Get Properties.
    /// </summary>
    /// <returns>Properties.</returns>
    /// <remarks>
    /// Java returns the field, which is <see langword="null"/> until <see cref="StartProcess"/> assigned it; the field is
    /// declared non-nullable here (with a <c>null!</c> initializer) so callers do not need null checks, and using it
    /// before <see cref="StartProcess"/> fails the same way Java fails.
    /// </remarks>
    public virtual IDictionary<string, object?> GetCtx() => ctx;   //  getCtx

    /// <summary>
    /// Get Name/Title.
    /// </summary>
    /// <returns>Name.</returns>
    protected virtual string? GetName() => processInfo.GetTitle();   //  getName

    /// <summary>
    /// Get Process Instance.
    /// </summary>
    /// <returns>Process Instance.</returns>
    protected virtual int GetAD_PInstance_ID() => processInfo.GetAD_PInstance_ID();   //  getAD_PInstance_ID

    /// <summary>
    /// Get Table_ID.
    /// </summary>
    /// <returns>AD_Table_ID.</returns>
    protected virtual int GetTable_ID() => processInfo.GetTable_ID();   //  getRecord_ID

    /// <summary>
    /// Get Record_ID.
    /// </summary>
    /// <returns>Record_ID.</returns>
    protected virtual int GetRecord_ID() => processInfo.GetRecord_ID();   //  getRecord_ID

    /// <summary>
    /// Get AD_User_ID.
    /// </summary>
    /// <returns>AD_User_ID of Process owner or -1 if not found.</returns>
    /// <remarks>
    /// Java reads the nullable generated values through <c>ProcessInfo</c>'s nullable getters; the port exposes those as
    /// <c>GetAD_User_IDOrNull()</c> / <c>GetAD_Client_IDOrNull()</c>.
    /// Java catches <c>SQLException</c>; the port catches <see cref="Exception"/>.
    /// </remarks>
    protected virtual int GetAD_User_ID()
    {
        if (processInfo.GetAD_User_IDOrNull() is null || processInfo.GetAD_Client_IDOrNull() is null)
        {
            const string sql = "SELECT AD_User_ID, AD_Client_ID FROM AD_PInstance WHERE AD_PInstance_ID=?";
            try
            {
                using var preparedStatement = DB.PrepareStatement(
                    sql, new object?[] { processInfo.GetAD_PInstance_ID() }, Get_TrxName());
                using var resultSet = preparedStatement.ExecuteReader();
                if (resultSet.Read())
                {
                    processInfo.SetAD_User_ID(resultSet.GetInt32(0));
                    processInfo.SetAD_Client_ID(resultSet.GetInt32(1));
                }
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
            }
            // Java's finally calls DB.close(resultSet, preparedStatement); the using declarations dispose both.
        }

        if (processInfo.GetAD_User_IDOrNull() is int userId)
        {
            return userId;
        }

        return -1;
    }   //  getAD_User_ID

    /// <summary>
    /// Get AD_User_ID.
    /// </summary>
    /// <returns>AD_User_ID of Process owner.</returns>
    protected virtual int GetAD_Client_ID()
    {
        if (processInfo.GetAD_Client_IDOrNull() is null)
        {
            GetAD_User_ID();	//	sets also Client
            if (processInfo.GetAD_Client_IDOrNull() is null)
            {
                return 0;
            }
        }

        return processInfo.GetAD_Client_IDOrNull() ?? 0;
    }   //	getAD_Client_ID

    /// <summary>
    /// FR [ 244 ]
    /// Is Selection or is standard process.
    /// </summary>
    /// <returns>Whether this process has a selection.</returns>
    protected virtual bool IsSelection() => processInfo.IsSelection();

    /// <summary>
    /// Get Selection keys (used just for key without values).
    /// </summary>
    /// <returns>The selection keys, or <see langword="null"/>.</returns>
    public virtual List<int>? GetSelectionKeys() => processInfo.GetSelectionKeys();

    /// <summary>
    /// Get Selection values from process info.
    /// </summary>
    /// <returns>The selection values, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>LinkedHashMap</c> → <see cref="Dictionary{TKey,TValue}"/>; see the ProcessInfo remarks.</remarks>
    public virtual Dictionary<int, Dictionary<string, object?>>? GetSelectionValues() => processInfo.GetSelectionValues();

    /// <summary>
    /// get instances from selection.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The instances of the selected records.</returns>
    /// <remarks>Java returns <c>List&lt;?&gt;</c> and declares <c>throws AdempiereException</c>.</remarks>
    public virtual List<PO> GetInstancesForSelection(string? trxName) => processInfo.GetInstancesForSelection(trxName);

    /// <summary>
    /// get instance from table id of process info.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The instance, or <see langword="null"/>.</returns>
    /// <remarks>Java declares <c>throws AdempiereException</c>.</remarks>
    public virtual PO? GetInstance(string? trxName) => processInfo.GetInstance(trxName);

    /**************************************************************************
     * 	Get Parameter
     *	@return parameter
     *	FR [ 325 ] Is preferable use any of getParameter(String) method
     */
    /// <remarks>
    /// Java can return <see langword="null"/> when the database load found nothing; the port returns an empty array in
    /// that case, so subclass loops do not need a null check (Java would throw a <c>NullPointerException</c>).
    /// </remarks>
    protected virtual ProcessInfoParameter[] GetParameter()
    {
        var parameter = processInfo.GetParameter();
        if (parameter is null)
        {
            ProcessInfoUtil.SetParameterFromDB(processInfo);
            parameter = processInfo.GetParameter();
        }

        return parameter ?? [];
    }   //	getParameter

    /// <summary>
    /// Get Parameter from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>The parameter, or <see langword="null"/>.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual ProcessInfoParameter? GetInfoParameter(string parameterName)
        => processInfo.GetInfoParameter(parameterName);

    /// <summary>
    /// Get a Parameter from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>Object with parameter value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual object? GetParameter(string parameterName) => processInfo.GetParameter(parameterName);

    /// <summary>
    /// Get a parameter like BigDecimal from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>BigDecimal with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual decimal? GetParameterAsBigDecimal(string parameterName)
        => processInfo.GetParameterAsBigDecimal(parameterName);

    /// <summary>
    /// Get a parameter like boolean from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>boolean with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual bool GetParameterAsBoolean(string parameterName)
        => processInfo.GetParameterAsBoolean(parameterName);

    /// <summary>
    /// Get a parameter like int from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>int with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual int GetParameterAsInt(string parameterName) => processInfo.GetParameterAsInt(parameterName);

    /// <summary>
    /// Get a parameter like String from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>String with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual string? GetParameterAsString(string parameterName)
        => processInfo.GetParameterAsString(parameterName);

    /// <summary>
    /// Get a parameter like Timestamp from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>Timestamp with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual DateTime? GetParameterAsTimestamp(string parameterName)
        => processInfo.GetParameterAsTimestamp(parameterName);

    /// <summary>
    /// Get a Parameter To from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>Object with parameter value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual object? GetParameterTo(string parameterName) => processInfo.GetParameterTo(parameterName);

    /// <summary>
    /// Get a parameter to like BigDecimal from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>BigDecimal with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual decimal? GetParameterToAsBigDecimal(string parameterName)
        => processInfo.GetParameterToAsBigDecimal(parameterName);

    /// <summary>
    /// Get a parameter to like boolean from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>boolean with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual bool GetParameterToAsBoolean(string parameterName)
        => processInfo.GetParameterToAsBoolean(parameterName);

    /// <summary>
    /// Get a parameter to like int from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>int with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual int GetParameterToAsInt(string parameterName) => processInfo.GetParameterToAsInt(parameterName);

    /// <summary>
    /// Get a parameter to like String from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>String with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual string? GetParameterToAsString(string parameterName)
        => processInfo.GetParameterToAsString(parameterName);

    /// <summary>
    /// Get a parameter like Timestamp from Name.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <returns>Timestamp with value.</returns>
    /// <remarks>FR [ 325 ].</remarks>
    public virtual DateTime? GetParameterToAsTimestamp(string parameterName)
        => processInfo.GetParameterToAsTimestamp(parameterName);

    /***************************************************
     * Get Selection Values                            *
     * FR [ 352 ]                                      *
     ***************************************************/

    /// <summary>
    /// Get a value of selection from a key.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public virtual object? GetSelection(int key, string columnName) => processInfo.GetSelection(key, columnName);

    /// <summary>
    /// Get a selection value like BigDecimal from key and column name.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>BigDecimal with value.</returns>
    /// <remarks>FR [ 352 ].</remarks>
    public virtual decimal? GetSelectionAsBigDecimal(int key, string columnName)
        => processInfo.GetSelectionAsBigDecimal(key, columnName);

    /// <summary>
    /// Get a selection value like boolean from key and column name.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>boolean with value.</returns>
    /// <remarks>FR [ 352 ].</remarks>
    public virtual bool GetSelectionAsBoolean(int key, string columnName)
        => processInfo.GetSelectionAsBoolean(key, columnName);

    /// <summary>
    /// Get a selection value like int from key and column name.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>int with value.</returns>
    /// <remarks>FR [ 352 ].</remarks>
    public virtual int GetSelectionAsInt(int key, string columnName)
        => processInfo.GetSelectionAsInt(key, columnName);

    /// <summary>
    /// Get a selection value like String from key and column name.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>String with value.</returns>
    /// <remarks>FR [ 352 ].</remarks>
    public virtual string? GetSelectionAsString(int key, string columnName)
        => processInfo.GetSelectionAsString(key, columnName);

    /// <summary>
    /// Get a selection value like Timestamp from key and column name.
    /// </summary>
    /// <param name="key">Record/selection key.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>Timestamp with value.</returns>
    /// <remarks>FR [ 352 ].</remarks>
    public virtual DateTime? GetSelectionAsTimestamp(int key, string columnName)
        => processInfo.GetSelectionAsTimestamp(key, columnName);

    /**************************************************************************
     *  Add Log Entry
     *  @param date date or null
     *  @param id record id or 0
     *  @param number number or null
     *  @param msg message or null
     */
    public virtual void AddLog(int id, DateTime? date, decimal? number, string? msg)
    {
        if (processInfo is not null)
        {
            processInfo.AddLog(id, date, number, msg);
        }

        log.Info(id + " - " + date + " - " + number + " - " + msg);
    }   //	addLog

    /// <summary>
    /// Add Log.
    /// </summary>
    /// <param name="msg">Message.</param>
    public virtual void AddLog(string? msg)
    {
        if (msg is not null)
        {
            AddLog(0, null, null, msg);
        }
    }   //	addLog

    /**************************************************************************
     * 	Execute function
     * 	@param className class
     * 	@param methodName method
     * 	@param args arguments
     * 	@return result
     */
    /// <remarks>
    /// <c>Class.forName</c> → <see cref="Type.GetType(string, bool)"/> with an assembly lookup of this class as fallback;
    /// <c>clazz.newInstance()</c> → <see cref="Activator.CreateInstance(Type)"/>; <c>getMethods()</c> →
    /// <see cref="Type.GetMethods()"/>; <c>Method.getName().equals(...)</c> → ordinal string equality; <c>invoke</c> is
    /// the same call. <c>RuntimeException</c> → <see cref="SystemException"/>.
    /// </remarks>
    public virtual object? DoIt(string className, string methodName, object?[]? args)
    {
        try
        {
            //	The dictionary stores the Java class name; JavaClassNameMapper maps org.compiere.* to the port's Compiere.* namespace.
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className, typeof(SvrProcess).Assembly)
                        ?? throw new TypeLoadException("Class not found: " + className);
            var @object = Activator.CreateInstance(clazz);
            var methods = clazz.GetMethods();
            foreach (var method in methods)
            {
                if (string.Equals(method.Name, methodName, StringComparison.Ordinal))
                {
                    return method.Invoke(@object, args);
                }
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "doIt", ex);
            throw new SystemException(ex.Message, ex);
        }

        return null;
    }   //	doIt

    /**************************************************************************
     *  Lock Process Instance
     */
    private void Lock()
    {
        log.Fine("AD_PInstance_ID=" + processInfo.GetAD_PInstance_ID());
        try
        {
            DB.ExecuteUpdate("UPDATE AD_PInstance SET IsProcessing='Y' WHERE AD_PInstance_ID="
                             + processInfo.GetAD_PInstance_ID(), parameters: null, trxName: null);		//	outside trx
        }
        catch (Exception e)
        {
            log.Severe("lock() - " + e.Message);
        }
    }   //  lock

    /// <summary>
    /// Unlock Process Instance.
    /// Update Process Instance DB and write option return message.
    /// </summary>
    /// <remarks>
    /// Java's generated <c>setIsProcessing(false)</c> writes the flag <c>"N"</c>, which is what the property assignment
    /// does here.
    /// </remarks>
    private void Unlock()
    {
        try
        {
            var instance = new MPInstance(GetCtx(), processInfo.GetAD_PInstance_ID(), null);
            if (instance.GetID() == 0)
            {
                log.Log(LogLevel.Severe, "Did not find PInstance " + processInfo.GetAD_PInstance_ID());
                return;
            }

            instance.IsProcessing = "N";
            instance.SetResult(!processInfo.IsError());
            instance.ErrorMsg = processInfo.GetSummary();
            instance.SaveEx();
            log.Fine(instance.ToString());

            ProcessInfoUtil.SaveLogToDB(processInfo);
        }
        catch (Exception e)
        {
            log.Severe("unlock() - " + e.Message);
        }
    }   //  unlock

    /// <summary>
    /// Return the main transaction of the current process.
    /// </summary>
    /// <returns>The transaction name, or <see langword="null"/>.</returns>
    public virtual string? Get_TrxName()
    {
        if (transaction is not null)
        {
            return transaction.TrxName;
        }

        return null;
    }   //	get_TrxName

    /// <summary>The table name of the process table.</summary>
    public virtual string? GetTableName() => processInfo.GetTableName();

    /// <summary>The table name of the selection table.</summary>
    public virtual string? GetTableNameSelection() => processInfo.GetTableNameSelection();

    /// <summary>
    /// Get Table selection Id.
    /// </summary>
    /// <returns>The table selection ID.</returns>
    public virtual int GetTableSelectionId() => processInfo.GetTableSelectionId();

    /// <summary>
    /// get Alias for Table Selection.
    /// </summary>
    /// <returns>The alias.</returns>
    public virtual string? GetAliasForTableSelection() => processInfo.GetAliasForTableSelection();

    /// <summary>
    /// Get the prefix of the alias for the table selection.
    /// </summary>
    /// <returns>The upper-case alias prefix.</returns>
    public virtual string? GetPrefixAliasForTableSelection() => processInfo.GetPrefixAliasForTableSelection();

    /// <summary>
    /// Old compatibility.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="printFormantName">Print format name.</param>
    public virtual void PrintDocument(PO document, string printFormantName)
    {
        PrintDocument(document, MPrintFormat.GetPrintFormat_ID(printFormantName, document.Get_Table_ID(), 0), true);
    }

    /// <summary>
    /// Print document with document type print format.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="askPrint">Whether the user should be asked.</param>
    public virtual void PrintDocument(PO document, bool askPrint)
    {
        var printFormatId = GetPrintFormatId(document);
        if (printFormatId != 0)
        {
            PrintDocument(document, printFormatId, askPrint);
        }
    }

    /// <summary>
    /// Get Print format from document.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <returns>The print format ID, or 0.</returns>
    /// <remarks>
    /// Java calls <c>document.get_ValueAsInt(String)</c>; the port's PO only exposes the index-based variant, so the
    /// column index is resolved first.
    /// </remarks>
    private int GetPrintFormatId(PO document)
    {
        var documentTypeId = document.Get_ValueAsInt(document.GetColumnIndex("C_DocType_ID"));
        if (documentTypeId == 0)
        {
            documentTypeId = document.Get_ValueAsInt(document.GetColumnIndex("C_DocTypeTarget_ID"));
        }

        //	Validate before print
        if (documentTypeId != 0)
        {
            var documentType = MDocType.Get(GetCtx(), documentTypeId);
            return documentType.AD_PrintFormat_ID;
        }

        return 0;
    }

    /// <summary>
    /// Print Document.
    /// </summary>
    /// <param name="document">Document.</param>
    /// <param name="printFormatId">Print format ID.</param>
    /// <param name="askPrint">Whether the user should be asked.</param>
    public virtual void PrintDocument(PO document, int printFormatId, bool askPrint)
    {
        GetPrintDocumentImplementation().Print(document, printFormatId, GetProcessInfo().GetWindowNo(), askPrint);
    }

    /// <summary>
    /// Print document without print format.
    /// </summary>
    /// <param name="documentList">Documents.</param>
    /// <param name="askPrint">Whether the user should be asked.</param>
    public virtual void PrintDocument(List<PO> documentList, bool askPrint)
    {
        if (documentList.Count == 0)
        {
            return;
        }

        var printFormatId = GetPrintFormatId(documentList[0]);
        if (printFormatId != 0)
        {
            PrintDocument(documentList, printFormatId, askPrint);
        }
    }

    /// <summary>
    /// Print a list.
    /// </summary>
    /// <param name="documentList">Documents.</param>
    /// <param name="printFormatId">Print format ID.</param>
    /// <param name="askPrint">Whether the user should be asked.</param>
    public virtual void PrintDocument(List<PO> documentList, int printFormatId, bool askPrint)
    {
        GetPrintDocumentImplementation().Print(documentList, printFormatId, GetProcessInfo().GetWindowNo(), askPrint);
    }

    /// <summary>
    /// Get print document implementation.
    /// </summary>
    /// <returns>The print-document implementation.</returns>
    /// <remarks>
    /// Gap: the Java class names <c>org.eevolution.form.VPrintDocument</c> / <c>org.eevolution.form.WPrintDocument</c>
    /// (implementations of <see cref="IPrintDocument"/>) are not ported, so their port-conventional names
    /// <c>Compiere.Form.VPrintDocument</c> / <c>Compiere.Form.WPrintDocument</c> are resolved reflectively and this
    /// method throws when neither type exists. Java's server branch loads the class through the thread context class
    /// loader and falls back to <c>GardenWorldCleanup</c>'s loader; .NET loads per assembly, so the assembly of this
    /// class replaces both. The client branch throws <c>RuntimeException</c> →
    /// <see cref="SystemException"/>; the server branch throws <c>AdempiereException</c>.
    /// </remarks>
    private IPrintDocument GetPrintDocumentImplementation()
    {
        IPrintDocument printDocument;
        //	OK to print shipments
        if (Ini.IsClient())
        {
            try
            {
                var clazz = Type.GetType("Compiere.Form.VPrintDocument", false)
                            ?? typeof(SvrProcess).Assembly.GetType("Compiere.Form.VPrintDocument", false)
                            ?? throw new TypeLoadException("Class not found: Compiere.Form.VPrintDocument");
                printDocument = (IPrintDocument)(Activator.CreateInstance(clazz)
                                                 ?? throw new TypeLoadException(
                                                     "No instance for " + clazz.FullName));
            }
            catch (Exception e)
            {
                throw new SystemException(e.Message, e);
            }
        }
        else
        {
            try
            {
                var clazz = Type.GetType("Compiere.Form.WPrintDocument", false)
                            ?? typeof(SvrProcess).Assembly.GetType("Compiere.Form.WPrintDocument", false)
                            ?? throw new TypeLoadException("Class not found: Compiere.Form.WPrintDocument");
                printDocument = (IPrintDocument)(Activator.CreateInstance(clazz)
                                                 ?? throw new TypeLoadException(
                                                     "No instance for " + clazz.FullName));
            }
            catch (Exception e)
            {
                throw new AdempiereException(e);
            }
        }

        return printDocument;
    }

    /// <summary>
    /// Open result from a table and IDs of process info.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    public virtual void OpenResult(string? tableName)
    {
        processInfo.OpenResult(tableName);
    }
}   //  SvrProcess

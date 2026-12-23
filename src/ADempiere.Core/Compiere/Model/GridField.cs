using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Grid Field Model: fields are a combination of <c>AD_Field</c> (the display attributes) and <c>AD_Column</c> (the
/// storage attributes).
/// Port of <c>org.compiere.model.GridField</c>.
/// </summary>
/// <remarks>
/// Placement: Java package <c>org.compiere.model</c> → namespace <see cref="Compiere.Model"/>; the file lives in
/// <c>Compiere\Model\Stage4</c> only because that folder is the batch staging area. The class is split over
/// <c>GridField.cs</c> (behaviour) and <c>GridField.PartB.cs</c> (the Java accessor block) with <c>partial</c>; the Java
/// member order is preserved inside each part.
/// <para><b>Documented substitutions (UI plumbing only — all business logic is kept):</b></para>
/// <list type="bullet">
/// <item><c>java.beans.PropertyChangeSupport</c>/<c>PropertyChangeListener</c> → a .NET event-listener list of
/// <c>EventHandler&lt;PropertyChangeEvent&gt;</c> (<see cref="AddPropertyChangeListener"/>/
/// <see cref="RemovePropertyChangeListener"/>); the ported <see cref="PropertyChangeEvent"/> carrier is used unchanged,
/// and Java's <c>firePropertyChange(String, Object, Object)</c> suppression rule (do not fire when both values are
/// non-null and equal) is reproduced in <see cref="FirePropertyChange"/>. No Swing/AWT type is referenced.</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>; <c>java.sql.Timestamp</c>/<c>Date</c> →
/// <see cref="DateTime"/>; <c>java.util.regex</c> → <see cref="Regex"/>; <c>StringTokenizer</c> →
/// <see cref="JavaStringTokenizer"/> (the ported stand-in).</item>
/// <item><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter serialization
/// is unavailable and no serialized form of this object exists in the port.</item>
/// <item><c>Env</c>'s window- and tab-level <c>getContext</c>/<c>getContextAsInt</c> (including
/// <see cref="Env.TAB_INFO"/> = 1113) are ported and used directly; the private helpers at the bottom of this file carry
/// the remaining Java bodies (<c>setContext</c>/<c>getPreference</c>/<c>parseContext</c>): context keys are
/// <c>WindowNo|key</c> and <c>WindowNo|TabNo|key</c>, a null/empty window value removes the key, a null tab-level value
/// becomes <c>"0"</c> for <c>*_ID</c> keys and <c>""</c> otherwise.</item>
/// <item><c>DisplayType.getDescription(int)</c> is not ported (see the <c>DisplayType</c> remarks); the
/// <c>setValueValidate</c> error message carries the numeric <c>AD_Reference_ID</c> instead of its description — text of
/// an error message only.</item>
/// <item><c>MLookup</c> hides the base <c>Lookup</c> members with <c>new</c> in the port (<c>Refresh</c>,
/// <c>IsValidated</c>, <c>GetValidation</c>, <c>Dispose</c>, <c>LoadComplete</c>), so the concrete call is made explicitly
/// (<see cref="RefreshConcreteLookup"/>, <see cref="GetConcreteValidation"/>, …) to keep Java's virtual dispatch; for the
/// Location/Locator/Account/PAttribute lookups the base implementation is used, exactly what Java would dispatch to.</item>
/// <item><c>Integer</c>/<c>Boolean</c>/<c>BigDecimal</c> return values of <c>createDefault</c> are boxed into
/// <see cref="object"/> the same way (<see cref="int"/>/<see cref="bool"/>/<see cref="decimal"/>).</item>
/// <item><b>ASP substitution</b> in <see cref="CreateFields"/>: <c>org.spin.util.ASPUtil</c> is not ported, so
/// <c>ASPUtil.getInstance(ctx).getWindowFields(tabId)</c> is replaced by the ported <see cref="MTab.GetFields"/> of the
/// same tab (the plain dictionary list ordered by <c>SeqNo</c>, i.e. the ASP utility's "dictionary level base"
/// fallback); the ASP customisation filter itself is not applied in this slice.</item>
/// <item><b>Peer assumptions</b>: <see cref="GridTab"/> (parallel work in this folder) exposes the Java members used
/// here as methods — <c>isReadOnly()</c> → <see cref="GridTab"/> <c>IsReadOnly()</c>, <c>isIncluded()</c> →
/// <c>IsIncluded()</c>, <c>getParentTab()</c> → <c>GetParentTab()</c>, <c>getField(String)</c> →
/// <c>GetField(String?)</c> — plus the <c>CTX_*</c> constants with their Java values.</item>
/// <item><c>MColumn</c> exposes only part of the Java getters; the remaining column attributes are read through the
/// generic <see cref="PO"/> accessors (see <c>GridFieldVO</c> remarks). This class only uses <c>MColumn</c> through the
/// value object, so no such access is needed here.</item>
/// <item><c>DB.prepareStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> and
/// <see cref="System.Data.Common.DbDataReader"/> released by <c>using</c>; JDBC reads use the <see cref="JdbcRead"/>
/// accessors; <c>SQLException</c> → <see cref="Exception"/>.</item>
/// <item><c>X_AD_Table.ACCESSLEVEL_SystemPlusClient</c> is not emitted by the port's generated model; its Java value
/// <c>"6"</c> is kept as a private constant (the <c>SystemOnly</c> value is available as
/// <see cref="MTable.ACCESSLEVEL_SystemOnly"/>).</item>
/// <item><c>CLogMgt.isLevelFiner()</c> (not ported) → <see cref="CLogMgt.IsEnabled"/> with
/// <see cref="LogLevel.Finer"/>, which is the same level test; <c>isLevelFinest()</c> →
/// <see cref="CLogMgt.IsLevelFinest"/>. Logging gate only.</item>
/// </list>
/// <para>
/// The field keeps the current edited value; when the value changes it fires the <see cref="PROPERTY"/> change, when the
/// background changes it fires <see cref="PROPERTY"/>/<see cref="INSERTING"/> as in Java.
/// </para>
/// </remarks>
public partial class GridField : Evaluatee
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridField));

    /// <summary>Maximum display length.</summary>
    public const int MAXDISPLAY_LENGTH = 60;

    /// <summary>Property change name.</summary>
    public const string PROPERTY = "FieldValue";

    /// <summary>Indicator for a new value.</summary>
    public const string INSERTING = "FieldValueInserting";

    /// <summary><c>AD_Table.ACCESSLEVEL_SystemPlusClient</c> value (see the type remarks).</summary>
    private const string ACCESSLEVEL_SystemPlusClient = "6";

    /// <summary>The old-value marker that forces a property change.</summary>
    private static readonly object s_oldValue = new();

    /// <summary>Value object.</summary>
    private GridFieldVO m_vo;

    /// <summary>The mnemonic.</summary>
    private char m_mnemonic = '\0';

    /// <summary>The grid tab this field belongs to (may be <see langword="null"/> for process parameters).</summary>
    private GridTab? m_gridTab;

    /// <summary>Lookup for this field.</summary>
    private Compiere.Model.Lookup.Lookup? m_lookup = null;

    /// <summary>New row / inserting.</summary>
    private bool m_inserting = false;

    /// <summary>The current value.</summary>
    private object? m_value = null;

    /// <summary>The old/previous value.</summary>
    private object? m_oldValue = s_oldValue;

    /// <summary>Only fire the property change if the old value really changed.</summary>
    private bool m_valueNoFire = true;

    /// <summary>Error status.</summary>
    private bool m_error = false;

    /// <summary>Parent check.</summary>
    private bool? m_parentValue = null;

    /// <summary>Property change listeners (Java <c>PropertyChangeSupport</c>).</summary>
    private List<EventHandler<PropertyChangeEvent>>? m_propertyChangeListeners = new();

    /// <summary>Error value for the HTML interface.</summary>
    private string? m_errorValue = null;

    /// <summary>Error value indicator for the HTML interface.</summary>
    private bool m_errorValueFlag = false;

    /// <summary>Related lookup flag.</summary>
    private bool isLookupRelated = false;

    /// <summary>Related lookup display column name.</summary>
    private string? lookupRelatedDisplay = null;

    /// <summary>Related lookup base column name.</summary>
    private string? lookupRelatedBase = null;

    /// <summary>Initial context value for this field (teo_sarca [ 1699826 ]).</summary>
    private string? m_backupValue = null;

    /// <summary>Whether the initial context value has been backed up (teo_sarca [ 1699826 ]).</summary>
    private bool m_isBackupValue = false;

    /**************************************************************************
     *  Field Constructor.
     *  requires initField for complete instantiation
     *  @param vo ValueObject
     *************************************************************************/

    /// <summary>Creates a field for a field value object.</summary>
    /// <param name="vo">Value object.</param>
    public GridField(GridFieldVO vo)
    {
        m_vo = vo;
        //  Set Attributes
        LoadLookup();
        SetError(false);

        // set related lookup (if column sql matches @BaseColumnName@.DisplayColumnName
        var columnSql = m_vo.ColumnSQL;
        if (columnSql != null)
        {
            var p = new Regex(@"^\@(.+)\@\.(.+)");
            var m = p.Match(columnSql);
            if (m.Success)
            {
                isLookupRelated = true;
                lookupRelatedBase = m.Groups[1].Value;
                lookupRelatedDisplay = m.Groups[2].Value;
            }
        }
    }   //  MField

    /// <summary>Disposes the field and its lookup.</summary>
    protected internal void Dispose()
    {
        m_propertyChangeListeners = null!;
        var lookup = m_lookup;
        if (lookup != null)
        {
            DisposeConcreteLookup(lookup);
        }

        m_lookup = null;
        m_vo.lookupInfo = null;
        m_vo = null!;
    }   //  dispose

    /**************************************************************************
     *  Set Lookup for columns with lookup
     *************************************************************************/

    /// <summary>Sets the lookup for columns with a lookup.</summary>
    public void LoadLookup()
    {
        if (!IsLookup())
        {
            return;
        }

        Log.Config("(" + m_vo.ColumnName + ")");

        if (DisplayType.IsLookup(m_vo.displayType) && m_vo.IsDisplayed)
        {
            var lookupInfo = m_vo.lookupInfo;
            if (lookupInfo == null)
            {
                Log.Log(LogLevel.Severe, "(" + m_vo.ColumnName + ") - No LookupInfo");
                return;
            }

            //	Prevent loading of CreatedBy/UpdatedBy
            if (m_vo.displayType == DisplayType.Table
                && (m_vo.ColumnName == "CreatedBy" || m_vo.ColumnName == "UpdatedBy"))
            {
                lookupInfo.IsCreadedUpdatedBy = true;
                lookupInfo.DisplayType = DisplayType.Search;
            }

            //
            lookupInfo.IsKey = IsKey();
            var ml = new MLookup(lookupInfo, m_vo.TabNo);
            m_lookup = ml;
        }
        else if (m_vo.displayType == DisplayType.Location) //  not cached
        {
            var ml = new MLocationLookup(m_vo.ctx, m_vo.WindowNo);
            m_lookup = ml;
        }
        else if (m_vo.displayType == DisplayType.Locator)
        {
            var ml = new MLocatorLookup(m_vo.ctx, m_vo.WindowNo);
            m_lookup = ml;
        }
        else if (m_vo.displayType == DisplayType.Account) //  not cached
        {
            var ma = new MAccountLookup(m_vo.ctx, m_vo.WindowNo);
            m_lookup = ma;
        }
        else if (m_vo.displayType == DisplayType.PAttribute) //  not cached
        {
            var pa = new MPAttributeLookup(m_vo.ctx, m_vo.WindowNo);
            m_lookup = pa;
        }
    }   //  m_lookup

    /***
     * bypass isdisplay validation, used by findwindow
     */
    /// <summary>Loads the lookup bypassing the display validation (used by the find window).</summary>
    public void LoadLookupNoValidate()
    {
        if (m_vo.lookupInfo == null && IsLookup())
        {
            m_vo.LoadLookupInfo();
        }

        var lookupInfo = m_vo.lookupInfo;
        if (lookupInfo == null)
        {
            return;
        }

        lookupInfo.IsKey = IsKey();
        var ml = new MLookup(lookupInfo, m_vo.TabNo);
        m_lookup = ml;
    }

    /// <summary>Waits until the lookup load is complete.</summary>
    public void LookupLoadComplete()
    {
        var lookup = m_lookup;
        if (lookup == null)
        {
            return;
        }

        LoadCompleteConcreteLookup(lookup);
    }   //  loadCompete

    /// <summary>Returns the lookup, may be <see langword="null"/>.</summary>
    /// <returns>The lookup.</returns>
    public Compiere.Model.Lookup.Lookup? GetLookup()
    {
        return m_lookup;
    }   //  getLookup

    /// <summary>Sets the lookup.</summary>
    /// <param name="lookup">The lookup.</param>
    public void SetLookup(Compiere.Model.Lookup.Lookup lookup)
    {
        m_lookup = lookup;
    }   //  getLookup

    /// <summary>Whether this field is a lookup.</summary>
    /// <returns><see langword="true"/> if lookup field.</returns>
    public bool IsLookup()
    {
        var retValue = false;
        if (DisplayType.IsLookup(m_vo.displayType))
        {
            retValue = true;
        }
        else if (m_vo.IsKey)
        {
            retValue = false;
        }
        else if (m_vo.displayType == DisplayType.Location
                 || m_vo.displayType == DisplayType.Locator
                 || m_vo.displayType == DisplayType.Account
                 || m_vo.displayType == DisplayType.PAttribute)
        {
            retValue = true;
        }

        return retValue;
    }   //  isLookup

    /// <summary>Whether this field is a related lookup.</summary>
    /// <returns><see langword="true"/> if lookup-related field.</returns>
    public bool IsLookupRelated()
    {
        return isLookupRelated;
    }   //  isLookupRelated

    /// <summary>Returns the related lookup display column name.</summary>
    /// <returns>The display column name for the related lookup field.</returns>
    public string? GetLookupDisplayColumnName()
    {
        return lookupRelatedDisplay;
    }

    /// <summary>Returns the related lookup base column name.</summary>
    /// <returns>The base column name for the related lookup field.</returns>
    public string? GetLookupBaseColumnName()
    {
        return lookupRelatedBase;
    }

    /// <summary>Refreshes the lookup if it is unstable.</summary>
    /// <returns><see langword="true"/> if the lookup is validated.</returns>
    public bool RefreshLookup()
    {
        //  if there is a validation string, the lookup is unstable
        var lookup = m_lookup;
        if (lookup == null || GetConcreteValidation(lookup).Length == 0)
        {
            return true;
        }

        //
        Log.Fine("(" + m_vo.ColumnName + ")");
        RefreshConcreteLookup(lookup);
        return IsConcreteValidated(lookup);
    }   //  refreshLookup

    /// <summary>Returns the list of variables this field depends on (display or lookup).</summary>
    /// <returns>The list of variables.</returns>
    public List<string> GetDependentOn()
    {
        var list = new List<string>();
        //  Display
        Evaluator.ParseDepends(list, m_vo.DisplayLogic);
        Evaluator.ParseDepends(list, m_vo.ReadOnlyLogic);
        Evaluator.ParseDepends(list, m_vo.MandatoryLogic);
        Evaluator.ParseDepends(list, m_vo.ColumnSQL);
        //	FR [ 305 ]
        Evaluator.ParseDepends(list, m_vo.DefaultValue);
        Evaluator.ParseDepends(list, m_vo.DefaultValue2);
        //  Lookup
        var lookup = m_lookup;
        if (lookup != null)
        {
            Evaluator.ParseDepends(list, GetConcreteValidation(lookup));
        }

        //
        if (list.Count > 0 && CLogMgt.IsEnabled(LogLevel.Finer))
        {
            var sb = new StringBuilder();
            for (var i = 0; i < list.Count; i++)
            {
                sb.Append(list[i]).Append(' ');
            }

            Log.Finer("(" + m_vo.ColumnName + ") " + sb);
        }

        return list;
    }   //  getDependentOn

    /**************************************************************************
     *	Set Error.
     *  Used by editors to set the color
     *  @param error true if error
     *************************************************************************/

    /// <summary>Sets the error state (used by editors to set the color).</summary>
    /// <param name="error"><see langword="true"/> if in error.</param>
    public void SetError(bool error)
    {
        m_error = error;
    }	//	setBackground

    /// <summary>Returns the background error state.</summary>
    /// <returns>The error state.</returns>
    public bool IsError()
    {
        return m_error;
    }	//	isError

    /// <summary>Whether it is mandatory to enter a value for the user.</summary>
    /// <param name="checkContext">Whether to check the environment (requires the correct row position).</param>
    /// <returns><see langword="true"/> if mandatory.</returns>
    public bool IsMandatory(bool checkContext)
    {
//	  Do we have a mandatory rule
        if (checkContext && m_vo.MandatoryLogic.Length > 0)
        {
            var retValue = Evaluator.EvaluateLogic(this, m_vo.MandatoryLogic);
            Log.Finest(m_vo.ColumnName + " Mandatory(" + m_vo.MandatoryLogic + ") => Mandatory-" + retValue);
            if (retValue)
            {
                return true;
            }
        }

        //  Not mandatory
        if (!m_vo.IsMandatory || IsVirtualColumn())
        {
            return false;
        }

        //  Numeric Keys and Created/Updated as well as
        //	DocumentNo/Value/ASI ars not mandatory (persistency layer manages them)
        if (m_gridTab != null // if gridtab doesn't exist then it's not a window field (probably a process parameter field)
            && ((m_vo.IsKey && m_vo.ColumnName.EndsWith("_ID", StringComparison.Ordinal))
                || m_vo.ColumnName.StartsWith("Created", StringComparison.Ordinal)
                || m_vo.ColumnName.StartsWith("Updated", StringComparison.Ordinal)
                || m_vo.ColumnName.Equals("Value")
                || m_vo.ColumnName.Equals("DocumentNo")
                || m_vo.ColumnName.Equals("M_AttributeSetInstance_ID") //	0 is valid
               )
           )
        {
            return false;
        }

        //  Mandatory if displayed
        return IsDisplayed(checkContext);
    }	//	isMandatory

    /// <summary>Whether the parameter is editable, i.e. not read-only.</summary>
    /// <param name="checkContext">Whether to check the context.</param>
    /// <returns><see langword="true"/> if editable.</returns>
    public bool IsEditablePara(bool checkContext)
    {
        if (checkContext && m_vo.ReadOnlyLogic.Length > 0)
        {
            var retValue = !Evaluator.EvaluateLogic(this, m_vo.ReadOnlyLogic);
            Log.Finest(m_vo.ColumnName + " R/O(" + m_vo.ReadOnlyLogic + ") => R/W-" + retValue);
            if (!retValue)
            {
                return false;
            }
        }

        //  ultimately visibility decides
        return IsDisplayed(checkContext);
    }

    /// <summary>Whether the field is editable, checking IsActive, IsUpdateable and visibility.</summary>
    /// <param name="checkContext">Whether to check the context for Active, IsProcessed and LinkColumn.</param>
    /// <returns><see langword="true"/> if editable.</returns>
    public bool IsEditable(bool checkContext)
    {
        if (IsVirtualColumn())
        {
            return false;
        }

        //  Fields always enabled (are usually not updateable)
        if (m_vo.ColumnName.Equals("Posted")
            || (m_vo.ColumnName.Equals("Record_ID") && m_vo.displayType == DisplayType.Button)
            || (m_vo.IsKey && m_vo.displayType == DisplayType.ID)) //  Zoom
        {
            return true;
        }

        //  Fields always updareable
        if (m_vo.IsAlwaysUpdateable) //  Zoom
        {
            return true;
        }

        //  Tab or field is R/O
        if (m_vo.tabReadOnly || m_vo.IsReadOnly)
        {
            Log.Finest(m_vo.ColumnName + " NO - TabRO=" + m_vo.tabReadOnly + ", FieldRO=" + m_vo.IsReadOnly);
            return false;
        }

        //check tab context
        if (checkContext && GetGridTab() != null)
        {
            if (GetGridTab()!.IsReadOnly())
            {
                return false;
            }
        }

        //	Not Updateable - only editable if new updateable row
        if (!m_vo.IsUpdateable && !m_inserting)
        {
            Log.Finest(m_vo.ColumnName + " NO - FieldUpdateable=" + m_vo.IsUpdateable);
            return false;
        }

        //	Field is the Link Column of the tab
        if (m_vo.ColumnName.Equals(Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, GridTab.CTX_LinkColumnName)))
        {
            Log.Finest(m_vo.ColumnName + " NO - LinkColumn");
            return false;
        }

        //	Role Access & Column Access
        if (checkContext)
        {
        var adClientId = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "AD_Client_ID");
        var adOrgId = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "AD_Org_ID");
        var keyColumn = Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, GridTab.CTX_KeyColumnName);
            if ("EntityType".Equals(keyColumn))
            {
                keyColumn = "AD_EntityType_ID";
            }

            if (!keyColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                keyColumn += "_ID"; //	AD_Language_ID
            }

        var recordId = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, keyColumn);
            var adTableId = m_vo.AD_Table_ID;
            if (!MRole.GetDefault(m_vo.ctx, false).CanUpdate(
                    adClientId, adOrgId, adTableId, recordId, false))
            {
                return false;
            }

            if (!MRole.GetDefault(m_vo.ctx, false).IsColumnAccess(adTableId, m_vo.AD_Column_ID, false))
            {
                return false;
            }
        }

        //  Do we have a readonly rule
        if (checkContext && m_vo.ReadOnlyLogic.Length > 0)
        {
            var retValue = !Evaluator.EvaluateLogic(this, m_vo.ReadOnlyLogic);
            Log.Finest(m_vo.ColumnName + " R/O(" + m_vo.ReadOnlyLogic + ") => R/W-" + retValue);
            if (!retValue)
            {
                return false;
            }
        }

        //BF [ 2910368 ]
        //  Always editable if Active
        if (checkContext && "Y".Equals(Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "IsActive"))
            && (m_vo.ColumnName.Equals("Processing")
                || m_vo.ColumnName.Equals("PaymentRule")
                || m_vo.ColumnName.Equals("DocAction")
                || m_vo.ColumnName.Equals("GenerateTo")))
        {
            return true;
        }

        //  Record is Processed	***
        if (checkContext
            && ("Y".Equals(Get_ValueAsString("Processed")) || "Y".Equals(Get_ValueAsString("Processing"))))
        {
            return false;
        }

        //  IsActive field is editable, if record not processed
        if (m_vo.ColumnName.Equals("IsActive"))
        {
            return true;
        }

        // BF [ 2910368 ]
        // Record is not Active
        if (checkContext && !Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, "IsActive").Equals("Y"))
        {
            return false;
        }

        //  ultimately visibility decides
        return IsDisplayed(checkContext);
    }	//	isEditable

    /// <summary>Sets the inserting state (allows entering non-updateable fields).</summary>
    /// <param name="inserting"><see langword="true"/> if inserting.</param>
    public void SetInserting(bool inserting)
    {
        m_inserting = inserting;
    }   //  setInserting

    /**************************************************************************
     *	Create default value.
     *
     *  @return default value or null
     *************************************************************************/

    /// <summary>Creates the default value.</summary>
    /// <returns>The default value, or <see langword="null"/>.</returns>
    public object? GetDefault()
    {
        return GetDefault(null);
    }   //  getDefault

    /**************************************************************************
     *	Create default value.
     *  <pre>
     *		(a) Key/Parent/IsActive/SystemAccess
     *      (b) SQL Default
     *		(c) Column Default		//	system integrity
     *      (d) User Preference
     *		(e) System Preference
     *		(f) DataType Defaults
     *
     *  Don't default from Context => use explicit defaultValue
     *  (would otherwise copy previous record)
     *  </pre>
     *  @return default value or null
     *************************************************************************/

    /// <summary>Creates the default value.</summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The default value, or <see langword="null"/>.</returns>
    public object? GetDefault(string? trxName)
    {
        /**
         *  (a) Key/Parent/IsActive/SystemAccess
         */

        //	No defaults for these fields
        if ((m_vo.IsKey && string.IsNullOrEmpty(GetColumnNameAlias()))
            || m_vo.displayType == DisplayType.RowID
            || DisplayType.IsLOB(m_vo.displayType))
        {
            return null;
        }

        //	Set Parent to context if not explitly set
        if (IsParentValue()
            && string.IsNullOrEmpty(m_vo.DefaultValue))
        {
            var columnName = string.IsNullOrEmpty(m_vo.ColumnNameAlias) ? m_vo.ColumnName : m_vo.ColumnNameAlias;
            var parent = Env.GetContext(m_vo.ctx, m_vo.WindowNo, columnName);
            Log.Fine("[Parent] " + m_vo.ColumnName + "=" + parent);
            return CreateDefault(parent);
        }

        //	Always Active
        if (m_vo.ColumnName.Equals("IsActive"))
        {
            Log.Fine("[IsActive] " + m_vo.ColumnName + "=Y");
            return "Y";
        }

        //	Set Client & Org to System, if System access
        if (MTable.ACCESSLEVEL_SystemOnly.Equals(Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo,
                GridTab.CTX_AccessLevel))
            && (m_vo.ColumnName.Equals("AD_Client_ID") || m_vo.ColumnName.Equals("AD_Org_ID")))
        {
            Log.Fine("[SystemAccess] " + m_vo.ColumnName + "=0");
            return 0;
        }

        //	Set Org to System, if Client access
        else if (ACCESSLEVEL_SystemPlusClient.Equals(Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo,
                     GridTab.CTX_AccessLevel))
                 && m_vo.ColumnName.Equals("AD_Org_ID"))
        {
            Log.Fine("[ClientAccess] " + m_vo.ColumnName + "=0");
            return 0;
        }

        /**
         *  (b) SQL Statement (for data integity & consistency)
         */
        var defStr = "";
        if (m_vo.DefaultValue.StartsWith("@SQL=", StringComparison.Ordinal))
        {
            var sql = m_vo.DefaultValue[5..]; //	w/o tag
            //hengsin, capture unparseable error to avoid subsequent sql exception
            sql = ParseContext(m_vo.ctx, m_vo.WindowNo, sql, false); //	replace variables
            if (sql.Length == 0)
            {
                Log.Log(LogLevel.Config, "(" + m_vo.ColumnName + ") - Default SQL variable parse failed: "
                                         + m_vo.DefaultValue);
            }
            else
            {
                try
                {
                    using var stmt = DB.PrepareStatement(sql, trxName);
                    using var rs = stmt.ExecuteReader();
                    if (rs.Read())
                    {
                        defStr = JdbcRead.GetString(rs, 0) ?? "";
                    }
                    else
                    {
                        Log.Log(LogLevel.Config, "(" + m_vo.ColumnName + ") - no Result: " + sql);
                    }
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Config, "(" + m_vo.ColumnName + ") " + sql, e);
                }
            }

            if (!string.IsNullOrEmpty(defStr))
            {
                Log.Fine("[SQL] " + m_vo.ColumnName + "=" + defStr);
                return CreateDefault(defStr);
            }
        }	//	SQL Statement

        /**
         * 	(c) Field DefaultValue		=== similar code in AStartRPDialog.getDefault ===
         */
        if (!m_vo.DefaultValue.Equals("") && !m_vo.DefaultValue.StartsWith("@SQL=", StringComparison.Ordinal))
        {
            defStr = ""; //	problem is with texts like 'sss;sss'
            //	It is one or more variables/constants
            var st = new JavaStringTokenizer(m_vo.DefaultValue, ",;", false);
            while (st.HasMoreTokens())
            {
                defStr = st.NextToken().Trim();
                if (defStr.Equals("@SysDate@")) //	System Time
                {
                    return DateTime.Now;
                }

                if (defStr.IndexOf('@') != -1) //	it is a variable
                {
                    defStr = Env.GetContext(m_vo.ctx, m_vo.WindowNo, defStr.Replace('@', ' ').Trim());
                }
                else if (defStr.StartsWith('\'') && defStr.EndsWith('\'')) //	it is a real 'String'
                {
                    defStr = defStr.Replace('\'', ' ').Trim();
                }

                if (!defStr.Equals(""))
                {
                    Log.Fine("[DefaultValue] " + m_vo.ColumnName + "=" + defStr);
                    return CreateDefault(defStr);
                }
            }	//	while more Tokens
        }	//	Default value
        /**
         *	(d) Preference (user) - P|
         */
        defStr = GetPreference(m_vo.ctx, m_vo.AD_Window_ID, m_vo.ColumnName, false);
        if (!defStr.Equals(""))
        {
            Log.Fine("[UserPreference] " + m_vo.ColumnName + "=" + defStr);
            return CreateDefault(defStr);
        }

        /**
         *	(e) Preference (System) - # $
         */
        defStr = GetPreference(m_vo.ctx, m_vo.AD_Window_ID, m_vo.ColumnName, true);
        if (!defStr.Equals(""))
        {
            Log.Fine("[SystemPreference] " + m_vo.ColumnName + "=" + defStr);
            return CreateDefault(defStr);
        }

        /**
         *	(f) DataType defaults
         */

        //	Button to N
        if (m_vo.displayType == DisplayType.Button && !m_vo.ColumnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            Log.Fine("[Button=N] " + m_vo.ColumnName);
            return "N";
        }

        //	CheckBoxes default to No
        if (m_vo.displayType == DisplayType.YesNo)
        {
            Log.Fine("[YesNo=N] " + m_vo.ColumnName);
            return "N";
        }

        //  IDs remain null
        if (m_vo.ColumnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            Log.Fine("[ID=null] " + m_vo.ColumnName);
            return null;
        }

        //  actual Numbers default to zero
        if (DisplayType.IsNumeric(m_vo.displayType))
        {
            if (m_vo.IsRange)
            {
                return null;
            }

            Log.Fine("[Number=0] " + m_vo.ColumnName);
            return CreateDefault("0");
        }

        /**
         *  No resolution
         */
        Log.Fine("[NONE] " + m_vo.ColumnName);
        return null;
    }	//	getDefault

    /**************************************************************************
     *	Create Default Object type.
     *  <pre>
     *		Integer 	(IDs, Integer)
     *		BigDecimal 	(Numbers)
     *		Timestamp	(Dates)
     *		Boolean		(YesNo)
     *		default: String
     *  </pre>
     *  @param value string
     *  @return type dependent converted object
     *************************************************************************/

    /// <summary>Creates the default object of the column's data type.</summary>
    /// <param name="value">String value.</param>
    /// <returns>The type-dependent converted object.</returns>
    private object? CreateDefault(string? value)
    {
        //	true NULL
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        //	see also MTable.readData
        try
        {
            //	IDs & Integer & CreatedBy/UpdatedBy
            if (m_vo.ColumnName.EndsWith("atedBy", StringComparison.Ordinal)
                || ((m_vo.ColumnName.EndsWith("_ID", StringComparison.Ordinal)
                     || m_vo.ColumnName.EndsWith("_ID_To", StringComparison.Ordinal)
                     || m_vo.ColumnName.Equals("AD_Key") || m_vo.ColumnName.Equals("AD_Display")
                     || m_vo.ColumnName.EndsWith("_Acct", StringComparison.Ordinal))
                    && DisplayType.IsID(m_vo.displayType))) // teo_sarca [ 1672725 ] Process parameter that ends with _ID but is boolean
            {
                try //	defaults -1 => null
                {
                    var ii = int.Parse(value, CultureInfo.InvariantCulture);
                    if (ii < 0)
                    {
                        return null;
                    }

                    return ii;
                }
                catch (Exception e)
                {
                    Log.Warning("Cannot parse: " + value + " - " + e.Message);
                }

                return 0;
            }

            //	Integer
            if (m_vo.displayType == DisplayType.Integer)
            {
                return int.Parse(value, CultureInfo.InvariantCulture);
            }

            //	Number
            if (DisplayType.IsNumeric(m_vo.displayType))
            {
                return decimal.Parse(value, NumberStyles.Number | NumberStyles.AllowExponent,
                    CultureInfo.InvariantCulture);
            }

            //	Timestamps
            if (DisplayType.IsDate(m_vo.displayType))
            {
                // try timestamp format - then date format -- [ 1950305 ]
                DateTime date;
                try
                {
                    date = DisplayType.GetTimestampFormat_Default().Parse(value);
                }
                catch (FormatException)
                {
                    date = DisplayType.GetDateFormat_Jdbc().Parse(value);
                }

                if (DisplayType.Date == m_vo.displayType)
                {
                    return TimeUtil.GetDay(date);
                }

                //	Default
                return date;
            }

            //	Boolean
            if (m_vo.displayType == DisplayType.YesNo)
            {
                return "Y".Equals(value);
            }

            //	Default
            return value;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, m_vo.ColumnName + " - " + e.Message);
        }

        return null;
    }	//	createDefault

    /// <summary>Validates the initial field value (called from GridTab.dataNew and setCurrentRow when inserting).</summary>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool ValidateValue()
    {
        var lookup = m_lookup;
        var currentValue = m_value;
        //  null
        if (currentValue == null || currentValue.ToString()!.Length == 0)
        {
            if (IsMandatory(true))
            {
                m_error = true;
                return false;
            }

            return true;
        }

        //	Search not cached
        if (GetDisplayType() == DisplayType.Search && lookup != null)
        {
            // need to re-set invalid values - OK BPartner in PO Line - not OK SalesRep in Invoice
            if (lookup.GetDirect(m_value, false, true) == null)
            {
                Log.Finest(m_vo.ColumnName + " Serach not valid - set to null");
                SetValue(null, m_inserting);
                m_error = true;
                return false;
            }

            return true;
        }

        //  cannot be validated
        if (!IsLookup()
            || lookup == null
            || lookup.ContainsKey(m_value))
        {
            return true;
        }

        //	it's not null, a lookup and does not have the key
        if (IsKey() || IsParentValue()) //	parents/ket are not validated
        {
            return true;
        }

        Log.Finest(m_vo.ColumnName + " - set to null");
        SetValue(null, m_inserting);
        m_error = true;
        return false;
    }   //  validateValue

    /**************************************************************************
     *	Is the Column Visible ?
     *  @param checkContext - check environment (requires correct row position)
     *  @return true, if visible
     *************************************************************************/

    /// <summary>Whether the column is visible.</summary>
    /// <param name="checkContext">Whether to check the environment (requires the correct row position).</param>
    /// <returns><see langword="true"/> if visible.</returns>
    public bool IsDisplayed(bool checkContext)
    {
        //  ** static content **
        //  not displayed
        if (!m_vo.IsDisplayed)
        {
            return false;
        }

        //  no restrictions
        if (m_vo.DisplayLogic.Equals(""))
        {
            return true;
        }

        //  ** dynamic content **
        if (checkContext)
        {
            var retValue = Evaluator.EvaluateLogic(this, m_vo.DisplayLogic);
            Log.Finest(m_vo.ColumnName
                       + " (" + m_vo.DisplayLogic + ") => " + retValue);
            return retValue;
        }

        return true;
    }	//	isDisplayed

    /// <summary>Preferred width in the list view.</summary>
    /// <returns>The preferred width.</returns>
    public int GetPreferredWidthInListView()
    {
        return m_vo.PreferredWidth;
    }

    /// <summary>
    /// Returns the variable value (Evaluatee).
    /// </summary>
    /// <param name="variableName">Variable name.</param>
    /// <returns>The value.</returns>
    public string? Get_ValueAsString(string? variableName)
    {
        if (m_vo.TabNo == 0)
        {
            return Env.GetContext(m_vo.ctx, m_vo.WindowNo, variableName, true);
        }

        return Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, variableName, false, true);
    }	//	get_ValueAsString

    /// <summary>Adds the display dependencies of this field to the given list (source: display logic).</summary>
    /// <param name="list">List to add to.</param>
    public void AddDependencies(List<string> list)
    {
        //	nothing to parse
        if (!m_vo.IsDisplayed || m_vo.DisplayLogic.Equals(""))
        {
            return;
        }

        var logic = new JavaStringTokenizer(m_vo.DisplayLogic.Trim(), "&|", false);

        while (logic.HasMoreTokens())
        {
            var st = new JavaStringTokenizer(logic.NextToken().Trim(), "!=^", false);
            while (st.HasMoreTokens())
            {
                var tag = st.NextToken().Trim(); //	get '@tag@'
                //	Do we have a @variable@ ?
                if (tag.IndexOf('@') != -1)
                {
                    tag = tag.Replace('@', ' ').Trim(); //	strip 'tag'
                    //	Add columns (they might not be a column, but then it is static)
                    if (!list.Contains(tag))
                    {
                        list.Add(tag);
                    }
                }
            }
        }
    }	//	addDependencies

    /**************************************************************************
     *  Remove Property Change Listener
     *  @param l listener
     *************************************************************************/

    /// <summary>Removes a property change listener.</summary>
    /// <param name="l">Listener.</param>
    public void RemovePropertyChangeListener(EventHandler<PropertyChangeEvent> l)
    {
        lock (this)
        {
            m_propertyChangeListeners?.Remove(l);
        }
    }

    /// <summary>Adds a property change listener.</summary>
    /// <param name="l">Listener.</param>
    public void AddPropertyChangeListener(EventHandler<PropertyChangeEvent> l)
    {
        lock (this)
        {
            m_propertyChangeListeners ??= new();
            m_propertyChangeListeners.Add(l);
        }
    }

    /// <summary>Fires a property change when the value really changed (Java <c>PropertyChangeSupport</c>).</summary>
    /// <param name="propertyName">Property name.</param>
    /// <param name="oldValue">Old value.</param>
    /// <param name="newValue">New value.</param>
    private void FirePropertyChange(string propertyName, object? oldValue, object? newValue)
    {
        if (oldValue is not null && newValue is not null && oldValue.Equals(newValue))
        {
            return;
        }

        var listeners = m_propertyChangeListeners;
        if (listeners is null || listeners.Count == 0)
        {
            return;
        }

        var evt = new PropertyChangeEvent(this, propertyName, oldValue, newValue);
        foreach (var listener in listeners)
        {
            listener(this, evt);
        }
    }

    /**************************************************************************
     * 	Create Fields.
     * 	Used by APanel.cmd_find and Viewer.cmd_find
     * 	@param ctx context
     * 	@param windowNo window
     * 	@param tabNo tab no
     * 	@param tabId tab
     * 	@return array of all fields in display order
     *************************************************************************/

    /// <summary>Creates all fields of a tab in display order.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="tabId">AD_Tab_ID.</param>
    /// <returns>The fields in display order.</returns>
    public static GridField[] CreateFields(IDictionary<string, object?> ctx, int windowNo, int tabNo, int tabId)
    {
        var listVO = new List<GridFieldVO>();
        const int windowId = 0;
        const bool readOnly = false;
        foreach (var field in MTab.Get(ctx, tabId)!.GetFields(true, null))
        {
            var vo = GridFieldVO.Create(ctx, windowNo, tabNo, windowId, tabId, readOnly, field);
            listVO.Add(vo);
        }

        //
        var retValue = new GridField[listVO.Count];
        for (var i = 0; i < listVO.Count; i++)
        {
            retValue[i] = new GridField(listVO[i]);
        }

        return retValue;
    }	//	createFields

    /// <summary>Checks whether the field is an indirect parent (bug[1637757]).</summary>
    /// <returns><see langword="true"/> when it is an indirect parent.</returns>
    private bool IsIndirectParentValue()
    {
        var result = false;
        var tabNo = m_vo.TabNo;
        var currentLevel = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, tabNo, GridTab.CTX_TabLevel);
        if (tabNo > 1 && currentLevel > 1)
        {
            while (tabNo >= 1 && !result)
            {
                tabNo--;
        var level = Env.GetContextAsInt(m_vo.ctx, m_vo.WindowNo, tabNo, GridTab.CTX_TabLevel);
                if (level > 0 && level < currentLevel)
                {
        var linkColumn = Env.GetContext(m_vo.ctx, m_vo.WindowNo, tabNo, GridTab.CTX_LinkColumnName);
                    if (m_vo.ColumnName.Equals(linkColumn))
                    {
                        result = true;
                        Log.Config(result
                                   + " - Link(" + linkColumn + ", W=" + m_vo.WindowNo + ",T=" + m_vo.TabNo
                                   + ") = " + m_vo.ColumnName);
                    }

                    currentLevel = level;
                }
            }
        }

        return result;
    }

    /// <summary>Backs up the context value (teo_sarca [ 1699826 ]).</summary>
    private void BackupValue()
    {
        if (!m_isBackupValue)
        {
            var columnName = string.IsNullOrEmpty(m_vo.ColumnNameAlias) ? m_vo.ColumnName : m_vo.ColumnNameAlias;
            m_backupValue = Get_ValueAsString(columnName);
            if (CLogMgt.IsLevelFinest())
            {
                Log.Finest("Backup " + m_vo.WindowNo + "|" + columnName + "=" + m_backupValue);
            }

            m_isBackupValue = true;
        }
    }

    /// <summary>Restores the backup value if any (teo_sarca [ 1699826 ]).</summary>
    public void RestoreValue()
    {
        if (m_isBackupValue)
        {
            var columnName = string.IsNullOrEmpty(m_vo.ColumnNameAlias) ? m_vo.ColumnName : m_vo.ColumnNameAlias;
            if (IsParentTabField())
            {
                if (CLogMgt.IsLevelFinest())
                {
                    Log.Finest("Restore " + m_vo.WindowNo + "|" + m_vo.TabNo + "|" + columnName + "="
                               + m_backupValue);
                }

                SetContextTab(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, columnName, m_backupValue);
            }
            else
            {
                if (CLogMgt.IsLevelFinest())
                {
                    Log.Finest("Restore " + m_vo.WindowNo + "|" + m_vo.ColumnName + "=" + m_backupValue);
                }

                SetContext(m_vo.ctx, m_vo.WindowNo, columnName, m_backupValue);
            }
        }
    }

    /// <summary>Enables the user to change the VFormat at runtime (Feature Request [1707462]).</summary>
    /// <param name="strNewFormat">New format mask.</param>
    public void SetVFormat(string? strNewFormat)
    {
        m_vo.VFormat = strNewFormat ?? "";
    } //setVFormat

    /// <summary>Returns the id of the included tab (FR [ 1757088 ]).</summary>
    /// <returns>The tab id.</returns>
    public int GetIncluded_Tab_ID()
    {
        return m_vo.Included_Tab_ID;
    }

    /// <summary>Sets the default collapse state of the field group type.</summary>
    /// <param name="flag">Collapsed by default.</param>
    public void SetIsCollapsedByDefault(bool flag)
    {
        m_vo.IsCollapsedByDefault = flag;
    }

    /// <summary>Returns the default collapse state of the field group type.</summary>
    /// <returns>Collapsed by default.</returns>
    public bool GetIsCollapsedByDefault()
    {
        return m_vo.IsCollapsedByDefault;
    }

    /// <summary>
    /// Returns a list containing all existing entries of this field with the actual AD_Org_ID and AD_Client_ID.
    /// </summary>
    /// <returns>List of existing entries for this field.</returns>
    public List<string> GetEntries()
    {
        var list = new List<string>();
        var sql = "";

        try
        {
            string? tableName = null;
            string? columnName = null;
            var adOrgId = Env.GetAD_Org_ID(Env.GetCtx());
            var adClientId = Env.GetAD_Client_ID(Env.GetCtx());
            sql = "SELECT t.TableName, c.ColumnName "
                  + " FROM AD_COLUMN c INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID)"
                  + " WHERE AD_Column_ID=?";
            using (var pstmt1 = DB.PrepareStatement(sql, [GetAD_Column_ID()], null))
            using (var rs1 = pstmt1.ExecuteReader())
            {
                if (rs1.Read())
                {
                    tableName = JdbcRead.GetString(rs1, 0);
                    columnName = JdbcRead.GetString(rs1, 1);
                }
            }

            if (tableName != null && columnName != null)
            {
                sql = "SELECT DISTINCT " + columnName + " FROM " + tableName + " WHERE AD_Client_ID=? "
                      + " AND AD_Org_ID=?";
                using var pstmt2 = DB.PrepareStatement(sql, [adClientId, adOrgId], null);
                using var rs2 = pstmt2.ExecuteReader();
                while (rs2.Read())
                {
                    list.Add(JdbcRead.GetString(rs2, 0) ?? "");
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return list;
    }

    /// <summary>Sets the grid tab this field belongs to.</summary>
    /// <param name="gridTab">The grid tab.</param>
    public void SetGridTab(GridTab gridTab)
    {
        m_gridTab = gridTab;
    }

    /// <summary>Returns the grid tab this field belongs to.</summary>
    /// <returns>The grid tab, or <see langword="null"/>.</returns>
    public GridTab? GetGridTab()
    {
        return m_gridTab;
    }

    /// <summary>Whether <paramref name="columnName"/> also exists in the parent tab.</summary>
    /// <param name="columnName">Column name.</param>
    /// <returns><see langword="true"/> if it exists in the parent tab.</returns>
    private bool IsParentTabField(string columnName)
    {
        var gridTab = m_gridTab;
        if (gridTab == null)
        {
            return false;
        }

        // this functionality must preserve the value of the parent tab JUST when is an included tab
        // not included tabs can have Processed fields and is valid to add records in details on these cases
        // like the Payment Schedule tab on Invoice (Customer) window
        if (!gridTab.IsIncluded())
        {
            return false;
        }

        var parentTab = gridTab.GetParentTab();
        if (parentTab == null)
        {
            return false;
        }

        return parentTab.GetField(columnName) != null;
    }

    /// <summary>Whether this field (m_vo.ColumnName) also exists in the parent tab.</summary>
    /// <returns><see langword="true"/> if it exists in the parent tab.</returns>
    private bool IsParentTabField()
    {
        return IsParentTabField(m_vo.ColumnName);
    }

    /// <summary>Whether this is a range-based selection column (FR [ 349 ]).</summary>
    /// <returns>Range lookup.</returns>
    public bool IsRangeLookup()
    {
        return m_vo.IsRangeLookup;
    }

    /// <summary>Whether this is a range, temporarily used for processes (FR [ 349 ]).</summary>
    /// <returns>Range.</returns>
    public bool IsRange()
    {
        return m_vo.IsRange;
    }

    /// <summary>Whether this field may be copied.</summary>
    /// <returns>Allow copy (reads <c>m_vo.IsAllowsCopy</c>, Java's capital-I <c>IsAllowCopy()</c>).</returns>
    /// <remarks>
    /// Renamed from Java's second overload: Java has both <c>isAllowCopy()</c> (already <c>IsAllowCopy</c> in PascalCase)
    /// and <c>IsAllowCopy()</c>; C# cannot declare both, so the latter keeps the value-object's field name
    /// <c>IsAllowsCopy</c>.
    /// </remarks>
    public bool IsAllowsCopy()
    {
        return m_vo.IsAllowsCopy;
    }

    /// <summary>Whether this field is embedded.</summary>
    /// <returns>Embedded.</returns>
    public bool IsEmbedded()
    {
        return m_vo.isEmbedded;
    }

    /// <summary>Whether this field is information only.</summary>
    /// <returns>Information only.</returns>
    public bool IsInfoOnly()
    {
        return m_vo.IsInfoOnly;
    }

    /// <summary>Whether this field is displayed in the Quick Entry form.</summary>
    /// <returns>Quick entry.</returns>
    public bool IsQuickEntry()
    {
        return m_vo.IsQuickEntry;
    }

    /// <summary>Returns the field definition id.</summary>
    /// <returns>The field definition id.</returns>
    public int GetAD_FieldDefinition_ID()
    {
        return m_vo.AD_FieldDefinition_ID;
    }
}   //  MField

/// <summary>
/// Second half of the <see cref="GridField"/> port: the value/context/validation members, the Java accessor block and the
/// private reproductions of the unported <c>Env</c> members.
/// See the remarks on the main file for the documented substitutions.
/// </summary>
public partial class GridField
{
    /// <summary>Sets the value to <see langword="null"/> (no context update; called from GridTab.setCurrentRow).</summary>
    public void SetValue()
    {
        if (m_valueNoFire) //  set the old value
        {
            m_oldValue = m_value;
        }

        m_value = null;
        m_inserting = false;
        m_error = false; //  reset error

        //  Does not fire, if same value
        FirePropertyChange(PROPERTY, m_oldValue, m_value);
    }   //  setValue

    /// <summary>
    /// Sets the value to <see langword="null"/> and updates the context (called from GridTab.setCurrentRow).
    /// </summary>
    public void SetValueAndUpdateContext()
    {
        if (m_valueNoFire) //  set the old value
        {
            m_oldValue = m_value;
        }

        m_value = null;
        m_inserting = false;
        m_error = false; //  reset error

        // [ 1881480 ] Navigation problem between tabs
        var columnName = string.IsNullOrEmpty(m_vo.ColumnNameAlias) ? m_vo.ColumnName : m_vo.ColumnNameAlias;
        SetContext(m_vo.ctx, m_vo.WindowNo, columnName, (string?)m_value);

        //  Does not fire, if same value
        FirePropertyChange(PROPERTY, m_oldValue, m_value);
    }   //  setValue

    /// <summary>
    /// Sets the value, updating the context if it is not text or RowID, and fires the property change.
    /// </summary>
    /// <param name="newValue">New value.</param>
    /// <param name="inserting"><see langword="true"/> if inserting.</param>
    public void SetValue(object? newValue, bool inserting)
    {
        if (m_valueNoFire) //  set the old value
        {
            m_oldValue = m_value;
        }

        m_value = newValue;
        m_inserting = inserting;
        m_error = false; //  reset error

        UpdateContext();

        //  Does not fire, if same value
        var oldValue = m_oldValue;
        if (inserting)
        {
            oldValue = INSERTING;
        }

        if (GetGridTab() == null ||
            (GetGridTab() != null))
        {
            FirePropertyChange(PROPERTY, oldValue, m_value);
        }
    }   //  setValue

    /// <summary>Updates the environment context with the current value.</summary>
    public void UpdateContext()
    {
        var columnName = string.IsNullOrEmpty(m_vo.ColumnNameAlias) ? m_vo.ColumnName : m_vo.ColumnNameAlias;
        //	Set Context
        if (m_vo.displayType == DisplayType.Text
            || m_vo.displayType == DisplayType.Memo
            || m_vo.displayType == DisplayType.TextLong
            || m_vo.displayType == DisplayType.Binary
            || m_vo.displayType == DisplayType.RowID
            || IsEncrypted())
        {
            //	ignore
        }
        else if (m_value is bool boolValue)
        {
            BackupValue(); // teo_sarca [ 1699826 ]
            if (!IsParentTabField())
            {
                SetContext(m_vo.ctx, m_vo.WindowNo, columnName, boolValue);
            }

            SetContextTab(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, columnName,
                m_value == null ? null : (boolValue ? "Y" : "N"));
        }
        else if (m_value is DateTime timestamp)
        {
            BackupValue(); // teo_sarca [ 1699826 ]
            if (!IsParentTabField())
            {
                SetContext(m_vo.ctx, m_vo.WindowNo, columnName, timestamp);
            }

            // BUG:3075946 KTU - Fix Thai Date
            // Java only leaves this null when m_value is null or its toString() is empty, which cannot happen for the
            // Timestamp branch; the formatted value is therefore always produced.
            var stringValue = DisplayType.GetTimestampFormat_Default().Format(timestamp);

            SetContextTab(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, columnName, stringValue);
            // KTU - Fix Thai Date
        }
        else
        {
            BackupValue(); // teo_sarca [ 1699826 ]
            if (!IsParentTabField())
            {
                SetContext(m_vo.ctx, m_vo.WindowNo, columnName,
                    m_value == null ? null : ToValueString(m_value));
            }

            SetContextTab(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, columnName,
                m_value == null ? null : ToValueString(m_value));
        }
    }

    /// <summary>Sets the value and validates it.</summary>
    /// <param name="newValue">Value.</param>
    /// <param name="inserting">Inserting.</param>
    /// <returns><see langword="null"/> or an error message.</returns>
    public string? SetValueValidate(string? newValue, bool inserting)
    {
        if (newValue == null)
        {
            SetValue();
        }

        //	Data Type Test
        var dt = GetDisplayType();
        try
        {
            //	Return Integer
            if (dt == DisplayType.Integer
                || (DisplayType.IsID(dt)
                    && (GetColumnName().EndsWith("_ID", StringComparison.Ordinal)
                        || GetColumnName().EndsWith("_ID_To", StringComparison.Ordinal)
                        || GetColumnName().Equals("AD_Key") || GetColumnName().Equals("AD_Display")
                        || GetColumnName().EndsWith("_Acct", StringComparison.Ordinal)))
                || GetColumnName().EndsWith("atedBy", StringComparison.Ordinal)
               )
            {
                var i = int.Parse(newValue!, CultureInfo.InvariantCulture);
                SetValue(i, inserting);
            }
            //	Return BigDecimal
            else if (DisplayType.IsNumeric(dt))
            {
                var value = ParseNumberValue(dt, newValue!);
                SetValue(value, inserting);
                return null;
            }
            //	Return Timestamp
            else if (DisplayType.IsDate(dt))
            {
                var time = DisplayType.GetDateFormat_Jdbc().Parse(newValue!);
                SetValue(time, inserting);
                return null;
            }
            //	Return Boolean
            else if (dt == DisplayType.YesNo)
            {
                bool? value = null;
                if (newValue!.Equals("Y"))
                {
                    value = true;
                }
                else if (newValue!.Equals("N"))
                {
                    value = false;
                }
                else
                {
                    return GetColumnName() + " = " + newValue + " - Must be Y/N";
                }

                SetValue(value, inserting);
                return null;
            }
            else if (DisplayType.IsText(dt))
            {
                SetValue(newValue, inserting);
                return null;
            }
            else
            {
                // Java: getColumnName() + " not mapped " + DisplayType.getDescription(dt);
                // getDescription(int) is not ported (see the DisplayType remarks), so the numeric id is reported.
                return GetColumnName() + " not mapped " + dt;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "Value=" + newValue, ex);

            var error = ex.Message;
            if (string.IsNullOrEmpty(error))
            {
                error = ex.ToString();
            }

            return GetColumnName() + " = " + newValue + " - " + error;
        }

        //	ID - test ID
        if (!DisplayType.IsID(dt))
        {
            return null;
        }

        //TODO: setValueValidate

        return null;
    }	//	setValueValidate

    /// <summary>Returns the current value.</summary>
    /// <returns>The current value.</returns>
    public object? GetValue()
    {
        return m_value;
    }   //  getValue

    /// <summary>Sets the old/previous value flag (i.e. do not fire the property change).</summary>
    /// <param name="value">If <see langword="false"/> the property change is always fired.</param>
    public void SetValueNoFire(bool value)
    {
        m_valueNoFire = value;
    }   //  setOldValue

    /// <summary>Returns the old/previous value (called from GridTab.processCallout).</summary>
    /// <returns>The old value.</returns>
    public object? GetOldValue()
    {
        return m_oldValue;
    }   //  getOldValue

    /// <summary>Sets the error value (the value that caused an error).</summary>
    /// <param name="errorValue">Error message.</param>
    public void SetErrorValue(string? errorValue)
    {
        m_errorValue = errorValue;
        m_errorValueFlag = true;
    }   //  setErrorValue

    /// <summary>Returns the error value (the value that caused an error) <b>and</b> resets it to null.</summary>
    /// <returns>The error value.</returns>
    public string? GetErrorValue()
    {
        var s = m_errorValue;
        m_errorValue = null;
        m_errorValueFlag = false;
        return s;
    }   //  getErrorValue

    /// <summary>Returns whether the value has an error (HTML interface) <b>and</b> resets it to false.</summary>
    /// <returns>Whether there is an error.</returns>
    public bool IsErrorValue()
    {
        var b = m_errorValueFlag;
        m_errorValueFlag = false;
        return b;
    }   //  isErrorValue

    /// <summary>Overwrites the default display length.</summary>
    /// <param name="length">New length.</param>
    public void SetDisplayLength(int length)
    {
        m_vo.DisplayLength = length;
    }   //  setDisplayLength

    /// <summary>Overwrites the displayed flag.</summary>
    /// <param name="displayed"><see langword="true"/> if displayed.</param>
    public void SetDisplayed(bool displayed)
    {
        m_vo.IsDisplayed = displayed;
    }   //  setDisplayed

    /// <summary>Whether a mnemonic should be created for the field.</summary>
    /// <returns><see langword="false"/> for read-only, client, org and document-no fields.</returns>
    public bool IsCreateMnemonic()
    {
        if (IsReadOnly()
            || m_vo.ColumnName.Equals("AD_Client_ID")
            || m_vo.ColumnName.Equals("AD_Org_ID")
            || m_vo.ColumnName.Equals("DocumentNo"))
        {
            return false;
        }

        return true;
    }

    /// <summary>Returns the label mnemonic.</summary>
    /// <returns>The mnemonic.</returns>
    public char GetMnemonic()
    {
        return m_mnemonic;
    }	//	getMnemonic

    /// <summary>Sets the label mnemonic.</summary>
    /// <param name="mnemonic">The mnemonic.</param>
    public void SetMnemonic(char mnemonic)
    {
        m_mnemonic = mnemonic;
    }	//	setMnemonic

    /// <summary>Returns the string representation.</summary>
    /// <returns>The string representation.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("GridField[")
            .Append(m_vo.ColumnName).Append('=').Append(m_value);
        if (IsKey())
        {
            sb.Append("(Key)");
        }

        if (IsParentColumn())
        {
            sb.Append("(Parent)");
        }

        sb.Append(", IsDisplayed=").Append(m_vo.IsDisplayed);
        sb.Append(']');
        return sb.ToString();
    }   //  toString

    /// <summary>Returns the extended string representation.</summary>
    /// <returns>The string representation.</returns>
    public string ToStringX()
    {
        var sb = new StringBuilder("MField[");
        sb.Append(m_vo.ColumnName).Append('=').Append(m_value)
            .Append(",DisplayType=").Append(GetDisplayType())
            .Append(']');
        return sb.ToString();
    }   //  toStringX

    /**************************************************************************
     *  Accessors
     *************************************************************************/

    /// <summary>Returns the column name.</summary>
    /// <returns>The column name.</returns>
    public string GetColumnName()
    {
        return m_vo.ColumnName;
    }	//	getColumnName

    /// <summary>Returns the column name alias (FR [ 344 ]).</summary>
    /// <returns>The alias.</returns>
    public string GetColumnNameAlias()
    {
        return m_vo.ColumnNameAlias;
    }	//	getColumnNameAlias

    /// <summary>Returns the column name or SQL, with/without <c>AS</c>.</summary>
    /// <param name="withAS">Include <c>AS ColumnName</c> for virtual columns in select statements.</param>
    /// <returns>The column name or SQL.</returns>
    public string GetColumnSQL(bool withAS)
    {
        var columnSql = m_vo.ColumnSQL;
        if (columnSql != null && columnSql.Length > 0)
        {
            var retValue = ParseContext(Env.GetCtx(), m_vo.WindowNo, columnSql, false);
            if (withAS)
            {
                return retValue + " AS " + m_vo.ColumnName;
            }

            return retValue;
        }

        return m_vo.ColumnName;
    }	//	getColumnSQL

    /// <summary>Whether the column is virtual.</summary>
    /// <returns><see langword="true"/> if the column is virtual.</returns>
    public bool IsVirtualColumn()
    {
        var columnSql = m_vo.ColumnSQL;
        if (columnSql != null && columnSql.Length > 0
                              //	FR [ 344 ]
                              && !m_vo.IsColumnSQLReference)
        {
            return true;
        }

        return false;
    }	//	isColumnVirtual

    /// <summary>Returns the header.</summary>
    /// <returns>The header.</returns>
    public string GetHeader()
    {
        return m_vo.Header;
    }

    /// <summary>Returns the display type.</summary>
    /// <returns>The display type.</returns>
    public int GetDisplayType()
    {
        return m_vo.displayType;
    }

    /// <summary>Sets the display type.</summary>
    /// <param name="displayType">The display type.</param>
    public void SetDisplayType(int displayType)
    {
        m_vo.displayType = displayType;
    }

    /// <summary>Returns <c>AD_Reference_Value_ID</c>.</summary>
    /// <returns>The reference value.</returns>
    public int GetAD_Reference_Value_ID()
    {
        return m_vo.AD_Reference_Value_ID;
    }

    /// <summary>Returns <c>AD_Window_ID</c>.</summary>
    /// <returns>The window.</returns>
    public int GetAD_Window_ID()
    {
        return m_vo.AD_Window_ID;
    }

    /// <summary>Returns the window number.</summary>
    /// <returns>The window number.</returns>
    public int GetWindowNo()
    {
        return m_vo.WindowNo;
    }

    /// <summary>Returns <c>AD_Column_ID</c>.</summary>
    /// <returns>The column.</returns>
    public int GetAD_Column_ID()
    {
        return m_vo.AD_Column_ID;
    }

    /// <summary>Returns the display length.</summary>
    /// <returns>The display length.</returns>
    public int GetDisplayLength()
    {
        return m_vo.DisplayLength;
    }

    /// <summary>Whether the field is on the same line.</summary>
    /// <returns><see langword="true"/> if on the same line.</returns>
    public bool IsSameLine()
    {
        return m_vo.IsSameLine;
    }

    /// <summary>Whether the field is displayed.</summary>
    /// <returns><see langword="true"/> if displayed.</returns>
    public bool IsDisplayed()
    {
        return m_vo.IsDisplayed;
    }

    /// <summary>Whether the field is displayed in the grid.</summary>
    /// <returns><see langword="true"/> if displayed.</returns>
    public bool IsDisplayedGrid()
    {
        return m_vo.IsDisplayedGrid;
    }

    /// <summary>Returns the grid sequence number.</summary>
    /// <returns>The sequence number.</returns>
    public int GetSeqNoGrid()
    {
        return m_vo.SeqNoGrid;
    }

    /// <summary>Returns the display logic.</summary>
    /// <returns>The display logic.</returns>
    public string GetDisplayLogic()
    {
        return m_vo.DisplayLogic;
    }

    /// <summary>Returns the default value.</summary>
    /// <returns>The default value.</returns>
    public string GetDefaultValue()
    {
        return m_vo.DefaultValue;
    }

    /// <summary>Sets the default value.</summary>
    /// <param name="defaultValue">The default value.</param>
    public void SetDefaultValue(string? defaultValue)
    {
        m_vo.DefaultValue = defaultValue ?? "";
    }

    /// <summary>Whether the field is read-only.</summary>
    /// <returns><see langword="true"/> if read-only.</returns>
    public bool IsReadOnly()
    {
        if (IsVirtualColumn())
        {
            return true;
        }

        return m_vo.IsReadOnly;
    }

    /// <summary>Whether the field is updateable.</summary>
    /// <returns><see langword="true"/> if updateable.</returns>
    public bool IsUpdateable()
    {
        if (IsVirtualColumn())
        {
            return false;
        }

        return m_vo.IsUpdateable;
    }

    /// <summary>Whether the field supports autocompletion.</summary>
    /// <returns><see langword="true"/> if autocomplete.</returns>
    public bool IsAutocomplete()
    {
        return m_vo.IsAutocomplete;
    }

    /// <summary>Whether the field may be copied.</summary>
    /// <returns><see langword="true"/> if copy is allowed.</returns>
    public bool IsAllowCopy()
    {
        return m_vo.IsAllowCopy;
    }

    /// <summary>Whether a new attribute instance may be created.</summary>
    /// <returns><see langword="true"/> if allowed.</returns>
    public bool IsAllowNewAttributeInstance()
    {
        return m_vo.IsAllowNewAttributeInstance;
    }

    /// <summary>Whether the field is always updateable.</summary>
    /// <returns><see langword="true"/> if always updateable.</returns>
    public bool IsAlwaysUpdateable()
    {
        if (IsVirtualColumn() || !m_vo.IsUpdateable)
        {
            return false;
        }

        return m_vo.IsAlwaysUpdateable;
    }

    /// <summary>Whether the field is a heading.</summary>
    /// <returns>The heading flag.</returns>
    public bool IsHeading()
    {
        return m_vo.IsHeading;
    }

    /// <summary>Whether the field is field-only.</summary>
    /// <returns>The field-only flag.</returns>
    public bool IsFieldOnly()
    {
        return m_vo.IsFieldOnly;
    }

    /// <summary>Whether the field is encrypted for display.</summary>
    /// <returns>The encrypted-field flag.</returns>
    public bool IsEncryptedField()
    {
        return m_vo.IsEncryptedField;
    }

    /// <summary>Whether the field is encrypted for display or obscured.</summary>
    /// <returns>The encrypted-field flag.</returns>
    public bool IsEncrypted()
    {
        if (m_vo.IsEncryptedField)
        {
            return true;
        }

        var ob = GetObscureType();
        if (ob != null && ob.Length > 0)
        {
            return true;
        }

        if (m_vo.ColumnName != null && m_vo.ColumnName.Equals("Password"))
        {
            return true;
        }

        return false;
    }

    /// <summary>Whether the column is encrypted for storage.</summary>
    /// <returns>The encrypted-column flag.</returns>
    public bool IsEncryptedColumn()
    {
        return m_vo.IsEncryptedColumn;
    }

    /// <summary>Whether the field is a selection column.</summary>
    /// <returns>The selection flag.</returns>
    public bool IsSelectionColumn()
    {
        return m_vo.IsSelectionColumn;
    }

    /// <summary>Returns the obscure type.</summary>
    /// <returns>The obscure type, or <see langword="null"/>.</returns>
    public string? GetObscureType()
    {
        return m_vo.ObscureType;
    }

    /// <summary>Returns the sort number.</summary>
    /// <returns>The sort number.</returns>
    public int GetSortNo()
    {
        return m_vo.SortNo;
    }

    /// <summary>Returns the field length.</summary>
    /// <returns>The field length.</returns>
    public int GetFieldLength()
    {
        return m_vo.FieldLength;
    }

    /// <summary>Returns the format.</summary>
    /// <returns>The format.</returns>
    public string GetVFormat()
    {
        return m_vo.VFormat;
    }

    /// <summary>Returns the minimum value.</summary>
    /// <returns>The minimum value.</returns>
    public string GetValueMin()
    {
        return m_vo.ValueMin;
    }

    /// <summary>Returns the maximum value.</summary>
    /// <returns>The maximum value.</returns>
    public string GetValueMax()
    {
        return m_vo.ValueMax;
    }

    /// <summary>Returns the field group.</summary>
    /// <returns>The field group.</returns>
    public string GetFieldGroup()
    {
        return m_vo.FieldGroup;
    }

    /// <summary>Returns the field group type.</summary>
    /// <returns>The field group type.</returns>
    public string GetFieldGroupType()
    {
        return m_vo.FieldGroupType;
    }

    /// <summary>Whether the field is the key.</summary>
    /// <returns>The key flag.</returns>
    public bool IsKey()
    {
        return m_vo.IsKey;
    }

    /// <summary>Whether the field is the parent column.</summary>
    /// <returns>The parent column flag.</returns>
    public bool IsParentColumn()
    {
        return m_vo.IsParent;
    }

    /// <summary>Whether the field is the parent link value.</summary>
    /// <returns>The parent value flag.</returns>
    public bool IsParentValue()
    {
        if (m_parentValue is bool parentValue)
        {
            return parentValue;
        }

        if (!DisplayType.IsID(m_vo.displayType) || m_vo.TabNo == 0)
        {
            m_parentValue = false;
        }
        else
        {
        var linkColumnName = Env.GetContext(m_vo.ctx, m_vo.WindowNo, m_vo.TabNo, GridTab.CTX_LinkColumnName);
            if (linkColumnName.Length == 0)
            {
                m_parentValue = false; // teo_sarca, [ 1673886 ]
            }
            else
            {
                m_parentValue = m_vo.ColumnName.Equals(linkColumnName);
            }

            if (m_parentValue == true)
            {
                Log.Config((m_parentValue == true ? "true" : "false")
                           + " - Link(" + linkColumnName + ", W=" + m_vo.WindowNo + ",T=" + m_vo.TabNo
                           + ") = " + m_vo.ColumnName);
            }
            else
            {
                m_parentValue = IsIndirectParentValue();
            }
        }

        return m_parentValue == true;
    }	//	isParentValue

    /// <summary>Returns the callout.</summary>
    /// <returns>The callout.</returns>
    public string GetCallout()
    {
        return m_vo.Callout;
    }

    /// <summary>Returns <c>AD_Process_ID</c>.</summary>
    /// <returns>The process.</returns>
    public int GetAD_Process_ID()
    {
        return m_vo.AD_Process_ID;
    }

    /// <summary>Returns <c>AD_Image_ID</c>.</summary>
    /// <returns>The image id.</returns>
    public int GetAD_Image_ID()
    {
        return m_vo.AD_Image_ID;
    }

    /// <summary>Returns <c>AD_Chart_ID</c>.</summary>
    /// <returns>The chart id.</returns>
    public int GetAD_Chart_ID()
    {
        return m_vo.AD_Chart_ID;
    }

    /// <summary>Returns the description.</summary>
    /// <returns>The description.</returns>
    public string GetDescription()
    {
        return m_vo.Description;
    }

    /// <summary>Returns the help.</summary>
    /// <returns>The help.</returns>
    public string GetHelp()
    {
        return m_vo.Help;
    }

    /// <summary>Returns <c>AD_Tab_ID</c>.</summary>
    /// <returns>The tab.</returns>
    public int GetAD_Tab_ID()
    {
        return m_vo.AD_Tab_ID;
    }

    /// <summary>Returns the value object.</summary>
    /// <returns>The value object.</returns>
    public GridFieldVO GetVO()
    {
        return m_vo;
    }

    /// <summary>Whether this is a long (string/text) field (over 60/2=30 characters).</summary>
    /// <returns><see langword="true"/> if long field.</returns>
    public bool IsLongField()
    {
        return m_vo.DisplayLength >= MAXDISPLAY_LENGTH / 2;
    }   //  isLongField

    /// <summary>Returns <c>AD_Field_ID</c>.</summary>
    /// <returns>The field.</returns>
    public int GetAD_Field_ID()
    {
        return m_vo.AD_Field_ID;
    }

    /**************************************************************************
     *  Helpers reproducing the unported Env / MLookup members
     *************************************************************************/

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }	//	setContext

    /// <summary>Sets a window context value from a <see cref="bool"/> (<c>Y</c>/<c>N</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, bool value)
        => SetContext(ctx, windowNo, context, value ? "Y" : "N");

    /// <summary>Sets a window context value from a <see cref="DateTime"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value (stored with the default timestamp format, as Java does).</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, DateTime value)
        => SetContext(ctx, windowNo, context, DisplayType.GetTimestampFormat_Default().Format(value));

    /// <summary>Sets a window/tab context value (Java <c>Env.setContext(Properties, int, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null becomes <c>"0"</c> for <c>*_ID</c> keys and <c>""</c> otherwise.</param>
    private static void SetContextTab(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context,
        string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (value is null)
        {
            value = context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        }

        ctx[windowNo + "|" + tabNo + "|" + context] = value;
    }	//	setContext

    /// <summary>Returns a preference value (Java <c>Env.getPreference(Properties, int, String, boolean)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWindowId">AD_Window_ID.</param>
    /// <param name="context">Entity to search.</param>
    /// <param name="system">System-level preference (vs. user-defined).</param>
    /// <returns>The preference value, or <c>""</c>.</returns>
    private static string GetPreference(IDictionary<string, object?> ctx, int adWindowId, string context, bool system)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        string? retValue;
        //
        if (!system) //	User Preferences
        {
            retValue = GetProperty(ctx, "P" + adWindowId + "|" + context); //	Window Pref
            retValue ??= GetProperty(ctx, "P|" + context); //	Global Pref
        }
        else //	System Preferences
        {
            retValue = GetProperty(ctx, "#" + context); //	Login setting
            retValue ??= GetProperty(ctx, "$" + context); //	Accounting setting
        }

        //
        return retValue ?? "";
    }	//	getPreference

    /// <summary>Returns a raw context property, or <see langword="null"/> when absent.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="key">Context key.</param>
    /// <returns>The property string, or <see langword="null"/>.</returns>
    private static string? GetProperty(IDictionary<string, object?> ctx, string key)
        => ctx.TryGetValue(key, out var value) ? value?.ToString() : null;

    /// <summary>
    /// Replaces global or window <c>@tag@</c> context variables in <paramref name="value"/>
    /// (Java <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c> with <c>ignoreUnparsable = false</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value,
        bool onlyWindow)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        //jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        { //odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Severe("No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; //	token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }	//	parseContext

    /// <summary>Formats a context value the way Java's <c>toString()</c> would (culture-invariant).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The string form.</returns>
    private static string? ToValueString(object? value)
        => value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses a number with the display type's number format.
    /// </summary>
    /// <param name="displayType">Display type.</param>
    /// <param name="value">String value.</param>
    /// <returns>The parsed number.</returns>
    /// <remarks>
    /// Substitute for Java's <c>(BigDecimal) DisplayType.getNumberFormat(dt).parse(newValue)</c>: the ported
    /// <see cref="DecimalFormat"/> formats but does not parse, so the value is parsed with the format's culture and the
    /// usual number styles (the same separators the formatter would accept).
    /// </remarks>
    private static decimal ParseNumberValue(int displayType, string value)
    {
        var format = DisplayType.GetNumberFormat(displayType);
        return decimal.Parse(value, NumberStyles.Number | NumberStyles.AllowExponent, format.Culture);
    }

    /// <summary>Disposes the lookup using the concrete implementation when available.</summary>
    /// <param name="lookup">The lookup.</param>
    private static void DisposeConcreteLookup(Compiere.Model.Lookup.Lookup lookup)
    {
        if (lookup is MLookup mlookup)
        {
            mlookup.Dispose();
            return;
        }

        lookup.Dispose();
    }

    /// <summary>Waits for the lookup load using the concrete implementation when available.</summary>
    /// <param name="lookup">The lookup.</param>
    private static void LoadCompleteConcreteLookup(Compiere.Model.Lookup.Lookup lookup)
    {
        if (lookup is MLookup mlookup)
        {
            mlookup.LoadComplete();
            return;
        }

        lookup.LoadComplete();
    }

    /// <summary>Returns the validation code using the concrete implementation when available.</summary>
    /// <param name="lookup">The lookup.</param>
    /// <returns>The validation code.</returns>
    private static string GetConcreteValidation(Compiere.Model.Lookup.Lookup lookup)
        => lookup is MLookup mlookup ? mlookup.GetValidation() : lookup.GetValidation();

    /// <summary>Refreshes the lookup using the concrete implementation when available.</summary>
    /// <param name="lookup">The lookup.</param>
    private static void RefreshConcreteLookup(Compiere.Model.Lookup.Lookup lookup)
    {
        if (lookup is MLookup mlookup)
        {
            mlookup.Refresh();
            return;
        }

        lookup.Refresh();
    }

    /// <summary>Returns whether the lookup is validated, using the concrete implementation when available.</summary>
    /// <param name="lookup">The lookup.</param>
    /// <returns><see langword="true"/> if validated.</returns>
    private static bool IsConcreteValidated(Compiere.Model.Lookup.Lookup lookup)
        => lookup is MLookup mlookup ? mlookup.IsValidated() : lookup.IsValidated();
}

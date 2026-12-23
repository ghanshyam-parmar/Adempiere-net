using Adempiere.Core.Domains.Models;
using Compiere.Model.Lookup;
using Compiere.Model.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Field Model Value Object: the display attributes of <c>AD_Field</c> combined with the storage attributes of
/// <c>AD_Column</c>.
/// Port of <c>org.compiere.model.GridFieldVO</c>.
/// </summary>
/// <remarks>
/// Placement: the Java class is in <c>org.compiere.model</c>; the port keeps it in <see cref="Compiere.Model"/> and the
/// file lives in <c>Compiere\Model\Stage4</c> only because that folder is the batch staging area (the Java package name
/// is what the namespace reproduces).
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c>/<c>Timestamp</c> are not part of this class.</item>
/// <item><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter serialization
/// is unavailable and no serialized form of this object exists in the port (same rule as <c>MLookupInfo</c>).</item>
/// <item><c>create</c>/<c>createParameter</c>/<c>createStdField</c>/<c>createField</c>/<c>setCtx</c>/<c>initFinish</c>/
/// <c>loadLookupInfo</c>/<c>clone</c>/<c>toString</c> → the same Java names in PascalCase
/// (<see cref="Create"/>, <see cref="CreateParameter(IDictionary{string,object?},int,MProcessPara)"/>,
/// <see cref="CreateStdField"/>, <see cref="CreateField"/>, <see cref="SetCtx"/>, <see cref="InitFinish"/>,
/// <see cref="LoadLookupInfo"/>, <see cref="Clone"/>, <see cref="ToString"/>).</item>
/// <item>The Java generated model is ported separately, so the <c>MField</c>/<c>MColumn</c>/<c>MProcessPara</c> getters
/// used by Java are the port's properties/accessors: <c>field.getName()</c> → <c>field.Name</c>,
/// <c>field.isSameLine()</c> → <c>field.IsSameLine == "Y"</c> (the generated column is the <c>Y</c>/<c>N</c>
/// <see cref="string"/>), <c>field.getSortNo()</c> (<c>Integer</c>) → <c>field.SortNo</c>
/// (<see cref="decimal"/>?) cast to <see cref="int"/>.</item>
/// <item><c>MColumn</c> in the port exposes only the Java getters that other ported code needed (<c>GetColumnName</c>,
/// <c>GetAD_Reference_ID</c>, <c>IsMandatory</c>, <c>IsUpdateable</c>, <c>IsKey</c>, <c>IsParent</c>,
/// <c>IsEncrypted</c>, <c>GetFieldLength</c>, <c>GetColumnSQL</c>, <c>GetDefaultValue</c>, …); the remaining column
/// attributes (<c>IsAlwaysUpdateable</c>, <c>IsSelectionColumn</c>, <c>VFormat</c>, <c>ValueMin</c>, <c>ValueMax</c>,
/// <c>Callout</c>, <c>AD_Process_ID</c>, <c>AD_Image_ID</c>, <c>AD_Chart_ID</c>, <c>ReadOnlyLogic</c>,
/// <c>MandatoryLogic</c>, <c>AD_Val_Rule_ID</c>, <c>InfoFactoryClass</c>, <c>IsAutocomplete</c>, <c>Description</c>,
/// <c>Help</c>, <c>IsRange</c>) are read through the generic <see cref="PO"/> accessors with the same column names
/// (<see cref="ColumnString"/>/<see cref="ColumnInt"/>/<see cref="ColumnYesNo"/>), exactly as <c>MField</c> reads
/// <c>AD_Element</c> in the port.</item>
/// <item><c>fieldGroup.get_Translation(COLUMNNAME_Name)</c>: the ported <see cref="PO.Get_Translation(string,string)"/>
/// takes the language explicitly, so <c>Env.getAD_Language(ctx)</c> is passed — the same language Java's one-argument
/// <c>get_Translation(String)</c> resolves.</item>
/// <item>JDBC <c>null</c> on the NOT NULL dictionary columns (<c>ColumnName</c>, <c>Name</c>, descriptions, …) is
/// normalized to <c>""</c> because the value-object fields are non-nullable <see cref="string"/> in the port; Java would
/// carry the <c>null</c>.</item>
/// <item>Java's trailing <c>if (vo.Header == null) vo.Header = vo.ColumnName;</c> in <see cref="Create"/> is folded into
/// <c>field.Name ?? vo.ColumnName</c> (same outcome, no nullable field).</item>
/// <item><see cref="CreateParameter(IDictionary{string,object?},int,MProcessPara)"/>'s trailing
/// <c>if (vo.DefaultValue2 == null) vo.DefaultValue2 = "";</c> is folded into the <c>?? ""</c> normalization of
/// <c>getDefaultValue2()</c>.</item>
/// <item><see cref="ToString"/> renders <c>ctx</c> with the dictionary's own <c>ToString()</c>; Java printed the
/// <c>Properties</c> dump. This is diagnostic text only.</item>
/// </list>
/// <para>
/// <b>Java duplicate kept:</b> <see cref="CreateStdField"/> and <see cref="CreateField"/> have identical bodies in Java
/// (lines 288-326); both are ported unchanged so callers written against either name keep compiling.
/// </para>
/// </remarks>
public class GridFieldVO
{
    /// <summary>Info factory class name.</summary>
    public string? InfoFactoryClass = null;

    /// <summary>Range lookup flag (FR [ 349 ]).</summary>
    public bool IsRangeLookup = false;

    /// <summary>Embedded flag.</summary>
    public bool isEmbedded = false;

    /// <summary>Context.</summary>
    public IDictionary<string, object?> ctx = null!;

    /// <summary>Window No.</summary>
    public int WindowNo;

    /// <summary>Tab No.</summary>
    public int TabNo;

    /// <summary>AD_Window_ID.</summary>
    public int AD_Window_ID;

    /// <summary>AD_Tab_ID.</summary>
    public int AD_Tab_ID;

    /// <summary>Is the tab read only.</summary>
    public bool tabReadOnly = false;

    /// <summary>Is process parameter.</summary>
    public bool isProcess = false;

    /// <summary>Column name.</summary>
    public string ColumnName = "";

    /// <summary>Column SQL (virtual column expression).</summary>
    public string? ColumnSQL;

    /// <summary>Label.</summary>
    public string Header = "";

    /// <summary>Display type.</summary>
    public int displayType = 0;

    /// <summary>Table ID.</summary>
    public int AD_Table_ID = 0;

    /// <summary>Column ID.</summary>
    public int AD_Column_ID = 0;

    /// <summary>Display length.</summary>
    public int DisplayLength = 0;

    /// <summary>Same line.</summary>
    public bool IsSameLine = false;

    /// <summary>Displayed.</summary>
    public bool IsDisplayed = false;

    /// <summary>Displayed in the grid.</summary>
    public bool IsDisplayedGrid = true;

    /// <summary>Displayed in the quick-entry form.</summary>
    public bool IsQuickEntry = false;

    /// <summary>Grid display sequence.</summary>
    public int SeqNoGrid = 0;

    /// <summary>Preferred size in list view.</summary>
    public int PreferredWidth = 0;

    /// <summary>Display logic.</summary>
    public string DisplayLogic = "";

    /// <summary>Default value.</summary>
    public string DefaultValue = "";

    /// <summary>Mandatory.</summary>
    public bool IsMandatory = false;

    /// <summary>Read only.</summary>
    public bool IsReadOnly = false;

    /// <summary>Updateable.</summary>
    public bool IsUpdateable = false;

    /// <summary>Always updateable.</summary>
    public bool IsAlwaysUpdateable = false;

    /// <summary>Heading only.</summary>
    public bool IsHeading = false;

    /// <summary>Field only.</summary>
    public bool IsFieldOnly = false;

    /// <summary>Display encryption.</summary>
    public bool IsEncryptedField = false;

    /// <summary>Storage encryption.</summary>
    public bool IsEncryptedColumn = false;

    /// <summary>Find selection.</summary>
    public bool IsSelectionColumn = false;

    /// <summary>Order by.</summary>
    public int SortNo = 0;

    /// <summary>Field length.</summary>
    public int FieldLength = 0;

    /// <summary>Format enforcement.</summary>
    public string VFormat = "";

    /// <summary>Minimum value.</summary>
    public string ValueMin = "";

    /// <summary>Maximum value.</summary>
    public string ValueMax = "";

    /// <summary>Field group.</summary>
    public string FieldGroup = "";

    /// <summary>Field group type.</summary>
    public string FieldGroupType = "";

    /// <summary>Primary key.</summary>
    public bool IsKey = false;

    /// <summary>Foreign key.</summary>
    public bool IsParent = false;

    /// <summary>Callout.</summary>
    public string Callout = "";

    /// <summary>Process.</summary>
    public int AD_Process_ID = 0;

    /// <summary>Image.</summary>
    public int AD_Image_ID = 0;

    /// <summary>Chart.</summary>
    public int AD_Chart_ID = 0;

    /// <summary>Description.</summary>
    public string Description = "";

    /// <summary>Help.</summary>
    public string Help = "";

    /// <summary>Mandatory logic.</summary>
    public string MandatoryLogic = "";

    /// <summary>Read only logic.</summary>
    public string ReadOnlyLogic = "";

    /// <summary>Display obscure.</summary>
    public string? ObscureType = null;

    /// <summary>Allow copy.</summary>
    public bool IsAllowsCopy = false;

    /// <summary>Information only.</summary>
    public bool IsInfoOnly = false;

    /// <summary>Lookup validation code.</summary>
    public string ValidationCode = "";

    /// <summary>Reference value.</summary>
    public int AD_Reference_Value_ID = 0;

    /// <summary>Process parameter range.</summary>
    public bool IsRange = false;

    /// <summary>Process parameter value 2.</summary>
    public string DefaultValue2 = "";

    /// <summary>Lookup value object.</summary>
    public MLookupInfo? lookupInfo = null;

    /// <summary>Field ID.</summary>
    public int AD_Field_ID = 0;

    /// <summary>Included tab ID (FR [ 1757088 ]).</summary>
    public int Included_Tab_ID = 0;

    /// <summary>Collapse by default.</summary>
    public bool IsCollapsedByDefault = false;

    /// <summary>Autocompletion for text fields (FR [ 1757088 ]).</summary>
    public bool IsAutocomplete = false;

    /// <summary>Alias defined by the smart browser.</summary>
    public string ColumnNameAlias = "";

    /// <summary>Is the column SQL like a reference (FR [ 344 ]).</summary>
    public bool IsColumnSQLReference = false;

    /// <summary>Allow copy (IDEMPIERE-67).</summary>
    public bool IsAllowCopy = false;

    /// <summary>Allow new attribute instance (Adaxa Ticket#1406).</summary>
    public bool IsAllowNewAttributeInstance = false;

    /// <summary>Field definition id (Adaxa Ticket#1406).</summary>
    public int AD_FieldDefinition_ID = 0;

    /**************************************************************************
     *  Create Field Value Object.
     *  @param ctx context
     *  @param windowNo window
     *  @param tabNo tab
     *  @param windowId window
     *  @param tabId tab
     *  @param readOnly r/o
     *  @param field field
     *  @return field value object
     *************************************************************************/

    /// <summary>Creates the field value object of an <c>AD_Field</c>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="windowId">AD_Window_ID.</param>
    /// <param name="tabId">AD_Tab_ID.</param>
    /// <param name="readOnly">Whether the tab is read-only.</param>
    /// <param name="field">The <c>AD_Field</c> row (columns <c>AD_Field</c> + <c>AD_Column</c>).</param>
    /// <returns>The field value object.</returns>
    public static GridFieldVO Create(IDictionary<string, object?> ctx, int windowNo, int tabNo,
        int windowId, int tabId, bool readOnly, MField field)
    {
        var vo = new GridFieldVO(ctx, windowNo, tabNo, windowId, tabId, readOnly);
        var column = MColumn.Get(ctx, field.AD_Column_ID);
        vo.ColumnName = column.GetColumnName() ?? "";
        vo.Header = field.Name ?? vo.ColumnName;
        vo.displayType = field.AD_Reference_ID;
        if (vo.displayType == 0)
        {
            vo.displayType = column.GetAD_Reference_ID();
        }

        vo.AD_Field_ID = field.AD_Field_ID;
        vo.AD_Column_ID = field.AD_Column_ID;
        vo.AD_Table_ID = column.GetAD_Table_ID();
        vo.DisplayLength = field.DisplayLength;
        vo.IsSameLine = field.IsSameLine == "Y";
        vo.IsDisplayed = field.IsDisplayed == "Y";
        vo.IsDisplayedGrid = field.IsDisplayedGrid == "Y";
        vo.SeqNoGrid = field.SeqNoGrid;
        vo.DisplayLogic = field.DisplayLogic ?? "";
        vo.DefaultValue = field.DefaultValue ?? "";
        // Default value.
        if (global::Compiere.Util.Util.IsEmpty(vo.DefaultValue))
        {
            vo.DefaultValue = column.GetDefaultValue() ?? "";
        }

        // Mandatory.
        if (!global::Compiere.Util.Util.IsEmpty(field.IsMandatory))
        {
            vo.IsMandatory = field.IsMandatory == "Y";
        }
        else
        {
            vo.IsMandatory = column.IsMandatory();
        }

        vo.IsReadOnly = field.IsReadOnly == "Y";
        vo.IsUpdateable = column.IsUpdateable();
        vo.IsAlwaysUpdateable = ColumnYesNo(column, "IsAlwaysUpdateable");
        vo.IsHeading = field.IsHeading == "Y";
        vo.IsFieldOnly = field.IsFieldOnly == "Y";
        vo.IsEncryptedField = field.IsEncrypted == "Y";
        vo.IsEncryptedColumn = column.IsEncrypted();
        vo.IsSelectionColumn = ColumnYesNo(column, "IsSelectionColumn");
        vo.SortNo = field.SortNo is decimal sortNo ? (int)sortNo : 0;
        vo.FieldLength = column.GetFieldLength();
        vo.VFormat = ColumnString(column, "VFormat") ?? "";
        vo.ValueMin = ColumnString(column, "ValueMin") ?? "";
        vo.ValueMax = ColumnString(column, "ValueMax") ?? "";
        if (field.AD_FieldGroup_ID > 0)
        {
            var fieldGroup = new X_AD_FieldGroup(ctx, field.AD_FieldGroup_ID, null);
            vo.FieldGroup = fieldGroup.Get_Translation(X_AD_FieldGroup.COLUMNNAME_Name, Env.GetAD_Language(ctx))
                            ?? "";
            vo.FieldGroupType = fieldGroup.FieldGroupType ?? "";
            vo.IsCollapsedByDefault = fieldGroup.IsCollapsedByDefault == "Y";
        }

        vo.IsKey = column.IsKey();
        vo.IsParent = column.IsParent();
        vo.Description = field.Description ?? "";
        if (global::Compiere.Util.Util.IsEmpty(vo.Description))
        {
            vo.Description = ColumnString(column, "Description") ?? "";
        }

        vo.Help = field.Help ?? "";
        if (global::Compiere.Util.Util.IsEmpty(vo.Help))
        {
            vo.Help = ColumnString(column, "Help") ?? "";
        }

        vo.Callout = ColumnString(column, "Callout") ?? "";
        vo.AD_Process_ID = ColumnInt(column, "AD_Process_ID");
        vo.AD_Image_ID = field.AD_Image_ID;
        if (vo.AD_Image_ID == 0)
        {
            vo.AD_Image_ID = ColumnInt(column, "AD_Image_ID");
        }

        vo.AD_Chart_ID = ColumnInt(column, "AD_Chart_ID");
        vo.ReadOnlyLogic = ColumnString(column, "ReadOnlyLogic") ?? "";
        vo.MandatoryLogic = ColumnString(column, "MandatoryLogic") ?? "";
        vo.ObscureType = field.ObscureType;
        //
        vo.AD_Reference_Value_ID = field.AD_Reference_Value_ID;
        if (vo.AD_Reference_Value_ID == 0)
        {
            vo.AD_Reference_Value_ID = column.GetAD_Reference_Value_ID();
        }

        // Validation rule.
        var validationRuleId = field.AD_Val_Rule_ID;
        if (validationRuleId == 0)
        {
            validationRuleId = ColumnInt(column, "AD_Val_Rule_ID");
        }

        if (validationRuleId > 0)
        {
            var validation = MValRule.Get(ctx, validationRuleId);
            vo.ValidationCode = validation.Code ?? "";
        }

        vo.ColumnSQL = column.GetColumnSQL();
        vo.Included_Tab_ID = field.Included_Tab_ID;
        // Info Factory class.
        vo.InfoFactoryClass = field.InfoFactoryClass;
        if (global::Compiere.Util.Util.IsEmpty(vo.InfoFactoryClass))
        {
            vo.InfoFactoryClass = ColumnString(column, "InfoFactoryClass");
        }

        vo.IsAutocomplete = ColumnYesNo(column, "IsAutocomplete");
        vo.PreferredWidth = field.PreferredWidth;
        // Allows copy.
        vo.IsAllowsCopy = field.IsAllowCopy == "Y";
        vo.IsRangeLookup = ColumnYesNo(column, "IsRange");
        vo.isEmbedded = field.IsEmbedded == "Y";
        vo.AD_FieldDefinition_ID = field.AD_FieldDefinition_ID;
        vo.IsQuickEntry = field.IsQuickEntry == "Y";
        //
        vo.InitFinish();
        return vo;
    }   //  create

    /// <summary>Creates the field value object of a process parameter.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number.</param>
    /// <param name="processParameter">The process parameter.</param>
    /// <returns>The field value object.</returns>
    public static GridFieldVO CreateParameter(IDictionary<string, object?> ctx, int WindowNo,
        MProcessPara processParameter)
    {
        var vo = new GridFieldVO(ctx, WindowNo, 0, 0, 0, false);
        vo.isProcess = true;
        vo.IsDisplayed = true;
        vo.IsReadOnly = false;
        vo.IsUpdateable = true;

        vo.AD_Table_ID = 0;
        vo.AD_Column_ID = processParameter.AD_Process_Para_ID; //	**
        vo.ColumnName = processParameter.ColumnName ?? "";
        vo.Header = processParameter.Get_Translation(X_AD_Process_Para.COLUMNNAME_Name, Env.GetAD_Language(ctx))
                    ?? "";
        vo.Description = processParameter.Get_Translation(X_AD_Process_Para.COLUMNNAME_Description,
                             Env.GetAD_Language(ctx))
                         ?? "";
        vo.Help = processParameter.Get_Translation(X_AD_Process_Para.COLUMNNAME_Help, Env.GetAD_Language(ctx))
                  ?? "";
        vo.displayType = processParameter.AD_Reference_ID;
        vo.IsMandatory = processParameter.IsMandatory == "Y";
        vo.FieldLength = processParameter.FieldLength;
        vo.DisplayLength = vo.FieldLength;
        vo.DefaultValue = processParameter.DefaultValue ?? "";
        vo.DefaultValue2 = processParameter.DefaultValue2 ?? "";
        vo.VFormat = processParameter.VFormat ?? "";
        vo.ValueMin = processParameter.ValueMin ?? "";
        vo.ValueMax = processParameter.ValueMax ?? "";
        vo.IsRange = processParameter.IsRange == "Y";
        //
        vo.AD_Reference_Value_ID = processParameter.AD_Reference_Value_ID;
        //  FR [ 566 ]
        if (processParameter.AD_Val_Rule_ID != 0)
        {
            var valRule = MValRule.Get(ctx, processParameter.AD_Val_Rule_ID);
            vo.ValidationCode = valRule.Code ?? "";
        }

        //
        vo.ReadOnlyLogic = processParameter.ReadOnlyLogic ?? "";
        vo.DisplayLogic = processParameter.DisplayLogic ?? "";
        //	FR [ 566 ]
        vo.IsInfoOnly = processParameter.IsInfoOnly == "Y";
        //
        vo.InitFinish();
        return vo;
    }   //  createParameter

    /// <summary>Creates the range "to" parameter field from the "from" parameter field.</summary>
    /// <param name="voF">The "from" field value object.</param>
    /// <returns>The "to" field value object.</returns>
    public static GridFieldVO CreateParameter(GridFieldVO voF)
    {
        var voT = new GridFieldVO(voF.ctx, voF.WindowNo, voF.TabNo,
            voF.AD_Window_ID, voF.AD_Tab_ID, voF.tabReadOnly);
        voT.isProcess = true;
        voT.IsDisplayed = true;
        voT.IsReadOnly = false;
        voT.IsUpdateable = true;
        //
        voT.AD_Table_ID = voF.AD_Table_ID;
        voT.AD_Column_ID = voF.AD_Column_ID; //  AD_Process_Para_ID
        voT.ColumnName = voF.ColumnName;
        voT.Header = voF.Header;
        voT.Description = voF.Description;
        voT.Help = voF.Help;
        voT.displayType = voF.displayType;
        voT.IsMandatory = voF.IsMandatory;
        voT.FieldLength = voF.FieldLength;
        voT.DisplayLength = voF.FieldLength;
        voT.DefaultValue = voF.DefaultValue;
        voT.DefaultValue2 = voF.DefaultValue2;
        voT.VFormat = voF.VFormat;
        voT.ValueMin = voF.ValueMin;
        voT.ValueMax = voF.ValueMax;
        voT.IsRange = voF.IsRange;
        voT.isEmbedded = voF.isEmbedded;
        voT.DisplayLogic = voF.DisplayLogic;
        voT.ReadOnlyLogic = voF.ReadOnlyLogic;
        voT.ValidationCode = voF.ValidationCode;
        voT.InfoFactoryClass = voF.InfoFactoryClass;
        voT.ColumnNameAlias = voF.ColumnNameAlias;
        //	FR [ 566 ]
        voT.IsInfoOnly = voF.IsInfoOnly;

        //
        // Genied: For a range parameter the second field
        // lookup behaviour should match the first one.
        voT.AD_Reference_Value_ID = voF.AD_Reference_Value_ID;
        voT.InitFinish();

        return voT;
    }   //  createParameter

    /// <summary>Makes a standard field (Created/Updated/By).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number.</param>
    /// <param name="TabNo">Tab number.</param>
    /// <param name="AD_Window_ID">Window.</param>
    /// <param name="AD_Tab_ID">Tab.</param>
    /// <param name="tabReadOnly">Tab is read-only.</param>
    /// <param name="isCreated">Created field (otherwise Updated).</param>
    /// <param name="isTimestamp">Timestamp (not <c>By</c>).</param>
    /// <returns>The field value object.</returns>
    public static GridFieldVO CreateStdField(IDictionary<string, object?> ctx, int WindowNo, int TabNo,
        int AD_Window_ID, int AD_Tab_ID, bool tabReadOnly,
        bool isCreated, bool isTimestamp)
    {
        var vo = new GridFieldVO(ctx, WindowNo, TabNo,
            AD_Window_ID, AD_Tab_ID, tabReadOnly);
        vo.ColumnName = isCreated ? "Created" : "Updated";
        if (!isTimestamp)
        {
            vo.ColumnName += "By";
        }

        vo.displayType = isTimestamp ? DisplayType.DateTime : DisplayType.Table;
        if (!isTimestamp)
        {
            vo.AD_Reference_Value_ID = 110; //	AD_User Table Reference
        }

        vo.IsDisplayed = false;
        vo.IsMandatory = false;
        vo.IsReadOnly = false;
        vo.IsUpdateable = true;
        vo.InitFinish();
        return vo;
    }   //  initStdField

    /// <summary>Makes a standard field (Created/Updated/By).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number.</param>
    /// <param name="TabNo">Tab number.</param>
    /// <param name="AD_Window_ID">Window.</param>
    /// <param name="AD_Tab_ID">Tab.</param>
    /// <param name="tabReadOnly">Tab is read-only.</param>
    /// <param name="isCreated">Created field (otherwise Updated).</param>
    /// <param name="isTimestamp">Timestamp (not <c>By</c>).</param>
    /// <returns>The field value object.</returns>
    /// <remarks>Kept verbatim although Java duplicates <see cref="CreateStdField"/> — see the type remarks.</remarks>
    public static GridFieldVO CreateField(IDictionary<string, object?> ctx, int WindowNo, int TabNo,
        int AD_Window_ID, int AD_Tab_ID, bool tabReadOnly,
        bool isCreated, bool isTimestamp)
    {
        var vo = new GridFieldVO(ctx, WindowNo, TabNo,
            AD_Window_ID, AD_Tab_ID, tabReadOnly);
        vo.ColumnName = isCreated ? "Created" : "Updated";
        if (!isTimestamp)
        {
            vo.ColumnName += "By";
        }

        vo.displayType = isTimestamp ? DisplayType.DateTime : DisplayType.Table;
        if (!isTimestamp)
        {
            vo.AD_Reference_Value_ID = 110; //	AD_User Table Reference
        }

        vo.IsDisplayed = false;
        vo.IsMandatory = false;
        vo.IsReadOnly = false;
        vo.IsUpdateable = true;
        vo.InitFinish();
        return vo;
    }   //  initStdField

    /**************************************************************************
     *  Private constructor.
     *  @param Ctx context
     *  @param windowNo window
     *  @param tabNo tab
     *  @param ad_Window_ID window
     *  @param ad_Tab_ID tab
     *  @param TabReadOnly tab read only
     *************************************************************************/

    /// <summary>Creates the value object; use the static <c>Create</c> factories.</summary>
    private GridFieldVO(IDictionary<string, object?> Ctx, int windowNo, int tabNo,
        int ad_Window_ID, int ad_Tab_ID, bool TabReadOnly)
    {
        ctx = Ctx;
        WindowNo = windowNo;
        TabNo = tabNo;
        AD_Window_ID = ad_Window_ID;
        AD_Tab_ID = ad_Tab_ID;
        tabReadOnly = TabReadOnly;
    }   //  MFieldVO

    /// <summary>Sets the context, including the contained lookup info.</summary>
    /// <param name="newCtx">New context.</param>
    public void SetCtx(IDictionary<string, object?> newCtx)
    {
        ctx = newCtx;
        var info = lookupInfo;
        if (info is not null)
        {
            info.ctx = newCtx;
        }
    }   //  setCtx

    /// <summary>Validates the fields and creates the lookup info if required.</summary>
    public void InitFinish()
    {
        //  Not null fields.
        if (DisplayLogic is null)
        {
            DisplayLogic = "";
        }

        if (DefaultValue is null)
        {
            DefaultValue = "";
        }

        if (FieldGroup is null)
        {
            FieldGroup = "";
        }

        if (FieldGroupType is null)
        {
            FieldGroupType = "";
        }

        if (Description is null)
        {
            Description = "";
        }

        if (Help is null)
        {
            Help = "";
        }

        if (Callout is null)
        {
            Callout = "";
        }

        if (ReadOnlyLogic is null)
        {
            ReadOnlyLogic = "";
        }

        if (MandatoryLogic is null)
        {
            MandatoryLogic = "";
        }

        if (ColumnNameAlias is null)
        {
            ColumnNameAlias = "";
        }

        //  Create Lookup, if not ID.
        if (DisplayType.IsLookup(displayType) && IsDisplayed)
        {
            LoadLookupInfo();
        }
    }   //  initFinish

    /// <summary>Loads the lookup info; used by find-window to load the info of an invisible field.</summary>
    public void LoadLookupInfo()
    {
        try
        {
            var info = MLookupFactory.GetLookupInfo(ctx, WindowNo, AD_Column_ID, displayType,
                Env.GetLanguage(ctx), ColumnName, AD_Reference_Value_ID,
                IsParent, ValidationCode);
            lookupInfo = info;
            if (info is null)
            {
                displayType = DisplayType.ID;
            }
            else
            {
                info.InfoFactoryClass = InfoFactoryClass;
            }
        }
        catch (Exception e) //  Cannot create Lookup
        {
            CLogger.Get().Log(LogLevel.Severe, "No LookupInfo for " + ColumnName, e);
            displayType = DisplayType.ID;
        }
    }  //  loadLookupInfo

    /// <summary>Clones the field.</summary>
    /// <param name="Ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="ad_Window_ID">Window.</param>
    /// <param name="ad_Tab_ID">Tab.</param>
    /// <param name="TabReadOnly">Read-only tab.</param>
    /// <returns>The clone.</returns>
    public GridFieldVO Clone(IDictionary<string, object?> Ctx, int windowNo, int tabNo,
        int ad_Window_ID, int ad_Tab_ID,
        bool TabReadOnly)
    {
        var clone = new GridFieldVO(Ctx, windowNo, tabNo,
            ad_Window_ID, ad_Tab_ID, TabReadOnly);
        //
        clone.isProcess = false;
        //  Database Fields.
        clone.ColumnName = ColumnName;
        clone.ColumnSQL = ColumnSQL;
        clone.Header = Header;
        clone.displayType = displayType;
        clone.AD_Table_ID = AD_Table_ID;
        clone.AD_Column_ID = AD_Column_ID;
        clone.DisplayLength = DisplayLength;
        clone.IsSameLine = IsSameLine;
        clone.IsDisplayed = IsDisplayed;
        clone.IsDisplayedGrid = IsDisplayedGrid;
        clone.SeqNoGrid = SeqNoGrid;
        clone.PreferredWidth = PreferredWidth;
        clone.DisplayLogic = DisplayLogic;
        clone.DefaultValue = DefaultValue;
        clone.IsMandatory = IsMandatory;
        clone.IsReadOnly = IsReadOnly;
        clone.IsUpdateable = IsUpdateable;
        clone.IsAlwaysUpdateable = IsAlwaysUpdateable;
        clone.IsHeading = IsHeading;
        clone.IsFieldOnly = IsFieldOnly;
        clone.IsEncryptedField = IsEncryptedField;
        clone.IsEncryptedColumn = IsEncryptedColumn;
        clone.IsSelectionColumn = IsSelectionColumn;
        clone.IsAutocomplete = IsAutocomplete;
        clone.SortNo = SortNo;
        clone.FieldLength = FieldLength;
        clone.VFormat = VFormat;
        clone.ValueMin = ValueMin;
        clone.ValueMax = ValueMax;
        clone.FieldGroup = FieldGroup;
        clone.FieldGroupType = FieldGroupType;
        clone.IsKey = IsKey;
        clone.IsParent = IsParent;
        clone.Callout = Callout;
        clone.AD_Process_ID = AD_Process_ID;
        clone.AD_Image_ID = AD_Image_ID;
        clone.AD_Chart_ID = AD_Chart_ID;
        clone.Description = Description;
        clone.Help = Help;
        clone.ReadOnlyLogic = ReadOnlyLogic;
        clone.MandatoryLogic = MandatoryLogic;
        clone.ObscureType = ObscureType;
        //	Lookup.
        clone.ValidationCode = ValidationCode;
        clone.AD_Reference_Value_ID = AD_Reference_Value_ID;
        clone.lookupInfo = lookupInfo;

        //  Process Parameter.
        clone.IsRange = IsRange;
        //	FR [ 349 ]
        clone.IsRangeLookup = IsRangeLookup;
        clone.isEmbedded = isEmbedded;
        clone.DefaultValue2 = DefaultValue2;
        clone.ColumnNameAlias = ColumnNameAlias;
        //	FR [ 566 ]
        clone.IsInfoOnly = IsInfoOnly;
        // IsQuickEntry.
        clone.IsQuickEntry = IsQuickEntry;

        clone.AD_FieldDefinition_ID = AD_FieldDefinition_ID;
        return clone;
    }	//	clone

    /// <inheritdoc />
    public override string ToString()
    {
        return "GridFieldVO [InfoFactoryClass=" + InfoFactoryClass + ", ctx=" + ctx + ", IsRangeLookup="
            + IsRangeLookup
            + ", isEmbedded=" + isEmbedded + ", WindowNo=" + WindowNo + ", TabNo=" + TabNo + ", AD_Window_ID="
            + AD_Window_ID + ", AD_Tab_ID=" + AD_Tab_ID + ", tabReadOnly=" + tabReadOnly + ", isProcess="
            + isProcess
            + ", ColumnName=" + ColumnName + ", ColumnSQL=" + ColumnSQL + ", Header=" + Header + ", displayType="
            + displayType + ", AD_Table_ID=" + AD_Table_ID + ", AD_Column_ID=" + AD_Column_ID + ", DisplayLength="
            + DisplayLength + ", IsSameLine=" + IsSameLine + ", IsDisplayed=" + IsDisplayed + ", IsDisplayedGrid="
            + IsDisplayedGrid + ", SeqNoGrid=" + SeqNoGrid + ", PreferredWidth=" + PreferredWidth + ", DisplayLogic="
            + DisplayLogic + ", DefaultValue=" + DefaultValue + ", IsMandatory=" + IsMandatory + ", IsReadOnly="
            + IsReadOnly + ", IsUpdateable=" + IsUpdateable + ", IsAlwaysUpdateable=" + IsAlwaysUpdateable
            + ", IsHeading="
            + IsHeading + ", IsFieldOnly=" + IsFieldOnly + ", IsEncryptedField=" + IsEncryptedField
            + ", IsEncryptedColumn=" + IsEncryptedColumn + ", IsSelectionColumn=" + IsSelectionColumn + ", SortNo="
            + SortNo + ", FieldLength=" + FieldLength + ", VFormat=" + VFormat + ", ValueMin=" + ValueMin
            + ", ValueMax="
            + ValueMax + ", FieldGroup=" + FieldGroup + ", FieldGroupType=" + FieldGroupType + ", IsKey=" + IsKey
            + ", IsParent=" + IsParent + ", Callout=" + Callout + ", AD_Process_ID=" + AD_Process_ID
            + ", AD_Image_ID=" + AD_Image_ID + ", AD_Chart_ID="
            + AD_Chart_ID + ", Description=" + Description + ", Help=" + Help + ", MandatoryLogic=" + MandatoryLogic
            + ", ReadOnlyLogic=" + ReadOnlyLogic + ", ObscureType=" + ObscureType + ", IsAllowsCopy=" + IsAllowsCopy
            + ", IsInfoOnly=" + IsInfoOnly + ", ValidationCode=" + ValidationCode + ", AD_Reference_Value_ID="
            + AD_Reference_Value_ID + ", IsRange=" + IsRange + ", DefaultValue2=" + DefaultValue2 + ", lookupInfo="
            + lookupInfo + ", Included_Tab_ID=" + Included_Tab_ID + ", IsCollapsedByDefault=" + IsCollapsedByDefault
            + ", IsAutocomplete=" + IsAutocomplete + ", ColumnNameAlias=" + ColumnNameAlias
            + ", IsColumnSQLReference="
            + IsColumnSQLReference + ", AD_FieldDefinition_ID=" + AD_FieldDefinition_ID + "]";
    }

    /// <summary>Creates a field value object for a generic process parameter description.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number.</param>
    /// <param name="AD_Column_ID">AD_Column_ID (or AD_Process_Para_ID).</param>
    /// <param name="ColumnName">Column name.</param>
    /// <param name="Name">Label.</param>
    /// <param name="AD_Reference_ID">Display type.</param>
    /// <param name="AD_Reference_Value_ID">Reference value.</param>
    /// <param name="IsMandatory">Mandatory.</param>
    /// <param name="IsEncrypted">Encrypted.</param>
    /// <returns>The field value object (Feature #1449).</returns>
    public static GridFieldVO CreateParameter(IDictionary<string, object?> ctx, int WindowNo, int AD_Column_ID,
        string ColumnName, string Name, int AD_Reference_ID, int AD_Reference_Value_ID, bool IsMandatory,
        bool IsEncrypted)
    {
        var vo = new GridFieldVO(ctx, WindowNo, 0, 0, 0, false);
        vo.isProcess = true;
        vo.IsDisplayed = true;
        vo.IsReadOnly = false;
        vo.IsUpdateable = true;
        vo.AD_Table_ID = 0;
        vo.AD_Column_ID = AD_Column_ID;
        vo.ColumnName = ColumnName;
        vo.Header = Name;
        vo.displayType = AD_Reference_ID;
        vo.AD_Reference_Value_ID = AD_Reference_Value_ID;
        vo.IsMandatory = IsMandatory;
        vo.IsEncryptedField = IsEncrypted;
        vo.InitFinish();

        return vo;
    } // createParameter

    /// <summary>Reads a text column of <paramref name="column"/> through the generic PO accessor.</summary>
    /// <param name="column">The column model.</param>
    /// <param name="columnName">Column name (see the type remarks).</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    private static string? ColumnString(MColumn column, string columnName)
        => column.Get_ValueAsString(column.GetColumnIndex(columnName));

    /// <summary>Reads an integer column of <paramref name="column"/> through the generic PO accessor.</summary>
    /// <param name="column">The column model.</param>
    /// <param name="columnName">Column name (see the type remarks).</param>
    /// <returns>The column value.</returns>
    private static int ColumnInt(MColumn column, string columnName)
        => column.Get_ValueAsInt(column.GetColumnIndex(columnName));

    /// <summary>Reads a <c>Y</c>/<c>N</c> column of <paramref name="column"/> through the generic PO accessor.</summary>
    /// <param name="column">The column model.</param>
    /// <param name="columnName">Column name (see the type remarks).</param>
    /// <returns><see langword="true"/> when the column is <c>Y</c>.</returns>
    private static bool ColumnYesNo(MColumn column, string columnName)
        => ColumnString(column, columnName) == "Y";
}   //  MFieldVO

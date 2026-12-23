using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Util;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Standard Request Type.
/// Line-for-line port of <c>org.compiere.model.MStandardRequestType</c> (316 Java lines).
/// </summary>
/// <remarks>
/// <para>Selection note: this file ties <c>MScheduler</c> at 316 Java lines as the largest unported file of
/// <c>org/compiere/model</c> after the four files owned by other workers (<c>MCCommissionRun</c>, <c>MProjectPhase</c>,
/// <c>MTemplate</c>, <c>MDunningRunLine</c>); it was chosen over <c>MScheduler</c> because its documented gap is cited by
/// the already-ported <c>MProject</c>/<c>MProjectPhase</c> and every type it needs (<c>MStandardRequest</c>,
/// <c>MRequest</c>, <c>MTable</c>/<c>MColumn</c>) is already ported, whereas <c>MScheduler</c> would still need the
/// unported <c>MSchedulerPara</c> and the absent <c>cron4j</c> library.</para>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/>; <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>ArrayList</c>/<c>List</c> → <see cref="List{T}"/>; <c>HashMap</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>StringBuilder</c> → <see cref="StringBuilder"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>Boolean</c> → <see cref="bool"/> (the Java methods only ever return <c>TRUE</c>/<c>FALSE</c>). Java's inherited
/// <c>log</c> becomes the static <see cref="Log"/> (no instance logger on <see cref="PO"/>).</para>
/// <para>Deviations required by the ported base classes: <c>PersistenceObject.set_Value(...)</c> is
/// <c>protected</c> in the port, so the identical public <c>Set_ValueOfColumn(...)</c> is used; the generated
/// <c>AD_Table_ID</c>/<c>Record_ID</c> properties are getter-only, so those two Java setters write through
/// <c>Set_ValueOfColumn</c> as well; <c>entity.get_ColumnDisplayType(index)</c> is <c>protected</c> on <see cref="PO"/>,
/// so the display type is read from the public <see cref="POInfo"/> (with the out-of-range fallback to
/// <c>DisplayType.String</c> that Java's <c>POInfo.getColumnDisplayType</c> performs); <c>Env.parseVariable</c> is not
/// ported, so the private <see cref="ParseVariable"/> below is a line-for-line copy of it (the same stop-gap used by
/// <c>MRelationType</c>/<c>MLookup</c> for <c>Env.parseContext</c>); <c>Query.first()</c> has no non-generic
/// counterpart, so the first row is loaded through <c>MTable.GetPO(whereClause, null, trxName)</c>, which performs the
/// same SELECT and returns the generated/GenericPO row.</para>
/// <para>Absent classes: none — every referenced model class is ported. <c>MStandardRequestType.getByTable</c>,
/// <c>getStandardRequest</c> and <c>createStandardRequest</c> therefore use the real ported
/// <c>MStandardRequest</c>/<c>MRequest</c> classes.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused import list. The Java
/// <c>Optional.ofNullable(...).ifPresent(...)</c> calls are reproduced as null checks.</para>
/// <para>Callers that can now be rebased: <c>MProject</c>/<c>MProjectPhase</c>, which currently document
/// <c>MStandardRequestType</c> as their missing request-generation path.</para>
/// </remarks>
public class MStandardRequestType : X_R_StandardRequestType
{
    private List<MStandardRequest> standardRequests = new();

    private readonly Dictionary<string, bool> columns = new();

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MStandardRequestType));

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="R_StandardRequestType_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MStandardRequestType(IDictionary<string, object?> ctx, int R_StandardRequestType_ID, string? trxName)
        : base(ctx, R_StandardRequestType_ID, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">reader.</param>
    /// <param name="trxName">trx.</param>
    public MStandardRequestType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get the standard request types of a table.</summary>
    /// <param name="model">model.</param>
    /// <returns>standard request types.</returns>
    public static List<MStandardRequestType> getByTable(PO model)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_AD_Table_ID).Append("=? ");
        return new Query(model.GetCtx(), Table_Name, whereClause.ToString(), model.Get_TrxName())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(model.Get_Table_ID())
            .SetOrderBy(COLUMNNAME_AD_Table_ID + "," + COLUMNNAME_C_DocType_ID)
            .List<MStandardRequestType>();
    }

    /// <summary>Get the standard requests of this type.</summary>
    /// <param name="reset">reload.</param>
    /// <returns>standard requests.</returns>
    public List<MStandardRequest> getStandardRequest(bool reset)
    {
        if (standardRequests.Count > 0 && !reset)
        {
            return standardRequests;
        }

        var whereClause = new StringBuilder();
        whereClause.Append(MStandardRequest.COLUMNNAME_R_StandardRequestType_ID).Append("=?");

        standardRequests = new Query(GetCtx(), MStandardRequest.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(R_StandardRequestType_ID)
            .List<MStandardRequest>();
        return standardRequests;
    }

    /// <summary>Create the standard requests for an entity.</summary>
    /// <param name="entity">entity.</param>
    /// <returns>created requests.</returns>
    public List<MRequest> createStandardRequest(PO entity)
    {
        // Related requests
        var relatedRequests = new Dictionary<int, MRequest>();
        // Load Request Columms
        if (columns.Count <= 0)
        {
            var requestTableInfo = MTable.Get(entity.GetCtx(), MRequest.Table_ID)!;
            foreach (var column in requestTableInfo.GetColumns(true))
            {
                columns[column.GetColumnName()!] = column.IsUpdateable();
            }
        }

        var today = DateTime.Now;
        var requests = new List<MRequest>();
        var standardRequests = getStandardRequest(true);
        var entityInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID());
        foreach (var standardRequest in standardRequests)
        {
            var request = new MRequest(entity.GetCtx(), 0, entity.Get_TrxName());
            // Set column based current context
            foreach (var columnName in columns.Keys)
            {
                if (!columns[columnName] || columnName.Equals(MRequest.COLUMNNAME_DocumentNo))
                {
                    continue;
                }

                var columnIndex = entity.GetColumnIndex(columnName);
                var displayType = columnIndex < 0 || columnIndex >= entityInfo.GetColumnCount()
                    ? DisplayType.StringType
                    : entityInfo.GetColumnDisplayType(columnIndex);
                if (!DisplayType.IsID(displayType)
                    && columnIndex > 0
                    && entity.Get_Value(columnName) is not null)
                {
                    request.Set_ValueOfColumn(columnName, entity.Get_Value(columnName));
                }
                else if (DisplayType.IsID(displayType)
                         && columnIndex > 0
                         && entity.Get_ValueAsInt(columnIndex) > 0)
                {
                    request.Set_ValueOfColumn(columnName, entity.Get_ValueAsInt(columnIndex));
                }
            }

            // Define Standad setting for Request
            request.R_RequestType_ID = standardRequest.R_RequestType_ID;
            request.Set_ValueOfColumn(MRequest.COLUMNNAME_AD_Table_ID, entity.Get_Table_ID());
            request.Set_ValueOfColumn(MRequest.COLUMNNAME_Record_ID, entity.GetID());
            request.Result = Msg.ParseTranslation(entity.GetCtx(), "@Generate@ @From@ " + Name);
            request.R_Group_ID = standardRequest.R_Group_ID;
            request.R_Category_ID = standardRequest.R_Category_ID;
            request.DueType = standardRequest.DueType;
            request.R_Status_ID = standardRequest.R_Status_ID;
            request.TaskStatus = standardRequest.TaskStatus;
            request.AD_Role_ID = standardRequest.AD_Role_ID;
            request.Summary = standardRequest.Summary;
            if (standardRequest.Subject is not null)
            {
                request.Subject = standardRequest.Subject;
            }

            request.Priority = standardRequest.Priority;
            request.DateStartPlan = today;

            if (entity.GetColumnIndex(MOrder.COLUMNNAME_DateOrdered) > 0)
            {
                var startPlanOptional = entity.Get_Value(MOrder.COLUMNNAME_DateOrdered);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }
            else if (entity.GetColumnIndex(MInventory.COLUMNNAME_MovementDate) > 0)
            {
                var startPlanOptional = entity.Get_Value(MInventory.COLUMNNAME_MovementDate);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }
            else if (entity.GetColumnIndex(MPayment.COLUMNNAME_DateTrx) > 0)
            {
                var startPlanOptional = entity.Get_Value(MPayment.COLUMNNAME_DateTrx);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }
            else if (entity.GetColumnIndex(MBankStatement.COLUMNNAME_StatementDate) > 0)
            {
                var startPlanOptional = entity.Get_Value(MBankStatement.COLUMNNAME_StatementDate);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }
            else if (entity.GetColumnIndex(MProject.COLUMNNAME_DateStart) > 0)
            {
                var startPlanOptional = entity.Get_Value(MProject.COLUMNNAME_DateStart);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }
            else if (entity.GetColumnIndex(MPaySelection.COLUMNNAME_DateDoc) > 0)
            {
                var startPlanOptional = entity.Get_Value(MPaySelection.COLUMNNAME_DateDoc);
                if (startPlanOptional is not null)
                {
                    request.DateStartPlan = (DateTime)startPlanOptional;
                }
            }

            // Set Entity Link Reference
            if (request.GetColumnIndex(entity.Get_TableName() + "_ID") > 0 && entity.GetID() > 0)
            {
                request.Set_ValueOfColumn(entity.Get_TableName() + "_ID", entity.GetID());
            }

            //Set Tanant Agent
            var salesRepId = standardRequest.SalesRep_ID;
            if (salesRepId == 0
                && entity.GetColumnIndex(MOrder.COLUMNNAME_SalesRep_ID) > -1)
            {
                salesRepId = entity.Get_ValueAsInt(entity.GetColumnIndex(MOrder.COLUMNNAME_SalesRep_ID));
            }
            if (salesRepId == 0)
            {
                salesRepId = Env.GetAD_User_ID(Env.GetCtx());
            }
            //	Set
            if (salesRepId > 0)
            {
                request.SalesRep_ID = salesRepId;
            }
            DateTime? dateNextAction = TimeUtil.AddDuration(
                request.DateStartPlan ?? today,
                standardRequest.DurationUnit,
                standardRequest.Duration);
            if (dateNextAction is not null)
            {
                request.DateNextAction = dateNextAction;
                request.DateCompletePlan = dateNextAction;
            }
            if (standardRequest.ConfidentialTypeEntry is not null)
            {
                request.ConfidentialTypeEntry = standardRequest.ConfidentialTypeEntry;
            }
            request.Set_ValueOfColumn(MStandardRequest.COLUMNNAME_R_StandardRequest_ID, standardRequest.GetID());
            request.SaveEx();
            relatedRequests[standardRequest.R_StandardRequest_ID] = request;
            requests.Add(request);
        }
        // setting related request
        foreach (var standardRequest in standardRequests)
        {
            if (standardRequest.R_RequestRelated_ID <= 0)
            {
                continue;
            }

            var relatedRequest = relatedRequests[standardRequest.R_RequestRelated_ID];
            var request = relatedRequests[standardRequest.R_StandardRequest_ID];
            request.R_RequestRelated_ID = relatedRequest.R_Request_ID;
            request.SaveEx();
        }

        return requests;
    }

    /// <summary>Whether this standard request type applies to the entity.</summary>
    /// <param name="entity">entity.</param>
    /// <returns>true when valid.</returns>
    public bool isValid(PO entity)
    {
        //	Only for client
        if (entity.GetAD_Client_ID() != AD_Client_ID)
        {
            return false;
        }

        return isValidFromTo() // Valid the Effective Date
               && isValidSOTrx(entity, IsSOTrx) // Valid Sales Transaction context
               && isValidWhereCondition(entity, WhereClause); // Valid Where Condition
    }

    /// <summary>Validate if Create Request for Document.</summary>
    /// <param name="entity">entity.</param>
    /// <param name="documentTypeId">document type.</param>
    /// <param name="documentStatus">document status.</param>
    /// <returns>true when valid.</returns>
    public bool isValidDocument(PO entity, int documentTypeId, string? documentStatus)
    {
        return isValid(entity)
               && AD_Table_ID == entity.Get_Table_ID()
               && (C_DocType_ID <= 0 || C_DocType_ID == documentTypeId)
               && (DocStatus is null || global::Compiere.Util.Util.IsEmpty(documentStatus)
                   || DocStatus.Equals(documentStatus));
    }

    /// <summary>Valid IsSOTrx with context.</summary>
    /// <param name="entity">entity.</param>
    /// <param name="standardRequestIsSOTrx">standard request IsSOTrx.</param>
    /// <returns>true when valid.</returns>
    private bool isValidSOTrx(PO entity, string? standardRequestIsSOTrx)
    {
        if (standardRequestIsSOTrx is null)
        {
            return true;
        }

        bool isSoTrx;
        if (entity.GetColumnIndex("IsSOTrx") > 0)
        {
            isSoTrx = entity.Get_ValueAsBoolean("IsSOTrx");
        }
        else
        {
            isSoTrx = Env.IsSOTrx(Env.GetCtx());
        }

        if (isSoTrx == "Y".Equals(standardRequestIsSOTrx))
        {
            return true;
        }
        else if (isSoTrx == "N".Equals(standardRequestIsSOTrx))
        {
            return false;
        }
        else
        {
            return false;
        }
    }

    /// <summary>Get if range date is valid vs current date.</summary>
    /// <returns>true when the current date is inside the valid range.</returns>
    public bool isValidFromTo()
    {
        var currentDate = DateTime.Now;

        if (ValidFrom is not null && currentDate < ValidFrom)
        {
            return false;
        }
        if (ValidTo is not null && currentDate > ValidTo)
        {
            return false;
        }
        return true;
    }

    /// <summary>Validate additional condition if it's stablish in the standard request type.</summary>
    /// <param name="entity">entity.</param>
    /// <param name="whereClause">condition.</param>
    /// <returns>true when valid.</returns>
    private bool isValidWhereCondition(PO entity, string? whereClause)
    {
        if (whereClause is null || whereClause.Length == 0)
        {
            return true;
        }

        if (!validateQueryObject(entity, whereClause))
        {
            Log.Severe("SQL logic evaluated to false (" + whereClause + ")");
            return false;
        }
        return true;
    }

    /// <summary>Test condition.</summary>
    /// <param name="entity">entity.</param>
    /// <param name="whereClause">condition.</param>
    /// <returns>true when the entity matches the condition.</returns>
    private bool validateQueryObject(PO entity, string whereClause)
    {
        var tableName = entity.Get_TableName();
        var keyColumns = entity.Get_KeyColumns();
        var whereConditions = "";
        if (keyColumns.Length != 1)
        {
            Log.Severe("Tables with more then one key column not supported - "
                       + tableName + " = " + keyColumns.Length);
            return false;
        }
        if (whereClause.IndexOf('@') > -1)
        {
            whereConditions = ParseVariable(whereClause, entity, entity.Get_TrxName(), false);
        }

        // Java: new Query(...).first(); the port has no non-generic first(), MTable.GetPO does the same SELECT.
        var instance = MTable.Get(entity.GetCtx(), tableName)?.GetPO(
            whereConditions.Length == 0
                ? whereClause
                : whereConditions + " AND " + keyColumns[0] + "=" + entity.GetID(),
            null,
            entity.Get_TrxName());

        return instance is not null && instance.GetID() > 0;
    }

    /// <summary>
    /// Line-for-line copy of <c>org.compiere.util.Env.parseVariable</c>, which is not part of the ported
    /// <see cref="Env"/>.
    /// </summary>
    /// <param name="expression">expression.</param>
    /// <param name="po">persistent object.</param>
    /// <param name="trxName">trx.</param>
    /// <param name="keepUnparseable">keep unparseable tokens.</param>
    /// <returns>parsed expression.</returns>
    private static string ParseVariable(string? expression, PO? po, string? trxName, bool keepUnparseable)
    {
        if (expression is null || expression.Length == 0)
        {
            return "";
        }

        var inStr = expression;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Log(LogLevel.Severe, "No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            //format string
            var format = "";
            var f = token.IndexOf('<');
            if (f > 0 && token.EndsWith(">", StringComparison.Ordinal))
            {
                format = token[(f + 1)..^1];
                token = token[..f];
            }

            if (token.StartsWith('#') || token.StartsWith('$'))
            {
                //take from context
                var ctx = po is not null ? po.GetCtx() : Env.GetCtx();
                var v = Env.GetContext(ctx, token);
                if (v is not null && v.Length > 0)
                {
                    outStr.Append(v);
                }
                else if (keepUnparseable)
                {
                    outStr.Append("@" + token + "@");
                }
            }
            else if (po is not null)
            {
                //take from po
                var v = po.Get_Value(token);
                if (v is not null)
                {
                    if (format.Length > 0)
                    {
                        if (v is int && token.EndsWith("_ID", StringComparison.Ordinal))
                        {
                            var tblIndex = format.IndexOf('.');
                            var table = tblIndex > 0 ? format[..tblIndex] : token[..^3];
                            var column = tblIndex > 0 ? format[(tblIndex + 1)..] : format;
                            outStr.Append(DB.GetSQLValueStringEx(trxName,
                                "select " + column + " from  " + table + " where " + table + "_id = ?", v));
                        }
                        else if (v is DateTime date)
                        {
                            outStr.Append(new SimpleDateFormat(format).Format(date));
                        }
                        else if (v is decimal or int or long or double or float)
                        {
                            var df = new DecimalFormat();
                            df.ApplyPattern(format);
                            outStr.Append(df.Format(Convert.ToDecimal(v, CultureInfo.InvariantCulture)));
                        }
                        else
                        {
                            outStr.Append(MessageFormatCompat.Format(format, v));
                        }
                    }
                    else
                    {
                        outStr.Append(v);
                    }
                }
                else if (keepUnparseable)
                {
                    outStr.Append("@" + token + "@");
                }
            }

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }
        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }
}

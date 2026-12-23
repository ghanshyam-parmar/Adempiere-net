using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Migration: a named, ordered set of migration steps that are applied or rolled back as one unit.
/// Line-for-line port of <c>org.compiere.model.MMigration</c> (511 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>StringBuffer</c>/<c>StringBuilder</c> → <see cref="StringBuilder"/>; <c>java.util.ArrayList&lt;Integer&gt;</c> →
/// <see cref="List{T}"/> of <see cref="int"/>; <c>java.util.List</c> → <see cref="List{T}"/>; <c>org.w3c.dom</c> →
/// <c>System.Xml</c> (<c>Document</c> → <see cref="XmlDocument"/>, <c>Element</c> → <see cref="XmlElement"/>,
/// <c>Node</c> → <see cref="XmlNode"/>, <c>NodeList</c> → <see cref="XmlNodeList"/>);
/// <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>.</para>
/// <para><b>Constants:</b> Java's generated <c>X_AD_Migration</c> declares the <c>APPLY_*</c> and <c>STATUSCODE_*</c>
/// reference-list constants; the C# generator emits only the columns, so they are declared here with the identical
/// names and values (the same substitution <c>MMigrationStep</c> already documents). <c>serialVersionUID</c> has no
/// .NET counterpart and is omitted.</para>
/// <para><b>Name substitutions:</b> Java's <c>apply()</c> is exposed as <see cref="ApplyMigration"/> because the
/// generated base already declares the <c>Apply</c> column property (the same reason <c>MMigrationStep</c> uses
/// <c>ApplyStep</c>); the <c>isForce()</c>/<c>setIsForce()</c> accessors are the <see cref="IsForce"/> property.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.setContext(Env.getCtx(), key, value)</c> → <see cref="SetContextValue"/> writes/removes the entry on
/// <see cref="Env.GetCtx"/> directly (the ported <c>Env</c> declares no <c>SetContext</c>).</item>
/// <item><c>I_AD_MigrationStep.Table_Name</c> (a Java interface constant) does not exist in the port; the identical
/// table name is taken from <see cref="MMigrationStep.Table_Name"/>.</item>
/// <item><c>MColumn.syncDatabase()</c> is not ported (the C# <c>MColumn</c> explicitly defers the DDL helpers), so
/// <see cref="SyncColumn"/> keeps Java's log line and documents the DDL call instead of executing it.</item>
/// <item><c>MMigrationStep.setParent(MMigration)</c> → <c>MMigrationStep.SetParent(X_AD_Migration?)</c>; this class
/// derives from that generated row and is passed directly.</item>
/// <item><c>PO.deleteEx(boolean force)</c> (single-argument) is not ported; the two-argument form is called with the
/// step's own transaction, which is what Java's single-argument overload uses.</item>
/// <item><c>Query.getIDs()</c> → <see cref="Query.GetIDsAsList"/> (the same single-key ID query).</item>
/// <item>Java's multi-catch <c>catch (IllegalStateException | SQLException e)</c> is <c>catch (Exception e)</c>;
/// the ported <c>DB.Commit</c> throws the runtime <c>DBException</c> instead of the two checked types.</item>
/// <item><c>Integer.parseInt(...)</c> → <see cref="int.Parse(string, IFormatProvider)"/> with the invariant culture;
/// <c>getLocalName()</c> is <see cref="XmlElement.LocalName"/> (System.Xml always provides it, whereas the Java DOM
/// returns <c>null</c> for a non-namespace-aware document — Java then returns <see langword="null"/> as well).</item>
/// </list>
/// <para><b>Callers that can now be rebased:</b> with this class ported, the placeholders documented by
/// <see cref="MMigrationStep"/> can be replaced by the real calls: <c>MMigrationStep.GetParent()</c> can return
/// <see cref="MMigration"/> instead of <see cref="X_AD_Migration"/>; its <c>UpdateParentStatus</c> helper
/// (a copy of <c>updateStatus</c>) can call <see cref="UpdateStatus"/>; its <c>syncColumn</c> log-only branches can
/// call <see cref="SyncColumn"/>, and the deferred column sync (<c>getParent().addColumnToList(...)</c>) can call
/// <see cref="AddColumnToList"/>. <c>MMigrationData</c> itself is still absent (the step uses the generated
/// <see cref="X_AD_MigrationData"/> rows).</para>
/// </remarks>
public class MMigration : X_AD_Migration
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Apply reference id.</summary>
    public const int APPLY_AD_Reference_ID = 53312;

    /// <summary>Apply.</summary>
    public const string APPLY_Apply = "A";

    /// <summary>Rollback.</summary>
    public const string APPLY_Rollback = "R";

    /// <summary>Status code reference id.</summary>
    public const int STATUSCODE_AD_Reference_ID = 53311;

    /// <summary>Applied.</summary>
    public const string STATUSCODE_Applied = "A";

    /// <summary>Unapplied.</summary>
    public const string STATUSCODE_Unapplied = "U";

    /// <summary>Failed.</summary>
    public const string STATUSCODE_Failed = "F";

    /// <summary>Partially applied.</summary>
    public const string STATUSCODE_PartiallyApplied = "P";

    // ---------------------------------------------------------------- state

    /// <summary>Column List to synchronizing.</summary>
    private List<int> columnList = [];

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMigration));

    /// <summary>Is Force.</summary>
    private bool isForce = true;

    /// <summary>Is force (Java <c>isForce()</c>).</summary>
    public bool IsForce
    {
        get => isForce;
        set => isForce = value;
    }

    /// <summary>Loads a migration by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_Migration_ID">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MMigration(IDictionary<string, object?> ctx, int AD_Migration_ID, string? trxName)
        : base(ctx, AD_Migration_ID, trxName)
    {
    }

    /// <summary>Loads a migration from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MMigration(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Apply or rollback a migration.
    /// </summary>
    /// <returns>A string indicating the result.</returns>
    /// <remarks>Java names this method <c>apply()</c>; the generated base declares the <c>Apply</c> column property,
    /// so it is exposed as <see cref="ApplyMigration"/> (see the type remarks).</remarks>
    public string ApplyMigration()
    {
        // TODO Translate the return values

        var apply = false;

        // The state of the migration is determined by the status code and the apply action.
        // These values should have been set by default or by previous actions.  Valid
        // values are (status/action):
        //    STATUSCODE_APPLIED/APPLY_Rollback
        //    STATUSCODE_PartiallyApplied/APPLY_Rollback
        //    STATUSCODE_Unapplied/APPLY_Apply

        // The status code may have been changed by the user.  Check/reset it:
        UpdateStatus();

        // If status code is null for some reason
        if (string.IsNullOrEmpty(StatusCode))
        {
            StatusCode = STATUSCODE_Unapplied;
        }

        // If action code is null for some reason
        if (string.IsNullOrEmpty(Apply))
        {
            Apply = APPLY_Apply;
        }

        // Fix improperly set status and actions based on the status code
        if ((STATUSCODE_Applied.Equals(StatusCode)
             || STATUSCODE_PartiallyApplied.Equals(StatusCode))
            && !APPLY_Rollback.Equals(Apply))
        {
            Apply = APPLY_Rollback;
        }
        else if (STATUSCODE_Unapplied.Equals(StatusCode)
                 && !APPLY_Apply.Equals(Apply))
        {
            Apply = APPLY_Apply;
        }

        // Determine whether to apply or rollback the migration
        if (STATUSCODE_Unapplied.Equals(StatusCode))
        {
            apply = true;
        }

        var retVal = ToString();

        try
        {
            //  Apply the Migration Steps
            //  Set a flag to prevent migration status updates
            SetContextValue("MigrationScriptBatchInProgress", "Y");

            // Get the set of active steps and apply each in order
            var all = true;  // Use !all to only get the relevant steps
            foreach (var stepId in GetStepIds(!all, !apply))
            {
                var step = new MMigrationStep(GetCtx(), stepId, Get_TrxName());
                step.SetParent(this);
                // The migration will only be applied if all steps are unapplied.  Any partially
                // applied migration will need to be rolled back first.
                if (!apply && MMigrationStep.STATUSCODE_Unapplied.Equals(step.StatusCode))
                {
                    Log.Log(LogLevel.Config, step + " ---> Migration Step unapplied - skipping.");
                    continue;
                }
                //	Apply
                try
                {
                    step.ApplyStep();
                }
                catch (Exception)
                {
                    if (!isForce)
                    {
                        //	Synchronize Columns
                        SyncColumn();
                        throw;
                    }
                }
            }
            //	Synchronize Columns
            SyncColumn();
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
            if (!isForce)    // abort on first error
            {
                if (apply) // Try to rollback the transaction
                {
                    // Set the status code to trigger a rollback
                    StatusCode = STATUSCODE_Failed;
                    try
                    {
                        ApplyMigration();  // Apply/rollback
                    }
                    catch (Exception rolbackException)
                    {
                        Log.Warning(rolbackException.Message);
                    }
                }
                throw new AdempiereException(e.Message, e);
            }
        }
        finally
        {
            // Unset a flag to prevent migration status updates
            SetContextValue("MigrationScriptBatchInProgress", "");
            // Update the status of the migration
            UpdateStatus();

            // Determine the return value
            if (apply)
            {
                if (STATUSCODE_Applied.Equals(StatusCode))
                {
                    retVal += "Migration successful";
                }
                else if (STATUSCODE_PartiallyApplied.Equals(StatusCode))
                {
                    retVal += "Migration partially applied. Please review migration steps for errors.";
                }
                else if (STATUSCODE_Failed.Equals(StatusCode))
                {
                    retVal += "Migration failed. Please review migration steps for errors.";
                }
                else if (STATUSCODE_Unapplied.Equals(StatusCode))
                {
                    retVal += "Migration not applied. Please review migration steps for errors.";
                }
                else
                {
                    retVal += "Migration status unknown. Please review migration steps for errors.";
                }
            }
            else
            {
                if (STATUSCODE_Unapplied.Equals(StatusCode))
                {
                    retVal += "Migration rollback successful.";
                }
                else if (STATUSCODE_PartiallyApplied.Equals(StatusCode)
                         || STATUSCODE_Failed.Equals(StatusCode)
                         || STATUSCODE_Applied.Equals(StatusCode))
                {
                    retVal += "Migration rollback failed. Please review migration steps for errors.";
                }
                else
                {
                    retVal += "Migration status unknown. Please review migration steps for errors.";
                }
            }
        }
        return retVal;
    }

    /// <summary>
    /// Update the status of a Migration to reflect the status of its steps.
    /// The status will be Applied, Partially Applied or Unapplied.
    /// </summary>
    public void UpdateStatus()
    {
        // Don't update in the middle of a batch
        if ("Y".Equals(Env.GetContext(GetCtx(), "MigrationScriptBatchInProgress"), StringComparison.Ordinal))
        {
            return;
        }

        var whereBase = new StringBuilder();
        whereBase.Append(COLUMNNAME_AD_Migration_ID).Append("=?");

        var total = new Query(GetCtx(), MMigrationStep.Table_Name, whereBase.ToString(), Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(AD_Migration_ID)
            .Count();

        var where = new StringBuilder(whereBase.ToString());
        where.Append(" AND ").Append(MMigrationStep.COLUMNNAME_StatusCode).Append("=?");
        var applied = new Query(GetCtx(), MMigrationStep.Table_Name, where.ToString(), Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(AD_Migration_ID, STATUSCODE_Applied)
            .Count();

        where = new StringBuilder(whereBase.ToString());
        where.Append(" AND ").Append(MMigrationStep.COLUMNNAME_StatusCode).Append(" IN( ? , ? )");
        var unapplied = new Query(GetCtx(), MMigrationStep.Table_Name, where.ToString(), Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(AD_Migration_ID, STATUSCODE_Failed, STATUSCODE_Unapplied)
            .Count();

        var status = "";

        if (applied == total && applied > 0)
        {
            StatusCode = STATUSCODE_Applied;
            Apply = APPLY_Rollback;
            status = "Applied";
        }
        else if (unapplied == total && unapplied > 0)
        {
            StatusCode = STATUSCODE_Unapplied;
            Apply = APPLY_Apply;
            status = "Unapplied";
        }
        else if (total > applied && applied > 0)
        {
            StatusCode = STATUSCODE_PartiallyApplied;
            Apply = APPLY_Rollback;
            status = "Partially Applied";
        }

        SaveEx();
        Log.Log(LogLevel.Config, this + " ---> " + status + " (" + StatusCode + ")");
    }

    /// <summary>
    /// Get the step IDs for this migration.
    /// </summary>
    /// <param name="all">If true, all IDs are returned regardless of the status. If false, only the IDs relevant to
    /// the setting of the rollback parameter are returned.</param>
    /// <param name="rollback">If false, only IDs that are unapplied or failed are returned; if true only the applied
    /// and failed step IDs are returned.</param>
    /// <returns>The array of Step IDs.</returns>
    private int[] GetStepIds(bool all, bool rollback)
    {
        var where = "AD_Migration_ID = " + AD_Migration_ID;

        object?[]? parameters = null;

        if (!all)
        {
            where += " AND ("
                    + MMigrationStep.COLUMNNAME_StatusCode + "=?"
                    + " OR "
                    + MMigrationStep.COLUMNNAME_StatusCode + "=?"
                    + ")";
            // Only get the relevant steps.
            parameters = new object?[2];
            if (rollback)
            {
                parameters[0] = MMigrationStep.STATUSCODE_Applied;
                parameters[1] = MMigrationStep.STATUSCODE_Failed;
            }
            else
            {
                parameters[0] = MMigrationStep.STATUSCODE_Unapplied;
                parameters[1] = MMigrationStep.STATUSCODE_Failed;
            }
        }
        var order = rollback ? "SeqNo DESC" : "SeqNo ASC";
        return [.. MTable.Get(GetCtx(), MMigrationStep.Table_ID)!
            .CreateQuery(where, null)  // Use a null Trx to generate a readonly query
            .SetOnlyActiveRecords(true)
            .SetOrderBy(order)
            .SetParameters(parameters ?? [])
            .GetIDsAsList()];
    }

    /// <summary>Get the migrations of the given processed state.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="processed">Processed state.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The migrations.</returns>
    public static List<MMigration> GetMigrations(IDictionary<string, object?> ctx, bool processed, string? trxName)
    {
        var where = "Processed = " + (processed ? "'Y'" : "'N'");
        return MTable.Get(ctx, Table_ID)!
            .CreateQuery(where, trxName)
            .SetOnlyActiveRecords(true)
            .List<MMigration>();
    }

    /// <summary>Loads (or creates) the migration described by a <c>Migration</c> XML element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">XML element.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The migration, or <see langword="null"/> when the element is not a <c>Migration</c>.</returns>
    public static MMigration? FromXmlNode(IDictionary<string, object?> ctx, XmlElement element, string? trxName)
    {
        if (!"Migration".Equals(element.LocalName, StringComparison.Ordinal))
        {
            return null;
        }

        // Restrict the name field to the field length in case the xml has extra characters.
        var col = MColumn.Get(ctx, MColumn.GetColumn_ID("AD_Migration", "Name"));
        var length = col.GetFieldLength();
        var name = element.GetAttribute("Name");
        if (name.Length > length)
        {
            name = name[..length];
        }
        name = name.Trim();

        var seqNo = element.GetAttribute("SeqNo").Trim();
        var entityType = element.GetAttribute("EntityType").Trim();
        var releaseNo = element.GetAttribute("ReleaseNo").Trim();

        var where = "TRIM(both from Name) = ?"
                    + " AND SeqNo = ?"
                    + " AND TRIM(both from EntityType) = ?"
                    + " AND TRIM(both from ReleaseNo) = ?";
        var mmigration = new Query(ctx, Table_Name, where, null)
            .SetParameters(name, int.Parse(seqNo, CultureInfo.InvariantCulture), entityType, releaseNo)
            .First<MMigration>();
        if (mmigration is not null)
        {
            return mmigration;  // already exists (TODO: update?)
        }
        mmigration = new MMigration(ctx, 0, trxName);
        mmigration.Name = name;
        mmigration.SeqNo = int.Parse(seqNo, CultureInfo.InvariantCulture);
        mmigration.EntityType = entityType;
        mmigration.ReleaseNo = releaseNo;

        var comment = element.GetElementsByTagName("Comments").Item(0);
        if (comment is not null)
        {
            mmigration.Comments = comment.InnerText;
        }

        mmigration.SaveEx();

        var children = element.GetElementsByTagName("Step");
        for (var i = 0; i < children.Count; i++)
        {
            var step = (XmlElement)children.Item(i)!;
            if ("Step".Equals(step.Name, StringComparison.Ordinal))
            {
                MMigrationStep.FromXmlNode(mmigration, step);
            }
            Trx.Get(trxName!, false)!.Commit(true);
        }

        return mmigration;
    }

    /// <summary>Serializes this migration to an XML node.</summary>
    /// <param name="document">Document.</param>
    /// <returns>The <c>Migration</c> node.</returns>
    public XmlNode ToXmlNode(XmlDocument document)
    {
        var migration = document.CreateElement("Migration");

        migration.SetAttribute("SeqNo", SeqNo.ToString(CultureInfo.InvariantCulture));
        migration.SetAttribute("Name", Name!);
        migration.SetAttribute("EntityType", EntityType!);
        migration.SetAttribute("ReleaseNo", ReleaseNo!);

        var comments = Comments;
        if (comments is not null)
        {
            var comment = document.CreateElement("Comments");
            migration.AppendChild(comment);
            comment.AppendChild(document.CreateTextNode(comments));
        }

        foreach (var stepId in GetStepIds(true, false))
        {
            var step = new MMigrationStep(GetCtx(), stepId, Get_TrxName());
            Log.Log(LogLevel.Fine, "Exporting step: " + step);
            migration.AppendChild(step.ToXmlNode(document));
        }

        return migration;
    }

    /// <summary>Moves the steps of another migration into this one and deletes the other migration.</summary>
    /// <param name="from">Migration to merge from.</param>
    public void MergeMigration(MMigration from)
    {
        var lastSeq = DB.GetSQLValue(Get_TrxName(),
            "SELECT COALESCE(MAX(SeqNo),0) FROM AD_MigrationStep WHERE AD_Migration_ID = " + AD_Migration_ID);

        var updateSql = "UPDATE AD_MigrationStep SET AD_Migration_ID = ?, SeqNo = SeqNo + ? WHERE AD_Migration_ID = ? ";
        var parameters = new object?[] { AD_Migration_ID, lastSeq, from.AD_Migration_ID };
        DB.ExecuteUpdateEx(updateSql, parameters, Get_TrxName());

        try
        {
            DB.Commit(false, Get_TrxName());
            from.DeleteEx(false, Get_TrxName());
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "[" + Get_TrxName() + "]", e);
        }
    }

    /// <summary>Before Delete.</summary>
    /// <returns>true if it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        // Get all the ids
        var all = true;
        foreach (var stepID in GetStepIds(all, false))
        {
            var step = new MMigrationStep(GetCtx(), stepID, Get_TrxName());
            step.DeleteEx(true, step.Get_TrxName());
        }
        return true;
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (GetAD_Client_ID() > 0)
        {
            Set_Value(COLUMNNAME_AD_Client_ID, 0); // Migrations are always owned by System
        }
        if (GetAD_Org_ID() > 0)
        {
            Set_Value(COLUMNNAME_AD_Org_ID, 0);
        }
        return true;
    }

    /// <summary>String representation of the Migration.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "Migration " + SeqNo + " - " + Name + " - " + ReleaseNo + " (" + EntityType + ") ";

    /// <summary>
    /// Clean the migration of data.  Only the header will be left.
    /// The migration should be applied and have the entity type for Dictionary 'D'.
    /// Steps and Step data will be deleted and the migration marked as "processed".
    /// The goal is to leave a record of the applied migration but reduce the database size.
    /// </summary>
    public void Clean()
    {
        if ("D".Equals(EntityType, StringComparison.Ordinal) && STATUSCODE_Applied.Equals(StatusCode))
        {
            Log.Log(LogLevel.Config, "Cleaning migration: " + ToString());

            Set_Value(COLUMNNAME_Processed, "Y"); //	setProcessed(true)

            var all = true;
            foreach (var stepId in GetStepIds(all, false))
            {
                var step = new MMigrationStep(GetCtx(), stepId, Get_TrxName());
                Log.Log(LogLevel.Config, "   Deleting step: " + step);
                step.DeleteEx(true, step.Get_TrxName());
            }
            SaveEx();
        }
    }

    /// <summary>Add column to array for next sync.</summary>
    /// <param name="p_AD_Column_ID">Column id.</param>
    public void AddColumnToList(int p_AD_Column_ID) => columnList.Add(p_AD_Column_ID);

    /// <summary>Synchronize the AD_Column changes with the database.</summary>
    public void SyncColumn()
    {
        //	Validate size
        if (columnList.Count == 0)
        {
            return;
        }
        //	Iterate
        foreach (var columnId in columnList)
        {
            var column = new MColumn(GetCtx(), columnId, Get_TrxName());
            Log.Log(LogLevel.Config, "Synchronizing column: " + column
                    + " in table: " + MTable.Get(Env.GetCtx(), column.GetAD_Table_ID()));
            // Java: column.syncDatabase(). The ported MColumn has no DDL/synchronisation helpers (see the type
            // remarks); the synchronisation intent is logged above instead.
        }
        //	flush column list
        columnList = [];
    }

    // ---------------------------------------------------------------- documented substitutions

    /// <summary>
    /// Writes the context value the way Java's <c>Env.setContext(ctx, key, value)</c> does (empty removes).
    /// </summary>
    /// <param name="key">Context key.</param>
    /// <param name="value">Context value.</param>
    /// <remarks>Java writes on <c>Env.getCtx()</c> (the global context), not on the instance context.</remarks>
    private static void SetContextValue(string key, string value)
    {
        var ctx = Env.GetCtx();
        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(key);
        }
        else
        {
            ctx[key] = value;
        }
    }
}

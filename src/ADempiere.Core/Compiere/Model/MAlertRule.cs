using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Alert Rule Model.
/// Line-for-line port of <c>org.compiere.model.MAlertRule</c> (230 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>. Ported together with
/// <see cref="MAlert"/> (they reference each other).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.util.logging</c> is not used by this class; <c>DB.executeUpdate(sql, int, trxName)</c> → the parameterised
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> overload; flags are the
/// <c>"Y"</c>/<c>"N"</c> strings (<c>setIsValid(true)</c> → <c>"Y"</c>, <c>isValid()</c> → <c>IsValid == "Y"</c>); the
/// deprecated Java <c>getSql()</c> keeps an <see cref="ObsoleteAttribute"/>.</para>
/// <para><b>Dependencies:</b> <c>MAlert</c> (ported in the same batch) and <c>MRole</c> are compiled, so Java's real
/// types and the <c>role.addAccessSQL(...)</c> call are kept. Java passes a <c>null</c> table name to
/// <c>addAccessSQL</c>; the ported <see cref="MRole.AddAccessSQL"/> accepts it (it only warns when a non-null name does
/// not match the parsed table), so <c>null!</c> is passed to keep the Java call.</para>
/// <para><b>Structural substitute — <c>java.io.File</c>:</b> <c>createReportFile</c> returns Java's
/// <see cref="System.IO.FileInfo"/> counterpart (the .NET file-info object used by the ported
/// <c>AbstractExcelExporter</c> for the same purpose). <c>System.getProperty("java.io.tmpdir")</c> →
/// <see cref="Path.GetTempPath"/>; <c>file.createNewFile()</c> → opening the path with
/// <see cref="FileMode.OpenOrCreate"/> (creates a missing file and leaves an existing one untouched, like Java's
/// method); the <c>File.createTempFile(prefix, suffix)</c> fallback → a unique <c>Alert_&lt;guid&gt;.&lt;ext&gt;</c> file
/// in the same temp directory, created the same way. Java's <c>IOException</c> path rethrows as
/// <see cref="AdempiereException"/>, as in Java. Java's <c>IllegalArgumentException</c> for an empty extension is kept.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization). No other member is omitted; the
/// <c>// TODO: add AD_AlertRule.FileName (maybe)</c> comment is kept.</para>
/// </remarks>
public class MAlertRule : X_AD_AlertRule
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_AlertRule_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MAlertRule(IDictionary<string, object?> ctx, int AD_AlertRule_ID, string? trxName)
        : base(ctx, AD_AlertRule_ID, trxName)
    {
    }	//	MAlertRule

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MAlertRule(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MAlertRule

    /// <summary>Alert.</summary>
    private MAlert? m_parent;

    /// <summary>
    /// Get parent.
    /// </summary>
    /// <returns>parent alert.</returns>
    public MAlert GetParent()
    {
        if (m_parent is null || m_parent.GetID() != AD_Alert_ID)
        {
            m_parent = new MAlert(GetCtx(), AD_Alert_ID, Get_TrxName());
        }

        return m_parent;
    }

    /// <summary>
    /// Set parent alert.
    /// NOTE: is not setting AD_Alert_ID.
    /// </summary>
    /// <param name="alert">alert.</param>
    public void SetParent(MAlert alert)
    {
        m_parent = alert;
    }

    /// <summary>
    /// Get Sql.
    /// </summary>
    /// <returns>sql.</returns>
    /// <remarks>Deprecated in Java; kept for line-for-line fidelity (use <see cref="GetSql(bool)"/> instead).</remarks>
    [Obsolete("Deprecated in Java.")]
    public string GetSql()
        => GetSql(false);

    /// <summary>
    /// Get Sql.
    /// </summary>
    /// <param name="applySecurity">apply role/client security.</param>
    /// <returns>sql.</returns>
    public string GetSql(bool applySecurity)
    {
        var sql = new StringBuilder();
        sql.Append("SELECT ").Append(SelectClause)
            .Append(" FROM ").Append(FromClause);
        if (WhereClause is not null && WhereClause.Length > 0)
        {
            sql.Append(" WHERE ").Append(WhereClause);
        }

        var finalSQL = sql.ToString();
        //
        // Apply Security:
        if (applySecurity)
        {
            var alert = GetParent();
            if (alert.EnforceRoleSecurity == "Y" //	isEnforceRoleSecurity()
                || alert.EnforceClientSecurity == "Y") //	isEnforceClientSecurity()
            {
                var AD_Role_ID = alert.GetFirstAD_Role_ID();
                if (AD_Role_ID == -1)
                {
                    AD_Role_ID = alert.GetFirstUserAD_Role_ID();
                }

                if (AD_Role_ID != -1)
                {
                    var role = MRole.Get(GetCtx(), AD_Role_ID);
                    finalSQL = role.AddAccessSQL(finalSQL, null!, true, false);
                }
            }
        }

        //
        if (OtherClause is not null && OtherClause.Length > 0)
        {
            finalSQL += " " + OtherClause;
        }

        return finalSQL;
    }	//	getSql

    /// <summary>
    /// Create Report File.
    /// </summary>
    /// <param name="extension">file extension.</param>
    /// <returns>newly created file (the .NET counterpart of Java's <c>java.io.File</c>).</returns>
    public FileInfo CreateReportFile(string? extension)
    {
        if (global::Compiere.Util.Util.IsEmpty(extension))
        {
            throw new ArgumentException("Parameter extension cannot be empty");
        }

        var name = new SimpleDateFormat("yyyyMMddhhmm").Format(DateTime.Now)
                   + "_" + (global::Compiere.Util.Util.StripDiacritics(Name!.Trim()) ?? "");
        FileInfo? file = null;
        try
        {
            file = new FileInfo(Path.Combine(Path.GetTempPath(), name + "." + extension));
            //	Java: file.createNewFile() — creates the file, leaves an existing one untouched.
            using (new FileStream(file.FullName, FileMode.OpenOrCreate))
            {
            }

            return file;
        }
        catch (Exception)
        {
            file = null;
        }

        // Fallback
        const string filePrefix = "Alert_"; // TODO: add AD_AlertRule.FileName (maybe)
        try
        {
            //	Java: File.createTempFile(filePrefix, "." + extension)
            file = new FileInfo(Path.Combine(Path.GetTempPath(),
                filePrefix + Guid.NewGuid().ToString("N") + "." + extension));
            using (new FileStream(file.FullName, FileMode.OpenOrCreate))
            {
            }
        }
        catch (IOException e)
        {
            throw new AdempiereException(e);
        }

        return file!;
    }	//	createReportFile

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord)
        {
            IsValid = "Y"; //	setIsValid(true)
        }

        if (IsValid == "Y") //	isValid()
        {
            ErrorMsg = null; //	setErrorMsg(null)
        }

        return true;
    }	//	beforeSave

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return false;
        }

        return UpdateParent();
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return false;
        }

        return UpdateParent();
    }

    /// <summary>
    /// Update parent flags.
    /// </summary>
    /// <returns><see langword="true"/> if success.</returns>
    private bool UpdateParent()
    {
        const string sqlCount = "SELECT COUNT(*) FROM " + Table_Name + " r"
                                + " WHERE r." + COLUMNNAME_AD_Alert_ID + "=a." + MAlert.COLUMNNAME_AD_Alert_ID
                                + " AND r." + COLUMNNAME_IsValid + "='N'"
                                + " AND r.IsActive='Y'";
        var sql = "UPDATE " + MAlert.Table_Name + " a SET "
                  + " " + MAlert.COLUMNNAME_IsValid + "=(CASE WHEN (" + sqlCount + ") > 0 THEN 'N' ELSE 'Y' END)"
                  + " WHERE a." + MAlert.COLUMNNAME_AD_Alert_ID + "=?";
        var no = DB.ExecuteUpdate(sql, new object?[] { AD_Alert_ID }, Get_TrxName());
        return no == 1;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MAlertRule[");
        sb.Append(GetID())
            .Append("-").Append(Name)
            .Append(",Valid=").Append(IsValid == "Y")
            .Append(",").Append(GetSql(false));
        sb.Append("]");
        return sb.ToString();
    }	//	toString
}	//	MAlertRule

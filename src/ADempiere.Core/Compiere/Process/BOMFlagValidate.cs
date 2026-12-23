using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate BOM flag.
/// Port of <c>org.compiere.process.BOMFlagValidate</c> (126 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with Java-style <c>?</c> parameters and
/// the <see cref="System.Data.Common.DbDataReader"/> it returns; <c>rs.next()</c>/<c>rs.getString(1)</c> →
/// <see cref="System.Data.Common.DbDataReader.Read"/> / <see cref="System.Data.Common.DbDataReader.GetString(int)"/>
/// (one-based Java column 1 → zero-based .NET index 0); <c>pstmt.close()</c> → the statement's <c>Dispose</c>, provided
/// by the <c>using</c> declarations.</para>
/// <para><c>DB.prepareStatement(sql, null)</c> keeps the explicit <see langword="null"/> transaction name of Java;
/// <c>Env.getAD_Client_ID(getCtx())</c> → <see cref="Env.GetAD_Client_ID"/>.</para>
/// <para>The Java update statements are executed through a prepared statement; the port uses
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with the same SQL and the same single
/// bound parameter, which is the same call the ported process classes use for <c>pstmt.executeUpdate()</c>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); Java's <c>throws Exception</c>
/// declarations have no C# counterpart (no checked exceptions).</para>
/// </remarks>
public class BOMFlagValidate : SvrProcess
{
    /// <summary>Product Category.</summary>
    private int p_M_Product_Category_ID;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        FlagNonBOMs();
        FlagBOMs();
        return "BOM Flags set correctly";
    }

    /// <summary>Flag products that have a BOM header but no lines as non-BOM.</summary>
    private void FlagNonBOMs()
    {
        //	Select Products where there's a BOM, and there are no lines
        var sql = "SELECT NAME FROM M_PRODUCT WHERE ISBOM = 'Y' AND " +
                  "M_PRODUCT_ID NOT IN (SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID ) AND ";
        if (p_M_Product_Category_ID == 0)
        {
            sql += "AD_Client_ID= ?";
        }
        else
        {
            sql += "M_Product_Category_ID= ?";
        }

        var parameter = p_M_Product_Category_ID == 0
            ? Env.GetAD_Client_ID(GetCtx())
            : p_M_Product_Category_ID;
        using (var preparedStatement = DB.PrepareStatement(sql, new object?[] { parameter }, null))
        using (var resultSet = preparedStatement.ExecuteReader())
        {
            while (resultSet.Read())
            {
                AddLog(0, null, null,
                    resultSet.GetString(0) + "Has Been Flagged as NonBOM as it has no lines");
            }
        }

        var update = "UPDATE M_Product SET ISBOM = 'N' WHERE ISBOM = 'Y' AND M_PRODUCT_ID NOT IN " +
                     "(SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON bl.PP_PRODUCT_BOM_ID = b.PP_PRODUCT_BOM_ID ) AND ";
        if (p_M_Product_Category_ID == 0)
        {
            update += "AD_Client_ID= ?";
        }
        else
        {
            update += "M_Product_Category_ID= ?";
        }

        DB.ExecuteUpdate(update, new object?[] { parameter }, null);
    }

    /// <summary>Flag products that have BOM lines but are not marked as BOM.</summary>
    private void FlagBOMs()
    {
        //	Select Products where there's a BOM, and there are no lines
        var sql = "SELECT NAME FROM M_PRODUCT WHERE ISBOM = 'N' AND " +
                  "M_PRODUCT_ID IN (SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID ) AND ";
        if (p_M_Product_Category_ID == 0)
        {
            sql += "AD_Client_ID= ?";
        }
        else
        {
            sql += "M_Product_Category_ID= ?";
        }

        var parameter = p_M_Product_Category_ID == 0
            ? Env.GetAD_Client_ID(GetCtx())
            : p_M_Product_Category_ID;
        using (var preparedStatement = DB.PrepareStatement(sql, new object?[] { parameter }, null))
        using (var resultSet = preparedStatement.ExecuteReader())
        {
            while (resultSet.Read())
            {
                AddLog(0, null, null,
                    resultSet.GetString(0) + "Has Been Flagged as BOM as it has BOM lines");
            }
        }

        var update = "UPDATE M_Product SET ISBOM = 'Y' WHERE ISBOM = 'N' AND M_PRODUCT_ID IN " +
                     "(SELECT b.M_PRODUCT_ID FROM PP_PRODUCT_BOM b JOIN PP_PRODUCT_BOMLINE bl ON b.PP_PRODUCT_BOM_ID = bl.PP_PRODUCT_BOM_ID  ) AND ";
        if (p_M_Product_Category_ID == 0)
        {
            update += "AD_Client_ID= ?";
        }
        else
        {
            update += "M_Product_Category_ID= ?";
        }

        DB.ExecuteUpdate(update, new object?[] { parameter }, null);
    }
}

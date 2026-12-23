using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Product download (file or URL attached to a product).
/// Port of <c>org.compiere.model.MProductDownload</c>.
/// </summary>
public class MProductDownload : X_M_ProductDownload
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MProductDownload));

    /// <summary>Loads a product download by ID.</summary>
    public MProductDownload(IDictionary<string, object?> ctx, int mProductDownloadId, string? trxName = null)
        : base(ctx, mProductDownloadId, trxName)
    {
    }

    /// <summary>Creates a product download from the current reader row.</summary>
    public MProductDownload(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Migrates the legacy <c>M_Product.DownloadURL</c> column into this table.</summary>
    public static void MigrateDownloads(IDictionary<string, object?> ctx)
    {
        const string CountSql = "SELECT COUNT(*) FROM M_ProductDownload";
        var no = DB.GetSQLValue(null, CountSql);
        if (no > 0)
        {
            return;
        }

        var count = 0;
        const string Sql = "SELECT AD_Client_ID, AD_Org_ID, M_Product_ID, Name, DownloadURL "
                           + "FROM M_Product "
                           + "WHERE DownloadURL IS NOT NULL";

        try
        {
            using var statement = DB.PrepareStatement(Sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var adClientId = reader.GetInt32(0);
                var adOrgId = reader.GetInt32(1);
                var mProductId = reader.GetInt32(2);
                var name = reader.IsDBNull(3) ? null : reader.GetString(3);
                var downloadUrl = reader.IsDBNull(4) ? null : reader.GetString(4);

                var productDownload = new MProductDownload(ctx, 0, null);
                productDownload.SetClientOrg(adClientId, adOrgId);
                productDownload.Set_ValueNoCheck("M_Product_ID", mProductId);
                productDownload.Set_ValueNoCheck("Name", name);
                productDownload.Set_ValueNoCheck("DownloadURL", downloadUrl);
                if (productDownload.Save())
                {
                    count++;
                    var sqlUpdate = "UPDATE M_Product SET DownloadURL = NULL WHERE M_Product_ID=" + mProductId;
                    var updated = DB.ExecuteUpdate(sqlUpdate, parameters: null, null);
                    if (updated != 1)
                    {
                        Log.Warning("Product not updated");
                    }
                }
                else
                {
                    Log.Warning("Product Download not created M_Product_ID=" + mProductId);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        Log.Info("#" + count);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MProductDownload[" + GetID()
           + ",M_Product_ID=" + Get_ValueAsInt(GetColumnIndex("M_Product_ID"))
           + "," + DownloadURL + "]";

    /// <summary>The file name of the download (after the last path separator), or <see langword="null"/>.</summary>
    public string? GetDownloadName()
    {
        var url = DownloadURL;
        if (url is null || IsActive != "Y")
        {
            return null;
        }

        var pos = Math.Max(url.LastIndexOf('/'), url.LastIndexOf('\\'));
        return pos != -1 ? url[(pos + 1)..] : url;
    }

    /// <summary>The download URI, resolved against <paramref name="directory"/> for relative paths.</summary>
    public Uri? GetDownloadURL(string? directory)
    {
        var downloadUrl = DownloadURL;
        if (downloadUrl is null || IsActive != "Y")
        {
            return null;
        }

        try
        {
            if (downloadUrl.Contains("://", StringComparison.Ordinal))
            {
                return new Uri(downloadUrl);
            }

            var file = GetDownloadFile(directory);
            return file is null ? null : new Uri(file.FullName);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, downloadUrl, ex);
            return null;
        }
    }

    /// <summary>The download file, resolved against <paramref name="directory"/> for relative paths.</summary>
    public FileInfo? GetDownloadFile(string? directory)
    {
        var url = DownloadURL ?? "";
        var file = new FileInfo(url); // Absolute file
        if (file.Exists)
        {
            return file;
        }

        if (string.IsNullOrEmpty(directory))
        {
            Log.Log(LogLevel.Severe, "Not found " + url);
            return null;
        }

        var downloadUrl2 = directory!;
        if (!downloadUrl2.EndsWith(Path.DirectorySeparatorChar))
        {
            downloadUrl2 += Path.DirectorySeparatorChar;
        }

        downloadUrl2 += url;
        file = new FileInfo(downloadUrl2);
        if (file.Exists)
        {
            return file;
        }

        Log.Log(LogLevel.Severe, "Not found " + url + " + " + downloadUrl2);
        return null;
    }

    /// <summary>The download content stream, or <see langword="null"/>.</summary>
    public Stream? GetDownloadStream(string? directory)
    {
        var downloadUrl = DownloadURL;
        if (downloadUrl is null || IsActive != "Y")
        {
            return null;
        }

        try
        {
            if (downloadUrl.Contains("://", StringComparison.Ordinal))
            {
                var client = new HttpClient();
                return client.GetStreamAsync(downloadUrl).GetAwaiter().GetResult();
            }

            var file = GetDownloadFile(directory);
            return file?.OpenRead();
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, downloadUrl, ex);
            return null;
        }
    }
}

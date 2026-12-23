using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Downloadable file attached to a product.
/// Port of <c>org.compiere.model.MProductDownload</c>.
/// </summary>
/// <remarks>
/// Substitutions: <c>java.net.URI</c>/<c>java.io.File</c> → <see cref="Uri"/>/<see cref="FileInfo"/>, and the download
/// stream opens either an HTTP(S) response or a file stream.
/// </remarks>
public class MProductDownload : X_M_ProductDownload
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MProductDownload));

    /// <summary>Migrates legacy <c>M_Product.DownloadURL</c> values into download records.</summary>
    public static void MigrateDownloads(IDictionary<string, object?> ctx)
    {
        const string CountSql = "SELECT COUNT(*) FROM M_ProductDownload";
        var no = DB.GetSQLValue(null, CountSql);
        if (no > 0)
        {
            return;
        }

        //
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
                //
                var pdl = new MProductDownload(ctx, 0, null);
                pdl.SetClientOrg(adClientId, adOrgId);
                pdl.Set_ValueNoCheck("M_Product_ID", mProductId);
                pdl.Name = name;
                pdl.DownloadURL = downloadUrl;
                if (pdl.Save())
                {
                    count++;
                    var sqlUpdate = "UPDATE M_Product SET DownloadURL = NULL WHERE M_Product_ID=" + mProductId;
                    var updated = DB.ExecuteUpdate(sqlUpdate, parameters: null, null);
                    if (updated != 1)
                    {
                        s_log.Warning("Product not updated");
                    }
                }
                else
                {
                    s_log.Warning("Product Download not created M_Product_ID=" + mProductId);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        s_log.Info("#" + count);
    }

    /// <summary>Loads a product download by ID.</summary>
    public MProductDownload(IDictionary<string, object?> ctx, int mProductDownloadId, string? trxName = null)
        : base(ctx, mProductDownloadId, trxName)
    {
    }

    /// <summary>Creates a product download from the current reader row.</summary>
    public MProductDownload(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
        => "MProductDownload[" + GetID()
           + ",M_Product_ID=" + Get_ValueAsInt(GetColumnIndex("M_Product_ID"))
           + "," + DownloadURL
           + "]";

    /// <summary>The file name part of the download URL, or <see langword="null"/>.</summary>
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

    /// <summary>The download URI (absolute URL or file under the directory), or <see langword="null"/>.</summary>
    public Uri? GetDownloadURL(string? directory)
    {
        var dlUrl = DownloadURL;
        if (dlUrl is null || IsActive != "Y")
        {
            return null;
        }

        Uri? url = null;
        try
        {
            if (dlUrl.IndexOf("://", StringComparison.Ordinal) != -1)
            {
                url = new Uri(dlUrl);
            }
            else
            {
                var file = GetDownloadFile(directory);
                if (file is not null)
                {
                    url = new Uri(file.FullName);
                }
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, dlUrl, ex);
            return null;
        }

        return url;
    }

    /// <summary>The resolved download file, or <see langword="null"/>.</summary>
    public FileInfo? GetDownloadFile(string? directory)
    {
        var file = new FileInfo(DownloadURL ?? ""); // absolute file
        if (file.Exists)
        {
            return file;
        }

        if (string.IsNullOrEmpty(directory))
        {
            s_log.Log(LogLevel.Severe, "Not found " + DownloadURL);
            return null;
        }

        var downloadUrl2 = directory;
        if (!downloadUrl2.EndsWith(Path.DirectorySeparatorChar))
        {
            downloadUrl2 += Path.DirectorySeparatorChar;
        }

        downloadUrl2 += DownloadURL;
        file = new FileInfo(downloadUrl2);
        if (file.Exists)
        {
            return file;
        }

        s_log.Log(LogLevel.Severe, "Not found " + DownloadURL + " + " + downloadUrl2);
        return null;
    }

    /// <summary>The download stream (HTTP response or file), or <see langword="null"/>.</summary>
    public Stream? GetDownloadStream(string? directory)
    {
        var dlUrl = DownloadURL;
        if (dlUrl is null || IsActive != "Y")
        {
            return null;
        }

        try
        {
            if (dlUrl.IndexOf("://", StringComparison.Ordinal) != -1)
            {
                var client = new HttpClient();
                return client.GetStreamAsync(dlUrl).GetAwaiter().GetResult();
            }

            // File.
            var file = GetDownloadFile(directory);
            return file?.OpenRead();
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, dlUrl, ex);
            return null;
        }
    }
}

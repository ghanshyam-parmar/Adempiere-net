using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Util;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Stored image (binary data or URL).
/// Port of <c>org.compiere.model.MImage</c>.
/// </summary>
/// <remarks>
/// Documented gaps: Java's <c>getImage()</c>/<c>getIcon()</c> return AWT <c>Image</c>/<c>Icon</c> objects built through
/// <c>Toolkit</c>/<c>ImageIO</c>. A headless C# port has no such raster type, so those two members are omitted; callers use
/// <see cref="GetData"/> (the bytes), which is what every non-UI consumer needs.
/// </remarks>
public class MImage : X_AD_Image
{
    private static readonly CCache<int, MImage> cache = new("AD_Image", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MImage));

    private byte[]? data;

    /// <summary>The cached image.</summary>
    public static MImage Get(IDictionary<string, object?> ctx, int adImageId) => Get(ctx, adImageId, null);

    /// <summary>The cached image, loaded in a transaction.</summary>
    public static MImage Get(IDictionary<string, object?> ctx, int adImageId, string? trxName)
    {
        if (adImageId == 0)
        {
            return new MImage(ctx, adImageId, trxName);
        }

        var cached = cache.Get(adImageId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MImage(ctx, adImageId, trxName);
        if (retValue.GetID() != 0 && Ini.IsClient())
        {
            cache.Put(adImageId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads an image by ID.</summary>
    public MImage(IDictionary<string, object?> ctx, int adImageId, string? trxName = null)
        : base(ctx, adImageId, trxName)
    {
        if (adImageId < 1)
        {
            Name = "-";
        }
    }

    /// <summary>Creates an image from the current reader row.</summary>
    public MImage(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the image URL (invalidating the cached image).</summary>
    public void SetImageURL(string? imageUrl)
    {
        ImageURL = imageUrl;
    }

    /// <summary>Sets the binary data (invalidating the cached image).</summary>
    public void SetBinaryData(byte[]? binaryData)
    {
        BinaryData = binaryData;
    }

    /// <summary>
    /// The binary data: from the external attachment store when configured for the client, otherwise from the column.
    /// </summary>
    public byte[]? GetBinaryData()
    {
        byte[]? binaryData = null;
        if (Get_ValueAsInt(GetColumnIndex("AD_Image_ID")) != 0)
        {
            var attachmentUtil = AttachmentUtil.GetInstance(GetCtx());
            if (attachmentUtil.IsValidForClient(AD_Client_ID))
            {
                try
                {
                    binaryData = attachmentUtil
                        .Clear()
                        .WithImageId(Get_ValueAsInt(GetColumnIndex("AD_Image_ID")))
                        .WithClientId(AD_Client_ID)
                        .GetAttachment();
                }
                catch (Exception e)
                {
                    Log.Warning("Error loading image: " + e.Message);
                }

                return binaryData;
            }

            // Get from DB.
            binaryData = base.BinaryData;
        }

        return binaryData;
    }

    /// <summary>The image bytes, read from the URL when there is no stored data.</summary>
    public byte[]? GetData()
    {
        var binaryData = GetBinaryData();
        if (binaryData is not null)
        {
            return binaryData;
        }

        // From URL.
        var str = ImageURL;
        if (Compiere.Util.Util.IsEmpty(str))
        {
            Log.Config("No Image URL");
            return null;
        }

        // Get from URL.
        var url = GetURL();
        if (url is null)
        {
            Log.Config("No URL");
            return null;
        }

        try
        {
            using var http = new HttpClient();
            binaryData = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Log.Config(e.ToString());
        }

        return binaryData;
    }

    private Uri? GetURL()
    {
        var str = ImageURL;
        if (Compiere.Util.Util.IsEmpty(str))
        {
            return null;
        }

        // Try URL directly.
        if (str!.Contains("://", StringComparison.Ordinal) && Uri.TryCreate(str, UriKind.Absolute, out var url))
        {
            return url;
        }

        // Try a local resource path.
        var path = Path.Combine(AppContext.BaseDirectory, str);
        if (File.Exists(path))
        {
            return new Uri(path);
        }

        Log.Warning("Not found: " + str);
        return null;
    }

    /// <inheritdoc />
    public override string ToString() => "MImage[ID=" + GetID() + ",Name=" + Name + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Org_ID != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        if (AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
        {
            data = base.BinaryData;
            BinaryData = null;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Save to the external store.
        if (AttachmentUtil.GetInstance(GetCtx()).IsValidForClient(AD_Client_ID))
        {
            try
            {
                AttachmentUtil.GetInstance(GetCtx())
                    .Clear()
                    .WithImageId(Get_ValueAsInt(GetColumnIndex("AD_Image_ID")))
                    .WithFileName(Name)
                    .WithDescription(Description)
                    .WithData(data)
                    .WithTansactionName(Get_TrxName())
                    .SaveAttachment();
            }
            catch (Exception e)
            {
                throw new AdempiereException(e);
            }
        }

        data = null;
        return success;
    }
}

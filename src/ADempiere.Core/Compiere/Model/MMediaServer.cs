#pragma warning disable SYSLIB0014 // FtpWebRequest is the BCL FTP client; WebRequest is obsolete but has no split-out replacement.

using System.Net;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Media Server Model.
/// Line-for-line port of <c>org.compiere.model.MMediaServer</c> (179 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.util.List</c> →
/// <see cref="List{T}"/>; the inherited Java <c>log</c> field → the private <see cref="Log"/> logger (no instance logger
/// on <see cref="PO"/>).</para>
/// <para>Absent class — <c>MMedia</c>: the media model is not ported, so <see cref="Deploy"/> takes the generated
/// <see cref="X_CM_Media"/> rows (the same table, <c>CM_Media</c>). Java's <c>isSummary()</c> is the generated
/// <c>IsSummary == "Y"</c> flag; Java's <c>get_ID()</c> is <see cref="PO.GetID"/>. Java's <c>getExtension()</c> (a
/// method of <c>MMedia</c>) is reproduced here as <see cref="Extension"/> with the identical
/// <c>MEDIATYPE_*</c> values (<c>PDF</c>, <c>GIF</c>, <c>JPG</c>, <c>PNG</c>, <c>CSS</c>, else <c>.dat</c>); those
/// reference-list constants are declared here because the generator does not emit them. Java's
/// <c>getImage()</c>/<c>getData()</c> become <c>MImage.Get(ctx, AD_Image_ID)</c>/<see cref="MImage.GetData"/>; the
/// image id is read with <c>Get_ValueAsInt(GetColumnIndex("AD_Image_ID"))</c> because the generated
/// <c>X_CM_Media.AD_Image_ID</c> property is mistyped as <c>byte[]</c> (display type 32) by the dictionary
/// generator — the column is an integer foreign key in the database.</para>
/// <para>Absent dependency — <c>org.apache.commons.net.ftp.FTPClient</c>: Apache Commons Net is not a dependency of this
/// port (only Npgsql is), so the private <see cref="FtpSession"/> nested class reproduces the FTP operations used by
/// Java on top of the BCL <see cref="FtpWebRequest"/>: <c>connect</c> (implicit/lazy), <c>login</c> (PWD command),
/// <c>changeWorkingDirectory</c> (path prefix — .NET forces the command per request), <c>listNames</c> (LIST),
/// <c>setFileType(BINARY_FILE_TYPE)</c> (UseBinary), <c>storeFile</c> (STOR with a byte array instead of an
/// InputStream) and the <c>logout</c>/<c>disconnect</c> no-ops (the BCL closes the control connection when the session
/// ends; <c>KeepAlive = false</c>). Documented deviations of that substitution: .NET uses passive mode by default
/// (Apache Commons Net defaults to active mode), the initial connect/login is a PWD request rather than a bare
/// connect+USER/PASS pair, and the extra Java <c>ByteArrayInputStream</c> wrapper is not needed because
/// <see cref="FtpSession.StoreFile"/> writes the byte array directly.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the commented-out FTP-file listing block
/// stays a comment; the unused <c>cmd = "cwd"</c> local sequence is kept exactly as Java writes it.</para>
/// <para>Callers that can now be rebased: <c>MWebProject</c>/<c>MMediaDeploy</c> and the web-media deployment paths
/// that currently document <c>MMediaServer</c> as missing (the deployment payload is supplied as generated rows until
/// <c>MMedia</c> is ported).</para>
/// </remarks>
public class MMediaServer : X_CM_Media_Server
{
    /// <summary>Media type: application/pdf; Java's generated <c>X_CM_Media</c> declares it.</summary>
    private const string MEDIATYPE_ApplicationPdf = "PDF";

    /// <summary>Media type: image/gif; Java's generated <c>X_CM_Media</c> declares it.</summary>
    private const string MEDIATYPE_ImageGif = "GIF";

    /// <summary>Media type: image/jpeg; Java's generated <c>X_CM_Media</c> declares it.</summary>
    private const string MEDIATYPE_ImageJpeg = "JPG";

    /// <summary>Media type: image/png; Java's generated <c>X_CM_Media</c> declares it.</summary>
    private const string MEDIATYPE_ImagePng = "PNG";

    /// <summary>Media type: text/css; Java's generated <c>X_CM_Media</c> declares it.</summary>
    private const string MEDIATYPE_TextCss = "CSS";

    /// <summary>Get Media Server.</summary>
    /// <param name="project">web project.</param>
    /// <returns>server list.</returns>
    public static MMediaServer[] GetMediaServer(MWebProject project)
    {
        const string WhereClause = I_CM_Media_Server.COLUMNNAME_CM_WebProject_ID + "=?";
        List<MMediaServer> list = new Query(project.GetCtx(), Table_Name, WhereClause, project.Get_TrxName())
            .SetParameters(project.CM_WebProject_ID)
            .SetOrderBy(I_CM_Media_Server.COLUMNNAME_CM_Media_Server_ID)
            .List<MMediaServer>();
        return [.. list];
    }

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMediaServer));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_Media_Server_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MMediaServer(IDictionary<string, object?> ctx, int CM_Media_Server_ID, string? trxName)
        : base(ctx, CM_Media_Server_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MMediaServer(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>(Re-)Deploy all media.</summary>
    /// <param name="media">array of media to deploy (generated rows; Java takes <c>MMedia[]</c>).</param>
    /// <returns>true if deployed.</returns>
    public bool Deploy(X_CM_Media[] media)
    {
        // Check whether the host is our example localhost, we will not deploy locally, but this is no error
        if (string.Equals(IP_Address, "127.0.0.1", StringComparison.Ordinal)
            || string.Equals(Name, "localhost", StringComparison.Ordinal))
        {
            Log.Warning("You have not defined your own server, we will not really deploy to localhost!");
            return true;
        }

        var ftp = new FtpSession(IP_Address!, UserName, Password);
        try
        {
            ftp.Connect();
            if (ftp.Login())
            {
                Log.Info("Connected to " + IP_Address + " as " + UserName);
            }
            else
            {
                Log.Warning("Could NOT connect to " + IP_Address + " as " + UserName);
                return false;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, "Could NOT connect to " + IP_Address
                                      + " as " + UserName, e);
            return false;
        }

        var success = true;
        string? cmd = null;
        //	List the files in the directory
        try
        {
            cmd = "cwd";
            ftp.ChangeWorkingDirectory(Folder);
            //
            cmd = "list";
            var fileNames = ftp.ListNames();
            Log.Log(LogLevel.Fine, "Number of files in " + Folder + ": " + fileNames.Length);

            /* FtpWebRequest has no FTPFile counterpart: Java's listFiles()/getTimestamp()/getName() block stays a comment.
            FTPFile[] files = ftp.listFiles();
            log.config("Number of files in " + getFolder() + ": " + files.length);
            for (int i = 0; i < files.length; i++)
                log.fine(files[i].getTimestamp() + " \t" + files[i].getName());*/
            //
            cmd = "bin";
            ftp.SetFileTypeBinary();
            //
            for (var i = 0; i < media.Length; i++)
            {
                if (media[i].IsSummary != "Y")
                {
                    Log.Log(LogLevel.Info,
                        " Deploying Media Item:" + media[i].GetID() + Extension(media[i].MediaType));
                    var thisImage = MImage.Get(GetCtx(),
                        media[i].Get_ValueAsInt(media[i].GetColumnIndex(X_CM_Media.COLUMNNAME_AD_Image_ID)));

                    // Open the file and output streams
                    var buffer = thisImage.GetData()!;
                    var fileName = media[i].GetID() + Extension(media[i].MediaType);
                    cmd = "put " + fileName;
                    ftp.StoreFile(fileName, buffer);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, cmd ?? string.Empty, e);
            success = false;
        }

        //	Logout from the FTP Server and disconnect
        try
        {
            cmd = "logout";
            ftp.Logout();
            cmd = "disconnect";
            ftp.Disconnect();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Warning, cmd ?? string.Empty, e);
        }

        return success;
    }

    /// <summary>Get Extension with dot (Java <c>MMedia.getExtension()</c>).</summary>
    /// <param name="mediaType">media type.</param>
    /// <returns>extension with dot.</returns>
    private static string Extension(string? mediaType)
    {
        if (MEDIATYPE_ApplicationPdf.Equals(mediaType))
        {
            return ".pdf";
        }

        if (MEDIATYPE_ImageGif.Equals(mediaType))
        {
            return ".gif";
        }

        if (MEDIATYPE_ImageJpeg.Equals(mediaType))
        {
            return ".jpg";
        }

        if (MEDIATYPE_ImagePng.Equals(mediaType))
        {
            return ".png";
        }

        if (MEDIATYPE_TextCss.Equals(mediaType))
        {
            return ".css";
        }

        //	Unknown
        return ".dat";
    }

    /// <summary>
    /// Minimal FTP client over <see cref="FtpWebRequest"/> (substitute for the absent Apache Commons Net
    /// <c>FTPClient</c>).
    /// </summary>
    /// <remarks>Only the operations <see cref="Deploy"/> uses are implemented; every request authenticates with the
    /// server's credentials and is closed after completion (<c>KeepAlive = false</c>).</remarks>
    private sealed class FtpSession
    {
        private readonly string host;
        private readonly string? userName;
        private readonly string? password;
        private string? folder;
        private bool binary;

        /// <summary>Creates a session; no network traffic yet.</summary>
        /// <param name="host">host name or IP address.</param>
        /// <param name="userName">user name.</param>
        /// <param name="password">password.</param>
        public FtpSession(string host, string? userName, string? password)
        {
            this.host = host;
            this.userName = userName;
            this.password = password;
        }

        /// <summary>Connects to the server (lazy: the first request opens the control connection).</summary>
        public void Connect()
        {
            // The BCL opens the control connection when the first request is issued.
        }

        /// <summary>Logs in (PWD command) and reports success.</summary>
        /// <returns>true when the server accepted the credentials.</returns>
        public bool Login()
        {
            using var response = (FtpWebResponse)CreateRequest(string.Empty,
                WebRequestMethods.Ftp.PrintWorkingDirectory).GetResponse();
            return response.StatusCode is FtpStatusCode.PathnameCreated or FtpStatusCode.CommandOK;
        }

        /// <summary>Changes the working directory (stored as the path prefix of the following requests).</summary>
        /// <param name="newFolder">folder.</param>
        public void ChangeWorkingDirectory(string? newFolder)
        {
            folder = newFolder;
        }

        /// <summary>Lists the file names of the current folder.</summary>
        /// <returns>file names.</returns>
        public string[] ListNames()
        {
            using var response = (FtpWebResponse)CreateRequest(folder ?? string.Empty,
                WebRequestMethods.Ftp.ListDirectory).GetResponse();
            using var reader = new StreamReader(response.GetResponseStream()!);
            var names = new List<string>();
            while (reader.ReadLine() is { } line)
            {
                names.Add(line);
            }

            return [.. names];
        }

        /// <summary>Switches to binary transfer mode.</summary>
        public void SetFileTypeBinary()
        {
            binary = true;
        }

        /// <summary>Uploads a file into the current folder.</summary>
        /// <param name="fileName">file name.</param>
        /// <param name="data">file content.</param>
        public void StoreFile(string fileName, byte[] data)
        {
            var request = CreateRequest(CombinePath(folder, fileName), WebRequestMethods.Ftp.UploadFile);
            request.ContentLength = data.Length;
            using (var stream = request.GetRequestStream())
            {
                stream.Write(data, 0, data.Length);
            }

            using var response = (FtpWebResponse)request.GetResponse();
        }

        /// <summary>Logs out (the BCL closes the control connection when the request session ends).</summary>
        public void Logout()
        {
            // No FTPClient.logout() counterpart: every request is closed after completion.
        }

        /// <summary>Disconnects (the BCL closes the control connection when the request session ends).</summary>
        public void Disconnect()
        {
            // No FTPClient.disconnect() counterpart: every request is closed after completion.
        }

        /// <summary>Creates an authenticated FTP request for a path relative to the host.</summary>
        /// <param name="path">path (folder/file).</param>
        /// <param name="method">FTP method.</param>
        /// <returns>the request.</returns>
        private FtpWebRequest CreateRequest(string path, string method)
        {
            var request = (FtpWebRequest)WebRequest.Create(BuildUri(path));
            request.Method = method;
            request.Credentials = new NetworkCredential(userName ?? string.Empty, password ?? string.Empty);
            request.UseBinary = binary;
            request.KeepAlive = false;
            return request;
        }

        /// <summary>Builds the FTP URI for a path.</summary>
        /// <param name="path">path.</param>
        /// <returns>URI.</returns>
        private Uri BuildUri(string path)
        {
            var uri = "ftp://" + host + "/";
            if (!global::Compiere.Util.Util.IsEmpty(path))
            {
                uri += path.TrimStart('/');
            }

            return new Uri(uri);
        }

        /// <summary>Combines a folder and a file name.</summary>
        /// <param name="thisFolder">folder.</param>
        /// <param name="fileName">file name.</param>
        /// <returns>combined path.</returns>
        private static string CombinePath(string? thisFolder, string fileName)
            => global::Compiere.Util.Util.IsEmpty(thisFolder)
                ? fileName
                : thisFolder!.TrimEnd('/') + "/" + fileName;
    }
}

#pragma warning restore SYSLIB0014

using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;

namespace Compiere.Util;

/// <summary>
/// Abstract class implementation for old compatibility.
/// Port of <c>org.compiere.util.PaymentExportList</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>java.io.File</c> → <see cref="FileInfo"/>; <c>FileWriter</c> →
/// <see cref="StreamWriter"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>ArrayList</c>/<c>List</c> →
/// <see cref="IReadOnlyList{T}"/>/<see cref="List{T}"/>; <c>Arrays.asList</c> → a new list over the array;
/// <c>String.format</c> → <see cref="string.Format(IFormatProvider,string,object?)"/>;
/// <c>@Deprecated</c> → <see cref="ObsoleteAttribute"/>.
/// <para>
/// Substitutions for the model classes that are not on disk (the generated <c>X_*</c> rows keep every column the Java code
/// reads, so the logic is unchanged):
/// <list type="bullet">
/// <item>Java <c>implements PaymentExport</c> — the interface lives in its own Java file
/// (<c>PaymentExport.java</c>), which is not part of this port, so it is not declared here. Its only method is the
/// deprecated array overload, which is reproduced on this class with the same contract; subclasses implement the list
/// overload exactly as in Java.</item>
/// <item><c>MPaySelectionCheck</c> → <see cref="X_C_PaySelectionCheck"/>. <c>check.getParent()</c> (the
/// <c>C_PaySelection</c> parent returned by <c>PO.getParent</c>) becomes a load of
/// <see cref="X_C_PaySelection"/> from <c>C_PaySelection_ID</c>; <c>check.getC_BP_BankAccount()</c> becomes a load of
/// <see cref="X_C_BP_BankAccount"/> from <c>C_BP_BankAccount_ID</c>.</item>
/// <item><c>MBankAccount</c> → <see cref="X_C_BankAccount"/> (the Java class adds a cache and helpers; only
/// <c>C_Bank_ID</c> is used here); <c>MBank.get(ctx, id)</c> is the ported <see cref="MBank.Get"/>.</item>
/// <item><c>MPaymentBatch</c> → <see cref="X_C_PaymentBatch"/> loaded from <c>firstPayment.getC_PaymentBatch()</c>,
/// which is the generated <c>C_PaymentBatch_ID</c> column of the payment row (only <c>DocumentNo</c> is read).</item>
/// <item><c>MBPBankAccount.getByPartner(ctx, C_BPartner_ID)</c> → the same query on <c>C_BP_BankAccount</c> through
/// <see cref="Query"/>; <c>account.isACH()</c> → <see cref="X_C_BP_BankAccount.IsACH"/> compared with "Y".</item>
/// <item><c>File.isFile()</c>/<c>File.exists()</c> and <c>File.getParent()</c>/<c>File.getAbsolutePath()</c> →
/// <see cref="Directory.Exists(string)"/> plus <see cref="FileInfo.DirectoryName"/>/<see cref="FileInfo.FullName"/>;
/// <c>File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>.</item>
/// <item>Java's <c>StringBuilder.append((String)null)</c> writes "null"; the port's <see cref="StringBuilder"/> appends
/// nothing for a null bank name or document number in <see cref="GetFileName(FileInfo,string,string)"/>.</item>
/// <item><c>IOException</c> is caught where Java catches it; ADO/IO exceptions outside that hierarchy (for example
/// <see cref="UnauthorizedAccessException"/>) propagate as they would from the Java runtime.</item>
/// </list>
/// </para>
/// </remarks>
// The base interface is [Obsolete] in Java (@Deprecated); deriving from it is required by the Java hierarchy.
#pragma warning disable CS0618
public abstract class PaymentExportList : PaymentExport
#pragma warning restore CS0618
{
    /// <summary>File Writer.</summary>
    private StreamWriter? fileWriter = null;

    /// <summary>Exported Payments.</summary>
    private int exportedPayments = 0;

    /// <summary>Error Message.</summary>
    private readonly StringBuilder errorMessage = new();

    /// <summary>File.</summary>
    private FileInfo? file = null;

    /**************************************************************************
     *  Export to File
     *  @param checks array of checks
     *  @param file file to export checks
     *  @return number of lines
     *************************************************************************/

    /// <summary>
    /// Export to File (deprecated array overload, Java's <c>PaymentExport</c> method).
    /// </summary>
    /// <param name="checks">Array of checks.</param>
    /// <param name="file">File to export checks.</param>
    /// <param name="error">Error buffer.</param>
    /// <returns>Number of lines.</returns>
    [Obsolete("Java: @Deprecated — use the IReadOnlyList overload")]
    public int ExportToFile(X_C_PaySelectionCheck[]? checks, FileInfo? file, StringBuilder? error)
    {
        return ExportToFile(new List<X_C_PaySelectionCheck>(checks ?? Array.Empty<X_C_PaySelectionCheck>()), file, error);
    }

    /**************************************************************************
     *  Export to File
     *  @param checks list of checks
     *  @param file file to export checks
     *  @return number of lines
     *************************************************************************/

    /// <summary>
    /// Export to File.
    /// </summary>
    /// <param name="checks">List of checks.</param>
    /// <param name="file">File to export checks.</param>
    /// <param name="error">Error buffer.</param>
    /// <returns>Number of lines.</returns>
    public abstract int ExportToFile(IReadOnlyList<X_C_PaySelectionCheck> checks, FileInfo? file, StringBuilder? error);

    /// <summary>
    /// Open File Writer.
    /// </summary>
    /// <param name="file">File.</param>
    public void OpenFileWriter(FileInfo? file)
    {
        if (fileWriter is not null)
        {
            return;
        }

        //	Open it
        try
        {
            fileWriter = new StreamWriter(file!.FullName);
            this.file = file;
        }
        catch (IOException e)
        {
            AddError(e.Message);
        }
    }

    /// <summary>
    /// Close File Writer and set to null.
    /// </summary>
    public void CloseFileWriter()
    {
        if (fileWriter is null)
        {
            return;
        }

        //	Open it
        try
        {
            fileWriter.Flush();
            fileWriter.Close();
            //	Set to null it
            fileWriter = null;
        }
        catch (IOException e)
        {
            AddError(e.Message);
        }
    }

    /// <summary>
    /// Open File from Payment Selection.
    /// </summary>
    /// <param name="file">File.</param>
    /// <param name="checks">Checks.</param>
    public void OpenFileWriter(FileInfo? file, IReadOnlyList<X_C_PaySelectionCheck> checks)
    {
        var check = checks[0];
        var paymentSelection = GetPaymentSelection(check);
        var bankAccount = new X_C_BankAccount(Env.GetCtx(), paymentSelection.C_BankAccount_ID, null);
        var bank = MBank.Get(Env.GetCtx(), bankAccount.C_Bank_ID);
        var fileName = GetFileName(file, bank.Name, paymentSelection.DocumentNo);
        OpenFileWriter(fileName);
    }

    /// <summary>
    /// Open File from Payments.
    /// </summary>
    /// <param name="file">File.</param>
    /// <param name="bankAccount">Bank account.</param>
    /// <param name="payments">Payments.</param>
    /// <param name="suffix">Suffix.</param>
    public void OpenFileWriter(FileInfo? file, X_C_BankAccount? bankAccount, IReadOnlyList<MPayment> payments, string? suffix)
    {
        if (global::Compiere.Util.Util.IsEmpty(suffix))
        {
            suffix = "";
        }

        var firstPayment = payments[0];
        //	Java: (MPaymentBatch) firstPayment.getC_PaymentBatch()
        var paymentBatch = new X_C_PaymentBatch(Env.GetCtx(), firstPayment.C_PaymentBatch_ID, null);
        var bank = MBank.Get(Env.GetCtx(), bankAccount!.C_Bank_ID);
        var fileName = GetFileName(file, bank.Name, paymentBatch.DocumentNo + suffix);
        OpenFileWriter(fileName);
    }

    /// <summary>
    /// Open file with new name and delete if exist.
    /// </summary>
    /// <param name="file">File.</param>
    /// <param name="bankName">Bank name.</param>
    /// <param name="documentNo">Document number.</param>
    public void OpenFileWriter(FileInfo? file, string? bankName, string? documentNo)
    {
        var fileName = GetFileName(file, bankName, documentNo);
        OpenFileWriter(fileName);
    }

    /// <summary>
    /// Open File with a new name.
    /// </summary>
    /// <param name="newName">New name.</param>
    public void OpenFileWriter(string? newName)
    {
        var newFile = new FileInfo(newName!);
        DeleteIfExist(newFile);
        OpenFileWriter(newFile);
    }

    /// <summary>
    /// Get Parent File Path.
    /// </summary>
    /// <param name="file">File.</param>
    /// <returns>Parent directory (Java <c>getParent()</c>) or the absolute path when the argument is a directory.</returns>
    public string? GetParentFileName(FileInfo? file)
    {
        //	Java dereferences the argument (a NullPointerException).
        var fileInfo = file!;
        var pathName = new StringBuilder();
        //	Java: file.isFile() || !file.exists() — for a FileInfo, "not a directory" is the equivalent test.
        if (!Directory.Exists(fileInfo.FullName))
        {
            pathName.Append(fileInfo.DirectoryName);
        }
        else
        {
            pathName.Append(fileInfo.FullName);
        }

        //	Return
        return pathName.ToString();
    }

    /// <summary>
    /// Get File Name for document.
    /// </summary>
    /// <param name="file">File.</param>
    /// <param name="bankName">Bank name.</param>
    /// <param name="documentNo">Document number.</param>
    /// <returns>File name.</returns>
    public string? GetFileName(FileInfo? file, string? bankName, string? documentNo)
    {
        if (file is null)
        {
            return null;
        }

        //	Extension
        const string extension = ".txt";
        //	Set new File Name
        var pathName = new StringBuilder(GetParentFileName(file));
        //	Add Separator
        pathName.Append(Path.DirectorySeparatorChar)
                .Append(bankName)
                .Append('_')
                .Append(documentNo)
                .Append(extension);
        //	Return
        return pathName.ToString().Replace(" ", "_", StringComparison.Ordinal);
    }

    /// <summary>
    /// Write a line to file.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <returns>True when written.</returns>
    public bool WriteLine(string? line)
    {
        if (fileWriter is null)
        {
            return false;
        }

        //	Write line
        var ok = false;
        try
        {
            fileWriter.Write(line);
            exportedPayments++;
            ok = true;
        }
        catch (IOException e)
        {
            AddError(e.Message);
        }

        return ok;
    }

    /// <summary>
    /// Delete File.
    /// </summary>
    /// <param name="file">File.</param>
    public void DeleteIfExist(FileInfo? file)
    {
        if (file is null)
        {
            return;
        }

        //	Delete it
        if (file.Exists)
        {
            file.Delete();
        }
    }

    /// <summary>
    /// Add error to buffer.
    /// </summary>
    /// <param name="error">Error.</param>
    public void AddError(string? error)
    {
        if (errorMessage.Length > 0)
        {
            errorMessage.Append(Env.NL);
        }

        //	Add error
        errorMessage.Append(error);
    }

    /// <summary>
    /// Get Error Message.
    /// </summary>
    /// <returns>Error message.</returns>
    public string GetError()
    {
        return errorMessage.ToString();
    }

    /// <summary>
    /// Get number of exported payments.
    /// </summary>
    /// <returns>Exported payments.</returns>
    public int GetExportedPayments()
    {
        return exportedPayments;
    }

    /// <summary>
    /// Set number of exported payments.
    /// </summary>
    /// <param name="exportedPayments">Exported payments.</param>
    public void SetExportedPayments(int exportedPayments)
    {
        this.exportedPayments = exportedPayments;
    }

    /// <summary>
    /// Add left padding.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padd">Padding.</param>
    /// <returns>Padded text.</returns>
    public string? LeftPadding(string? text, int length, string? padd)
    {
        return AddPadding(text, length, padd, true);
    }

    /// <summary>
    /// Add right padding.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padd">Padding.</param>
    /// <returns>Padded text.</returns>
    public string? RightPadding(string? text, int length, string? padd)
    {
        return AddPadding(text, length, padd, false);
    }

    /// <summary>
    /// Add padding, used for add to left and right padding.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padd">Padding.</param>
    /// <param name="left">Left padding.</param>
    /// <returns>Padded text.</returns>
    private static string? AddPadding(string? text, int length, string? padd, bool left)
    {
        if (text is null
            || padd is null)
        {
            return text;
        }

        //
        //	Java: String.format("%1$" + length + "s", text) — "%1$-..." for left justification.
        var format = left ? "{0," + length + "}" : "{0,-" + length + "}";
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, format, text)
            .Replace(" ", padd, StringComparison.Ordinal);
    }

    /// <summary>
    /// Process or change value for import.
    /// <para>
    /// You can implement it method for replace special characters.
    /// </para>
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>Processed value.</returns>
    public string? ProcessValue(string? value)
    {
        if (global::Compiere.Util.Util.IsEmpty(value))
        {
            return value;
        }

        //
        return Regex.Replace(value!, "[+^:&áàäéèëíìïóòöúùñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$]", "");
    }

    /// <summary>
    /// Left padding optional fixed length.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padding">Padding.</param>
    /// <param name="isFixedLength">Fixed length.</param>
    /// <returns>Padded text.</returns>
    public string? LeftPadding(string? text, int length, string? padding, bool isFixedLength)
    {
        return LeftPadding(text, length, padding, isFixedLength, false, null);
    }

    /// <summary>
    /// Right padding optional fixed length.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padding">Padding.</param>
    /// <param name="isFixedLength">Fixed length.</param>
    /// <returns>Padded text.</returns>
    public string? RightPadding(string? text, int length, string? padding, bool isFixedLength)
    {
        return RightPadding(text, length, padding, isFixedLength, false, null);
    }

    /// <summary>
    /// Left padding, it also cut text if it is necessary.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padding">Padding.</param>
    /// <param name="isFixedLength">Fixed length.</param>
    /// <param name="isMandatory">Mandatory.</param>
    /// <param name="mandatoryMessage">Mandatory message.</param>
    /// <returns>Padded text.</returns>
    public string? LeftPadding(string? text, int length, string? padding, bool isFixedLength, bool isMandatory, string? mandatoryMessage)
    {
        return AddPadding(text, length, padding, isFixedLength, isMandatory, mandatoryMessage, true);
    }

    /// <summary>
    /// Right padding, it also cut text if it is necessary.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padding">Padding.</param>
    /// <param name="isFixedLength">Fixed length.</param>
    /// <param name="isMandatory">Mandatory.</param>
    /// <param name="mandatoryMessage">Mandatory message.</param>
    /// <returns>Padded text.</returns>
    public string? RightPadding(string? text, int length, string? padding, bool isFixedLength, bool isMandatory, string? mandatoryMessage)
    {
        return AddPadding(text, length, padding, isFixedLength, isMandatory, mandatoryMessage, false);
    }

    /// <summary>
    /// Add Padding, for using internal.
    /// </summary>
    /// <param name="text">Text.</param>
    /// <param name="length">Length.</param>
    /// <param name="padding">Padding.</param>
    /// <param name="isFixedLength">Fixed length.</param>
    /// <param name="isMandatory">Mandatory.</param>
    /// <param name="mandatoryMessage">Mandatory message.</param>
    /// <param name="isLeft">Left padding.</param>
    /// <returns>Padded text.</returns>
    private string? AddPadding(string? text, int length, string? padding, bool isFixedLength, bool isMandatory, string? mandatoryMessage, bool isLeft)
    {
        if (global::Compiere.Util.Util.IsEmpty(text))
        {
            if (isMandatory
                && !global::Compiere.Util.Util.IsEmpty(mandatoryMessage))
            {
                AddError(mandatoryMessage);
                //
                return null;
            }

            //	Return void text
            text = "";
        }

        var processedText = text ?? "";
        //	Process it
        if (isFixedLength)
        {
            processedText = processedText[..(processedText.Length >= length ? length : processedText.Length)];
        }

        //	For padding 
        if (isLeft)
        {
            processedText = LeftPadding(processedText, length, padding);
        }
        else
        {
            processedText = RightPadding(processedText, length, padding);
        }

        //	Return
        return processedText;
    }

    /// <summary>
    /// Get business partner account information as PO.
    /// </summary>
    /// <param name="check">Payment selection check.</param>
    /// <param name="defaultWhenNull">If payment selection account is null try get a account of bp.</param>
    /// <returns>BP bank account or <see langword="null"/>.</returns>
    public X_C_BP_BankAccount? GetBPAccountInfo(X_C_PaySelectionCheck check, bool defaultWhenNull)
    {
        if (check.C_BP_BankAccount_ID != 0)
        {
            //	Java: (MBPBankAccount) check.getC_BP_BankAccount()
            return new X_C_BP_BankAccount(check.GetCtx(), check.C_BP_BankAccount_ID, null);
        }

        //	Get any bp account
        if (defaultWhenNull)
        {
            var bpAccountList = GetByPartner(check.GetCtx(), check.C_BPartner_ID);
            if (bpAccountList is null
                || bpAccountList.Count == 0)
            {
                return null;
            }

            //	Get 
            var first = bpAccountList.FirstOrDefault(IsACH);
            if (first is not null)
            {
                return first;
            }

            //	Java reads bpAccountList.get(0) here without returning it; the method falls through to null.
        }

        //	default
        return null;
    }

    /// <summary>
    /// Get business partner account information as PO.
    /// </summary>
    /// <param name="payment">Payment.</param>
    /// <param name="defaultWhenNull">If payment account is null try get a account of bp.</param>
    /// <returns>BP bank account or <see langword="null"/>.</returns>
    public X_C_BP_BankAccount? GetBPAccountInfo(MPayment payment, bool defaultWhenNull)
    {
        if (payment.C_BP_BankAccount_ID != 0)
        {
            //	Java: (MBPBankAccount) payment.getC_BP_BankAccount()
            return new X_C_BP_BankAccount(Env.GetCtx(), payment.C_BP_BankAccount_ID, null);
        }

        //	Get any bp account
        if (defaultWhenNull)
        {
            var bpAccountList = GetByPartner(Env.GetCtx(), payment.C_BPartner_ID);
            if (bpAccountList is null
                || bpAccountList.Count == 0)
            {
                return null;
            }

            //	Get 
            var first = bpAccountList.FirstOrDefault(IsACH);
            if (first is not null)
            {
                return first;
            }

            //	Java reads bpAccountList.get(0) here without returning it; the method falls through to null.
        }

        //	default
        return null;
    }

    /// <summary>
    /// Get File Name of generated TXT.
    /// </summary>
    /// <returns>File, or <see langword="null"/> when the writer was never opened.</returns>
    public FileInfo? GetFile()
    {
        return file;
    }

    /**************************************************************************
     * 	Helper reproductions of the unported model members
     *************************************************************************/

    /// <summary>Java <c>MPaySelectionCheck.getParent()</c> (the <c>C_PaySelection</c> parent).</summary>
    private static X_C_PaySelection GetPaymentSelection(X_C_PaySelectionCheck check)
    {
        return new X_C_PaySelection(check.GetCtx(), check.C_PaySelection_ID, null);
    }	//	getParent

    /// <summary>Java <c>MBPBankAccount.getByPartner(ctx, C_BPartner_ID)</c>.</summary>
    private static List<X_C_BP_BankAccount> GetByPartner(IDictionary<string, object?> ctx, int cBPartnerId)
    {
        return new Query(ctx, "C_BP_BankAccount", "C_BPartner_ID = ?", null)
            .SetParameters(cBPartnerId)
            .List<X_C_BP_BankAccount>();
    }	//	getByPartner

    /// <summary>Java <c>MBPBankAccount.isACH()</c>.</summary>
    private static bool IsACH(X_C_BP_BankAccount account) => string.Equals(account.IsACH, "Y", StringComparison.Ordinal);
}	//	PaymentExport

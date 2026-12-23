using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Account Model Lookup - Maintains ValidCombination Info for Display &amp; Edit - not cached.
/// Port of <c>org.compiere.model.MAccountLookup</c>.
/// </summary>
/// <remarks>
/// <para>Substitutions from Java:</para>
/// <list type="bullet">
/// <item><description>Java's <c>MAccountLookup extends Lookup</c> is a Swing list model
/// (<c>AbstractListModel</c>/<c>MutableComboBoxModel</c>); the ported <see cref="Lookup"/> base keeps the data/selection
/// API and replaces the Swing notifications with the <see cref="Lookup.ContentsChanged"/> event. No Swing or
/// <c>java.awt</c> type is referenced here.</description></item>
/// <item><description><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of the context; Java
/// <c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/>; Java <c>final</c> class → <see langword="sealed"/>.</description></item>
/// <item><description><c>new Query(...).setParameters(ID).firstOnly()</c> → <see cref="Query.SetParameters"/> plus
/// <see cref="Query.First{T}"/>; <c>setOnlyActiveRecords(…).list()</c> → <see cref="Query.SetOnlyActiveRecords"/> plus
/// <see cref="Query.List{T}"/>. The Java <c>ArrayList</c> of bind parameters becomes the
/// <see cref="Query.SetParameters"/> array because the ported <see cref="Query"/> only accepts positional
/// arguments.</description></item>
/// <item><description><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter
/// serialization is unavailable and no serialized form of a lookup exists in the port.</description></item>
/// <item><description>The private <c>Combination</c> field is initialized to <c>""</c> (Java leaves it
/// <see langword="null"/> until <see cref="Load"/> runs) because <see cref="ToString"/> is declared to return a
/// non-nullable <see cref="string"/>. A SQL NULL <c>Combination</c> column is therefore stored as <c>""</c> instead of
/// <see langword="null"/>; the Java code would have returned that <see langword="null"/> from <c>toString()</c>.</description></item>
/// <item><description>Java string concatenation renders <see langword="null"/> as <c>"null"</c>; C# renders it as
/// <c>""</c>. In <see cref="GetDisplay"/> the Java <c>value.toString()</c> of a <see langword="null"/> value (which would
/// throw) becomes the same string concatenation the ported <see cref="Lookup"/> implementations use.</description></item>
/// <item><description><c>Integer.parseInt(key.toString())</c> → <c>int.Parse(key.ToString(), CultureInfo.InvariantCulture)</c>
/// (a <see cref="FormatException"/> replaces <c>NumberFormatException</c>), exactly as in the ported
/// <see cref="MLookup.GetDirect"/>.</description></item>
/// <item><description>The unused Java parameters <c>onlyValidated</c> and <c>temporary</c> of <see cref="GetData"/> are
/// kept for base-class signature compatibility; they are ignored exactly as in Java.</description></item>
/// </list>
/// </remarks>
public sealed class MAccountLookup : Lookup
{
    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Account_ID (Java's public field).</summary>
    public int C_ValidCombination_ID;

    /// <summary>The combination string of the loaded account.</summary>
    /// <remarks>Initialized to <c>""</c> instead of Java's <see langword="null"/>; see the type remarks.</remarks>
    private string Combination = "";

    /// <summary>The description of the loaded account.</summary>
    private string? Description;

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window no.</param>
    public MAccountLookup(IDictionary<string, object?> ctx, int WindowNo)
        : base(DisplayType.TableDir, WindowNo)
    {
        m_ctx = ctx;
    } // MAccountLookup

    /// <summary>Get Display for Value.</summary>
    /// <param name="value">Value.</param>
    /// <returns>String.</returns>
    /// <remarks>Java concatenates <c>value.toString()</c>; the port concatenates the value itself (the
    /// <see langword="null"/> case is unreachable because <see cref="ContainsKey"/> of a null key loads the empty
    /// record).</remarks>
    public override string? GetDisplay(object? value)
    {
        if (!ContainsKey(value))
        {
            return "<" + value + ">";
        }

        return ToString();
    } // getDisplay

    /// <summary>Get Object of Key Value.</summary>
    /// <param name="value">Value.</param>
    /// <returns>Object or <see langword="null"/>.</returns>
    public override NamePair? Get(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (!ContainsKey(value))
        {
            return null;
        }

        return new KeyNamePair(C_ValidCombination_ID, ToString());
    } // get

    /// <summary>The Lookup contains the key.</summary>
    /// <param name="key">Key.</param>
    /// <returns><see langword="true"/> if exists.</returns>
    /// <remarks>Java's <c>instanceof Integer</c> test becomes a pattern match on a boxed <see cref="int"/>; any other
    /// non-null value is parsed with the invariant culture as in Java.</remarks>
    public override bool ContainsKey(object? key)
    {
        var intValue = 0;
        if (key is int intKey)
        {
            intValue = intKey;
        }
        else if (key is not null)
        {
            intValue = int.Parse(key.ToString()!, CultureInfo.InvariantCulture);
        }

        //
        return Load(intValue);
    } // containsKey

    /// <summary>Get Description.</summary>
    /// <returns>Description.</returns>
    public string? GetDescription() => Description; // getDescription

    /// <summary>Return String representation.</summary>
    /// <returns>Combination.</returns>
    public override string ToString()
    {
        if (C_ValidCombination_ID == 0)
        {
            return "";
        }

        return Combination;
    } // toString

    /// <summary>Load C_ValidCombination with ID.</summary>
    /// <param name="ID">C_ValidCombination_ID.</param>
    /// <returns><see langword="true"/> if found.</returns>
    /// <remarks>Java's <c>firstOnly()</c> is <see cref="Query.First{T}"/>; the ported <see cref="Query"/> has no
    /// <c>firstOnly</c> member. A NULL <c>Combination</c> column is mapped to <c>""</c> (see the type remarks).</remarks>
    public bool Load(int ID)
    {
        if (ID == 0) // new
        {
            C_ValidCombination_ID = 0;
            Combination = "";
            Description = "";
            return true;
        }

        if (ID == C_ValidCombination_ID) // already loaded
        {
            return true;
        }

        var whereClause = "C_ValidCombination_ID=?";
        var account = new Query(Env.GetCtx(), I_C_ValidCombination.Table_Name, whereClause, null)
            .SetParameters(ID)
            .First<MAccount>();

        if (account is null)
        {
            return false;
        }

        C_ValidCombination_ID = account.C_ValidCombination_ID;
        Combination = account.Combination ?? "";
        Description = account.Description;
        return true;
    } // load

    /// <summary>Get underlying fully qualified Table.Column Name.</summary>
    /// <returns><c>""</c>.</returns>
    public override string? GetColumnName() => ""; // getColumnName

    /// <summary>Return data as sorted Array.</summary>
    /// <param name="mandatory">Mandatory.</param>
    /// <param name="onlyValidated">Only valid (ignored, as in Java).</param>
    /// <param name="onlyActive">Only active.</param>
    /// <param name="temporary">Force load for temporary display (ignored, as in Java).</param>
    /// <returns><see cref="List{T}"/> with <see cref="KeyNamePair"/> entries.</returns>
    /// <remarks>Used in the Web Interface. Java's <c>list()</c> is <see cref="Query.List{T}"/>; the <c>varargs</c>
    /// <c>setParameters(ArrayList)</c> is the <see cref="Query.SetParameters"/> array. Java string concatenation of a
    /// NULL <c>Combination</c>/<c>Description</c> renders <c>"null"</c>; the port renders an empty string.</remarks>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        var list = new List<object?>();
        if (!mandatory)
        {
            list.Add(new KeyNamePair(-1, ""));
        }

        //
        var parameters = new List<object?> { Env.GetAD_Client_ID(m_ctx) };
        var whereClause = "AD_Client_ID=?";

        var accounts = new Query(Env.GetCtx(), I_C_ValidCombination.Table_Name, whereClause, null)
            .SetParameters(parameters.ToArray())
            .SetOrderBy(I_C_ValidCombination.COLUMNNAME_Combination)
            .SetOnlyActiveRecords(onlyActive)
            .List<MAccount>();

        foreach (var account in accounts)
        {
            list.Add(new KeyNamePair(account.C_ValidCombination_ID,
                account.Combination + " - " +
                account.Description));
        }

        // Sort & return
        return list;
    } // getData
} // MAccountLookup

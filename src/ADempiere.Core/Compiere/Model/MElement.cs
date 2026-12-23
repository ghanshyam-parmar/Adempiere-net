using Adempiere.Core.Domains.Models;
using Compiere.Util;

using CLogger = Compiere.Util.CLogger;

namespace Compiere.Model;

/// <summary>
/// Accounting element (account, user-defined element).
/// Port of <c>org.compiere.model.MElement</c>.
/// </summary>
/// <remarks>
/// The element-type and tree-type constants are declared here because the generator does not emit reference-list
/// constants; the values match Java's <c>X_C_Element.ELEMENTTYPE_*</c> and <c>X_AD_Tree.TREETYPE_*</c>.
/// </remarks>
public class MElement : X_C_Element
{
    /// <summary>Account element type.</summary>
    public const string ELEMENTTYPE_Account = "A";

    /// <summary>User-defined element type.</summary>
    public const string ELEMENTTYPE_UserDefined = "U";

    /// <summary>Element-value tree type.</summary>
    public const string TREETYPE_ElementValue = "EV";

    /// <summary>User tree type 1.</summary>
    public const string TREETYPE_User1 = "U1";

    /// <summary>User tree type 2.</summary>
    public const string TREETYPE_User2 = "U2";

    /// <summary>User tree type 3.</summary>
    public const string TREETYPE_User3 = "U3";

    /// <summary>User tree type 4.</summary>
    public const string TREETYPE_User4 = "U4";

    private static readonly CCache<int, MElement> s_cache = new("C_Element", 10);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MElement));

    private X_AD_Tree? m_tree;

    /// <summary>Loads an element by ID.</summary>
    public MElement(IDictionary<string, object?> ctx, int cElementId, string? trxName = null)
        : base(ctx, cElementId, trxName)
    {
        if (cElementId == 0)
        {
            IsBalancing = "N";
            IsNaturalAccount = "N";
        }
    }

    /// <summary>Creates an element from the current reader row.</summary>
    public MElement(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an element for a client.</summary>
    public MElement(MClient client, string? name, string? elementType, int adTreeId)
        : this(client.GetCtx(), 0, client.Get_TrxName())
    {
        SetClientOrg(client);
        Name = name;
        Set_ValueNoCheck("ElementType", elementType);
        Set_ValueNoCheck("AD_Tree_ID", adTreeId);
        IsNaturalAccount = elementType == ELEMENTTYPE_Account ? "Y" : "N";
    }

    /// <summary>The tree of this element.</summary>
    public X_AD_Tree? GetTree()
    {
        if (m_tree is null)
        {
            m_tree = new X_AD_Tree(GetCtx(), Get_ValueAsInt(GetColumnIndex("AD_Tree_ID")), Get_TrxName());
        }

        return m_tree;
    }

    /// <summary>Returns the cached element.</summary>
    public static MElement Get(IDictionary<string, object?> ctx, int cElementId, string? trxName)
    {
        var retValue = s_cache.Get(cElementId) ?? new MElement(ctx, cElementId, trxName);
        s_cache.Put(cElementId, retValue);
        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        var elementType = ElementType;
        // Natural account.
        if (elementType == ELEMENTTYPE_UserDefined && IsNaturalAccount == "Y")
        {
            IsNaturalAccount = "N";
        }

        // Tree validation.
        var tree = GetTree();
        if (tree is null)
        {
            return false;
        }

        var treeType = tree.TreeType;
        if (elementType == ELEMENTTYPE_UserDefined)
        {
            if (treeType is TREETYPE_User1 or TREETYPE_User2 or TREETYPE_User3 or TREETYPE_User4)
            {
                // Valid.
            }
            else
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@TreeType@ <> @ElementType@ (U)"), false);
                return false;
            }
        }
        else if (treeType != TREETYPE_ElementValue)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@TreeType@ <> @ElementType@ (A)"), false);
            return false;
        }

        return true;
    }
}

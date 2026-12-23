using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Accounts from one Acct Schema to another.
/// Port of <c>org.compiere.process.AcctSchemaCopyAcct</c> (242 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port: the same source-schema parameter and target-schema record id, the same <c>prepare()</c>,
/// the same checks and the same
/// <c>copyGL</c>/<c>copyDefault</c>/<c>createAccount</c> helpers, in the same order.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/>; <c>Integer.valueOf(…)</c> → the
/// <see cref="int"/>? parameter of the ported <c>setValue</c>.</item>
/// <item><c>MAcctSchema.get/setC_AcctSchema_ID</c> → <see cref="MAcctSchema.Get(IDictionary{string,object?}, int, string?)"/>
/// and the generated <c>C_AcctSchema_ID</c>/<c>AD_Client_ID</c> properties.</item>
/// <item><c>MAcctSchemaGL.get(ctx,id)</c>/<c>MAcctSchemaDefault.get(ctx,id)</c> →
/// <see cref="MAcctSchemaGL.Get(IDictionary{string,object?}, int)"/> /
/// <see cref="MAcctSchemaDefault.Get(IDictionary{string,object?}, int)"/>, which return <see langword="null"/> when the
/// row does not exist (the Java methods do too); <c>getAcctInfo()</c> → <see cref="MAcctSchemaGL.GetAcctInfo"/> /
/// <see cref="MAcctSchemaDefault.GetAcctInfo"/>; <c>setValue(columnName, Integer)</c> →
/// <see cref="MAcctSchemaGL.SetValue(string, int?)"/> / <see cref="MAcctSchemaDefault.SetValue(string, int?)"/>.</item>
/// <item><c>target.setC_AcctSchema_ID(…)</c>: the generated C# key column is getter-only, so the same write is made with
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on the target instance itself (the Java generated setter uses
/// <c>set_ValueNoCheck</c>; <see cref="PO.Set_ValueNoCheck"/> is <c>protected</c> in the ported <see cref="PO"/>).</item>
/// <item><c>MAccount.getValidCombination(…)</c> → <see cref="MAccount.GetValidCombination"/>;
/// <c>MAccount.get(ctx, 21 dimensions, trxName)</c> → the ported 21-dimension
/// <see cref="MAccount.Get(IDictionary{string,object?}, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, string?)"/>
/// overload. <c>get_ID()</c> → <see cref="PO.GetID"/>.</item>
/// <item><c>log.info/log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Info(string)"/> /
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>; <c>AdempiereSystemError</c> →
/// <see cref="AdempiereSystemError"/>, <c>AdempiereUserError</c> → <see cref="AdempiereUserError"/> (both ported).</item>
/// </list>
/// <para>Substitutions: <c>createAccount</c> returns <c>MAccount?</c> because the ported
/// <see cref="MAccount.Get(IDictionary{string,object?}, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, int, string?)"/>
/// returns <see langword="null"/> when the new combination cannot be saved (Java's <c>MAccount.get</c> does the same,
/// and both callers then fail on the dereference); the null-forgiving operator keeps that failure point.</para>
/// <para>Preserved Java quirks: <c>copyDefault</c> sets <c>C_AcctSchema_ID</c> twice, and the <c>UserList4</c> element
/// type fills <c>User3_ID</c> from <c>getUser4_ID()</c> (not <c>User4_ID</c>), exactly as in Java.</para>
/// </remarks>
public class AcctSchemaCopyAcct : SvrProcess
{
    /// <summary>Source Acct Schema.</summary>
    private int p_SourceAcctSchema_ID = 0;

    /// <summary>Target Acct Schema.</summary>
    private int p_TargetAcctSchema_ID = 0;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("C_AcctSchema_ID".Equals(name))
            {
                p_SourceAcctSchema_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
        p_TargetAcctSchema_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info message.</returns>
    protected override string? DoIt()
    {
        log.Info("SourceAcctSchema_ID=" + p_SourceAcctSchema_ID
                 + ", TargetAcctSchema_ID=" + p_TargetAcctSchema_ID);

        if (p_SourceAcctSchema_ID == 0 || p_TargetAcctSchema_ID == 0)
        {
            throw new AdempiereSystemError("ID=0");
        }

        if (p_SourceAcctSchema_ID == p_TargetAcctSchema_ID)
        {
            throw new AdempiereUserError("Must be different");
        }

        var source = MAcctSchema.Get(GetCtx(), p_SourceAcctSchema_ID, null);
        if (source.GetID() == 0)
        {
            throw new AdempiereSystemError("NotFound Source C_AcctSchema_ID=" + p_SourceAcctSchema_ID);
        }
        var target = new MAcctSchema(GetCtx(), p_TargetAcctSchema_ID, Get_TrxName());
        if (target.GetID() == 0)
        {
            throw new AdempiereSystemError("NotFound Target C_AcctSchema_ID=" + p_TargetAcctSchema_ID);
        }
        //
        var targetElements = target.GetAcctSchemaElements();
        if (targetElements.Length == 0)
        {
            throw new AdempiereUserError("NotFound Target C_AcctSchema_Element");
        }

        //	Accounting Element must be the same
        var sourceAcctElement = source.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account);
        if (sourceAcctElement is null)
        {
            throw new AdempiereUserError("NotFound Source AC C_AcctSchema_Element");
        }
        var targetAcctElement = target.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account);
        if (targetAcctElement is null)
        {
            throw new AdempiereUserError("NotFound Target AC C_AcctSchema_Element");
        }
        if (sourceAcctElement.C_Element_ID != targetAcctElement.C_Element_ID)
        {
            throw new AdempiereUserError("@C_Element_ID@ different");
        }

        if (MAcctSchemaGL.Get(GetCtx(), p_TargetAcctSchema_ID) is null)
        {
            CopyGL(target);
        }
        if (MAcctSchemaDefault.Get(GetCtx(), p_TargetAcctSchema_ID) is null)
        {
            CopyDefault(target);
        }

        return "@OK@";
    }   //	doIt

    /// <summary>
    /// Copy GL.
    /// </summary>
    /// <param name="targetAS">Target acct schema.</param>
    private void CopyGL(MAcctSchema targetAS)
    {
        var source = MAcctSchemaGL.Get(GetCtx(), p_SourceAcctSchema_ID)!;
        var target = new MAcctSchemaGL(GetCtx(), 0, Get_TrxName());
        target.Set_ValueOfColumn("C_AcctSchema_ID", p_TargetAcctSchema_ID);
        var list = source.GetAcctInfo();
        for (var i = 0; i < list.Count; i++)
        {
            var keyNamePair = list[i];
            var sourceValidCombinationId = keyNamePair.Key;
            var columnName = keyNamePair.Name;
            var sourceAccount = MAccount.GetValidCombination(GetCtx(), sourceValidCombinationId, Get_TrxName());
            var targetAccount = CreateAccount(targetAS, sourceAccount);
            target.SetValue(columnName, targetAccount!.C_ValidCombination_ID);
        }
        if (!target.Save())
        {
            throw new AdempiereSystemError("Could not Save GL");
        }
    }   //	copyGL

    /// <summary>
    /// Copy Default.
    /// </summary>
    /// <param name="acctSchema">Target acct schema.</param>
    private void CopyDefault(MAcctSchema acctSchema)
    {
        var source = MAcctSchemaDefault.Get(GetCtx(), p_SourceAcctSchema_ID)!;
        var target = new MAcctSchemaDefault(GetCtx(), 0, Get_TrxName());
        target.Set_ValueOfColumn("C_AcctSchema_ID", p_TargetAcctSchema_ID);
        target.Set_ValueOfColumn("C_AcctSchema_ID", p_TargetAcctSchema_ID);
        var list = source.GetAcctInfo();
        for (var i = 0; i < list.Count; i++)
        {
            var pp = list[i];
            var sourceValidCombinationId = pp.Key;
            var columnName = pp.Name;
            var sourceAccount = MAccount.GetValidCombination(GetCtx(), sourceValidCombinationId, Get_TrxName());
            var targetAccount = CreateAccount(acctSchema, sourceAccount);
            target.SetValue(columnName, targetAccount!.C_ValidCombination_ID);
        }
        if (!target.Save())
        {
            throw new AdempiereSystemError("Could not Save Default");
        }
    }   //	copyDefault

    /// <summary>
    /// Create the target account combination for the source account.
    /// </summary>
    /// <param name="targetAS">Target acct schema.</param>
    /// <param name="sourceAcct">Source account.</param>
    /// <returns>The target account, or <see langword="null"/> when it cannot be saved.</returns>
    private MAccount? CreateAccount(MAcctSchema targetAS, MAccount sourceAcct)
    {
        var AD_Client_ID = targetAS.AD_Client_ID;
        var C_AcctSchema_ID = targetAS.C_AcctSchema_ID;
        //
        var AD_Org_ID = 0;
        var Account_ID = 0;
        var C_SubAcct_ID = 0;
        var M_Product_ID = 0;
        var C_BPartner_ID = 0;
        var AD_OrgTrx_ID = 0;
        var C_LocFrom_ID = 0;
        var C_LocTo_ID = 0;
        var C_SalesRegion_ID = 0;
        var C_Project_ID = 0;
        var C_Campaign_ID = 0;
        var C_Activity_ID = 0;
        var User1_ID = 0;
        var User2_ID = 0;
        var User3_ID = 0;
        var User4_ID = 0;
        var UserElement1_ID = 0;
        var UserElement2_ID = 0;
        //
        //  Active Elements
        var elements = targetAS.GetAcctSchemaElements();
        for (var i = 0; i < elements.Length; i++)
        {
            var ase = elements[i];
            var elementType = ase.ElementType;
            //
            if (elementType == MAcctSchemaElement.ELEMENTTYPE_Organization)
            {
                AD_Org_ID = sourceAcct.AD_Org_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Account)
            {
                Account_ID = sourceAcct.Account_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_SubAccount)
            {
                C_SubAcct_ID = sourceAcct.C_SubAcct_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_BPartner)
            {
                C_BPartner_ID = sourceAcct.C_BPartner_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Product)
            {
                M_Product_ID = sourceAcct.M_Product_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Activity)
            {
                C_Activity_ID = sourceAcct.C_Activity_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_LocationFrom)
            {
                C_LocFrom_ID = sourceAcct.C_LocFrom_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_LocationTo)
            {
                C_LocTo_ID = sourceAcct.C_LocTo_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Campaign)
            {
                C_Campaign_ID = sourceAcct.C_Campaign_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_OrgTrx)
            {
                AD_OrgTrx_ID = sourceAcct.AD_OrgTrx_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_Project)
            {
                C_Project_ID = sourceAcct.C_Project_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_SalesRegion)
            {
                C_SalesRegion_ID = sourceAcct.C_SalesRegion_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList1)
            {
                User1_ID = sourceAcct.User1_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList2)
            {
                User2_ID = sourceAcct.User2_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList3)
            {
                User3_ID = sourceAcct.User3_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserList4)
            {
                //  Preserved Java quirk: the UserList4 element fills User3_ID from getUser4_ID().
                User3_ID = sourceAcct.User4_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserElement1)
            {
                UserElement1_ID = sourceAcct.UserElement1_ID;
            }
            else if (elementType == MAcctSchemaElement.ELEMENTTYPE_UserElement2)
            {
                UserElement2_ID = sourceAcct.UserElement2_ID;
            }
            //	No UserElement
        }
        //
        return MAccount.Get(GetCtx(), AD_Client_ID, AD_Org_ID,
            C_AcctSchema_ID, Account_ID, C_SubAcct_ID,
            M_Product_ID, C_BPartner_ID, AD_OrgTrx_ID,
            C_LocFrom_ID, C_LocTo_ID, C_SalesRegion_ID,
            C_Project_ID, C_Campaign_ID, C_Activity_ID,
            User1_ID, User2_ID, User3_ID, User4_ID, UserElement1_ID, UserElement2_ID, null);
    }   //	createAccount
}   //	AcctSchemaCopyAcct

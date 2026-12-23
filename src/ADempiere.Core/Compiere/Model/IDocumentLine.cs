namespace Compiere.Model;

/// <summary>Document line abstraction used by the cost/engine layer.</summary>
/// <remarks>Port of <c>org.compiere.model.IDocumentLine</c>.</remarks>
public interface IDocumentLine
{
    /// <summary>The context.</summary>
    IDictionary<string, object?> GetCtx();

    /// <summary>The transaction name.</summary>
    string? Get_TrxName();

    /// <summary>The table name.</summary>
    string? Get_TableName();

    /// <summary>The record id.</summary>
    int GetID();

    /// <summary>The client id.</summary>
    int AD_Client_ID { get; }

    /// <summary>The organization id.</summary>
    int AD_Org_ID { get; }

    /// <summary>The product id.</summary>
    int M_Product_ID { get; }

    /// <summary>The document type id.</summary>
    int C_DocType_ID { get; }

    /// <summary>The description.</summary>
    string? GetDescription();

    /// <summary>The locator id.</summary>
    int M_Locator_ID { get; set; }

    /// <summary>The target locator id.</summary>
    int M_LocatorTo_ID { get; }

    /// <summary>The attribute-set instance id.</summary>
    int M_AttributeSetInstance_ID { get; set; }

    /// <summary>The target attribute-set instance id.</summary>
    int M_AttributeSetInstanceTo_ID { get; }

    /// <summary>The accounting date.</summary>
    DateTime? GetDateAcct();

    /// <summary>The movement quantity.</summary>
    decimal? GetMovementQty();

    /// <summary>Whether this is a sales transaction.</summary>
    bool IsSOTrx();

    /// <summary>The reversed line id.</summary>
    int GetReversalLine_ID();

    /// <summary>The currency id.</summary>
    int C_Currency_ID { get; }

    /// <summary>The conversion type id.</summary>
    int C_ConversionType_ID { get; }

    /// <summary>The actual price.</summary>
    decimal? GetPriceActual();

    /// <summary>The actual price in the document currency.</summary>
    decimal? GetPriceActualCurrency();

    /// <summary>The reversed document line, or <see langword="null"/>.</summary>
    IDocumentLine? GetReversalDocumentLine();

    /// <summary>Whether this line is a reversal parent.</summary>
    bool IsReversalParent();
}

namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>
/// The 40 triggers of sql/20_triggers_integrity.sql (31) and sql/21_triggers_lifecycle.sql (9),
/// one per table. EF must not use the OUTPUT clause on these tables (plan D.3 item 11).
/// Read from the CREATE OR ALTER TRIGGER ... ON dbo.&lt;Table&gt; lines.
/// Integration test DB-10 compares this list with sys.triggers.
/// </summary>
public static class TriggerCatalog
{
    private static readonly TriggerEntry[] AllEntries =
    {
        new("AuditLog", "TR_AuditLog_AppendOnly"),
        new("Cart", "TR_Cart_Guard"),
        new("Category", "TR_Category_NoCycle"),
        new("CheckoutOffer", "TR_CheckoutOffer_Guard"),
        new("CheckoutSession", "TR_CheckoutSession_Guard"),
        new("CommissionRule", "TR_CommissionRule_Guard"),
        new("Coupon", "TR_Coupon_Guard"),
        new("CouponRedemption", "TR_CouponRedemption_Guard"),
        new("DeliveryAttempt", "TR_DeliveryAttempt_Guard"),
        new("FinancialAdjustmentRequest", "TR_FinancialAdjustmentRequest_Guard"),
        new("FinancialHold", "TR_FinancialHold_Guard"),
        new("InspectionCorrection", "TR_InspectionCorrection_Guard"),
        new("InspectionRecord", "TR_InspectionRecord_Guard"),
        new("Inventory", "TR_Inventory_Guard"),
        new("InventoryMovement", "TR_InventoryMovement_Guard"),
        new("Order", "TR_Order_Guard"),
        new("OrderLine", "TR_OrderLine_Guard"),
        new("OrderLineCancellation", "TR_OrderLineCancellation_Guard"),
        new("OutboxMessage", "TR_OutboxMessage_Guard"),
        new("PaymentAttempt", "TR_PaymentAttempt_Guard"),
        new("PaymentEvent", "TR_PaymentEvent_Guard"),
        new("PlatformPolicy", "TR_PlatformPolicy_Guard"),
        new("Product", "TR_Product_Guard"),
        new("Refund", "TR_Refund_Guard"),
        new("RefundAttempt", "TR_RefundAttempt_Guard"),
        new("ReturnLine", "TR_ReturnLine_Guard"),
        new("ReturnRequest", "TR_ReturnRequest_Guard"),
        new("Seller", "TR_Seller_Guard"),
        new("SellerLedgerEntry", "TR_SellerLedgerEntry_Guard"),
        new("SellerListing", "TR_SellerListing_Guard"),
        new("SellerOrder", "TR_SellerOrder_Guard"),
        new("SellerOrderStatusHistory", "TR_SellerOrderStatusHistory_Guard"),
        new("Settlement", "TR_Settlement_Guard"),
        new("SettlementLine", "TR_SettlementLine_Guard"),
        new("Shipment", "TR_Shipment_Guard"),
        new("ShipmentItem", "TR_ShipmentItem_Guard"),
        new("ShippingAddressSnapshot", "TR_ShippingAddressSnapshot_Immutable"),
        new("ShippingRate", "TR_ShippingRate_Guard"),
        new("StockReservation", "TR_StockReservation_Guard"),
        new("StockReservationItem", "TR_StockReservationItem_Guard"),
    };

    private static readonly Dictionary<string, IReadOnlyList<string>> ByTable = AllEntries.GroupBy(e => e.Table, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(e => e.Trigger)], StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<TriggerEntry> Entries => AllEntries;

    public static bool ContainsTable(string table) => ByTable.ContainsKey(table);

    /// <summary>Trigger names on a table (empty when none).</summary>
    public static IReadOnlyList<string> For(string table) =>
        ByTable.TryGetValue(table, out var triggers) ? triggers : Array.Empty<string>();
}

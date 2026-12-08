using System;
using System.Collections.Generic;
using System.Text;
using Azure.Core.Pipeline;
using Microsoft.Data.SqlClient;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Names of the SQL table types used as table-valued parameters (plan D.7).
/// Column order and types are listed by each module plan after reading sql/10_types_functions.sql.
/// </summary>
public static class SqlTypeNames
{
    public const string StockItemList = "dbo.StockItemList";
    public const string AllocationInput = "dbo.AllocationInput";
    public const string PlaceOrderSellerList = "dbo.PlaceOrderSellerList";
    public const string PlaceOrderLineList = "dbo.PlaceOrderLineList";
    public const string ReturnToSellerIdList = "dbo.ReturnToSellerIdList";
    public const string ReturnLineInputList = "dbo.ReturnLineInputList";
    public const string GuidList = "dbo.GuidList";
}


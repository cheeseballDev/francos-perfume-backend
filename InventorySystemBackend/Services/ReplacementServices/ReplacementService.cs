using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.DTOs.ReplacementDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.ReplacementServices
{
    public class ReplacementService
    {
        public static readonly string[] Reasons = { "CHANGE OF MIND", "HIDDEN DEFECT" };
        public static readonly string[] ReturnedItemActions = { "RETURN TO STOCK", "DISCARD" };
        public static readonly string[] PaymentMethods = { "CASH", "GCASH" };

        private readonly DatabaseContext dbContext;
        private readonly POSInventoryService inventoryService;
        private readonly NotificationService notificationService;

        public ReplacementService(DatabaseContext dbContext, POSInventoryService inventoryService, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.inventoryService = inventoryService;
            this.notificationService = notificationService;
        }

        private static bool CanUse(ClaimsGetter claims)
        {
            var role = claims.Role?.ToUpper();
            return role == "OWNER" || role == "MANAGER";
        }

        private static bool IsOwner(ClaimsGetter claims) => string.Equals(claims.Role, "OWNER", StringComparison.OrdinalIgnoreCase);

        private static int UserBranchId(ClaimsGetter claims) =>
            !IsOwner(claims) && int.TryParse(claims.BranchId, out var id) ? id : 0;

        private static int Tier(string? productType) =>
            productType != null && productType.ToUpper().Contains("PREMIUM") ? 2 : 1;

        private static string TierName(string? productType) => Tier(productType) == 2 ? "Premium" : "Classic";

        private static bool IsSameDay(DateTime saleUtc) => FilipinoTime.ToPh(saleUtc).Date == FilipinoTime.NowPh.Date;

        private static string Label(string value) =>
            string.Join(" ", value.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpper(w[0]) + w[1..]));

        public async Task<ServiceResult> LookupSale(string salesOrderKey, ClaimsGetter claims)
        {
            if (!CanUse(claims))
                return ServiceResult.Fail("Only the Owner or a Manager can process replacements.");

            var key = (salesOrderKey ?? string.Empty).Trim().ToUpper();
            if (key == string.Empty)
                return ServiceResult.Fail("Enter a Sales Order ID.");

            var hasNumber = int.TryParse(key, out var number);

            var sale = await dbContext.SalesOrders
                .Include(s => s.Items).ThenInclude(i => i.Products)
                .Include(s => s.Branch)
                .Include(s => s.Employee)
                .FirstOrDefaultAsync(s =>
                    (s.SalesOrderDisplayId != null && s.SalesOrderDisplayId.ToUpper() == key) ||
                    (hasNumber && s.SalesOrderId == number));

            if (sale == null)
                return ServiceResult.Fail($"Sales order {salesOrderKey} was not found.");

            var userBranchId = UserBranchId(claims);
            if (!IsOwner(claims) && sale.BranchId != userBranchId)
                return ServiceResult.Fail("This sale belongs to another branch.");

            var detailIds = sale.Items.Select(i => i.SalesOrderDetailId).ToList();
            var replaced = await dbContext.ProductReplacements
                .Where(r => detailIds.Contains(r.SalesOrderDetailId))
                .GroupBy(r => r.SalesOrderDetailId)
                .Select(g => new { DetailId = g.Key, Qty = g.Sum(r => r.Quantity) })
                .ToDictionaryAsync(x => x.DetailId, x => x.Qty);

            var items = sale.Items.Select(i =>
            {
                replaced.TryGetValue(i.SalesOrderDetailId, out var replacedQty);
                return new
                {
                    i.SalesOrderDetailId,
                    i.ProductId,
                    ProductName = i.Products?.ProductName ?? "Unknown",
                    ProductType = i.Products?.ProductType ?? string.Empty,
                    Tier = TierName(i.Products?.ProductType),
                    i.Quantity,
                    ReplacedQuantity = replacedQty,
                    ReplaceableQuantity = Math.Max(0, i.Quantity - replacedQty),
                    i.UnitPrice
                };
            }).ToList();

            string? notEligibleReason = null;
            if (sale.ReplacementsSalesOrderId != null)
                notEligibleReason = "This sale is an upgrade payment from an earlier replacement and can't be replaced again.";
            else if (!IsSameDay(sale.SalesTimestamp))
                notEligibleReason = $"Replacements are only accepted on the day of purchase. This sale was made on {FilipinoTime.ToPh(sale.SalesTimestamp):MMMM d, yyyy}.";
            else if (items.All(i => i.ReplaceableQuantity == 0))
                notEligibleReason = "Every item on this sale has already been replaced.";

            return ServiceResult.Ok(new
            {
                sale.SalesOrderId,
                SalesOrderDisplayId = sale.SalesOrderDisplayId ?? string.Empty,
                sale.BranchId,
                BranchLocation = sale.Branch?.BranchLocation ?? string.Empty,
                TransactionDate = sale.SalesTimestamp,
                ProcessedBy = sale.Employee == null ? string.Empty : $"{sale.Employee.FirstName} {sale.Employee.LastName}",
                sale.TotalAmount,
                IsEligible = notEligibleReason == null,
                NotEligibleReason = notEligibleReason,
                Items = items
            });
        }

        public async Task<ServiceResult> GetReplacementProducts(int branchId, ClaimsGetter claims)
        {
            if (!CanUse(claims))
                return ServiceResult.Fail("Only the Owner or a Manager can process replacements.");

            var userBranchId = UserBranchId(claims);
            if (!IsOwner(claims) && branchId != userBranchId)
                return ServiceResult.Fail("You can only replace items for your own branch.");

            var stock = await dbContext.InventoryBatchItems
                .Where(b => b.InventoryBatch != null && b.InventoryBatch.BranchId == branchId && b.Quantity > 0)
                .GroupBy(b => b.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(b => b.Quantity) })
                .ToDictionaryAsync(x => x.ProductId, x => x.Qty);

            var productIds = stock.Keys.ToList();
            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.ProductId) && p.ProductStatus != "ARCHIVED")
                .OrderBy(p => p.ProductName)
                .ToListAsync();

            return ServiceResult.Ok(products.Select(p => new
            {
                p.ProductId,
                p.ProductName,
                p.ProductType,
                Tier = TierName(p.ProductType),
                p.ProductPrice,
                AvailableQty = stock[p.ProductId]
            }));
        }

        public async Task<ServiceResult> ProcessReplacement(CreateReplacementDTO dto, ClaimsGetter claims)
        {
            if (!CanUse(claims))
                return ServiceResult.Fail("Only the Owner or a Manager can process replacements.");

            var reason = (dto.Reason ?? string.Empty).Trim().ToUpper();
            var action = (dto.ReturnedItemAction ?? string.Empty).Trim().ToUpper();
            if (!Reasons.Contains(reason))
                return ServiceResult.Fail("Choose a reason: Change of mind or Hidden defect.");
            if (!ReturnedItemActions.Contains(action))
                return ServiceResult.Fail("Choose what happens to the returned perfume: Return to stock or Discard.");
            if (!dto.Inspected)
                return ServiceResult.Fail("Confirm that the returned perfume was inspected (defects, cracks, missing liquid).");
            if (dto.Quantity < 1)
                return ServiceResult.Fail("Quantity must be at least 1.");

            var userBranchId = UserBranchId(claims);
            int.TryParse(claims.EmployeeId, out var userId);

            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var detail = await dbContext.SalesOrderDetails
                    .Include(d => d.Products)
                    .Include(d => d.Sales).ThenInclude(s => s!.Branch)
                    .FirstOrDefaultAsync(d => d.SalesOrderDetailId == dto.SalesOrderDetailId);

                if (detail == null || detail.Sales == null)
                    return ServiceResult.Fail("The sold item was not found.");

                var sale = detail.Sales;

                if (!IsOwner(claims) && sale.BranchId != userBranchId)
                    return ServiceResult.Fail("This sale belongs to another branch.");
                if (sale.ReplacementsSalesOrderId != null)
                    return ServiceResult.Fail("This sale is an upgrade payment from an earlier replacement and can't be replaced again.");
                if (!IsSameDay(sale.SalesTimestamp))
                    return ServiceResult.Fail("Replacements are only accepted on the day of purchase.");

                var alreadyReplaced = await dbContext.ProductReplacements
                    .Where(r => r.SalesOrderDetailId == detail.SalesOrderDetailId)
                    .SumAsync(r => (int?)r.Quantity) ?? 0;
                var replaceable = detail.Quantity - alreadyReplaced;
                if (replaceable <= 0)
                    return ServiceResult.Fail("This item has already been replaced.");
                if (dto.Quantity > replaceable)
                    return ServiceResult.Fail($"Only {replaceable} of this item can still be replaced.");

                var newProduct = await dbContext.Products.FirstOrDefaultAsync(p => p.ProductId == dto.ReplacementProductId);
                if (newProduct == null)
                    return ServiceResult.Fail("The replacement perfume was not found.");
                if (string.Equals(newProduct.ProductStatus, "ARCHIVED", StringComparison.OrdinalIgnoreCase))
                    return ServiceResult.Fail($"{newProduct.ProductName} is archived.");

                var oldProduct = detail.Products;
                if (Tier(newProduct.ProductType) < Tier(oldProduct?.ProductType))
                    return ServiceResult.Fail("A Premium perfume can't be exchanged for a Classic one. Downgrades aren't allowed under the no-refund policy.");

                var unitDifference = newProduct.ProductPrice - detail.UnitPrice;
                var difference = unitDifference > 0 ? Math.Round(unitDifference * dto.Quantity, 2) : 0m;

                string? paymentMethod = null;
                if (difference > 0)
                {
                    paymentMethod = (dto.PaymentMethod ?? string.Empty).Trim().ToUpper();
                    if (!PaymentMethods.Contains(paymentMethod))
                        return ServiceResult.Fail($"The customer must pay ₱{difference:N2} for the upgrade. Choose Cash or GCash.");
                    if (paymentMethod == "CASH" && dto.AmountPaid < difference)
                        return ServiceResult.Fail($"Amount received is less than ₱{difference:N2}.");
                    if (paymentMethod == "GCASH" && string.IsNullOrWhiteSpace(dto.ReferenceNumber))
                        return ServiceResult.Fail("Enter the GCash reference number.");
                }

                var (_, _, stockError) = await inventoryService.ProcessItems(
                    new List<SalesOrderItemDTO> { new SalesOrderItemDTO { ProductId = newProduct.ProductId, Quantity = dto.Quantity } },
                    sale.BranchId,
                    0);
                if (stockError != null)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult.Fail($"{newProduct.ProductName}: {stockError}");
                }

                if (action == "RETURN TO STOCK")
                {
                    var hasInventory = await dbContext.Inventories.AnyAsync(i => i.ProductId == detail.ProductId && i.BranchId == sale.BranchId);
                    if (!hasInventory)
                        dbContext.Inventories.Add(new Inventory { ProductId = detail.ProductId, BranchId = sale.BranchId });

                    var batch = new InventoryBatch
                    {
                        BranchId = sale.BranchId,
                        DeliveryId = null,
                        CreatedAt = DateTime.UtcNow,
                        ExpiryDate = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh.AddMonths(1))
                    };
                    dbContext.InventoryBatch.Add(batch);
                    await dbContext.SaveChangesAsync();

                    dbContext.InventoryBatchItems.Add(new InventoryBatchItems
                    {
                        BatchId = batch.BatchId,
                        ProductId = detail.ProductId,
                        Quantity = dto.Quantity,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                SalesOrder? upgradeSale = null;
                Payment? payment = null;
                if (difference > 0)
                {
                    upgradeSale = new SalesOrder
                    {
                        EmployeeId = userId,
                        BranchId = sale.BranchId,
                        SalesTimestamp = DateTime.UtcNow,
                        TotalAmount = difference,
                        ReplacementsSalesOrderId = sale.SalesOrderId
                    };
                    dbContext.SalesOrders.Add(upgradeSale);
                    await dbContext.SaveChangesAsync();

                    dbContext.SalesOrderDetails.Add(new SalesOrderDetail
                    {
                        SalesOrderId = upgradeSale.SalesOrderId,
                        ProductId = newProduct.ProductId,
                        Quantity = dto.Quantity,
                        UnitPrice = Math.Round(unitDifference, 2)
                    });

                    var amountPaid = paymentMethod == "GCASH" ? difference : dto.AmountPaid;
                    payment = new Payment
                    {
                        SalesOrderId = upgradeSale.SalesOrderId,
                        PaymentMethod = paymentMethod!,
                        ReferenceNumber = paymentMethod == "GCASH" ? dto.ReferenceNumber!.Trim() : null,
                        AmountPaid = amountPaid,
                        ChangeAmount = amountPaid - difference,
                        PaymentDate = DateTime.UtcNow
                    };
                    dbContext.Payments.Add(payment);
                }

                var replacement = new ProductReplacement
                {
                    SalesOrderId = sale.SalesOrderId,
                    SalesOrderDetailId = detail.SalesOrderDetailId,
                    BranchId = sale.BranchId,
                    OriginalProductId = detail.ProductId,
                    ReplacementProductId = newProduct.ProductId,
                    Quantity = dto.Quantity,
                    OriginalUnitPrice = detail.UnitPrice,
                    ReplacementUnitPrice = newProduct.ProductPrice,
                    PriceDifference = difference,
                    UpgradeSalesOrderId = upgradeSale?.SalesOrderId,
                    Reason = reason,
                    ReturnedItemAction = action,
                    Remarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim(),
                    ProcessedBy = userId,
                    ReplacedAt = DateTime.UtcNow
                };
                dbContext.ProductReplacements.Add(replacement);
                await dbContext.SaveChangesAsync();

                var oldName = oldProduct?.ProductName ?? "Unknown";
                var upgradeText = upgradeSale != null
                    ? $" Upgrade payment ₱{difference:N2} ({paymentMethod}) recorded as {upgradeSale.SalesOrderDisplayId}."
                    : string.Empty;
                var summary = $"{sale.SalesOrderDisplayId}: {oldName} ×{dto.Quantity} replaced with {newProduct.ProductName} ({Label(reason)}, {Label(action).ToLower()}).{upgradeText}";

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Processed replacement {replacement.ReplacementDisplayId} - {summary}",
                    LogModule = "REPLACEMENTS",
                    LogTimestamp = DateTime.UtcNow
                });
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                await SendReplacementNotifications(sale.BranchId, summary, replacement.ReplacementId, claims);

                ReceiptDTO? receipt = null;
                if (upgradeSale != null && payment != null)
                {
                    var vatableSales = Math.Round(difference / 1.12m, 2);
                    receipt = new ReceiptDTO
                    {
                        ReceiptNumber = upgradeSale.SalesOrderDisplayId ?? string.Empty,
                        TransactionDate = upgradeSale.SalesTimestamp,
                        Items = new List<ReceiptItemDTO>
                        {
                            new ReceiptItemDTO
                            {
                                ProductName = $"{newProduct.ProductName} (upgrade from {oldName})",
                                Quantity = dto.Quantity,
                                UnitPrice = Math.Round(unitDifference, 2),
                                TotalPrice = difference
                            }
                        },
                        Subtotal = difference,
                        DiscountAmount = 0,
                        Total = difference,
                        PaymentMethod = payment.PaymentMethod,
                        AmountPaid = payment.AmountPaid,
                        Change = payment.ChangeAmount,
                        VatableSales = vatableSales,
                        VatAmount = Math.Round(difference - vatableSales, 2),
                        Branch = sale.Branch?.BranchLocation ?? string.Empty,
                        TransactionId = payment.PaymentDisplayId ?? string.Empty,
                        EmployeeId = claims.EmployeeDisplayId,
                        EmployeeName = claims.EmployeeName
                    };
                }

                return ServiceResult.Ok(new
                {
                    replacement.ReplacementId,
                    replacement.ReplacementDisplayId,
                    SalesOrderDisplayId = sale.SalesOrderDisplayId,
                    PriceDifference = difference,
                    UpgradeSalesOrderDisplayId = upgradeSale?.SalesOrderDisplayId,
                    Message = summary,
                    Receipt = receipt
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Stock changed while saving. Try again.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.Message);
            }
        }

        private async Task SendReplacementNotifications(int branchId, string summary, int replacementId, ClaimsGetter claims)
        {
            try
            {
                await notificationService.NotifyBranch(
                    branchId,
                    "Product Replaced",
                    summary,
                    "REPLACEMENT",
                    replacementId.ToString());

                if (IsOwner(claims))
                    return;

                var owner = await dbContext.EmployeeProfiles
                    .Where(e => e.EmployeeAuths != null && e.EmployeeAuths.EmployeeRole == "OWNER")
                    .Select(e => new { e.EmployeeId, e.BranchId })
                    .FirstOrDefaultAsync();

                if (owner != null && owner.BranchId != branchId)
                {
                    await notificationService.NotifyEmployee(
                        owner.EmployeeId,
                        owner.BranchId,
                        "Product Replaced",
                        summary,
                        "REPLACEMENT",
                        replacementId.ToString());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Replacement notification failed: {ex.Message}");
            }
        }

        public async Task<ServiceResult> GetReplacements(ReplacementFilterDTO filter, ClaimsGetter claims)
        {
            if (!CanUse(claims))
                return ServiceResult.Fail("Only the Owner or a Manager can view replacements.");

            var query = dbContext.ProductReplacements
                .Include(r => r.SalesOrder)
                .Include(r => r.UpgradeSalesOrder)
                .Include(r => r.Branch)
                .Include(r => r.OriginalProduct)
                .Include(r => r.ReplacementProduct)
                .Include(r => r.Employee)
                .AsQueryable();

            var userBranchId = UserBranchId(claims);
            if (!IsOwner(claims))
                query = query.Where(r => r.BranchId == userBranchId);
            else if (!string.IsNullOrWhiteSpace(filter.Branches))
                query = query.Where(r => r.Branch != null && r.Branch.BranchLocation == filter.Branches);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = $"%{filter.Search.Trim()}%";
                query = query.Where(r =>
                    EF.Functions.ILike(r.ReplacementDisplayId ?? "", s) ||
                    EF.Functions.ILike(r.SalesOrder!.SalesOrderDisplayId ?? "", s) ||
                    EF.Functions.ILike(r.UpgradeSalesOrder!.SalesOrderDisplayId ?? "", s) ||
                    EF.Functions.ILike(r.OriginalProduct!.ProductName, s) ||
                    EF.Functions.ILike(r.ReplacementProduct!.ProductName, s));
            }

            if (filter.FromDate.HasValue)
            {
                var from = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);
                query = query.Where(r => r.ReplacedAt >= from);
            }
            if (filter.ToDate.HasValue)
            {
                var to = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);
                query = query.Where(r => r.ReplacedAt <= to);
            }
            if (!string.IsNullOrWhiteSpace(filter.Reasons))
            {
                var reason = filter.Reasons.Trim().ToUpper();
                query = query.Where(r => r.Reason == reason);
            }
            if (!string.IsNullOrWhiteSpace(filter.ReturnedItemActions))
            {
                var action = filter.ReturnedItemActions.Trim().ToUpper();
                query = query.Where(r => r.ReturnedItemAction == action);
            }

            var total = await query.CountAsync();
            var pageSize = filter.PageSize <= 0 ? 10 : filter.PageSize;
            var page = filter.PageCount <= 0 ? 1 : filter.PageCount;

            var rows = await query
                .OrderByDescending(r => r.ReplacedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.ReplacementId,
                    ReplacementDisplayId = r.ReplacementDisplayId ?? "",
                    r.ReplacedAt,
                    SalesOrderId = r.SalesOrderId,
                    SalesOrderDisplayId = r.SalesOrder != null ? r.SalesOrder.SalesOrderDisplayId : "",
                    OriginalProductName = r.OriginalProduct != null ? r.OriginalProduct.ProductName : "Unknown",
                    ReplacementProductName = r.ReplacementProduct != null ? r.ReplacementProduct.ProductName : "Unknown",
                    r.Quantity,
                    r.OriginalUnitPrice,
                    r.ReplacementUnitPrice,
                    r.PriceDifference,
                    UpgradeSalesOrderDisplayId = r.UpgradeSalesOrder != null ? r.UpgradeSalesOrder.SalesOrderDisplayId : null,
                    r.Reason,
                    r.ReturnedItemAction,
                    r.Remarks,
                    BranchLocation = r.Branch != null ? r.Branch.BranchLocation : "",
                    ProcessedBy = r.Employee != null ? r.Employee.FirstName + " " + r.Employee.LastName : ""
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalReplacements = total,
                totalReplacementPages = (int)Math.Ceiling(total / (double)pageSize),
                pageCount = page,
                pageSize,
                data = rows
            });
        }

        public async Task<ServiceResult> GetFilters(ClaimsGetter claims)
        {
            if (!CanUse(claims))
                return ServiceResult.Fail("Only the Owner or a Manager can view replacements.");

            var branches = IsOwner(claims)
                ? await dbContext.Branches
                    .Where(b => !b.IsWarehouse)
                    .OrderBy(b => b.BranchLocation)
                    .Select(b => b.BranchLocation)
                    .ToListAsync()
                : new List<string>();

            return ServiceResult.Ok(new
            {
                Reasons,
                ReturnedItemActions,
                Branches = branches
            });
        }
    }
}

using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.EntityFrameworkCore;

public class POSService
{
    private readonly DatabaseContext dbContext;
    private readonly POSInventoryService inventoryService;
    private readonly DiscountApplyingService discountService;
    private readonly PaymentService paymentService;

    public POSService(DatabaseContext dbContext, POSInventoryService inventoryService, DiscountApplyingService discountService, PaymentService paymentService)
    {
        this.dbContext = dbContext;
        this.inventoryService = inventoryService;
        this.discountService = discountService;
        this.paymentService = paymentService;
    }

    public async Task<ServiceResult> CheckoutAsync(POSDTO posdto, ClaimsGetter claims)
    {
        if (posdto == null || posdto.Items == null || !posdto.Items.Any())
            return ServiceResult.Fail("No items provided");

        if(posdto.Items.Count <= 0)
            return ServiceResult.Fail("Items cannot be less than or equal to 0");

        if (posdto.PaymentMethod?.ToUpper() != "GCASH" && posdto.AmountPaid <= 0)
            return ServiceResult.Fail("Invalid payment amount");

        if (claims.Role.ToUpper() == "OWNER" || claims.Role.ToUpper() == "ADMIN")
        {
            return ServiceResult.Fail("Current role cannot use POS");
        }

        using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            int employeeId = Convert.ToInt32(claims.EmployeeId);
            int branchId = Convert.ToInt32(claims.BranchId);
            string employeeDisplayId = claims.EmployeeDisplayId;
            string branchLocation = claims.BranchLocation;
            string employeeName = claims.EmployeeName;

            var order = new SalesOrder
            {
                EmployeeId = employeeId,
                BranchId = branchId,
                SalesTimestamp = DateTime.UtcNow
            };

            dbContext.SalesOrders.Add(order);
            await dbContext.SaveChangesAsync();

            var (total, orderDetails, error) =
                await inventoryService.ProcessItems(posdto.Items, branchId, order.SalesOrderId);

            if (error != null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(error);
            }

            var (finalTotal, discountError) = await discountService.ApplyDiscount(posdto.DiscountId, total);

            if (discountError != null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(discountError);

            }

            total = finalTotal;

            if(posdto.PaymentMethod.ToUpper() == "CASH" && posdto.AmountPaid < total)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("Amount paid is less than total.");
            }

            if (posdto.PaymentMethod.ToUpper() == "GCASH")
            {
                posdto.AmountPaid = total;
            }

            order.TotalAmount = total;

            dbContext.SalesOrderDetails.AddRange(orderDetails);

            var payment = await paymentService.CreatePayment(order.SalesOrderId, posdto, total);

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            var subtotal = orderDetails.Sum(x => x.UnitPrice * x.Quantity);
            var vatableSales = Math.Round(total / 1.12m, 2);
            var vatAmount = Math.Round(total - vatableSales, 2);

            var receipt = new ReceiptDTO
            {
                ReceiptNumber = order.SalesOrderDisplayId,
                TransactionDate = order.SalesTimestamp,
                Items = orderDetails.Select(od => new ReceiptItemDTO
                {
                    ProductName = od.Products.ProductName,
                    Quantity = od.Quantity,
                    UnitPrice = od.UnitPrice,
                    TotalPrice = od.UnitPrice * od.Quantity
                }).ToList(),

                Subtotal = subtotal,
                DiscountAmount = subtotal - total,
                Total = total,
                PaymentMethod = posdto.PaymentMethod,
                AmountPaid = payment.AmountPaid,
                Change = payment.ChangeAmount,
                VatableSales = vatableSales,
                VatAmount = vatAmount,
                Branch = branchLocation,
                TransactionId = payment.PaymentDisplayId,
                EmployeeId = employeeDisplayId,
                EmployeeName = employeeName
            };

            return ServiceResult.Ok(new
            {
                order.SalesOrderDisplayId,
                payment.PaymentDisplayId,
                receipt
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail("Stock changed, try again");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail(ex.Message);
        }
    }
    public async Task<ServiceResult> ScanBarcodeAsync(BarcodeScanDTO dto, ClaimsGetter claims)
    {
        if (dto == null || string.IsNullOrEmpty(dto.Barcode))
            return ServiceResult.Fail("Barcode is required");

        int userBranchId = int.Parse(claims.BranchId);

        var product = await dbContext.Products
            .FirstOrDefaultAsync(p => p.ProductBarcode == dto.Barcode);

        if (product == null)
            return ServiceResult.Fail("Product not found with this barcode");

        var inventoryItem = await dbContext.Inventories
            .FirstOrDefaultAsync(i => i.ProductId == product.ProductId && i.BranchId == userBranchId);

        if (inventoryItem == null)
            return ServiceResult.Fail("Product not found in inventory");

        if (string.Equals(product.ProductStatus, "ARCHIVED", StringComparison.OrdinalIgnoreCase))
            return ServiceResult.Fail("Product is archived");

        var productQty = await dbContext.InventoryBatchItems
            .Where(b => b.ProductId == product.ProductId && b.InventoryBatch.BranchId == userBranchId)
            .SumAsync(b => (int?)b.Quantity) ?? 0;

        if (productQty <= 0)
            return ServiceResult.Fail("Out of stock");

        return ServiceResult.Ok(new
        {
            product.ProductId,
            product.ProductName,
            product.ProductPrice,
            product.ProductDescription,
            product.ProductImageUrl,
            ProductQty = productQty
        });
    }
}
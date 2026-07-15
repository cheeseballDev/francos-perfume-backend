using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;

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

        if (posdto.AmountPaid <= 0)
            return ServiceResult.Fail("Invalid payment amount");

        if (claims.role.ToUpper() == "OWNER" || claims.role.ToUpper() == "ADMIN")
        {
            return ServiceResult.Fail("Current role cannot use POS");
        }

        using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            int employeeId = Convert.ToInt32(claims.employeeId);
            int branchId = Convert.ToInt32(claims.branchId);
            string employeeDisplayId = claims.employeeDisplayId;
            string branchDisplayId = claims.branchDisplayId;
            string employeeName = claims.employeeName;

            var order = new SalesOrder
            {
                employee_id = employeeId,
                branch_id = branchId,
                sales_timestamp = DateTime.UtcNow
            };

            dbContext.SalesOrders.Add(order);
            await dbContext.SaveChangesAsync();

            var (total, orderDetails, error) =
                await inventoryService.ProcessItems(posdto.Items, branchId, order.sales_order_id);

            if (error != null)
                return ServiceResult.Fail(error);

            total = await discountService.ApplyDiscount(posdto.DiscountId, total);

            if (posdto.AmountPaid < total)
                return ServiceResult.Fail("Amount paid is less than total.");

            order.total_amount = total;

            dbContext.SalesOrderDetails.AddRange(orderDetails);

            var payment = await paymentService.CreatePayment(order.sales_order_id, posdto, total);

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            var subtotal = orderDetails.Sum(x => x.unit_price * x.quantity);
            var vatableSales = Math.Round(total / 1.12m, 2);
            var vatAmount = Math.Round(total - vatableSales, 2);

            var receipt = new ReceiptDTO
            {
                ReceiptNumber = order.sales_order_display_id,
                TransactionDate = order.sales_timestamp,
                Items = orderDetails.Select(od => new ReceiptItemDTO
                {
                    ProductName = od.Products.product_name,
                    Quantity = od.quantity,
                    UnitPrice = od.unit_price,
                    TotalPrice = od.unit_price * od.quantity
                }).ToList(),

                Subtotal = subtotal,
                DiscountAmount = subtotal - total,
                Total = total,
                PaymentMethod = posdto.PaymentMethod,
                AmountPaid = payment.amount_paid,
                Change = payment.change_amount,
                VatableSales = vatableSales,
                VatAmount = vatAmount,
                Branch = branchDisplayId,
                TransactionId = payment.payment_display_id,
                EmployeeId = employeeDisplayId,
                EmployeeName = employeeName
            };

            return ServiceResult.Ok(new
            {
                order.sales_order_display_id,
                payment.payment_display_id,
                receipt
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail(ex.Message);
        }
    }
}
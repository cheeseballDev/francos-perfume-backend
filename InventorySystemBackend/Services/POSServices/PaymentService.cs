using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.Services
{
    public class PaymentService
    {
        private readonly DatabaseContext dbContext;

        public PaymentService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<Payment> CreatePayment(int orderId, POSDTO dto, decimal total)
        {
            var payment = new Payment
            {
                SalesOrderId = orderId,
                PaymentMethod = dto.PaymentMethod,
                ReferenceNumber = dto.ReferenceNumber,
                AmountPaid = dto.AmountPaid,
                ChangeAmount = dto.AmountPaid - total,
                DiscountName = dto.DiscountId > 0 ? dbContext.Discounts.FirstOrDefault(d => d.DiscountId == dto.DiscountId)?.DiscountName : null,
                DiscountType = dto.DiscountId > 0 ? dbContext.Discounts.FirstOrDefault(d => d.DiscountId == dto.DiscountId)?.DiscountType : null,
                DiscountAmount = dto.DiscountId > 0 ? dbContext.Discounts.FirstOrDefault(d => d.DiscountId == dto.DiscountId)?.DiscountAmount.ToString() : null,
                DiscountPercent = dto.DiscountId > 0 ? dbContext.Discounts.FirstOrDefault(d => d.DiscountId == dto.DiscountId)?.DiscountPercent.ToString() : null,
                PaymentDate = DateTime.UtcNow
            };

            dbContext.Payments.Add(payment);
            return payment;
        }
    }
}

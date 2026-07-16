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
                AmountPaid = dto.AmountPaid,
                ChangeAmount = dto.AmountPaid - total,
                PaymentDate = DateTime.UtcNow
            };

            dbContext.Payments.Add(payment);
            return payment;
        }
    }
}

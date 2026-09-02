using InventorySystemBackend.Data;

namespace InventorySystemBackend.Services
{
    public class KPISerivces
    {
        private readonly DatabaseContext dbContext;
        public KPISerivces(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }
        /*
        public async Task<ServiceResult> GetInventoryKPI(ClaimsGetter claims)
        {
            var totalInventory = await dbContext.Inventories
            return ServiceResult.Ok(new
                { TotalProducts = totalInventory }
            );
        }
        */
    }
}

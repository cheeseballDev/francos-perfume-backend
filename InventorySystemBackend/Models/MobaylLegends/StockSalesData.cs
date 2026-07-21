using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class StockSalesData
    {
        public float Month { get; set; }
        public float DiscountPercent { get; set; }
        public float DiscountAmount { get; set; }
        public float IsHoliday { get; set; }
        [ColumnName("Label")]
        public float UnitsSold { get; set; }
    }
}

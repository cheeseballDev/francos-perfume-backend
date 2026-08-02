using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class StockForecast
    {
        [ColumnName("Score")]
        public float PredictedMonthUnitsSold { get; set; }
    }
}

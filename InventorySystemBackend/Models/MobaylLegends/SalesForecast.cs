using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class SalesForecast
    {
        [ColumnName("Score")]
        public float PredictedRevenue { get; set; }
    }
}

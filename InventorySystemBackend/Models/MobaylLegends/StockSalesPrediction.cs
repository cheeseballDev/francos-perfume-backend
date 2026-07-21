using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class StockSalesPrediction
    {
        [ColumnName("Score")]
        public float PredictedUnitsSold { get; set; }
    }
}

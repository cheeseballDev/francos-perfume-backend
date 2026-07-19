using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class SalesForecast
    {
        [VectorType]
        public float[] Forecasting { get; set; } = System.Array.Empty<float>();
    }
}

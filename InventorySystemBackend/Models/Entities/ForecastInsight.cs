using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("forecast_insights")]
    public class ForecastInsight
    {
        [Key]
        public int ForecastInsightId { get; set; }
        public int ProductId { get; set; }
        public int BranchId { get; set; }
        public int ForecastYear { get; set; }
        public int ForecastMonth { get; set; }
        public DateOnly InsightDate { get; set; }
        public required string Model { get; set; }
        public required string Payload { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

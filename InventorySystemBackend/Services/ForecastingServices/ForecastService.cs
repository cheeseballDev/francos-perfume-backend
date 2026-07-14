using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.MobaylLegends;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class ForecastService
    {
        private readonly DatabaseContext dbContext;

        public ForecastService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ForecastResultDTO> ForecastSalesAsync()
        {
            var sales = await dbContext.SalesOrders
                .OrderBy(x => x.sales_timestamp)
                .Select(x => new SalesData
                {
                    Sales = (float)x.total_amount
                })
                .ToListAsync();

            var context = new MLContext();

            var data = context.Data.LoadFromEnumerable(sales);

            var pipeline = context.Forecasting.ForecastBySsa(
                "Forecasting",
                nameof(SalesData.Sales),
                windowSize: 5,
                seriesLength: 10,
                trainSize: 100,
                horizon: 4);

            var model = pipeline.Fit(data);

            var engine = model.CreateTimeSeriesEngine<SalesData, SalesForecast>(context);

            var prediction = engine.Predict();

            return new ForecastResultDTO
            {
                Forecast = prediction.Forecasting.ToList()
            };
        }
    }
}

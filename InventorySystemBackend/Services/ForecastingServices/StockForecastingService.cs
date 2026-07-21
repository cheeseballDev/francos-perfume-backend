using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.MobaylLegends;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class StockForecastingService
    {
        private readonly DatabaseContext dbContext;

        public StockForecastingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ForecastResultDTO> ForecastStocksAsync()
        {
            var salesDetails = await dbContext.SalesOrderDetails
                .Include(sod => sod.Sales)
                    .ThenInclude(s => s.Payments)
                .ToListAsync();

            var trainingData = salesDetails
                .Select(x => {
                    var paymentDiscountPercentString = x.Sales?.Payments?.FirstOrDefault()?.DiscountPercent;
                    var paymentDiscountAmountString = x.Sales?.Payments?.FirstOrDefault()?.DiscountAmount;
                    return new StockSalesData
                    {
                        Month = x.Sales?.SalesTimestamp.Month ?? default,
                        DiscountPercent = float.TryParse(paymentDiscountPercentString, out var d) ? d : 0f,
                        DiscountAmount = float.TryParse(paymentDiscountAmountString, out var a) ? a : 0f,
                        IsHoliday = 0f,
                        UnitsSold = x.Quantity
                    };
                })
                .ToList();

            var context = new MLContext();

            var pipeline = context.Transforms.Concatenate(
                    "Features",
                    nameof(StockSalesData.Month),
                    nameof(StockSalesData.DiscountPercent),
                    nameof(StockSalesData.IsHoliday)).Append(context.Regression.Trainers.FastTree());

            var data = context.Data.LoadFromEnumerable(trainingData);

            var model = pipeline.Fit(data);

            var predictor = context.Model.CreatePredictionEngine<StockSalesData, StockSalesPrediction>(model);

            var prediction = predictor.Predict(new StockSalesData
            {
                Month = 7,
                DiscountPercent = 0.5f,
                DiscountAmount = 50,
                IsHoliday = 0
            });

            return new ForecastResultDTO
            {
                Forecast = new List<float>
                {
                    prediction.PredictedUnitsSold
                }
            };
        }
    }
}
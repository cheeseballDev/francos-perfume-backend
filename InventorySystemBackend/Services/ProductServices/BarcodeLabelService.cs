using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.Text;
using ZXing;
using ZXing.Common;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class BarcodeLabelService
    {
        private readonly DatabaseContext dbContext;

        public BarcodeLabelService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<byte[]> GenerateBarcodePdfAsync(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                throw new ArgumentException(
                    "Barcode is required.",
                    nameof(barcode));

            var productName = await dbContext.Products
                .Where(p => p.ProductBarcode == barcode)
                .Select(p => p.ProductName)
                .FirstOrDefaultAsync();

            var labels = new List<BarcodeLabel>
            {
                CreateBarcodeLabel(barcode, productName)
            };

            var document = new BarcodeDocument(labels);

            return document.GeneratePdf();
        }

        public async Task<byte[]> GenerateBarcodePdfAsync(
            List<Products> products)
        {
            if (products == null || products.Count == 0)
                throw new ArgumentException(
                    "No products were provided.",
                    nameof(products));

            var labels = new List<BarcodeLabel>();

            foreach (var product in products)
            {
                if (string.IsNullOrWhiteSpace(product.ProductBarcode))
                {
                    continue;
                }

                try
                {
                    labels.Add(CreateBarcodeLabel(product.ProductBarcode, product.ProductName));
                }
                catch (Exception)
                {
                    continue;
                }
            }

            if (labels.Count == 0)
                throw new ArgumentException(
                    "No products with valid barcodes were found.");

            var document = new BarcodeDocument(labels);

            return document.GeneratePdf();
        }

        private static BarcodeLabel CreateBarcodeLabel(string barcode, string? productName = null)
        {
            var matrix = new ZXing.OneD.Code128Writer().encode(barcode, BarcodeFormat.CODE_128, 0, 0);

            return new BarcodeLabel
            {
                Barcode = barcode,
                ProductName = productName,
                Svg = GenerateSvg(matrix)
            };
        }


        private static string GenerateSvg(BitMatrix matrix, int barHeight = 100, int quietZone = 10)
        {
            var width = matrix.Width + quietZone * 2;
            var svg = new StringBuilder();

            svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{barHeight}\" viewBox=\"0 0 {width} {barHeight}\" shape-rendering=\"crispEdges\">");
            svg.Append("<rect width=\"100%\" height=\"100%\" fill=\"white\"/>");

            var x = 0;
            while (x < matrix.Width)
            {
                if (!matrix[x, 0]) { x++; continue; }

                var start = x;
                while (x < matrix.Width && matrix[x, 0]) x++;

                svg.Append($"<rect x=\"{start + quietZone}\" y=\"0\" width=\"{x - start}\" height=\"{barHeight}\" fill=\"black\"/>");
            }

            svg.Append("</svg>");
            return svg.ToString();
        }

        private class BarcodeLabel
        {
            public string Barcode { get; set; } = string.Empty;

            public string? ProductName { get; set; }

            public string Svg { get; set; } = string.Empty;
        }

        private class BarcodeDocument : IDocument
        {
            private readonly List<BarcodeLabel> _labels;

            public BarcodeDocument(List<BarcodeLabel> labels)
            {
                _labels = labels;
            }

            public DocumentMetadata GetMetadata()
                => DocumentMetadata.Default;


            public void Compose(IDocumentContainer container)
            {
                container.Page(page =>
                {
                    page.Margin(20);

                    page.Header()
                        .Text("Barcode Labels")
                        .FontSize(18)
                        .Bold()
                        .AlignCenter();

                    page.Content()
                        .Column(column =>
                        {
                            foreach (var label in _labels)
                            {
                                column.Item()
                                    .PaddingBottom(20)
                                    .Column(labelColumn =>
                                    {
                                        if (!string.IsNullOrWhiteSpace(
                                            label.ProductName))
                                        {
                                            labelColumn.Item()
                                                .Text(label.ProductName)
                                                .FontSize(12)
                                                .Bold()
                                                .AlignCenter();
                                        }

                                        labelColumn.Item()
                                            .AlignCenter()
                                            .Width(300)
                                            .Height(100)
                                            .Svg(label.Svg);

                                        labelColumn.Item()
                                            .PaddingTop(5)
                                            .Text(label.Barcode)
                                            .FontSize(14)
                                            .AlignCenter();
                                    });
                            }
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Page ");
                            text.CurrentPageNumber();
                        });
                });
            }
        }
    }
}

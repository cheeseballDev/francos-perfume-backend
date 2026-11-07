using InventorySystemBackend.DTOs.TransactionDTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionsDocument : IDocument
    {
        private readonly List<DisplayTransactionDTO> transactionList;

        public TransactionsDocument(List<DisplayTransactionDTO> transactions)
        {
            transactionList = transactions;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Margin(20);

                page.Header()
                    .Text("Transaction Report")
                    .FontSize(18)
                    .Bold()
                    .AlignCenter();

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(100);
                        columns.RelativeColumn();
                        columns.ConstantColumn(100);
                        columns.ConstantColumn(80);
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Sales Order ID").Bold();
                        header.Cell().Text("Processed By").Bold();
                        header.Cell().Text("Amount").Bold();
                        header.Cell().Text("Items").Bold();
                        header.Cell().Text("Date").Bold();
                    });

                    foreach (var t in transactionList)
                    {
                        table.Cell().Text(t.SalesOrderId);
                        table.Cell().Text(t.ProcessedBy);
                        table.Cell().Text(t.Amount.ToString("N2"));

                        var itemsText = string.Join(", ",
                            t.ProductList.Select(i => $"{i.ProductName} (x{i.Qty})"));

                        table.Cell().Text(itemsText);
                        table.Cell().Text(FilipinoTime.ToPh(t.TransactionDate).ToString("yyyy-MM-dd hh:mm tt"));
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                    });
            });
        }
    }
}

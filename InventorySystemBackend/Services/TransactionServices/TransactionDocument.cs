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
                        header.Cell().Text("Order ID").Bold();
                        header.Cell().Text("Processed By").Bold();
                        header.Cell().Text("Date").Bold();
                        header.Cell().Text("Amount").Bold();
                        header.Cell().Text("Items").Bold();
                    });

                    foreach (var t in transactionList)
                    {
                        table.Cell().Text(t.sales_order_id);
                        table.Cell().Text(t.processed_by);
                        table.Cell().Text(t.transaction_date.ToString("yyyy-MM-dd"));
                        table.Cell().Text(t.amount.ToString("N2"));

                        var itemsText = string.Join(", ",
                            t.product_list.Select(i => $"{i.product_name} (x{i.qty})"));

                        table.Cell().Text(itemsText);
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

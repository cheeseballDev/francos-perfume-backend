using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;


namespace InventorySystemBackend.Services.AuditLogServices
{
    public class AuditLogDocument : IDocument
    {
        private readonly List<AuditLogDisplayDTO> auditLogList;

        public AuditLogDocument(List<AuditLogDisplayDTO> auditLogs)
        {
            auditLogList = auditLogs;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Margin(20);

                page.Header()
                    .Text("Audit Log Report")
                    .FontSize(18)
                    .Bold()
                    .AlignCenter();

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(60);
                        columns.ConstantColumn(60);
                        columns.RelativeColumn(2);   
                        columns.RelativeColumn(2);  
                        columns.RelativeColumn(1.5f);
                        columns.ConstantColumn(95);  
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Log Display ID").Bold().FontSize(8);
                        header.Cell().Text("Employee Display ID").Bold().FontSize(8);
                        header.Cell().Text("Employee Name").Bold().FontSize(8);
                        header.Cell().Text("Branch Location").Bold().FontSize(8);
                        header.Cell().Text("Log Action").Bold().FontSize(8);
                        header.Cell().Text("Log Module").Bold().FontSize(8);
                        header.Cell().Text("Timestamp").Bold().FontSize(8);
                    });

                    foreach (var t in auditLogList)
                    {
                        table.Cell().Text(t.LogDisplayId).FontSize(8);
                        table.Cell().Text(t.EmployeeDisplayId).FontSize(8);
                        table.Cell().Text(t.EmployeeName).FontSize(8);
                        table.Cell().Text(t.BranchLocation).FontSize(8);
                        table.Cell().Text(t.LogAction).FontSize(8);
                        table.Cell().Text(t.LogModule).FontSize(8);
                        table.Cell().Text(FilipinoTime.ToPh(t.LogTimestamp).ToString("yyyy-MM-dd HH:mm")).FontSize(8);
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


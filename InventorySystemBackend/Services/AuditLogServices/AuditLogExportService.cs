using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System.Security.Claims;

namespace InventorySystemBackend.Services.AuditLogServices
{
    public class AuditLogExportService
    {
        private readonly DatabaseContext dbContext;
        public AuditLogExportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<byte[]> GenerateAuditLogPDF(ClaimsGetter claims, AuditLogFilterDTO? filter = null)
        {
            var query = dbContext.AuditLogs.AsQueryable();

            if (filter != null)
            {
                if (filter.FromDate.HasValue)
                {
                    var cleanFromDate = filter.FromDate.Value.Date;
                    var fromDate = FilipinoTime.StartOfDayUtc(cleanFromDate);
                    query = query.Where(i => i.LogTimestamp >= fromDate);
                }

                if (filter.ToDate.HasValue)
                {
                    var cleanToDate = filter.ToDate.Value.Date;
                    var toDate = FilipinoTime.EndOfDayUtc(cleanToDate);
                    query = query.Where(i => i.LogTimestamp <= toDate);
                }
            }

            query = query.OrderByDescending(so => so.LogTimestamp);
            var logs = await query.ToListAsync();

            var data = logs.Select(i => new AuditLogDisplayDTO
            {
                LogDisplayId = i.LogDisplayId ?? "N/A",
                EmployeeDisplayId = i.EmployeeDisplayId ?? "N/A",
                EmployeeName = i.EmployeeName ?? "N/A",
                BranchLocation = i.BranchLocation ?? "N/A",
                LogAction = i.LogAction ?? "N/A",
                LogModule = i.LogModule ?? "N/A",
                LogTimestamp = i.LogTimestamp
            }).ToList();

            dbContext.AuditLogs.Add(new AuditLogs
            {
                EmployeeDisplayId = claims.EmployeeDisplayId,
                EmployeeName = claims.EmployeeName,
                BranchLocation = claims.BranchLocation,
                LogAction = $"Exported audit logs",
                LogModule = "AUDIT LOGS",
                LogTimestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            var document = new AuditLogDocument(data);
            return document.GeneratePdf();
        }

        public async Task<byte[]> GenerateAuditLogXlsx(ClaimsGetter claims, AuditLogFilterDTO? filter = null)
        {
            var query = dbContext.AuditLogs.AsQueryable();

            if (filter != null)
            {
                if (filter.FromDate.HasValue)
                {
                    var cleanFromDate = filter.FromDate.Value.Date;
                    var fromDate = FilipinoTime.StartOfDayUtc(cleanFromDate);
                    query = query.Where(i => i.LogTimestamp >= fromDate);
                }

                if (filter.ToDate.HasValue)
                {
                    var cleanToDate = filter.ToDate.Value.Date;
                    var toDate = FilipinoTime.EndOfDayUtc(cleanToDate);
                    query = query.Where(i => i.LogTimestamp <= toDate);
                }
            }

            query = query.OrderByDescending(so => so.LogTimestamp);
            var logs = await query.ToListAsync();

            var data = logs.Select(i => new AuditLogDisplayDTO
            {
                LogDisplayId = i.LogDisplayId ?? "N/A",
                EmployeeDisplayId = i.EmployeeDisplayId ?? "N/A",
                EmployeeName = i.EmployeeName ?? "N/A",
                BranchLocation = i.BranchLocation ?? "N/A",
                LogAction = i.LogAction ?? "N/A",
                LogModule = i.LogModule ?? "N/A",
                LogTimestamp = i.LogTimestamp
            }).ToList();

            using (var package = new XLWorkbook())
            {
                var worksheet = package.Worksheets.Add("Audit Logs");

                worksheet.Cells("A1").Value = "Log ID";
                worksheet.Cells("B1").Value = "Employee ID";
                worksheet.Cells("C1").Value = "Employee Name";
                worksheet.Cells("D1").Value = "Branch Location";
                worksheet.Cells("E1").Value = "Action";
                worksheet.Cells("F1").Value = "Module";
                worksheet.Cells("G1").Value = "Timestamp";

                for (int i = 0; i < data.Count; i++)
                {
                    worksheet.Cell(i + 2, 1).Value = data[i].LogDisplayId;
                    worksheet.Cell(i + 2, 2).Value = data[i].EmployeeDisplayId;
                    worksheet.Cell(i + 2, 3).Value = data[i].EmployeeName;
                    worksheet.Cell(i + 2, 4).Value = data[i].BranchLocation;
                    worksheet.Cell(i + 2, 5).Value = data[i].LogAction;
                    worksheet.Cell(i + 2, 6).Value = data[i].LogModule;
                    worksheet.Cell(i + 2, 7).Value = data[i].LogTimestamp.ToString("yyyy-MM-dd HH:mm:ss");
                }

                using var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Exported audit logs",
                    LogModule = "AUDIT LOGS",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();

                return stream.ToArray();
            }
        }
    }
}

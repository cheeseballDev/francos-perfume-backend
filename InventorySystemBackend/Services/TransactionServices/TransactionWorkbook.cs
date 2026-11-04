using ClosedXML.Excel;
using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionSheetRow
    {
        public string SalesOrderId { get; set; } = "";
        public string ProcessedBy { get; set; } = "";
        public decimal? Amount { get; set; }
        public string PaymentMethod { get; set; } = "";
        public string DiscountName { get; set; } = "";
        public string ProductList { get; set; } = "";
        public DateTime? TransactionDatePh { get; set; }
        public string ReferenceNumber { get; set; } = "";
    }

    public class TransactionSheetLists
    {
        public List<string> Employees { get; set; } = new();
        public List<string> PaymentMethods { get; set; } = new();
        public List<string> Discounts { get; set; } = new();
        public List<(string Name, decimal Price)> Products { get; set; } = new();
    }

    public static class TransactionWorkbook
    {
        public const string DataSheet = "Transactions";
        public const string NoDiscount = "None";
        public static readonly string[] PaymentMethods = { "CASH", "GCASH" };
        public const int BlankRowsForNewSales = 500;

        public const int ColId = 1, ColProcessedBy = 2, ColAmount = 3, ColPayment = 4, ColDiscount = 5, ColProducts = 6, ColDate = 7, ColReference = 8;

        public static string EmployeeLabel(string? lastName, string? firstName, string? displayId) =>
            $"{lastName?.Trim()}, {firstName?.Trim()} ({displayId})";

        public static bool CanSeeAllBranches(ClaimsGetter claims)
        {
            var role = claims.Role?.ToUpper();
            return role == "OWNER" || role == "ADMIN";
        }

        public static async Task<TransactionSheetLists> LoadListsAsync(DatabaseContext dbContext, ClaimsGetter claims)
        {
            var allBranches = CanSeeAllBranches(claims);
            int.TryParse(claims.BranchId, out var branchId);

            var employees = await dbContext.EmployeeProfiles
                .Include(e => e.EmployeeAuths)
                .Include(e => e.Branch)
                .Where(e => e.EmployeeAuths != null
                    && e.EmployeeAuths.AccountStatus == "ACTIVE"
                    && (e.EmployeeAuths.EmployeeRole == "MANAGER" || e.EmployeeAuths.EmployeeRole == "STAFF")
                    && e.Branch != null && !e.Branch.IsWarehouse
                    && (allBranches || e.BranchId == branchId))
                .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                .ToListAsync();

            var discounts = await dbContext.Discounts
                .Where(d => d.DiscountStatus == "ACTIVE")
                .OrderBy(d => d.DiscountName)
                .Select(d => d.DiscountName)
                .ToListAsync();

            var productQuery = dbContext.Inventories
                .Include(i => i.Products)
                .Where(i => i.Products != null && i.Products.ProductStatus != "ARCHIVED");
            if (!allBranches) productQuery = productQuery.Where(i => i.BranchId == branchId);

            var products = (await productQuery.Select(i => new { i.Products!.ProductName, i.Products.ProductPrice }).ToListAsync())
                .GroupBy(p => p.ProductName)
                .Select(g => (g.Key, g.First().ProductPrice))
                .OrderBy(p => p.Key)
                .ToList();

            var lists = new TransactionSheetLists
            {
                Employees = employees.Select(e => EmployeeLabel(e.LastName, e.FirstName, e.EmployeeDisplayId)).ToList(),
                PaymentMethods = PaymentMethods.ToList(),
                Products = products
            };
            lists.Discounts.Add(NoDiscount);
            lists.Discounts.AddRange(discounts);
            return lists;
        }

        public static byte[] Build(List<TransactionSheetRow> rows, TransactionSheetLists lists)
        {
            using var workbook = new XLWorkbook();

            var sheet = workbook.Worksheets.Add(DataSheet);
            var guide = workbook.Worksheets.Add("How to use");
            var productSheet = workbook.Worksheets.Add("Products");
            var listSheet = workbook.Worksheets.Add("Lists");

            string[] headers = { "Sales Order ID", "Processed By", "Amount", "Payment Method", "Discount Name", "Product List", "Transaction Date", "GCash Reference No." };
            for (int c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];

            for (int i = 0; i < rows.Count; i++)
            {
                int r = i + 2;
                var row = rows[i];
                sheet.Cell(r, ColId).Value = row.SalesOrderId;
                sheet.Cell(r, ColProcessedBy).Value = row.ProcessedBy;
                if (row.Amount.HasValue) sheet.Cell(r, ColAmount).Value = row.Amount.Value;
                sheet.Cell(r, ColPayment).Value = row.PaymentMethod;
                sheet.Cell(r, ColDiscount).Value = string.IsNullOrWhiteSpace(row.DiscountName) ? NoDiscount : row.DiscountName;
                sheet.Cell(r, ColProducts).Value = row.ProductList;
                if (row.TransactionDatePh.HasValue) sheet.Cell(r, ColDate).Value = row.TransactionDatePh.Value;
                sheet.Cell(r, ColReference).Value = row.ReferenceNumber;
            }

            int lastRow = rows.Count + 1 + BlankRowsForNewSales;

            WriteList(listSheet, 1, "Processed By", lists.Employees);
            WriteList(listSheet, 2, "Payment Method", lists.PaymentMethods);
            WriteList(listSheet, 3, "Discount Name", lists.Discounts);
            listSheet.Visibility = XLWorksheetVisibility.VeryHidden;

            AddDropdown(sheet, ColProcessedBy, lastRow, listSheet, 1, lists.Employees.Count,
                "Processed By", "Pick the employee who made the sale.", "Pick a name from the list. Only active staff and managers can be chosen.");
            AddDropdown(sheet, ColPayment, lastRow, listSheet, 2, lists.PaymentMethods.Count,
                "Payment Method", "Pick CASH or GCASH.", "Pick CASH or GCASH from the list.");
            AddDropdown(sheet, ColDiscount, lastRow, listSheet, 3, lists.Discounts.Count,
                "Discount Name", "Pick the discount used, or None.", "Pick a discount from the list, or None.");

            var productTip = sheet.Range(2, ColProducts, lastRow, ColProducts).CreateDataValidation();
            productTip.ShowInputMessage = true;
            productTip.InputTitle = "Product List";
            productTip.InputMessage = "Name (Qty: 1), Name (Qty: 2). Use the exact names in the Products tab.";

            var dateTip = sheet.Range(2, ColDate, lastRow, ColDate).CreateDataValidation();
            dateTip.ShowInputMessage = true;
            dateTip.InputTitle = "Transaction Date";
            dateTip.InputMessage = "Date and time of the sale, e.g. 2026-11-03 14:30";

            sheet.Range(2, ColAmount, lastRow, ColAmount).Style.NumberFormat.Format = "#,##0.00";
            sheet.Range(2, ColDate, lastRow, ColDate).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
            sheet.Range(2, ColId, lastRow, ColId).Style.NumberFormat.Format = "@";
            sheet.Range(2, ColReference, lastRow, ColReference).Style.NumberFormat.Format = "@";
            if (rows.Count > 0) sheet.Range(2, ColId, rows.Count + 1, ColId).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");

            var header = sheet.Row(1);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.LightBlue;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns(1, headers.Length).AdjustToContents();
            sheet.Column(ColProcessedBy).Width = Math.Max(sheet.Column(ColProcessedBy).Width, 32);
            sheet.Column(ColProducts).Width = Math.Max(Math.Min(sheet.Column(ColProducts).Width, 70), 45);
            sheet.Column(ColDate).Width = 20;

            productSheet.Cell(1, 1).Value = "Product Name";
            productSheet.Cell(1, 2).Value = "Price";
            for (int i = 0; i < lists.Products.Count; i++)
            {
                productSheet.Cell(i + 2, 1).Value = lists.Products[i].Name;
                productSheet.Cell(i + 2, 2).Value = lists.Products[i].Price;
            }
            productSheet.Column(2).Style.NumberFormat.Format = "#,##0.00";
            productSheet.Row(1).Style.Font.Bold = true;
            productSheet.Row(1).Style.Fill.BackgroundColor = XLColor.LightBlue;
            productSheet.Columns(1, 2).AdjustToContents();
            productSheet.SheetView.FreezeRows(1);

            string[] steps =
            {
                "Recording sales while the internet is down",
                "",
                "1. Go to the first empty row of the Transactions tab.",
                "2. Leave Sales Order ID empty. The system gives the sale its ID when it is imported.",
                "3. Pick Processed By, Payment Method and Discount Name from the dropdowns.",
                "4. Type the Product List as: Product Name (Qty: 2), Other Product (Qty: 1). Copy the names from the Products tab.",
                "5. Type the Transaction Date and time of the sale, e.g. 2026-11-03 14:30.",
                "6. For GCASH, type the GCash reference number.",
                "7. Amount is optional. If you type it, it must match the total the system works out from the prices and the discount.",
                "",
                "When the internet is back: Transactions > Import Transactions > upload this file.",
                "",
                "Rules",
                "- Rows that already have a Sales Order ID are already in the system and are skipped, so importing an exported file never creates duplicates.",
                "- A new sale that was already imported (same employee, date and time, and total) is skipped too.",
                "- If any row has a problem, nothing is imported. The website lists each row number and what to fix.",
                "- Importing a new sale takes the products out of that branch's stock, the same as the POS.",
                "- Do not rename, move or delete the columns or tabs."
            };
            for (int i = 0; i < steps.Length; i++) guide.Cell(i + 1, 1).Value = steps[i];
            guide.Cell(1, 1).Style.Font.Bold = true;
            guide.Cell(1, 1).Style.Font.FontSize = 14;
            guide.Cell(13, 1).Style.Font.Bold = true;
            guide.Column(1).Width = 120;

            sheet.SetTabActive();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void WriteList(IXLWorksheet listSheet, int column, string title, List<string> values)
        {
            listSheet.Cell(1, column).Value = title;
            for (int i = 0; i < values.Count; i++) listSheet.Cell(i + 2, column).Value = values[i];
        }

        private static void AddDropdown(IXLWorksheet sheet, int column, int lastRow, IXLWorksheet listSheet, int listColumn, int count,
            string title, string inputMessage, string errorMessage)
        {
            var source = listSheet.Range(2, listColumn, Math.Max(count, 1) + 1, listColumn);
            var validation = sheet.Range(2, column, lastRow, column).CreateDataValidation();
            validation.List(source, true);
            validation.IgnoreBlanks = true;
            validation.ShowInputMessage = true;
            validation.InputTitle = title;
            validation.InputMessage = inputMessage;
            validation.ShowErrorMessage = true;
            validation.ErrorStyle = XLErrorStyle.Stop;
            validation.ErrorTitle = $"Invalid {title}";
            validation.ErrorMessage = errorMessage;
        }
    }
}

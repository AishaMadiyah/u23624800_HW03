using System;
using System.Data.Entity;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using iTextSharp.text.pdf;
using PagedList;
using BikeStoresManagement.Models;

namespace BikeStoresManagement.Controllers
{
    public class ReportsController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();


        public async Task<ActionResult> Index(int? page)
        {
            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var currentSales = await db.order_items
                .Include(oi => oi.order.customer)
                .Include(oi => oi.order.staff)
                .Include(oi => oi.order.staff.store)
                .Include(oi => oi.product)
                .Include(oi => oi.product.brand)
                .Include(oi => oi.product.category)
                .OrderByDescending(oi => oi.order.order_date)
                .ToListAsync();

            var reportItems = currentSales.Select(oi => new CurrentSalesReportItem
            {
                OrderId = oi.order_id,
                OrderDate = oi.order.order_date,
                CustomerName = oi.order.customer.first_name + " " + oi.order.customer.last_name,
                CustomerEmail = oi.order.customer.email,
                ProductName = oi.product.product_name,
                BrandName = oi.product.brand.brand_name,
                CategoryName = oi.product.category.category_name,
                ModelYear = oi.product.model_year,
                Quantity = oi.quantity,
                ListPrice = oi.list_price,
                Discount = oi.discount,
                TotalPrice = (oi.quantity * oi.list_price * (1 - oi.discount)),
                StaffName = oi.order.staff.first_name + " " + oi.order.staff.last_name,
                StoreName = oi.order.staff.store.store_name
            }).ToList();

            
            var brandSales = reportItems
                .GroupBy(r => r.BrandName)
                .ToDictionary(g => g.Key, g => g.Sum(r => r.TotalPrice));

            var viewModel = new ReportViewModel
            {
                CurrentSales = reportItems.ToPagedList(pageNumber, pageSize),
                BrandSalesData = brandSales
            };

           
            var archivePath = Server.MapPath("~/ReportFiles/Archive");
            var savedReports = new List<SavedReportInfo>();

            if (System.IO.Directory.Exists(archivePath))
            {
                var files = System.IO.Directory.GetFiles(archivePath);
                foreach (var file in files)
                {
                    var fileInfo = new System.IO.FileInfo(file);

                    
                    if (fileInfo.Name.EndsWith(".description.txt"))
                        continue;

                    savedReports.Add(new SavedReportInfo
                    {
                        FileName = fileInfo.Name,
                        FileType = fileInfo.Extension.Replace(".", "").ToUpper(),
                        DateCreated = fileInfo.CreationTime,
                        Description = LoadDescription(fileInfo.Name)
                    });
                }
            }

            ViewBag.SavedReports = savedReports.OrderByDescending(r => r.DateCreated).ToList();

            return View(viewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public async Task<ActionResult> SaveReport(string fileName, string fileType, string reportDescription)
        {
            try
            {
                
                var currentSales = await db.order_items
                    .Include(oi => oi.order.customer)
                    .Include(oi => oi.order.staff)
                    .Include(oi => oi.order.staff.store)
                    .Include(oi => oi.product)
                    .Include(oi => oi.product.brand)
                    .Include(oi => oi.product.category)
                    .OrderByDescending(oi => oi.order.order_date)
                    .Take(100)
                    .ToListAsync();

                var reportItems = currentSales.Select(oi => new CurrentSalesReportItem
                {
                    OrderId = oi.order_id,
                    OrderDate = oi.order.order_date,
                    CustomerName = oi.order.customer.first_name + " " + oi.order.customer.last_name,
                    CustomerEmail = oi.order.customer.email,
                    ProductName = oi.product.product_name,
                    BrandName = oi.product.brand.brand_name,
                    CategoryName = oi.product.category.category_name,
                    ModelYear = oi.product.model_year,
                    Quantity = oi.quantity,
                    ListPrice = oi.list_price,
                    Discount = oi.discount,
                    TotalPrice = (oi.quantity * oi.list_price * (1 - oi.discount)),
                    StaffName = oi.order.staff.first_name + " " + oi.order.staff.last_name,
                    StoreName = oi.order.staff.store.store_name
                }).ToList();

                
                string archivePath = Server.MapPath("~/ReportFiles/Archive");
                if (!System.IO.Directory.Exists(archivePath))
                {
                    System.IO.Directory.CreateDirectory(archivePath);
                }

                string fullFileName = fileName + "." + fileType;
                string filePath = System.IO.Path.Combine(archivePath, fullFileName);

                
                switch (fileType.ToLower())
                {
                    case "csv":
                        SaveAsCSV(reportItems, filePath);
                        break;
                    case "html":
                        SaveAsHTML(reportItems, filePath);
                        break;
                    case "pdf":
                        SaveAsPDF(reportItems, filePath);
                        break;
                }
                SaveDescription(fullFileName, reportDescription ?? string.Empty);

                TempData["SuccessMessage"] = "Report saved successfully as " + fullFileName;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error saving report: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        private void SaveAsCSV(List<CurrentSalesReportItem> reportItems, string filePath)
        {
            var csv = new System.Text.StringBuilder();

            
            csv.AppendLine("Order ID,Date,Customer,Product,Brand,Category,Quantity,Price,Total,Staff,Store");

            
            foreach (var item in reportItems)
            {
                csv.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}",
                    item.OrderId,
                    item.OrderDate.HasValue ? item.OrderDate.Value.ToShortDateString() : "N/A",
                    item.CustomerName,
                    item.ProductName,
                    item.BrandName,
                    item.CategoryName,
                    item.Quantity,
                    item.ListPrice.ToString("N2"),
                    item.TotalPrice.ToString("N2"),
                    item.StaffName,
                    item.StoreName));
            }

            System.IO.File.WriteAllText(filePath, csv.ToString());
        }

        
        private void SaveAsHTML(List<CurrentSalesReportItem> reportItems, string filePath)
        {
            var html = new System.Text.StringBuilder();

            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html><head><title>Current Sales Report</title>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            html.AppendLine("h1 { color: #333; }");
            html.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; }");
            html.AppendLine("th, td { border: 1px solid #ddd; padding: 8px; text-align: left; }");
            html.AppendLine("th { background-color: #4CAF50; color: white; }");
            html.AppendLine("tr:nth-child(even) { background-color: #f2f2f2; }");
            html.AppendLine("</style></head><body>");
            html.AppendLine("<h1>Current Sales Report</h1>");
            html.AppendLine("<p>Generated on: " + DateTime.Now.ToString("dd MMM yyyy HH:mm") + "</p>");

            
            html.AppendLine("<h3>Summary Statistics</h3>");
            html.AppendLine("<p><strong>Total Sales:</strong> $" + reportItems.Sum(s => s.TotalPrice).ToString("N2") + "</p>");
            html.AppendLine("<p><strong>Total Transactions:</strong> " + reportItems.Count + "</p>");
            html.AppendLine("<p><strong>Total Units Sold:</strong> " + reportItems.Sum(s => s.Quantity) + "</p>");

            html.AppendLine("<h3>Sales Details</h3>");
            html.AppendLine("<table>");
            html.AppendLine("<tr><th>Order ID</th><th>Date</th><th>Customer</th><th>Product</th><th>Brand</th><th>Category</th><th>Qty</th><th>Price</th><th>Total</th><th>Staff</th><th>Store</th></tr>");

            foreach (var item in reportItems)
            {
                html.AppendLine("<tr>");
                html.AppendLine("<td>" + item.OrderId + "</td>");
                html.AppendLine("<td>" + (item.OrderDate.HasValue ? item.OrderDate.Value.ToShortDateString() : "N/A") + "</td>");
                html.AppendLine("<td>" + item.CustomerName + "</td>");
                html.AppendLine("<td>" + item.ProductName + "</td>");
                html.AppendLine("<td>" + item.BrandName + "</td>");
                html.AppendLine("<td>" + item.CategoryName + "</td>");
                html.AppendLine("<td>" + item.Quantity + "</td>");
                html.AppendLine("<td>$" + item.ListPrice.ToString("N2") + "</td>");
                html.AppendLine("<td><strong>$" + item.TotalPrice.ToString("N2") + "</strong></td>");
                html.AppendLine("<td>" + item.StaffName + "</td>");
                html.AppendLine("<td>" + item.StoreName + "</td>");
                html.AppendLine("</tr>");
            }

            html.AppendLine("</table>");
            html.AppendLine("</body></html>");

            System.IO.File.WriteAllText(filePath, html.ToString());
        }

        private void SaveAsPDF(List<CurrentSalesReportItem> reportItems, string filePath)
        {
          
            var document = new iTextSharp.text.Document(iTextSharp.text.PageSize.A4.Rotate());

            using (var writer = iTextSharp.text.pdf.PdfWriter.GetInstance(document, new System.IO.FileStream(filePath, System.IO.FileMode.Create)))
            {
                document.Open();

                
                var titleFont = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 18);
                document.Add(new iTextSharp.text.Paragraph("Current Sales Report", titleFont));
                document.Add(new iTextSharp.text.Paragraph("Generated on: " + DateTime.Now.ToString("dd MMM yyyy HH:mm")));
                document.Add(new iTextSharp.text.Paragraph(" "));

                
                document.Add(new iTextSharp.text.Paragraph("Total Sales: $" + reportItems.Sum(s => s.TotalPrice).ToString("N2")));
                document.Add(new iTextSharp.text.Paragraph("Total Transactions: " + reportItems.Count));
                document.Add(new iTextSharp.text.Paragraph(" "));

                
                var table = new iTextSharp.text.pdf.PdfPTable(11);
                table.WidthPercentage = 100;

                
                table.AddCell("Order ID");
                table.AddCell("Date");
                table.AddCell("Customer");
                table.AddCell("Product");
                table.AddCell("Brand");
                table.AddCell("Category");
                table.AddCell("Qty");
                table.AddCell("Price");
                table.AddCell("Total");
                table.AddCell("Staff");
                table.AddCell("Store");

               
                foreach (var item in reportItems)
                {
                    table.AddCell(item.OrderId.ToString());
                    table.AddCell(item.OrderDate.HasValue ? item.OrderDate.Value.ToShortDateString() : "N/A");
                    table.AddCell(item.CustomerName);
                    table.AddCell(item.ProductName);
                    table.AddCell(item.BrandName);
                    table.AddCell(item.CategoryName);
                    table.AddCell(item.Quantity.ToString());
                    table.AddCell("$" + item.ListPrice.ToString("N2"));
                    table.AddCell("$" + item.TotalPrice.ToString("N2"));
                    table.AddCell(item.StaffName);
                    table.AddCell(item.StoreName);
                }

                document.Add(table);
                document.Close();
            }
        }

       
        public ActionResult DownloadReport(string fileName)
        {
            try
            {
                var filePath = Server.MapPath("~/ReportFiles/Archive/" + fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    TempData["ErrorMessage"] = "File not found.";
                    return RedirectToAction("Index");
                }

                var fileBytes = System.IO.File.ReadAllBytes(filePath);
                var contentType = GetContentType(fileName);

                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error downloading file: " + ex.Message;
                return RedirectToAction("Index");
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteReport(string fileName)
        {
            try
            {
                var filePath = Server.MapPath("~/ReportFiles/Archive/" + fileName);
                var descriptionFilePath = Server.MapPath("~/ReportFiles/Archive/" + fileName + ".description.txt");

                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);

                    
                    if (System.IO.File.Exists(descriptionFilePath))
                    {
                        System.IO.File.Delete(descriptionFilePath);
                    }

                    TempData["SuccessMessage"] = "Report deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "File not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting file: " + ex.Message;
            }

            return RedirectToAction("Index");
        }


        private string GetContentType(string fileName)
        {
            var extension = System.IO.Path.GetExtension(fileName).ToLower();
            switch (extension)
            {
                case ".pdf":
                    return "application/pdf";
                case ".html":
                    return "text/html";
                case ".csv":
                    return "text/csv";
                default:
                    return "application/octet-stream";
            }
        }

        
        private void SaveDescription(string fileName, string description)
        {
            string archivePath = Server.MapPath("~/ReportFiles/Archive");
            string descriptionFile = System.IO.Path.Combine(archivePath, fileName + ".description.txt");
            System.IO.File.WriteAllText(descriptionFile, description);
        }

        
        private string LoadDescription(string fileName)
        {
            string archivePath = Server.MapPath("~/ReportFiles/Archive");
            string descriptionFile = System.IO.Path.Combine(archivePath, fileName + ".description.txt");

            if (System.IO.File.Exists(descriptionFile))
            {
                return System.IO.File.ReadAllText(descriptionFile);
            }

            return string.Empty;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
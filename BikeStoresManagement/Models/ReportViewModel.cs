using System;
using System.Collections.Generic;
using PagedList;

namespace BikeStoresManagement.Models
{
    public class ReportViewModel
    {
        public IPagedList<CurrentSalesReportItem> CurrentSales { get; set; }  
        public Dictionary<string, decimal> BrandSalesData { get; set; }
    }

    public class CurrentSalesReportItem
    {
        public int OrderId { get; set; }
        public DateTime? OrderDate { get; set; }
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string ProductName { get; set; }
        public string BrandName { get; set; }
        public string CategoryName { get; set; }
        public short ModelYear { get; set; }
        public int Quantity { get; set; }
        public decimal ListPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalPrice { get; set; }
        public string StaffName { get; set; }
        public string StoreName { get; set; }
    }

    public class SavedReportInfo
    {
        public string FileName { get; set; }
        public string FileType { get; set; }
        public DateTime DateCreated { get; set; }
        public string Description { get; set; }
    }
}
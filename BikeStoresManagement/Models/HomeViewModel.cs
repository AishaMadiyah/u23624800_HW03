using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using PagedList;

namespace BikeStoresManagement.Models
{
    public class HomeViewModel
    {
        public IPagedList<staff> Staffs { get; set; }
        public IPagedList<customer> Customers { get; set; }
        public List<product> Products { get; set; }
    }
}
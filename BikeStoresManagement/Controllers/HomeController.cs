using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using BikeStoresManagement.Models;
using PagedList;

namespace BikeStoresManagement.Controllers
{
    public class HomeController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();
        public HomeController()
        {
            db.Configuration.ProxyCreationEnabled = false;
            db.Configuration.LazyLoadingEnabled = false;
        }

        public async Task<ActionResult> Index(int? staffPage, int? customerPage, int? brandId, int? categoryId)
        {
            
            int staffPageNumber = staffPage ?? 1;
            int customerPageNumber = customerPage ?? 1;
            int pageSize = 5;

            
            var staffList = await db.staffs
                .Include(s => s.orders)
                .Include(s => s.store)
                .OrderBy(s => s.staff_id)
                .ToListAsync();

            foreach (var staff in staffList)
            {
                if (staff.store != null)
                {
                    var storeName = staff.store.store_name; 
                }
            }


            var customerList = await db.customers
                .Include(c => c.orders)
                .OrderBy(c => c.customer_id)
                .ToListAsync();

            
            var productsQuery = db.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .AsQueryable();

            
            if (brandId.HasValue && brandId > 0)
            {
                productsQuery = productsQuery.Where(p => p.brand_id == brandId);
            }

            if (categoryId.HasValue && categoryId > 0)
            {
                productsQuery = productsQuery.Where(p => p.category_id == categoryId);
            }

            var productList = await productsQuery.OrderBy(p => p.product_id).ToListAsync();

            
            foreach (var product in productList)
            {
                if (product.brand != null)
                {
                    var brandName = product.brand.brand_name; 
                }
                if (product.category != null)
                {
                    var categoryName = product.category.category_name; 
                }
            }


            ViewBag.Brands = await db.brands.OrderBy(b => b.brand_name).ToListAsync();
            ViewBag.Categories = await db.categories.OrderBy(c => c.category_name).ToListAsync();

            
            ViewBag.SelectedBrandId = brandId ?? 0;
            ViewBag.SelectedCategoryId = categoryId ?? 0;

          
            var viewModel = new HomeViewModel
            {
                Staffs = staffList.ToPagedList(staffPageNumber, pageSize),
                Customers = customerList.ToPagedList(customerPageNumber, pageSize),
                Products = productList
            };

            return View(viewModel);
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateStaff(staff newStaff)
        {
            if (ModelState.IsValid)
            {
                db.staffs.Add(newStaff);
                await db.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateCustomer(customer newCustomer)
        {
            if (ModelState.IsValid)
            {
                db.customers.Add(newCustomer);
                await db.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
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
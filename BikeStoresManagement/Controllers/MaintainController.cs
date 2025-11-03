using System;
using System.Data.Entity;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using BikeStoresManagement.Models;
using PagedList;
using PagedList.Mvc;

namespace BikeStoresManagement.Controllers
{
    public class MaintainController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();

        
        public async Task<ActionResult> Index(int? staffPage, int? customerPage, int? productPage)
        {
            int staffPageSize = 5;
            int customerPageSize = 5;
            int productPageSize = 5;
            int staffPageNumber = (staffPage ?? 1);
            int customerPageNumber = (customerPage ?? 1);
            int productPageNumber = (productPage ?? 1);

            var staffList = db.staffs
                .Include(s => s.store)
                .Include(s => s.orders)
                .OrderBy(s => s.staff_id)
                .ToList();

            var customerList = db.customers
                .Include(c => c.orders)
                .OrderBy(c => c.customer_id)
                .ToList();

            var productList = db.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .Include(p => p.order_items)
                .OrderBy(p => p.product_id)
                .ToList();

            ViewBag.Staffs = staffList.ToPagedList(staffPageNumber, staffPageSize);
            ViewBag.Customers = customerList.ToPagedList(customerPageNumber, customerPageSize);
            ViewBag.Products = productList.ToPagedList(productPageNumber, productPageSize);

            ViewBag.Stores = await db.stores.ToListAsync();
            ViewBag.Brands = await db.brands.ToListAsync();
            ViewBag.Categories = await db.categories.ToListAsync();

            return View();
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditStaff(int staff_id, string first_name, string last_name, string email, string phone, int store_id, byte active, int? manager_id)
        {
            if (ModelState.IsValid)
            {
                var staff = await db.staffs.FindAsync(staff_id);
                if (staff != null)
                {
                    staff.first_name = first_name;
                    staff.last_name = last_name;
                    staff.email = email;
                    staff.phone = phone;
                    staff.store_id = store_id;
                    staff.active = active;
                    staff.manager_id = manager_id;

                    db.Entry(staff).State = EntityState.Modified;
                    await db.SaveChangesAsync();
                }
            }
            return RedirectToAction("Index");
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteStaff(int staff_id)
        {
            var staff = await db.staffs.FindAsync(staff_id);
            if (staff != null)
            {
                
                var subordinates = db.staffs.Where(s => s.manager_id == staff_id).ToList();

                
                foreach (var subordinate in subordinates)
                {
                    subordinate.manager_id = null;
                    db.Entry(subordinate).State = EntityState.Modified;
                }

                
                db.staffs.Remove(staff);
                await db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditCustomer(int customer_id, string first_name, string last_name, string email, string phone, string street, string city, string state, string zip_code)
        {
            if (ModelState.IsValid)
            {
                var customer = await db.customers.FindAsync(customer_id);
                if (customer != null)
                {
                    customer.first_name = first_name;
                    customer.last_name = last_name;
                    customer.email = email;
                    customer.phone = phone;
                    customer.street = street;
                    customer.city = city;
                    customer.state = state;
                    customer.zip_code = zip_code;

                    db.Entry(customer).State = EntityState.Modified;
                    await db.SaveChangesAsync();
                }
            }
            return RedirectToAction("Index");
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteCustomer(int customer_id)
        {
            var customer = await db.customers.FindAsync(customer_id);
            if (customer != null)
            {
                db.customers.Remove(customer);
                await db.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditProduct(int product_id, string product_name, int brand_id, int category_id, short model_year, decimal list_price)
        {
            if (ModelState.IsValid)
            {
                var product = await db.products.FindAsync(product_id);
                if (product != null)
                {
                    product.product_name = product_name;
                    product.brand_id = brand_id;
                    product.category_id = category_id;
                    product.model_year = model_year;
                    product.list_price = list_price;

                    db.Entry(product).State = EntityState.Modified;
                    await db.SaveChangesAsync();
                }
            }
            return RedirectToAction("Index");
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteProduct(int product_id)
        {
            var product = await db.products.FindAsync(product_id);
            if (product != null)
            {
                db.products.Remove(product);
                await db.SaveChangesAsync();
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
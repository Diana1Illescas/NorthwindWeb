using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using NorthwindWeb.Models;
using Microsoft.AspNetCore.Authorization;

namespace NorthwindWeb.Controllers
{
    
    public class ProductsController : Controller
    {
        private readonly NorthwindContext _context;

        public ProductsController(NorthwindContext context)
        {
            _context = context;
        }

        // GET: Products
        public async Task<IActionResult> Index()
        {
            // ViewBag.TotalProducts = await _context.Products.CountAsync();
            // ViewBag.ConStockProducts = await _context.Products.CountAsync(p => p.UnitsInStock > 0);

            // decimal? promedio = await _context.Products.AverageAsync(p => p.UnitPrice);

            // ViewBag.Promedio = promedio?.ToString("N2") ?? "Sin datos";

            // // JOIN entre Products y Categories (5 productos)
            // var resultado = await _context.Products
            //     .Join(_context.Categories,
            //         p => p.CategoryId,
            //         c => c.CategoryId,
            //         (p, c) => new
            //         {
            //             p.ProductName,
            //             c.CategoryName
            //         })
            //     .OrderByDescending(pc => pc.ProductName)
            //     .Take(5)
            //     .ToListAsync();

            // ViewBag.ResultadoJoin = resultado
            //     .Select(x => $"{x.ProductName} — {x.CategoryName}")
            //     .ToList();

            // // Productos de Beverages cuyo proveedor empieza con "A"
            // var products = _context.Products
            //     .Include(p => p.Category)
            //     .Include(p => p.Supplier)
            //     .Where(p => p.Category != null && p.Category.CategoryName == "Beverages"
            //                 && p.Supplier != null && EF.Functions.ILike(p.Supplier.CompanyName, "a%"))
            //     .OrderByDescending(p => p.UnitPrice)
            //     .ThenBy(p => p.ProductName);

            //Reporte de los 5 pedidos más recientes, mostrando el OrderId, CompanyName y OrderDate
            var reporte = await _context.Orders.
            Join(
                _context.Customers,
                o => o.CustomerId,
                c => c.CustomerId,
                (o, c) => new {
                    o.OrderId,
                    o.OrderDate,
                    c.CompanyName,
                }
            ).OrderByDescending(x => x.OrderDate)
            .ThenBy(x => x.OrderId)
            .Take(5).ToListAsync();

            //Reporte de los 5 pedidos más recientes, mostrando el OrderId, CompanyName y OrderDate
            // ViewBag.ReporteJoin = reporte.
            // Select( x =>
            // $"{x.OrderId} — {x.CompanyName} — {x.OrderDate?.ToString("dd/MM/yyyy")}"
            // ).ToList();

            // //Reporte 10 
            // var products = await _context.Products
            // .Include(p => p.Category)
            // .Include(p => p.Supplier)
            // .Take(10).ToListAsync();

            // return View(products);
            // var consulta = _context.Products
            // .Include(p => p.Category)
            // .Include(p => p.Supplier)
            // .Where(p => p.UnitsInStock > 0)
            // .OrderByDescending(p => p.UnitPrice)
            // .ThenBy(p => p.ProductId)
            // .Skip(4)
            // .Take(4);

            //  return View(await consulta.ToListAsync());


// Paso 1: producto con mayor cantidad total de unidades vendidas
var productoTop = await (
    from od in _context.OrderDetails
    join p in _context.Products on od.ProductId equals p.ProductId
    group od by new { p.ProductId, p.ProductName } into g
    select new
    {
        g.Key.ProductId,
        g.Key.ProductName,
        Unidades = g.Sum(x => (int)x.Quantity)
    })
    .OrderByDescending(x => x.Unidades)
    .ThenBy(x => x.ProductName)
    .FirstAsync();

// Paso 2: cliente que más unidades adquirió de ese producto
var clienteTop = await (
    from od in _context.OrderDetails
    where od.ProductId == productoTop.ProductId
    join o in _context.Orders on od.OrderId equals o.OrderId
    join c in _context.Customers on o.CustomerId equals c.CustomerId
    group od by new { c.CustomerId, c.CompanyName } into g
    select new
    {
        Cliente = g.Key.CompanyName,
        Unidades = g.Sum(x => (int)x.Quantity)
    })
    .OrderByDescending(x => x.Unidades)
    .ThenBy(x => x.Cliente)
    .FirstAsync();

ViewBag.Reporte = new[]
{
    new
    {
        Producto = productoTop.ProductName,
        UnidadesDelProducto = productoTop.Unidades,
        Cliente = clienteTop.Cliente,
        UnidadesDelCliente = clienteTop.Unidades,
        Criterio = "Suma de Quantity; desempate por nombre ascendente"
    }
};

ViewBag.TituloReporte = "Reto integrador: producto más vendido y su mejor cliente";

// Listado original del CRUD (sin cambios)
var productos = _context.Products
    .Include(p => p.Category)
    .Include(p => p.Supplier);
return View(await productos.ToListAsync());




        }

        // GET: Products/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        

        // GET: Products/Create
        [Authorize(Roles = "Administrador, Vendedor")]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName");
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName");
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [Authorize(Roles = "Administrador, Vendedor")] 
        
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product product)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // GET: Products/Edit/5
        [Authorize(Roles = "Administrador, Vendedor")]
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador, Vendedor")]
        public async Task<IActionResult> Edit(short id, [Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product product)
        {
            if (id != product.ProductId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // GET: Products/Delete/5
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(short id)
        {
            return _context.Products.Any(e => e.ProductId == id);
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AspNetCoreCrudDemo.Data;
using AspNetCoreCrudDemo.Models;
using Microsoft.AspNetCore.Razor.Language.Intermediate;
using Microsoft.IdentityModel.Tokens;
using System.Collections;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using System.IO;
using System.Text;
using Rotativa.AspNetCore;

public static class ViewResultExtensions
{
    public static async Task<string> ToHtml(this ViewResult result, HttpContext httpContext)
    {
        var actionContext = new ActionContext(httpContext, httpContext.GetRouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var viewName = result.ViewName ?? actionContext.RouteData.Values["action"] as string;

        var viewEngine = httpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
        var viewEngineResult = viewEngine.FindView(actionContext, viewName, true);

        if (!viewEngineResult.Success)
        {
            throw new InvalidOperationException($"Could not find view '{viewName}'");
        }

        var view = viewEngineResult.View;

        using (var writer = new StringWriter())
        {
            var viewContext = new ViewContext(
                actionContext,
                view,
                result.ViewData,
                result.TempData,
                writer,
                new HtmlHelperOptions()
            );

            await view.RenderAsync(viewContext);
            return writer.GetStringBuilder().ToString();
        }
    }
}

namespace AspNetCoreCrudDemo.Controllers
{
    public class WrapperData{
        public Pedido pedido;
        public DateTime tiempo;
        public WrapperData(Pedido pedido) {
            this.pedido = pedido;
            this.tiempo = DateTime.Parse(pedido.Dia + " " + pedido.Hora);
        }
    }

    public class OrdenarPedido {
        List<WrapperData> datos;
        public OrdenarPedido(List<Pedido> datos) {
            this.datos = new List<WrapperData>();
            foreach (Pedido pedido in datos) {
                this.datos.Add(new WrapperData(pedido));
            }
        }

        public List<Pedido> ordenarPorFechas() {
            List<Pedido> retorno = new List<Pedido>();
            List<WrapperData> orden = datos.OrderBy(e => e.tiempo).ToList();
            foreach (WrapperData pedido in orden) {
                retorno.Add(pedido.pedido);
            }
            return retorno;
        }
    }

    public class PedidosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PedidosController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Pedidos
        public async Task<IActionResult> Index()
        {
            var datos = await _context.Pedidos.ToListAsync();
            OrdenarPedido ordenar = new OrdenarPedido(datos);
            return View(ordenar.ordenarPorFechas());
        }

        // GET: Pedidos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos
                .FirstOrDefaultAsync(m => m.Id == id);

            if (pedido == null)
            {
                return NotFound();
            }

            return View(pedido);
        }

        // GET: Pedidos/Crear
        public IActionResult Crear()
        {
            return View();
        }

        // POST: Pedidos/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Pedido pedido, string[] arrayArreglo, string[] arrayEnvoltura, string[] arrayColorArreglo, string[] arrayFlores, string[] arrayColorFlor, string[] arrayEntrega)
        {
            // Unimos los arrays de checkboxes en strings simples
            pedido.TipoArreglo = string.Join(", ", arrayArreglo);
            pedido.Envoltura = string.Join(", ", arrayEnvoltura);
            pedido.ColorArreglo = string.Join(", ", arrayColorArreglo);
            pedido.ResumenFlores = string.Join(", ", arrayFlores);
            pedido.ColorFlor = string.Join(", ", arrayColorFlor);
            pedido.TipoEntrega = string.Join(", ", arrayEntrega);

            // CALCULAR RESTANTE
            pedido.Restan = pedido.Total - pedido.Abono;

            if (ModelState.IsValid)
            {
                _context.Add(pedido);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(pedido);
        }

        // GET: Pedidos/PDF/5
        public async Task<IActionResult> PDF(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }
            // Return the PDF document to the client
            if (pedido.Restan <= 0) {
                pedido.Restan = 0;
            }
            return new ViewAsPdf("PDF", pedido){
                FileName = pedido.PedidoNo + ".pdf"
            };
        }

        // POST: Pedidos/PDF/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PDF(int id, Pedido pedido, string[] arrayArreglo, string[] arrayEnvoltura, string[] arrayColorArreglo, string[] arrayFlores, string[] arrayColorFlor, string[] arrayEntrega)
        {
            if (id != pedido.Id)
            {
                return NotFound();
            }

            // Unimos los arrays de checkboxes en strings simples
            pedido.TipoArreglo = string.Join(", ", arrayArreglo);
            pedido.Envoltura = string.Join(", ", arrayEnvoltura);
            pedido.ColorArreglo = string.Join(", ", arrayColorArreglo);
            pedido.ResumenFlores = string.Join(", ", arrayFlores);
            pedido.ColorFlor = string.Join(", ", arrayColorFlor);
            pedido.TipoEntrega = string.Join(", ", arrayEntrega);

            // CALCULAR RESTANTE (Se realiza de nuevo al editar)
            pedido.Restan = pedido.Total - pedido.Abono;

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(pedido);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Pedidos.Any(e => e.Id == pedido.Id))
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

            if (pedido.Restan <= 0) {
                pedido.Restan = 0;
            }
            // Return the PDF document to the client
            return new ViewAsPdf("PDF", pedido)
            {
                FileName = pedido.PedidoNo + ".pdf"
            };
        }

        // GET: Pedidos/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido == null)
            {
                return NotFound();
            }
            return View(pedido);
        }

        // POST: Pedidos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Pedido pedido, string[] arrayArreglo, string[] arrayEnvoltura, string[] arrayColorArreglo, string[] arrayFlores, string[] arrayColorFlor, string[] arrayEntrega)
        {
            if (id != pedido.Id)
            {
                return NotFound();
            }

            // Unimos los arrays de checkboxes en strings simples
            pedido.TipoArreglo = string.Join(", ", arrayArreglo);
            pedido.Envoltura = string.Join(", ", arrayEnvoltura);
            pedido.ColorArreglo = string.Join(", ", arrayColorArreglo);
            pedido.ResumenFlores = string.Join(", ", arrayFlores);
            pedido.ColorFlor = string.Join(", ", arrayColorFlor);
            pedido.TipoEntrega = string.Join(", ", arrayEntrega);

            // CALCULAR RESTANTE (Se realiza de nuevo al editar)
            pedido.Restan = pedido.Total - pedido.Abono;

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(pedido);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Pedidos.Any(e => e.Id == pedido.Id))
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
            return View(pedido);
        }

        // GET: Pedidos/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pedido = await _context.Pedidos
                .FirstOrDefaultAsync(m => m.Id == id);
            if (pedido == null)
            {
                return NotFound();
            }

            return View(pedido);
        }

        // POST: Pedidos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pedido = await _context.Pedidos.FindAsync(id);
            if (pedido != null)
            {
                _context.Pedidos.Remove(pedido);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

    }
}
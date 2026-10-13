using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Data;
using WebApp.Models;

namespace WebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProductosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetProductos()
    {
        var productos = await _context.Productos
            .Include(p => p.Categoria)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Precio,
                p.Descripcion,
                Categoria = p.Categoria!.Nombre
            })
            .ToListAsync();

        return Ok(new
        {
            statusCode = 200,
            data = productos
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProducto(int id)
    {
        var producto = await _context.Productos
            .Include(p => p.Categoria)
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Precio,
                p.Descripcion,
                Categoria = p.Categoria!.Nombre
            })
            .FirstOrDefaultAsync();

        if (producto == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                data = (object?)null
            });
        }

        return Ok(new
        {
            statusCode = 200,
            data = producto
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateProducto(Producto producto)
    {
        var categoria = await _context.Categorias
            .FindAsync(producto.CategoriaId);

        if (categoria == null)
        {
            return BadRequest(new
            {
                statusCode = 400,
                data = "La categoría no existe."
            });
        }

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            statusCode = 200,
            data = producto
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProducto(
        int id,
        Producto producto)
    {
        var existente = await _context.Productos.FindAsync(id);

        if (existente == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                data = (object?)null
            });
        }

        existente.Nombre = producto.Nombre;
        existente.Precio = producto.Precio;
        existente.Descripcion = producto.Descripcion;
        existente.CategoriaId = producto.CategoriaId;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            statusCode = 200,
            data = existente
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProducto(int id)
    {
        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
        {
            return NotFound(new
            {
                statusCode = 404,
                data = (object?)null
            });
        }

        _context.Productos.Remove(producto);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            statusCode = 200,
            data = "Producto eliminado correctamente."
        });
    }
}

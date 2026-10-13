using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Data;
using WebApp.Models;

namespace WebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategorias()
    {
        var categorias = await _context.Categorias
            .Select(c => new
            {
                c.Id,
                c.Nombre
            })
            .ToListAsync();

        return Ok(new
        {
            statusCode = 200,
            data = categorias
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategoria(
        Categoria categoria)
    {
        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            statusCode = 200,
            data = categoria
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetCategoria(int id)
    {
        var categoria = await _context.Categorias
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Nombre
            })
            .FirstOrDefaultAsync();

        if (categoria == null)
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
            data = categoria
        });
    }
}

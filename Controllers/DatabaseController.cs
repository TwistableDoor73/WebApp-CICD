using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Data;

namespace WebApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DatabaseController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public DatabaseController(
        AppDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // Endpoint 9
    // POST /api/Database/backup
    [HttpPost("backup")]
    public async Task<IActionResult> BackupDatabase()
    {
        try
        {
            var databasePath = Path.Combine(
                _environment.ContentRootPath,
                "database.db"
            );

            if (!System.IO.File.Exists(databasePath))
            {
                return NotFound(new
                {
                    statusCode = 404,
                    data = "La base de datos no existe."
                });
            }

            var backupDirectory = Path.Combine(
                _environment.ContentRootPath,
                "backups"
            );

            Directory.CreateDirectory(backupDirectory);

            var fileName =
                $"database-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.db";

            var backupPath = Path.Combine(
                backupDirectory,
                fileName
            );

            await _context.Database.CloseConnectionAsync();

            System.IO.File.Copy(
                databasePath,
                backupPath,
                true
            );

            return Ok(new
            {
                statusCode = 200,
                data = new
                {
                    message = "Backup creado correctamente.",
                    file = fileName
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                statusCode = 500,
                data = $"Error al crear el backup: {ex.Message}"
            });
        }
    }

    // Endpoint 10
    // DELETE /api/Database/clear
    [HttpDelete("clear")]
    public async Task<IActionResult> ClearDatabase()
    {
        try
        {
            await _context.Productos.ExecuteDeleteAsync();
            await _context.Categorias.ExecuteDeleteAsync();

            return Ok(new
            {
                statusCode = 200,
                data = "La base de datos fue vaciada correctamente."
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                statusCode = 500,
                data = $"Error al vaciar la base de datos: {ex.Message}"
            });
        }
    }
}
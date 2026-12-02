using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using WebApp.Controllers;
using WebApp.Data;
using WebApp.Models;
using Xunit;

namespace WebApp.Tests;

public class ControladoresTests
{
    private static AppDbContext CrearContexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .ConfigureWarnings(w => w.Ignore(
                RelationalEventId.AmbientTransactionWarning))
            .Options;

        var context = new AppDbContext(options);

        context.Database.OpenConnection();
        context.Database.EnsureCreated();

        return context;
    }

    private static async Task<Categoria> CrearCategoria(
        AppDbContext context,
        string nombre = "Electrónica")
    {
        var categoria = new Categoria
        {
            Nombre = nombre
        };

        context.Categorias.Add(categoria);
        await context.SaveChangesAsync();

        return categoria;
    }

    private static async Task<Producto> CrearProducto(
        AppDbContext context,
        int categoriaId,
        string nombre = "Laptop")
    {
        var producto = new Producto
        {
            Nombre = nombre,
            Precio = 15000,
            Descripcion = "Producto de prueba",
            CategoriaId = categoriaId
        };

        context.Productos.Add(producto);
        await context.SaveChangesAsync();

        return producto;
    }

    // PRODUCTOS

    [Fact]
    public async Task GetProductos_SinProductos_DevuelveOk()
    {
        using var context = CrearContexto();
        var controller = new ProductosController(context);

        var resultado = await controller.GetProductos();

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(200, ok.StatusCode ?? 200);
    }

    [Fact]
    public async Task GetProductos_ConProductos_DevuelveOk()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        await CrearProducto(context, categoria.Id);

        var controller = new ProductosController(context);

        var resultado = await controller.GetProductos();

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task GetProducto_Existente_DevuelveOk()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        var producto = await CrearProducto(context, categoria.Id);

        var controller = new ProductosController(context);

        var resultado = await controller.GetProducto(producto.Id);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task GetProducto_Inexistente_DevuelveNotFound()
    {
        using var context = CrearContexto();
        var controller = new ProductosController(context);

        var resultado = await controller.GetProducto(999);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task CreateProducto_CategoriaExistente_CreaProducto()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        var controller = new ProductosController(context);

        var producto = new Producto
        {
            Nombre = "Teclado",
            Precio = 500,
            Descripcion = "Teclado mecánico",
            CategoriaId = categoria.Id
        };

        var resultado = await controller.CreateProducto(producto);

        Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(1, await context.Productos.CountAsync());
    }

    [Fact]
    public async Task CreateProducto_CategoriaInexistente_DevuelveBadRequest()
    {
        using var context = CrearContexto();
        var controller = new ProductosController(context);

        var producto = new Producto
        {
            Nombre = "Monitor",
            Precio = 3000,
            Descripcion = "Monitor de prueba",
            CategoriaId = 999
        };

        var resultado = await controller.CreateProducto(producto);

        Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(0, await context.Productos.CountAsync());
    }

    [Fact]
    public async Task UpdateProducto_Existente_ActualizaDatos()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        var producto = await CrearProducto(context, categoria.Id);
        var controller = new ProductosController(context);

        var actualizado = new Producto
        {
            Nombre = "Laptop actualizada",
            Precio = 18000,
            Descripcion = "Descripción nueva",
            CategoriaId = categoria.Id
        };

        var resultado = await controller.UpdateProducto(
            producto.Id,
            actualizado);

        Assert.IsType<OkObjectResult>(resultado);

        var guardado = await context.Productos.FindAsync(producto.Id);
        Assert.NotNull(guardado);
        Assert.Equal("Laptop actualizada", guardado.Nombre);
        Assert.Equal(18000, guardado.Precio);
    }

    [Fact]
    public async Task UpdateProducto_Inexistente_DevuelveNotFound()
    {
        using var context = CrearContexto();
        var controller = new ProductosController(context);

        var resultado = await controller.UpdateProducto(
            999,
            new Producto { Nombre = "No existe" });

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task DeleteProducto_Existente_EliminaProducto()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        var producto = await CrearProducto(context, categoria.Id);
        var controller = new ProductosController(context);

        var resultado = await controller.DeleteProducto(producto.Id);

        Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(0, await context.Productos.CountAsync());
    }

    [Fact]
    public async Task DeleteProducto_Inexistente_DevuelveNotFound()
    {
        using var context = CrearContexto();
        var controller = new ProductosController(context);

        var resultado = await controller.DeleteProducto(999);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    // CATEGORÍAS

    [Fact]
    public async Task GetCategorias_SinCategorias_DevuelveOk()
    {
        using var context = CrearContexto();
        var controller = new CategoriasController(context);

        var resultado = await controller.GetCategorias();

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task GetCategorias_ConCategorias_DevuelveOk()
    {
        using var context = CrearContexto();
        await CrearCategoria(context);
        var controller = new CategoriasController(context);

        var resultado = await controller.GetCategorias();

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task GetCategoria_Existente_DevuelveOk()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        var controller = new CategoriasController(context);

        var resultado = await controller.GetCategoria(categoria.Id);

        Assert.IsType<OkObjectResult>(resultado);
    }

    [Fact]
    public async Task GetCategoria_Inexistente_DevuelveNotFound()
    {
        using var context = CrearContexto();
        var controller = new CategoriasController(context);

        var resultado = await controller.GetCategoria(999);

        Assert.IsType<NotFoundObjectResult>(resultado);
    }

    [Fact]
    public async Task CreateCategoria_CategoriaValida_CreaCategoria()
    {
        using var context = CrearContexto();
        var controller = new CategoriasController(context);

        var categoria = new Categoria
        {
            Nombre = "Accesorios"
        };

        var resultado = await controller.CreateCategoria(categoria);

        Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(1, await context.Categorias.CountAsync());
    }

    // BASE DE DATOS

    [Fact]
    public async Task BackupDatabase_SinArchivo_DevuelveNotFound()
    {
        using var context = CrearContexto();

        var directorio = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        Directory.CreateDirectory(directorio);

        try
        {
            var environment = new TestWebHostEnvironment
            {
                ContentRootPath = directorio
            };

            var controller = new DatabaseController(
                context,
                environment);

            var resultado = await controller.BackupDatabase();

            Assert.IsType<NotFoundObjectResult>(resultado);
        }
        finally
        {
            Directory.Delete(directorio, true);
        }
    }

    [Fact]
    public async Task ClearDatabase_ConDatos_EliminaRegistros()
    {
        using var context = CrearContexto();
        var categoria = await CrearCategoria(context);
        await CrearProducto(context, categoria.Id);

        var environment = new TestWebHostEnvironment();
        var controller = new DatabaseController(context, environment);

        var resultado = await controller.ClearDatabase();

        Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(0, await context.Productos.CountAsync());
        Assert.Equal(0, await context.Categorias.CountAsync());
    }
    [Fact]
    public async Task BackupDatabase_ConArchivo_CreaCopiaDeSeguridad()
    {
        using var context = CrearContexto();

        var directorio = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString()
        );

        Directory.CreateDirectory(directorio);

        try
        {
            var databasePath = Path.Combine(
                directorio,
                "database.db"
            );

            await File.WriteAllTextAsync(
                databasePath,
                "Contenido de prueba"
            );

            var environment = new TestWebHostEnvironment
            {
                ContentRootPath = directorio
            };

            var controller = new DatabaseController(
                context,
                environment
            );

            var resultado = await controller.BackupDatabase();

            Assert.IsType<OkObjectResult>(resultado);

            var backupDirectory = Path.Combine(
                directorio,
                "backups"
            );

            Assert.True(Directory.Exists(backupDirectory));

            var archivos = Directory.GetFiles(
                backupDirectory,
                "*.db"
            );

            Assert.Single(archivos);

            var contenido = await File.ReadAllTextAsync(
                archivos[0]
            );

            Assert.Equal("Contenido de prueba", contenido);
        }
        finally
        {
            Directory.Delete(directorio, true);
        }
    }

    [Fact]
    public async Task BackupDatabase_ErrorAlCrearDirectorio_DevuelveError500()
    {
        using var context = CrearContexto();

        var directorio = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString()
        );

        Directory.CreateDirectory(directorio);

        try
        {
            var databasePath = Path.Combine(
                directorio,
                "database.db"
            );

            await File.WriteAllTextAsync(
                databasePath,
                "Contenido de prueba"
            );

            // Se crea un archivo llamado "backups".
            // Esto impide crear un directorio con ese mismo nombre.
            var backupPath = Path.Combine(
                directorio,
                "backups"
            );

            await File.WriteAllTextAsync(
                backupPath,
                "Archivo que provoca el error"
            );

            var environment = new TestWebHostEnvironment
            {
                ContentRootPath = directorio
            };

            var controller = new DatabaseController(
                context,
                environment
            );

            var resultado = await controller.BackupDatabase();

            var error = Assert.IsType<ObjectResult>(resultado);

            Assert.Equal(500, error.StatusCode);
        }
        finally
        {
            Directory.Delete(directorio, true);
        }
    }

    [Fact]
    public async Task ClearDatabase_ErrorEnTabla_DevuelveError500()
    {
        using var context = CrearContexto();

        var environment = new TestWebHostEnvironment();

        var controller = new DatabaseController(
            context,
            environment
        );

        // Eliminamos la tabla para provocar un error controlado.
        await context.Database.ExecuteSqlRawAsync(
            "DROP TABLE Productos"
        );

        var resultado = await controller.ClearDatabase();

        var error = Assert.IsType<ObjectResult>(resultado);

        Assert.Equal(500, error.StatusCode);
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "WebApp.Tests";
        public string EnvironmentName { get; set; } = "Testing";
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider
        {
            get; set;
        } = new Microsoft.Extensions.FileProviders.NullFileProvider();

        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider
        {
            get; set;
        } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}

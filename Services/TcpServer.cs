using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WebApp.Data;
using WebApp.Models;

namespace WebApp.Services;

public class TcpServer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TcpServer> _logger;
    private TcpListener? _listener;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };

    public TcpServer(
        IServiceScopeFactory scopeFactory,
        ILogger<TcpServer> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _listener = new TcpListener(IPAddress.Any, 6061);
        _listener.Start();

        _logger.LogInformation(
            "Servidor TCP escuchando en el puerto 6061.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(
                    stoppingToken);

                _ = HandleClientAsync(client, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // El servicio se está deteniendo.
        }
        catch (ObjectDisposedException)
        {
            // El listener se cerró al detener el servicio.
        }
        finally
        {
            _listener.Stop();
        }
    }

    private async Task HandleClientAsync(
        TcpClient client,
        CancellationToken stoppingToken)
    {
        using (client)
        {
            try
            {
                using NetworkStream stream = client.GetStream();

                using var reader = new StreamReader(
                    stream,
                    Encoding.UTF8,
                    leaveOpen: true);

                using var writer = new StreamWriter(
                    stream,
                    new UTF8Encoding(false),
                    leaveOpen: true)
                {
                    AutoFlush = true
                };

                string? line;

                while (!stoppingToken.IsCancellationRequested &&
                       (line = await reader.ReadLineAsync(
                           stoppingToken)) != null)
                {
                    string response;

                    try
                    {
                        response = await ProcessMessageAsync(
                            line,
                            stoppingToken);
                    }
                    catch (JsonException)
                    {
                        response = JsonSerializer.Serialize(new
                        {
                            statusCode = 400,
                            error = "El mensaje recibido no contiene JSON valido."
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Error procesando mensaje TCP.");

                        response = JsonSerializer.Serialize(new
                        {
                            statusCode = 500,
                            error = "Error interno al procesar la solicitud."
                        });
                    }

                    await writer.WriteLineAsync(response);
                }
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Se cerro una conexion TCP durante la comunicacion.");
            }
            catch (OperationCanceledException)
            {
                // Se canceló la conexión al detener la aplicación.
            }
        }
    }

    private async Task<string> ProcessMessageAsync(
        string message,
        CancellationToken cancellationToken)
    {
        using JsonDocument document = JsonDocument.Parse(message);

        JsonElement root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            return JsonSerializer.Serialize(new
            {
                statusCode = 400,
                error = "El mensaje debe ser un objeto JSON."
            });
        }

        if (root.TryGetProperty("insert", out JsonElement insertElement))
        {
            Producto? producto = insertElement.Deserialize<Producto>(
                JsonOptions);

            if (producto == null)
            {
                return JsonSerializer.Serialize(new
                {
                    statusCode = 400,
                    error = "No se proporcionaron datos del producto."
                });
            }

            if (string.IsNullOrWhiteSpace(producto.Nombre) ||
                producto.Precio < 0 ||
                producto.CategoriaId <= 0)
            {
                return JsonSerializer.Serialize(new
                {
                    statusCode = 400,
                    error = "El producto debe tener nombre, precio valido y CategoriaId."
                });
            }

            producto.Id = 0;
            producto.Categoria = null;

            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            bool categoriaExiste = await db.Categorias.AnyAsync(
                c => c.Id == producto.CategoriaId,
                cancellationToken);

            if (!categoriaExiste)
            {
                return JsonSerializer.Serialize(new
                {
                    statusCode = 400,
                    error = "La categoria indicada no existe."
                });
            }

            db.Productos.Add(producto);

            await db.SaveChangesAsync(cancellationToken);

            return JsonSerializer.Serialize(new
            {
                statusCode = 200,
                data = producto
            }, JsonOptions);
        }

        if (root.TryGetProperty("get", out JsonElement getElement))
        {
            int id;

            if (getElement.ValueKind == JsonValueKind.Number &&
                getElement.TryGetInt32(out int numericId))
            {
                id = numericId;
            }
            else if (getElement.ValueKind == JsonValueKind.Object &&
                     getElement.TryGetProperty("id", out JsonElement idElement) &&
                     idElement.TryGetInt32(out int objectId))
            {
                id = objectId;
            }
            else
            {
                return JsonSerializer.Serialize(new
                {
                    statusCode = 400,
                    error = "get debe contener el ID numerico del producto."
                });
            }

            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            Producto? producto = await db.Productos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Id == id,
                    cancellationToken);

            if (producto == null)
            {
                return JsonSerializer.Serialize(new
                {
                    statusCode = 404,
                    error = "Producto no encontrado."
                });
            }

            return JsonSerializer.Serialize(new
            {
                statusCode = 200,
                data = producto
            }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            statusCode = 400,
            error = "Operacion no reconocida. Usa insert o get."
        });
    }

    public override void Dispose()
    {
        _listener?.Stop();
        base.Dispose();
    }
}

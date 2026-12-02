using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebApp.Data;
using WebApp.Models;
using WebApp.Services;
using Xunit;

namespace WebApp.Tests;

public class TcpServerTests
{
[Fact]
public async Task TcpServer_ProcesaOperacionesYMensajesInvalidos()
{
var directorio = Path.Combine(
Path.GetTempPath(),
Guid.NewGuid().ToString("N"));

    Directory.CreateDirectory(directorio);
    var databasePath = Path.Combine(
        directorio,
        "test.db");
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite($"Data Source={databasePath}"));
int categoriaId;   
 await using (var provider = services.BuildServiceProvider())
    {
        var server = new TcpServer(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<TcpServer>>());
        try
        {
            using (var scope = provider.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.EnsureCreatedAsync();

    var categoria = new Categoria
    {
        Nombre = "Electrónica"
    };

    db.Categorias.Add(categoria);

    await db.SaveChangesAsync();

    categoriaId = categoria.Id;
}
            await server.StartAsync(CancellationToken.None);

            TcpClient? client = null;

            for (int intento = 0; intento < 50; intento++)
            {
                var candidato = new TcpClient();

                try
                {
                    await candidato.ConnectAsync(
                        System.Net.IPAddress.Loopback,
                        6061);

                    client = candidato;
                    break;
                }
                catch (SocketException)
                {
                    candidato.Dispose();
                    await Task.Delay(100);
                }
            }

            Assert.NotNull(client);

            using (client)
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
            async Task<JsonDocument> Enviar(string mensaje)
            {
                await writer.WriteLineAsync(mensaje);
                var respuesta = await reader.ReadLineAsync();
                Assert.NotNull(respuesta);
                return JsonDocument.Parse(respuesta!);
            }
            // 1. JSON inválido.
            using (var respuesta = await Enviar("esto no es JSON"))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 2. La raíz del JSON no es un objeto.
            using (var respuesta = await Enviar("[]"))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 3. Insertar un producto nulo.
            using (var respuesta = await Enviar(
                """{"insert":null}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 4. Producto con nombre inválido.
            using (var respuesta = await Enviar(
                """{"insert":{"Nombre":" ","Precio":100,"CategoriaId":1}}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 5. Producto con precio negativo.
            using (var respuesta = await Enviar(
                """{"insert":{"Nombre":"Laptop","Precio":-10,"CategoriaId":1}}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 6. Producto con categoría inexistente.
            using (var respuesta = await Enviar(
                """{"insert":{"Nombre":"Laptop","Precio":100,"CategoriaId":999}}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
// 7. Insertar correctamente un producto.
var mensajeInsertar =
    "{\"insert\":{\"Nombre\":\"Teclado\",\"Precio\":500,\"Descripcion\":\"Teclado de prueba\",\"CategoriaId\":"
    + categoriaId + "}}";

using (var respuesta = await Enviar(mensajeInsertar))
{
    var statusCode = respuesta.RootElement
        .GetProperty("statusCode")
        .GetInt32();

    Assert.True(
        statusCode == 200,
        $"La inserción falló. Respuesta del servidor: {respuesta.RootElement}");
}
            // 8. Consultar el producto mediante un ID numérico.
            using (var respuesta = await Enviar(
                """{"get":1}"""))
            {
                Assert.Equal(
                    200,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 9. Consultar mediante un objeto con ID.
            using (var respuesta = await Enviar(
                """{"get":{"id":1}}"""))
            {
                Assert.Equal(
                    200,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 10. Consultar un producto inexistente.
            using (var respuesta = await Enviar(
                """{"get":999}"""))
            {
                Assert.Equal(
                    404,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 11. Solicitud GET con formato de ID inválido.
            using (var respuesta = await Enviar(
                """{"get":"abc"}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
            // 12. Operación desconocida.
            using (var respuesta = await Enviar(
                """{"buscar":1}"""))
            {
                Assert.Equal(
                    400,
                    respuesta.RootElement
                        .GetProperty("statusCode")
                        .GetInt32());
            }
        }
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
            server.Dispose();
        }
    }
    Directory.Delete(directorio, true);
}

}

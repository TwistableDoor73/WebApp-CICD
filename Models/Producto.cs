namespace WebApp.Models;

public class Producto
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public decimal Precio { get; set; }

    public string Descripcion { get; set; } = string.Empty;

    public int CategoriaId { get; set; }

    public Categoria? Categoria { get; set; }
}

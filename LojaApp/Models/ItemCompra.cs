using SQLite;

namespace LojaApp.Models;

public class ItemCompra
{
    [PrimaryKey, AutoIncrement]
    public int CodigoItem { get; set; }

    [Indexed]
    public int CodigoProduto { get; set; }

    [Indexed]
    public int CodigoCompra { get; set; }

    public int Quantidade { get; set; }

    public decimal ValorParcial { get; set; }

    [Ignore]
    public string NomeProduto { get; set; } = string.Empty;

    [Ignore]
    public decimal PrecoUnitario => Quantidade > 0 ? ValorParcial / Quantidade : 0;
}

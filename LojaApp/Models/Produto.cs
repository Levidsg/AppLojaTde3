using SQLite;

namespace LojaApp.Models;

public class Produto
{
    [PrimaryKey, AutoIncrement]
    public int CodigoProduto { get; set; }

    [MaxLength(50), NotNull]
    public string NomeProduto { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Tipo { get; set; } = string.Empty;

    public decimal Preco { get; set; }

    public int QtdEstoque { get; set; }

    [Ignore]
    public string Descricao => $"{NomeProduto} - R$ {Preco:N2} (estoque: {QtdEstoque})";
}

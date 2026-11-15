using SQLite;

namespace LojaApp.Models;

public class Cliente
{
    [PrimaryKey, AutoIncrement]
    public int CodigoCliente { get; set; }

    [MaxLength(50), NotNull]
    public string Nome { get; set; } = string.Empty;

    // INT(10) pode passar do limite do int de 32 bits, por isso long
    public long RG { get; set; }

    [MaxLength(14)]
    public string Telefone { get; set; } = string.Empty;
}

using System.Globalization;
using LojaApp.Models;

namespace LojaApp.Services;

/// <summary>Validações feitas no back-end de cada página, antes de acessar o banco.</summary>
public static class Validador
{
    public static (List<string> Erros, Cliente? Cliente) ValidarCliente(
        int codigo, string? nome, string? rg, string? telefone)
    {
        var erros = new List<string>();

        nome = (nome ?? string.Empty).Trim();
        if (nome.Length < 3) erros.Add("O nome deve ter pelo menos 3 caracteres.");
        else if (nome.Length > 50) erros.Add("O nome deve ter no máximo 50 caracteres.");

        rg = (rg ?? string.Empty).Trim();
        long rgNumero = 0;
        if (rg.Length == 0) erros.Add("Informe o RG.");
        else if (!rg.All(char.IsAsciiDigit)) erros.Add("O RG deve conter somente números.");
        else if (rg.Length < 5 || rg.Length > 10) erros.Add("O RG deve ter entre 5 e 10 dígitos.");
        else rgNumero = long.Parse(rg);

        var digitos = new string((telefone ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        var telefoneFormatado = string.Empty;
        if (digitos.Length is not (10 or 11))
            erros.Add("O telefone deve ter DDD + 8 ou 9 dígitos.");
        else
            telefoneFormatado = FormatarTelefone(digitos);

        if (erros.Count > 0) return (erros, null);

        return (erros, new Cliente
        {
            CodigoCliente = codigo,
            Nome = nome,
            RG = rgNumero,
            Telefone = telefoneFormatado
        });
    }

    public static (List<string> Erros, Produto? Produto) ValidarProduto(
        int codigo, string? nome, string? tipo, string? preco, string? estoque)
    {
        var erros = new List<string>();

        nome = (nome ?? string.Empty).Trim();
        if (nome.Length == 0) erros.Add("Informe o nome do produto.");
        else if (nome.Length > 50) erros.Add("O nome do produto deve ter no máximo 50 caracteres.");

        tipo = (tipo ?? string.Empty).Trim();
        if (tipo.Length == 0) erros.Add("Informe o tipo do produto.");
        else if (tipo.Length > 50) erros.Add("O tipo deve ter no máximo 50 caracteres.");

        decimal precoValor = 0;
        if (!TentarDecimal(preco, out precoValor) || precoValor <= 0)
            erros.Add("Informe um preço válido maior que zero (ex.: 19,90).");
        else if (precoValor > 9_999_999m)
            erros.Add("O preço informado é alto demais.");

        int estoqueValor = 0;
        if (!int.TryParse((estoque ?? string.Empty).Trim(), out estoqueValor) || estoqueValor < 0)
            erros.Add("Informe uma quantidade em estoque inteira (0 ou mais).");

        if (erros.Count > 0) return (erros, null);

        return (erros, new Produto
        {
            CodigoProduto = codigo,
            NomeProduto = nome,
            Tipo = tipo,
            Preco = Math.Round(precoValor, 2),
            QtdEstoque = estoqueValor
        });
    }

    public static (string? Erro, int Quantidade) ValidarQuantidade(string? texto, int disponivel, string nomeProduto)
    {
        if (!int.TryParse((texto ?? string.Empty).Trim(), out var qtd) || qtd <= 0)
            return ("Informe uma quantidade inteira maior que zero.", 0);

        if (qtd > disponivel)
            return ($"Estoque insuficiente para \"{nomeProduto}\". Disponível: {disponivel}.", 0);

        return (null, qtd);
    }

    public static List<string> ValidarCompra(Cliente? cliente, DateTime data, IReadOnlyCollection<ItemCompra> itens)
    {
        var erros = new List<string>();

        if (cliente is null) erros.Add("Selecione o cliente da compra.");
        if (data.Date > DateTime.Today) erros.Add("A data da compra não pode ser futura.");
        if (itens.Count == 0) erros.Add("Adicione pelo menos um item à compra.");
        if (itens.Any(i => i.Quantidade <= 0)) erros.Add("Todos os itens devem ter quantidade maior que zero.");

        return erros;
    }

    public static bool TentarDecimal(string? texto, out decimal valor)
    {
        valor = 0;
        texto = (texto ?? string.Empty).Replace("R$", "").Trim();
        if (texto.Length == 0) return false;

        // "1.234,50" (pt-BR) -> "1234.50" ; "10.5" já está no formato certo
        var normalizado = texto.Contains(',') ? texto.Replace(".", "").Replace(",", ".") : texto;

        return decimal.TryParse(normalizado,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out valor);
    }

    private static string FormatarTelefone(string d) => d.Length == 11
        ? $"({d[..2]}){d.Substring(2, 5)}-{d.Substring(7)}"
        : $"({d[..2]}){d.Substring(2, 4)}-{d.Substring(6)}";
}

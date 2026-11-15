using LojaApp.Models;
using SQLite;

namespace LojaApp.Services;

public class DatabaseService
{
    private readonly SQLiteAsyncConnection _db;
    private bool _inicializado;

    public DatabaseService(string caminhoBanco)
    {
        _db = new SQLiteAsyncConnection(caminhoBanco);
    }

    private async Task InitAsync()
    {
        if (_inicializado) return;
        await _db.CreateTableAsync<Cliente>();
        await _db.CreateTableAsync<Produto>();
        await _db.CreateTableAsync<Compra>();
        await _db.CreateTableAsync<ItemCompra>();
        _inicializado = true;
    }

    // ===================== CLIENTE =====================

    public async Task<List<Cliente>> ListarClientesAsync()
    {
        await InitAsync();
        return await _db.Table<Cliente>().OrderBy(c => c.Nome).ToListAsync();
    }

    public async Task<bool> RgJaExisteAsync(long rg, int codigoIgnorar)
    {
        await InitAsync();
        var qtd = await _db.Table<Cliente>()
            .Where(c => c.RG == rg && c.CodigoCliente != codigoIgnorar)
            .CountAsync();
        return qtd > 0;
    }

    public async Task SalvarClienteAsync(Cliente cliente)
    {
        await InitAsync();
        if (cliente.CodigoCliente == 0) await _db.InsertAsync(cliente);
        else await _db.UpdateAsync(cliente);
    }

    public async Task ExcluirClienteAsync(int codigoCliente)
    {
        await InitAsync();
        var qtd = await _db.Table<Compra>().Where(c => c.CodigoCliente == codigoCliente).CountAsync();
        if (qtd > 0)
            throw new InvalidOperationException($"O cliente possui {qtd} compra(s) registrada(s). Exclua as compras primeiro.");

        await _db.DeleteAsync<Cliente>(codigoCliente);
    }

    // ===================== PRODUTO =====================

    public async Task<List<Produto>> ListarProdutosAsync()
    {
        await InitAsync();
        return await _db.Table<Produto>().OrderBy(p => p.NomeProduto).ToListAsync();
    }

    public async Task SalvarProdutoAsync(Produto produto)
    {
        await InitAsync();
        if (produto.CodigoProduto == 0) await _db.InsertAsync(produto);
        else await _db.UpdateAsync(produto);
    }

    public async Task ExcluirProdutoAsync(int codigoProduto)
    {
        await InitAsync();
        var qtd = await _db.Table<ItemCompra>().Where(i => i.CodigoProduto == codigoProduto).CountAsync();
        if (qtd > 0)
            throw new InvalidOperationException($"O produto está em {qtd} item(ns) de compra. Exclua ou altere essas compras primeiro.");

        await _db.DeleteAsync<Produto>(codigoProduto);
    }

    // ===================== COMPRA / ITEM COMPRA =====================

    public async Task<List<Compra>> ListarComprasAsync()
    {
        await InitAsync();
        var compras = await _db.Table<Compra>().OrderByDescending(c => c.DataCompra).ToListAsync();
        var clientes = await _db.Table<Cliente>().ToListAsync();

        foreach (var compra in compras)
        {
            compra.NomeCliente = clientes
                .FirstOrDefault(c => c.CodigoCliente == compra.CodigoCliente)?.Nome ?? "(cliente removido)";
        }
        return compras;
    }

    public async Task<List<ItemCompra>> ListarItensDaCompraAsync(int codigoCompra)
    {
        await InitAsync();
        var itens = await _db.Table<ItemCompra>().Where(i => i.CodigoCompra == codigoCompra).ToListAsync();
        var produtos = await _db.Table<Produto>().ToListAsync();

        foreach (var item in itens)
        {
            item.NomeProduto = produtos
                .FirstOrDefault(p => p.CodigoProduto == item.CodigoProduto)?.NomeProduto ?? "(produto removido)";
        }
        return itens;
    }

    /// <summary>
    /// Salva (insere ou atualiza) a compra e todos os itens em uma única transação.
    /// Ajusta o estoque dos produtos. Se algo falhar, nada é gravado.
    /// </summary>
    public async Task SalvarCompraAsync(Compra compra, List<ItemCompra> itens)
    {
        await InitAsync();

        await _db.RunInTransactionAsync(conn =>
        {
            var idCompra = compra.CodigoCompra;

            if (idCompra != 0)
            {
                // Edição: devolve ao estoque os itens antigos e apaga todos
                var antigos = conn.Table<ItemCompra>().Where(i => i.CodigoCompra == idCompra).ToList();
                foreach (var antigo in antigos)
                {
                    var p = conn.Find<Produto>(antigo.CodigoProduto);
                    if (p != null)
                    {
                        p.QtdEstoque += antigo.Quantidade;
                        conn.Update(p);
                    }
                    conn.Delete(antigo);
                }
                conn.Update(compra);
            }
            else
            {
                conn.Insert(compra); // preenche CodigoCompra
            }

            foreach (var item in itens)
            {
                var produto = conn.Find<Produto>(item.CodigoProduto)
                    ?? throw new InvalidOperationException("Um dos produtos da compra não existe mais.");

                if (produto.QtdEstoque < item.Quantidade)
                    throw new InvalidOperationException(
                        $"Estoque insuficiente para \"{produto.NomeProduto}\". Disponível: {produto.QtdEstoque}.");

                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);

                conn.Insert(new ItemCompra
                {
                    CodigoCompra = compra.CodigoCompra,
                    CodigoProduto = item.CodigoProduto,
                    Quantidade = item.Quantidade,
                    ValorParcial = item.ValorParcial
                });
            }
        });
    }

    /// <summary>Exclui a compra e seus itens, devolvendo as quantidades ao estoque.</summary>
    public async Task ExcluirCompraAsync(int codigoCompra)
    {
        await InitAsync();

        await _db.RunInTransactionAsync(conn =>
        {
            var itens = conn.Table<ItemCompra>().Where(i => i.CodigoCompra == codigoCompra).ToList();
            foreach (var item in itens)
            {
                var p = conn.Find<Produto>(item.CodigoProduto);
                if (p != null)
                {
                    p.QtdEstoque += item.Quantidade;
                    conn.Update(p);
                }
                conn.Delete(item);
            }
            conn.Delete<Compra>(codigoCompra);
        });
    }
}

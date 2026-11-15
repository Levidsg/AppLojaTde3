using LojaApp.Models;
using LojaApp.Services;

namespace LojaApp.Pages;

public partial class CompraFormPage : ContentPage
{
    private readonly Compra? _compra;                       // null = nova compra
    private List<Cliente> _clientes = new();
    private List<Produto> _produtos = new();
    private readonly List<ItemCompra> _itens = new();
    private readonly Dictionary<int, int> _qtdOriginal = new(); // produto -> qtd já reservada nesta compra
    private bool _carregado;

    public CompraFormPage(Compra? compra = null)
    {
        InitializeComponent();
        _compra = compra;

        DpData.MaximumDate = DateTime.Today;
        DpData.Date = compra?.DataCompra.Date ?? DateTime.Today;
        LblTitulo.Text = compra is null ? "Nova compra" : $"Editando compra #{compra.CodigoCompra}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_carregado) return;
        _carregado = true;

        try
        {
            _clientes = await App.Db.ListarClientesAsync();
            _produtos = await App.Db.ListarProdutosAsync();
            PkCliente.ItemsSource = _clientes;
            PkProduto.ItemsSource = _produtos;

            if (_compra is not null)
            {
                PkCliente.SelectedItem = _clientes.FirstOrDefault(c => c.CodigoCliente == _compra.CodigoCliente);

                var itens = await App.Db.ListarItensDaCompraAsync(_compra.CodigoCompra);
                foreach (var item in itens)
                {
                    _itens.Add(item);
                    _qtdOriginal[item.CodigoProduto] = item.Quantidade;
                }
            }

            AtualizarItens();

            if (_clientes.Count == 0 || _produtos.Count == 0)
                await DisplayAlert("Atenção",
                    "Cadastre pelo menos um cliente e um produto antes de registrar uma compra.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao carregar dados: {ex.Message}", "OK");
        }
    }

    // Estoque que pode ser usado nesta compra (estoque atual + o que ela já tinha reservado)
    private int EstoqueDisponivel(Produto p)
        => p.QtdEstoque + (_qtdOriginal.TryGetValue(p.CodigoProduto, out var q) ? q : 0);

    private void AtualizarItens()
    {
        BindableLayout.SetItemsSource(ListaItens, _itens.ToList());
        var total = _itens.Sum(i => i.ValorParcial);
        LblTotal.Text = $"Total: R$ {total:N2}";
    }

    private async void OnAdicionarItemClicked(object? sender, EventArgs e)
    {
        if (PkProduto.SelectedItem is not Produto produto)
        {
            await DisplayAlert("Atenção", "Selecione um produto.", "OK");
            return;
        }

        if (_itens.Any(i => i.CodigoProduto == produto.CodigoProduto))
        {
            await DisplayAlert("Atenção", "Esse produto já está na compra. Use \"Alterar qtd\".", "OK");
            return;
        }

        var (erro, qtd) = Validador.ValidarQuantidade(EntQuantidade.Text, EstoqueDisponivel(produto), produto.NomeProduto);
        if (erro is not null)
        {
            await DisplayAlert("Dados inválidos", erro, "OK");
            return;
        }

        _itens.Add(new ItemCompra
        {
            CodigoProduto = produto.CodigoProduto,
            NomeProduto = produto.NomeProduto,
            Quantidade = qtd,
            ValorParcial = Math.Round(produto.Preco * qtd, 2)
        });

        EntQuantidade.Text = string.Empty;
        PkProduto.SelectedItem = null;
        AtualizarItens();
    }

    private async void OnAlterarItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not ItemCompra item) return;

        var produto = _produtos.FirstOrDefault(p => p.CodigoProduto == item.CodigoProduto);
        if (produto is null)
        {
            await DisplayAlert("Atenção", "Este produto não existe mais.", "OK");
            return;
        }

        var texto = await DisplayPromptAsync("Alterar quantidade",
            $"Nova quantidade para \"{item.NomeProduto}\":",
            accept: "OK", cancel: "Cancelar",
            keyboard: Keyboard.Numeric,
            initialValue: item.Quantidade.ToString());

        if (texto is null) return; // cancelou

        var (erro, qtd) = Validador.ValidarQuantidade(texto, EstoqueDisponivel(produto), item.NomeProduto);
        if (erro is not null)
        {
            await DisplayAlert("Dados inválidos", erro, "OK");
            return;
        }

        var precoUnitario = item.PrecoUnitario;
        item.Quantidade = qtd;
        item.ValorParcial = Math.Round(precoUnitario * qtd, 2);
        AtualizarItens();
    }

    private async void OnRemoverItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not ItemCompra item) return;

        var confirmar = await DisplayAlert("Remover item",
            $"Remover \"{item.NomeProduto}\" da compra?", "Sim", "Não");
        if (!confirmar) return;

        _itens.Remove(item);
        AtualizarItens();
    }

    private async void OnSalvarClicked(object? sender, EventArgs e)
    {
        try
        {
            var cliente = PkCliente.SelectedItem as Cliente;
            var data = ((DateTime?)DpData.Date ?? DateTime.Today).Date;

            var erros = Validador.ValidarCompra(cliente, data, _itens);
            if (erros.Count > 0 || cliente is null)
            {
                await DisplayAlert("Dados inválidos", string.Join("\n", erros), "OK");
                return;
            }

            var compra = new Compra
            {
                CodigoCompra = _compra?.CodigoCompra ?? 0,
                CodigoCliente = cliente.CodigoCliente,
                DataCompra = data,
                ValorTotal = Math.Round(_itens.Sum(i => i.ValorParcial), 2)
            };

            await App.Db.SalvarCompraAsync(compra, _itens);

            await DisplayAlert("Sucesso", "Compra salva com sucesso!", "OK");
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("Não foi possível salvar", ex.Message, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao salvar: {ex.Message}", "OK");
        }
    }

    private async void OnCancelarClicked(object? sender, EventArgs e)
        => await Navigation.PopAsync();
}

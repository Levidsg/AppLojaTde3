using System.Globalization;
using LojaApp.Models;
using LojaApp.Services;

namespace LojaApp.Pages;

public partial class ProdutosPage : ContentPage
{
    private Produto? _selecionado;

    public ProdutosPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarListaAsync();
    }

    private async Task CarregarListaAsync()
    {
        try
        {
            ListaProdutos.ItemsSource = await App.Db.ListarProdutosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao carregar produtos: {ex.Message}", "OK");
        }
    }

    private void LimparFormulario()
    {
        _selecionado = null;
        EntNome.Text = string.Empty;
        EntTipo.Text = string.Empty;
        EntPreco.Text = string.Empty;
        EntEstoque.Text = string.Empty;
        LblTitulo.Text = "Novo produto";
        BtnExcluir.IsEnabled = false;
        ListaProdutos.SelectedItem = null;
    }

    private void OnSelecionado(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Produto produto) return;

        _selecionado = produto;
        EntNome.Text = produto.NomeProduto;
        EntTipo.Text = produto.Tipo;
        EntPreco.Text = produto.Preco.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        EntEstoque.Text = produto.QtdEstoque.ToString();
        LblTitulo.Text = $"Editando produto #{produto.CodigoProduto}";
        BtnExcluir.IsEnabled = true;
    }

    private void OnLimparClicked(object? sender, EventArgs e) => LimparFormulario();

    private async void OnSalvarClicked(object? sender, EventArgs e)
    {
        try
        {
            var (erros, produto) = Validador.ValidarProduto(
                _selecionado?.CodigoProduto ?? 0,
                EntNome.Text, EntTipo.Text, EntPreco.Text, EntEstoque.Text);

            if (erros.Count > 0 || produto is null)
            {
                await DisplayAlert("Dados inválidos", string.Join("\n", erros), "OK");
                return;
            }

            await App.Db.SalvarProdutoAsync(produto);
            await DisplayAlert("Sucesso", "Produto salvo com sucesso!", "OK");

            LimparFormulario();
            await CarregarListaAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao salvar: {ex.Message}", "OK");
        }
    }

    private async void OnExcluirClicked(object? sender, EventArgs e)
    {
        if (_selecionado is null)
        {
            await DisplayAlert("Atenção", "Selecione um produto na lista.", "OK");
            return;
        }

        var confirmar = await DisplayAlert("Confirmar exclusão",
            $"Excluir o produto \"{_selecionado.NomeProduto}\"?", "Sim", "Não");
        if (!confirmar) return;

        try
        {
            await App.Db.ExcluirProdutoAsync(_selecionado.CodigoProduto);
            LimparFormulario();
            await CarregarListaAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("Não foi possível excluir", ex.Message, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao excluir: {ex.Message}", "OK");
        }
    }
}

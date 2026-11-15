using LojaApp.Models;

namespace LojaApp.Pages;

public partial class ComprasPage : ContentPage
{
    private Compra? _selecionada;

    public ComprasPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarAsync();
    }

    private async Task CarregarAsync()
    {
        try
        {
            _selecionada = null;
            ListaCompras.ItemsSource = await App.Db.ListarComprasAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao carregar compras: {ex.Message}", "OK");
        }
    }

    private void OnSelecionada(object? sender, SelectionChangedEventArgs e)
        => _selecionada = e.CurrentSelection.FirstOrDefault() as Compra;

    private async void OnNovaClicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new CompraFormPage());

    private async void OnEditarClicked(object? sender, EventArgs e)
    {
        if (_selecionada is null)
        {
            await DisplayAlert("Atenção", "Selecione uma compra na lista.", "OK");
            return;
        }
        await Navigation.PushAsync(new CompraFormPage(_selecionada));
    }

    private async void OnExcluirClicked(object? sender, EventArgs e)
    {
        if (_selecionada is null)
        {
            await DisplayAlert("Atenção", "Selecione uma compra na lista.", "OK");
            return;
        }

        var confirmar = await DisplayAlert("Confirmar exclusão",
            $"Excluir a compra #{_selecionada.CodigoCompra}?\nO estoque dos produtos será devolvido.",
            "Sim", "Não");
        if (!confirmar) return;

        try
        {
            await App.Db.ExcluirCompraAsync(_selecionada.CodigoCompra);
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao excluir: {ex.Message}", "OK");
        }
    }
}

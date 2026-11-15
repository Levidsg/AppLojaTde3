using LojaApp.Models;
using LojaApp.Services;

namespace LojaApp.Pages;

public partial class ClientesPage : ContentPage
{
    private Cliente? _selecionado;

    public ClientesPage()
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
            ListaClientes.ItemsSource = await App.Db.ListarClientesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao carregar clientes: {ex.Message}", "OK");
        }
    }

    private void LimparFormulario()
    {
        _selecionado = null;
        EntNome.Text = string.Empty;
        EntRg.Text = string.Empty;
        EntTelefone.Text = string.Empty;
        LblTitulo.Text = "Novo cliente";
        BtnExcluir.IsEnabled = false;
        ListaClientes.SelectedItem = null;
    }

    private void OnSelecionado(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Cliente cliente) return;

        _selecionado = cliente;
        EntNome.Text = cliente.Nome;
        EntRg.Text = cliente.RG.ToString();
        EntTelefone.Text = cliente.Telefone;
        LblTitulo.Text = $"Editando cliente #{cliente.CodigoCliente}";
        BtnExcluir.IsEnabled = true;
    }

    private void OnLimparClicked(object? sender, EventArgs e) => LimparFormulario();

    private async void OnSalvarClicked(object? sender, EventArgs e)
    {
        try
        {
            // Validação no back-end da página, antes de acessar o banco
            var (erros, cliente) = Validador.ValidarCliente(
                _selecionado?.CodigoCliente ?? 0, EntNome.Text, EntRg.Text, EntTelefone.Text);

            if (cliente is not null && await App.Db.RgJaExisteAsync(cliente.RG, cliente.CodigoCliente))
                erros.Add("Já existe um cliente cadastrado com este RG.");

            if (erros.Count > 0 || cliente is null)
            {
                await DisplayAlert("Dados inválidos", string.Join("\n", erros), "OK");
                return;
            }

            await App.Db.SalvarClienteAsync(cliente);
            await DisplayAlert("Sucesso", "Cliente salvo com sucesso!", "OK");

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
            await DisplayAlert("Atenção", "Selecione um cliente na lista.", "OK");
            return;
        }

        var confirmar = await DisplayAlert("Confirmar exclusão",
            $"Excluir o cliente \"{_selecionado.Nome}\"?", "Sim", "Não");
        if (!confirmar) return;

        try
        {
            await App.Db.ExcluirClienteAsync(_selecionado.CodigoCliente);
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

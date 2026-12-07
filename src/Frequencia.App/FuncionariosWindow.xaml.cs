using System.Windows;
using System.Windows.Controls;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>Janela de cadastro de Funcionários. Só traduz cliques em chamadas ao núcleo.</summary>
public partial class FuncionariosWindow : Window
{
    private readonly Ata _ata;
    private int? _emEdicao;

    public FuncionariosWindow(Ata ata)
    {
        _ata = ata;
        InitializeComponent();
        Recarregar();
        Novo();
    }

    private void Recarregar(int? selecionar = null)
    {
        var funcionarios = _ata.Funcionarios.Listar();
        Lista.ItemsSource = funcionarios;
        Lista.SelectedItem = funcionarios.FirstOrDefault(f => f.Id == selecionar);
    }

    private void Novo()
    {
        _emEdicao = null;
        Lista.SelectedItem = null;
        TituloDoFormulario.Text = "Novo Funcionário";
        CampoNome.Text = "";
        CampoCargo.Text = "";
        CampoAdmissao.SelectedDate = _ata.Relogio.Hoje.ToDateTime(TimeOnly.MinValue);
        CampoDesligamento.SelectedDate = null;
        Erro.Text = "";
        CampoNome.Focus();
    }

    private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is not Funcionario f) return;
        _emEdicao = f.Id;
        TituloDoFormulario.Text = "Editar Funcionário";
        CampoNome.Text = f.Nome;
        CampoCargo.Text = f.Cargo ?? "";
        CampoAdmissao.SelectedDate = f.Admissao.ToDateTime(TimeOnly.MinValue);
        CampoDesligamento.SelectedDate = f.Desligamento?.ToDateTime(TimeOnly.MinValue);
        Erro.Text = "";
    }

    private void Novo_Click(object sender, RoutedEventArgs e) => Novo();

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        if (CampoAdmissao.SelectedDate is not { } admissao)
        {
            Erro.Text = "Informe a data de Admissão.";
            return;
        }

        var dados = new DadosDoFuncionario(
            CampoNome.Text,
            CampoCargo.Text,
            DateOnly.FromDateTime(admissao),
            CampoDesligamento.SelectedDate is { } d ? DateOnly.FromDateTime(d) : null);

        try
        {
            var salvo = _emEdicao is { } id ? _ata.Funcionarios.Editar(id, dados) : _ata.Funcionarios.Cadastrar(dados);
            Recarregar(selecionar: salvo.Id);
            Erro.Text = "";
        }
        catch (Exception ex) when (ex is DadosInvalidosException or RegistrosForaDoPeriodoException)
        {
            Erro.Text = ex.Message;
        }
        catch (FuncionarioNaoEncontradoException)
        {
            Erro.Text = "Este Funcionário não existe mais. A lista foi recarregada.";
            Recarregar();
            Novo();
        }
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Janelinha do dia: edita ou limpa o Registro de dia de um Funcionário numa data.
/// Só traduz a escolha em chamadas ao núcleo; o núcleo valida extra e período.
/// </summary>
public partial class DiaWindow : Window
{
    private readonly Ata _ata;
    private readonly Funcionario _funcionario;
    private readonly DateOnly _data;
    private TipoDeDia? _tipo;

    public DiaWindow(Ata ata, Funcionario funcionario, DateOnly data)
    {
        _ata = ata;
        _funcionario = funcionario;
        _data = data;
        InitializeComponent();

        Titulo.Text = funcionario.Nome;
        Subtitulo.Text = data.ToString("dddd, dd/MM/yyyy", Aparencia.PtBr);

        var registro = ata.Registros.Obter(funcionario.Id, data);
        _tipo = registro?.Tipo;
        CampoExtra.IsChecked = registro?.Extra == true;
        CampoObservacao.Text = registro?.Observacao ?? "";
        BotaoLimpar.IsEnabled = registro is not null;
        Atualizar();
    }

    /// <summary>Extra só fica disponível em Dia trabalhado; trocar para outro tipo desmarca o extra.</summary>
    private void Atualizar()
    {
        BotoesDeTipo.Children.Clear();
        foreach (var (tipo, rotulo, cor) in Aparencia.Tipos)
        {
            var escolhido = _tipo == tipo;
            var botao = new Button
            {
                Content = rotulo,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(6),
                Background = cor,
                BorderBrush = escolhido ? Brushes.Black : Brushes.Transparent,
                BorderThickness = new Thickness(2),
                FontWeight = escolhido ? FontWeights.SemiBold : FontWeights.Normal,
            };
            botao.Click += (_, _) =>
            {
                if (_tipo != tipo) CampoExtra.IsChecked = false;
                _tipo = tipo;
                Atualizar();
            };
            BotoesDeTipo.Children.Add(botao);
        }

        CampoExtra.IsEnabled = _tipo == TipoDeDia.Trabalhado;
        CampoObservacao.IsEnabled = _tipo is not null;
    }

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        if (_tipo is not { } tipo)
        {
            Erro.Text = "Escolha o Tipo de dia.";
            return;
        }
        Gravar(() => _ata.Registros.Definir(_funcionario.Id, _data,
            new DadosDoRegistro(tipo, CampoExtra.IsChecked == true, CampoObservacao.Text)));
    }

    private void Limpar_Click(object sender, RoutedEventArgs e) =>
        Gravar(() => _ata.Registros.Limpar(_funcionario.Id, _data));

    private void Gravar(Action acao)
    {
        try
        {
            acao();
            DialogResult = true;
        }
        catch (Exception ex) when (ex is DadosInvalidosException or FuncionarioNaoEncontradoException)
        {
            Erro.Text = ex.Message;
        }
    }
}

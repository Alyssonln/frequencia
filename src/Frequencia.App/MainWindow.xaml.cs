using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Tela do dia: uma linha por Funcionário ativo na data, para marcar o Registro de dia.
/// Só traduz cliques em chamadas ao núcleo.
/// </summary>
public partial class MainWindow : Window
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly (TipoDeDia Tipo, string Rotulo, Color Cor)[] Tipos =
    [
        (TipoDeDia.Trabalhado, "Trabalhado", Color.FromRgb(0xC8, 0xEB, 0xC8)),
        (TipoDeDia.Folga, "Folga", Color.FromRgb(0xC6, 0xDF, 0xF7)),
        (TipoDeDia.Falta, "Falta", Color.FromRgb(0xF6, 0xC4, 0xC4)),
        (TipoDeDia.Atestado, "Atestado", Color.FromRgb(0xFB, 0xD9, 0xB0)),
        (TipoDeDia.Ferias, "Férias", Color.FromRgb(0xDD, 0xCC, 0xF2)),
        (TipoDeDia.Feriado, "Feriado", Color.FromRgb(0xD6, 0xD6, 0xD6)),
    ];

    private readonly Ata _ata;
    private DateOnly _data;

    /// <summary>Grava a Observação que está com o foco. Fechar a janela não dispara LostFocus.</summary>
    private Action? _observacaoEmEdicao;

    public MainWindow(Ata ata)
    {
        _ata = ata;
        InitializeComponent();
        IrPara(_ata.Relogio.Hoje);
    }

    private void IrPara(DateOnly data)
    {
        _data = data;
        Erro.Text = "";
        Recarregar();
    }

    private void Recarregar()
    {
        TituloDoDia.Text = _data.ToString("dddd, d 'de' MMMM 'de' yyyy", PtBr);
        Aviso.Text = _data.DayOfWeek == DayOfWeek.Sunday
            ? "Domingo — o dia não fica em aberto, mas aceita registro (por exemplo, de quem trabalhou)."
            : "Marque cada Funcionário. Quem ficar sem marcação vira Dia em aberto.";

        Linhas.Children.Clear();
        var dia = _ata.Registros.ListarDia(_data);
        if (dia.Count == 0)
            Linhas.Children.Add(new TextBlock { Text = "Nenhum Funcionário ativo nesta data.", Foreground = Brushes.DimGray });
        foreach (var linha in dia)
            Linhas.Children.Add(MontarLinha(linha));
    }

    private UIElement MontarLinha(LinhaDoDia linha)
    {
        var (funcionario, registro) = linha;
        var grade = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var nome = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nome.Children.Add(new TextBlock { Text = funcionario.Nome, FontWeight = FontWeights.SemiBold });
        if (funcionario.Cargo is { } cargo)
            nome.Children.Add(new TextBlock { Text = cargo, FontSize = 12, Foreground = Brushes.DimGray });
        Colocar(grade, nome, 0);

        var botoes = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (tipo, rotulo, cor) in Tipos)
        {
            var escolhido = registro?.Tipo == tipo;
            var botao = new Button
            {
                Content = rotulo,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 4, 0),
                Background = escolhido ? new SolidColorBrush(cor) : Brushes.WhiteSmoke,
                FontWeight = escolhido ? FontWeights.SemiBold : FontWeights.Normal,
                BorderBrush = escolhido ? Brushes.DimGray : Brushes.Gainsboro,
            };
            botao.Click += (_, _) => Executar(() => _ata.Registros.DefinirTipo(funcionario.Id, _data, tipo));
            botoes.Children.Add(botao);
        }
        Colocar(grade, botoes, 1);

        var extra = new CheckBox
        {
            Content = "extra",
            IsChecked = registro?.Extra == true,
            IsEnabled = registro?.Tipo == TipoDeDia.Trabalhado,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 12, 0),
            ToolTip = "Dia extra: trabalhou a mais. Só para Dia trabalhado.",
        };
        extra.Click += (_, _) => Executar(() =>
            _ata.Registros.Definir(funcionario.Id, _data, new DadosDoRegistro(registro!.Tipo, extra.IsChecked == true, registro.Observacao)));
        Colocar(grade, extra, 2);

        var observacao = new TextBox
        {
            Text = registro?.Observacao ?? "",
            IsEnabled = registro is not null,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = registro is null ? "Escolha o Tipo de dia antes de escrever a Observação." : "Observação (ex.: Atraso: chegou 08:10)",
        };
        // Grava sem recarregar a tela: recarregar aqui engoliria o clique que tirou o foco.
        void GravarObservacao()
        {
            if (registro is null || observacao.Text.Trim() == (registro.Observacao ?? "")) return;
            Executar(() => registro = _ata.Registros.Definir(
                funcionario.Id, _data, new DadosDoRegistro(registro.Tipo, registro.Extra, observacao.Text)), recarregar: false);
        }
        observacao.GotFocus += (_, _) => _observacaoEmEdicao = GravarObservacao;
        observacao.LostFocus += (_, _) =>
        {
            _observacaoEmEdicao = null;
            GravarObservacao();
        };
        observacao.KeyDown += (_, e) => { if (e.Key == Key.Enter) GravarObservacao(); };
        Colocar(grade, observacao, 3);

        var limpar = new Button
        {
            Content = "Limpar",
            Padding = new Thickness(8, 3, 8, 3),
            Margin = new Thickness(8, 0, 0, 0),
            IsEnabled = registro is not null,
            ToolTip = "Apagar o Registro de dia desta data",
        };
        limpar.Click += (_, _) => Executar(() => _ata.Registros.Limpar(funcionario.Id, _data));
        Colocar(grade, limpar, 4);

        return grade;
    }

    private static void Colocar(Grid grade, UIElement elemento, int coluna)
    {
        Grid.SetColumn(elemento, coluna);
        grade.Children.Add(elemento);
    }

    private void Executar(Action acao, bool recarregar = true)
    {
        try
        {
            acao();
            Erro.Text = "";
        }
        catch (Exception ex) when (ex is DadosInvalidosException or FuncionarioNaoEncontradoException)
        {
            Erro.Text = ex.Message;
            recarregar = true;
        }
        if (recarregar) Recarregar();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        _observacaoEmEdicao?.Invoke();
        base.OnClosing(e);
    }

    private void DiaAnterior_Click(object sender, RoutedEventArgs e) => IrPara(_data.AddDays(-1));

    private void DiaSeguinte_Click(object sender, RoutedEventArgs e) => IrPara(_data.AddDays(1));

    private void Hoje_Click(object sender, RoutedEventArgs e) => IrPara(_ata.Relogio.Hoje);

    private void Funcionarios_Click(object sender, RoutedEventArgs e)
    {
        new FuncionariosWindow(_ata) { Owner = this }.ShowDialog();
        Recarregar();
    }
}

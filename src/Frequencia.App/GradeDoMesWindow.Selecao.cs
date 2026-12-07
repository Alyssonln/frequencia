using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Seleção múltipla na grade: arrastar seleciona um retângulo, Ctrl+clique soma ou tira células, Esc limpa.
/// Um clique simples, sem arrastar, continua abrindo a janelinha do dia. As regras de cada ação ficam no núcleo (Lotes).
/// </summary>
public partial class GradeDoMesWindow
{
    /// <summary>Linha (Funcionário) e coluna (dia) de uma célula na grade.</summary>
    private readonly record struct Posicao(int Linha, int Coluna);

    private sealed record CelulaNaTela(Funcionario Funcionario, DateOnly Data, Border Borda);

    private readonly Dictionary<Posicao, CelulaNaTela> _celulas = [];
    private readonly HashSet<Posicao> _selecao = [];

    /// <summary>Onde o botão foi apertado, e a seleção que já existia (para o arraste com Ctrl somar a ela).</summary>
    private Posicao? _ancora;
    private HashSet<Posicao> _selecaoAntesDoArraste = [];
    private bool _comCtrl;
    private bool _arrastou;

    private void EsquecerCelulas()
    {
        _celulas.Clear();
        _selecao.Clear();
        _ancora = null;
        AtualizarBarra();
    }

    private void Lembrar(Posicao posicao, CelulaNaTela celula) => _celulas[posicao] = celula;

    private void MontarBotoesDeTipoDaSelecao()
    {
        foreach (var (tipo, rotulo, cor) in Aparencia.Tipos)
        {
            var botao = new Button { Content = rotulo, Background = cor, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 4, 0) };
            botao.Click += (_, _) => AplicarNaSelecao(
                lotes => lotes.AplicarTipo(Selecionadas(), tipo),
                n => $"{Aparencia.Rotulo(tipo)} aplicado em {n} célula(s).");
            BotoesDeTipoDaSelecao.Children.Add(botao);
        }
    }

    private void IniciarSelecao(Posicao posicao, MouseButtonEventArgs e)
    {
        _ancora = posicao;
        _arrastou = false;
        _comCtrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        _selecaoAntesDoArraste = _comCtrl ? [.. _selecao] : [];
        if (_comCtrl && !_selecao.Remove(posicao))
            _selecao.Add(posicao);
        Tabela.CaptureMouse();
        PintarSelecao();
        e.Handled = true;
    }

    private void Tabela_MouseMove(object sender, MouseEventArgs e)
    {
        if (_ancora is not { } ancora || e.LeftButton != MouseButtonState.Pressed) return;
        if (PosicaoSob(e.GetPosition(Tabela)) is not { } atual) return;
        if (atual == ancora && !_arrastou) return;

        _arrastou = true;
        _selecao.Clear();
        _selecao.UnionWith(_selecaoAntesDoArraste);
        foreach (var posicao in _celulas.Keys)
            if (Entre(posicao.Linha, ancora.Linha, atual.Linha) && Entre(posicao.Coluna, ancora.Coluna, atual.Coluna))
                _selecao.Add(posicao);
        PintarSelecao();
    }

    private void Tabela_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_ancora is not { } ancora) return;
        _ancora = null;
        Tabela.ReleaseMouseCapture();
        if (_arrastou || _comCtrl) return;

        // Clique simples: desfaz a seleção e abre o dia.
        _selecao.Clear();
        PintarSelecao();
        var celula = _celulas[ancora];
        AbrirDia(celula.Funcionario, celula.Data);
    }

    private void Janela_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Esc com seleção (ou no meio de um arraste) só limpa a seleção; sem nada, segue para "Voltar ao dia".
        if (e.Key != Key.Escape || (_selecao.Count == 0 && _ancora is null)) return;
        Tabela.ReleaseMouseCapture();
        DesfazerSelecao();
        e.Handled = true;
    }

    /// <summary>Alt+Tab ou outra janela no meio do clique: abandona o gesto para um soltar posterior não abrir um dia antigo.</summary>
    private void Tabela_LostMouseCapture(object sender, MouseEventArgs e) => _ancora = null;

    private Posicao? PosicaoSob(Point ponto)
    {
        for (var elemento = Tabela.InputHitTest(ponto) as DependencyObject; elemento is not null && elemento != Tabela;
             elemento = VisualTreeHelper.GetParent(elemento))
            if (elemento is Border { Tag: Posicao posicao })
                return posicao;
        return null;
    }

    private static bool Entre(int valor, int a, int b) => valor >= Math.Min(a, b) && valor <= Math.Max(a, b);

    private void PintarSelecao()
    {
        foreach (var (posicao, celula) in _celulas)
        {
            var selecionada = _selecao.Contains(posicao);
            celula.Borda.BorderBrush = selecionada ? AzulHoje : Borda;
            celula.Borda.BorderThickness = new Thickness(selecionada ? 3 : 1);
        }
        AtualizarBarra();
    }

    /// <summary>As ações aparecem com mais de uma célula selecionada; sem isso, a mesma faixa mostra a dica de uso.</summary>
    private void AtualizarBarra()
    {
        var ativa = _selecao.Count > 1;
        AcoesDaSelecao.Visibility = ativa ? Visibility.Visible : Visibility.Collapsed;
        DicaDeSelecao.Visibility = ativa ? Visibility.Collapsed : Visibility.Visible;
        BarraDeSelecao.Background = ativa ? Aparencia.FundoDaSelecao : Brushes.Transparent;
        BarraDeSelecao.BorderBrush = ativa ? AzulHoje : Brushes.Transparent;
        ContagemDaSelecao.Text = $"{_selecao.Count} células selecionadas";
    }

    private List<DiaDoFuncionario> Selecionadas() =>
        _selecao.Select(p => _celulas[p]).Select(c => new DiaDoFuncionario(c.Funcionario.Id, c.Data)).ToList();

    /// <summary>Aplica a ação e redesenha a grade mantendo a seleção, para encadear (ex.: tipo e depois "Mais…").</summary>
    private void AplicarNaSelecao(Func<Lotes, int> acao, Func<int, string> mensagem)
    {
        var selecionadas = _selecao.ToList();
        try
        {
            var quantas = acao(_ata.Lotes);
            Resultado.Foreground = Brushes.DarkGreen;
            Resultado.Text = mensagem(quantas);
        }
        catch (Exception ex) when (ex is DadosInvalidosException or FuncionarioNaoEncontradoException)
        {
            Resultado.Foreground = Brushes.Firebrick;
            Resultado.Text = ex.Message;
        }
        Recarregar();
        _selecao.UnionWith(selecionadas.Where(_celulas.ContainsKey));
        PintarSelecao();
    }

    private void Mais_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new MaisWindow(_selecao.Count) { Owner = this };
        if (dialogo.ShowDialog() != true) return;
        AplicarNaSelecao(
            lotes => lotes.AplicarExtraEObservacao(Selecionadas(), dialogo.MarcarExtra, dialogo.Observacao),
            n => n == 0 ? "Nada mudou: células sem registro são ignoradas e campos em branco não alteram nada." : $"{n} célula(s) alterada(s); as sem registro foram ignoradas.");
    }

    private void LimparSelecao_Click(object sender, RoutedEventArgs e)
    {
        var resposta = MessageBox.Show(this, $"Apagar os registros das {_selecao.Count} células selecionadas?",
            "Limpar registros", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel);
        if (resposta != MessageBoxResult.OK) return;
        AplicarNaSelecao(lotes => lotes.Limpar(Selecionadas()), n => $"{n} registro(s) apagado(s).");
    }

    private void DesfazerSelecao_Click(object sender, RoutedEventArgs e) => DesfazerSelecao();

    private void DesfazerSelecao()
    {
        _selecao.Clear();
        PintarSelecao();
    }
}

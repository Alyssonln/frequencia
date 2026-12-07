using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Grade do mês: Funcionários nas linhas, dias nas colunas, células só com cor e os totais do mês.
/// Clique numa célula ativa abre a janelinha do dia; a seleção múltipla fica em GradeDoMesWindow.Selecao.cs.
/// Só desenha o que o núcleo devolve.
/// </summary>
public partial class GradeDoMesWindow : Window
{
    private static readonly Brush Borda = new SolidColorBrush(Color.FromRgb(0x86, 0x8E, 0x96));
    private static readonly Brush AzulHoje = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xEB));
    private static readonly string[] LetrasDaSemana = ["D", "S", "T", "Q", "Q", "S", "S"];
    /// <summary>As colunas de totais no fim de cada linha: título, valor tirado do resumo e se o valor acima de zero fica em destaque.</summary>
    private static readonly (string Titulo, Func<ResumoDoMes, int> Valor, bool Destacar)[] Totais =
    [
        ("Trab.", r => r.Trabalhados, false),
        ("Extras", r => r.Extras, false),
        ("Folgas", r => r.Folgas, false),
        ("Faltas", r => r.Faltas, false),
        ("Atest.", r => r.Atestados, false),
        ("Férias", r => r.Ferias, false),
        ("Feriad.", r => r.Feriados, false),
        ("Aberto", r => r.EmAberto, true),
    ];

    private readonly Ata _ata;
    private DateOnly _mes;

    public GradeDoMesWindow(Ata ata, int ano, int mes)
    {
        _ata = ata;
        _mes = new DateOnly(ano, mes, 1);
        InitializeComponent();
        MontarLegenda();
        MontarBotoesDeTipoDaSelecao();
        Recarregar();
    }

    private void MontarLegenda()
    {
        foreach (var (_, rotulo, cor) in Aparencia.Tipos)
            Legenda.Children.Add(Etiqueta(rotulo, cor));
        Legenda.Children.Add(Etiqueta("em aberto", Aparencia.PendenciaListrada));
        Legenda.Children.Add(Etiqueta("domingo / inativo", Aparencia.DiaApagado));
        Legenda.Children.Add(Etiqueta("+ extra", Brushes.White));
        Legenda.Children.Add(Etiqueta("◢ observação", Brushes.White));
    }

    private static Border Etiqueta(string texto, Brush fundo) => new()
    {
        Background = fundo,
        BorderBrush = Borda,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(3),
        Padding = new Thickness(6, 1, 6, 1),
        Margin = new Thickness(0, 0, 8, 0),
        Child = new TextBlock { Text = texto, FontSize = 12 },
    };

    private void Recarregar()
    {
        TituloDoMes.Text = _mes.ToString("MMMM 'de' yyyy", Aparencia.PtBr);
        var grade = _ata.Grade.DoMes(_mes.Year, _mes.Month);
        var hoje = _ata.Relogio.Hoje;

        EsquecerCelulas();
        Tabela.Children.Clear();
        Tabela.ColumnDefinitions.Clear();
        Tabela.RowDefinitions.Clear();
        Tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 130 });
        foreach (var _ in grade.Dias)
            Tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        foreach (var _ in Totais)
            Tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        Tabela.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Colocar(new TextBlock { Text = "Funcionário", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Bottom }, 0, 0);
        for (var i = 0; i < grade.Dias.Count; i++)
            Colocar(CabecalhoDoDia(grade.Dias[i], hoje), 0, 1 + i);
        for (var i = 0; i < Totais.Length; i++)
            Colocar(new TextBlock
            {
                Text = Totais[i].Titulo, FontSize = 10, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(3, 0, 3, 2), VerticalAlignment = VerticalAlignment.Bottom,
            }, 0, 1 + grade.Dias.Count + i);

        if (grade.Linhas.Count == 0)
        {
            Tabela.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Colocar(new TextBlock { Text = "Nenhum Funcionário ativo neste mês.", Foreground = Brushes.DimGray, Margin = new Thickness(0, 8, 0, 0) }, 1, 0);
        }

        for (var l = 0; l < grade.Linhas.Count; l++)
        {
            var linha = grade.Linhas[l];
            var r = l + 1;
            Tabela.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Colocar(NomeDoFuncionario(linha.Funcionario), r, 0);
            for (var c = 0; c < linha.Celulas.Count; c++)
                Colocar(Celula(linha.Funcionario, linha.Celulas[c], new Posicao(l, c)), r, 1 + c);
            for (var t = 0; t < Totais.Length; t++)
            {
                var (_, valorDe, destacar) = Totais[t];
                var valor = valorDe(linha.Resumo);
                var emDestaque = destacar && valor > 0;
                Colocar(new TextBlock
                {
                    Text = valor.ToString(Aparencia.PtBr),
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = emDestaque ? Brushes.Firebrick : Brushes.Black,
                    FontWeight = emDestaque ? FontWeights.Bold : FontWeights.Normal,
                }, r, 1 + linha.Celulas.Count + t);
            }
        }

        var emAberto = _ata.Registros.ListarDiasEmAberto().Count;
        Rodape.Text = emAberto == 0 ? "Nenhum Dia em aberto." : $"Dias em aberto (todos os meses, até hoje): {emAberto}";
    }

    private static UIElement CabecalhoDoDia(DateOnly data, DateOnly hoje)
    {
        var ehHoje = data == hoje;
        var tinta = ehHoje ? Brushes.White : Brushes.Black;
        var pilha = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        pilha.Children.Add(new TextBlock { Text = data.Day.ToString(Aparencia.PtBr), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = tinta, HorizontalAlignment = HorizontalAlignment.Center });
        pilha.Children.Add(new TextBlock { Text = LetrasDaSemana[(int)data.DayOfWeek], FontSize = 10, Foreground = tinta, HorizontalAlignment = HorizontalAlignment.Center });
        return new Border
        {
            Child = pilha,
            Margin = new Thickness(1.5),
            CornerRadius = new CornerRadius(3),
            Background = ehHoje ? AzulHoje : Brushes.Transparent,
        };
    }

    private static UIElement NomeDoFuncionario(Funcionario funcionario)
    {
        var texto = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), FontSize = 13 };
        texto.Inlines.Add(new System.Windows.Documents.Run(funcionario.Nome) { FontWeight = FontWeights.SemiBold });
        if (funcionario.Desligamento is { } desligamento)
        {
            texto.Inlines.Add(new System.Windows.Documents.LineBreak());
            texto.Inlines.Add(new System.Windows.Documents.Run($"(desl. {desligamento.ToString("dd/MM", Aparencia.PtBr)})") { Foreground = Brushes.DimGray, FontSize = 11 });
        }
        return texto;
    }

    private UIElement Celula(Funcionario funcionario, CelulaDaGrade celula, Posicao posicao)
    {
        var conteudo = new Grid();
        if (celula.Extra)
            conteudo.Children.Add(new TextBlock
            {
                Text = "+", FontSize = 11, FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -3, 2, 0),
            });
        if (celula.TemObservacao)
            conteudo.Children.Add(new Polygon
            {
                Points = [new Point(8, 0), new Point(8, 8), new Point(0, 8)],
                Fill = Brushes.Firebrick,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            });

        var borda = new Border
        {
            Child = conteudo,
            Height = 28,
            Margin = new Thickness(1.5),
            CornerRadius = new CornerRadius(3),
            BorderBrush = Borda,
            BorderThickness = new Thickness(1),
            Background = Fundo(celula),
            ToolTip = Dica(celula),
            Cursor = celula.Inativo ? Cursors.Arrow : Cursors.Hand,
        };
        if (!celula.Inativo)
        {
            borda.Tag = posicao;
            Lembrar(posicao, new CelulaNaTela(funcionario, celula.Data, borda));
            borda.MouseLeftButtonDown += (_, e) => IniciarSelecao(posicao, e);
        }
        return borda;
    }

    private static Brush Fundo(CelulaDaGrade celula) => celula switch
    {
        { Inativo: true } => Aparencia.DiaApagado,
        { Tipo: { } tipo } => Aparencia.Cor(tipo),
        { EmAberto: true } => Aparencia.PendenciaListrada,
        _ when celula.Data.DayOfWeek == DayOfWeek.Sunday => Aparencia.DiaApagado,
        _ => Brushes.White,
    };

    private static string Dica(CelulaDaGrade celula)
    {
        var data = celula.Data.ToString("ddd dd/MM", Aparencia.PtBr);
        if (celula.Inativo) return $"{data}: fora do período do Funcionário";
        if (celula.Tipo is not { } tipo) return celula.EmAberto ? $"{data}: Dia em aberto" : $"{data}: sem registro";
        var texto = $"{data}: {Aparencia.Rotulo(tipo)}{(celula.Extra ? " (extra)" : "")}";
        return celula.Observacao is { } observacao ? $"{texto}\n{observacao}" : texto;
    }

    private void AbrirDia(Funcionario funcionario, DateOnly data)
    {
        if (new DiaWindow(_ata, funcionario, data) { Owner = this }.ShowDialog() == true)
            Recarregar();
    }

    private void Colocar(UIElement elemento, int linha, int coluna)
    {
        Grid.SetRow(elemento, linha);
        Grid.SetColumn(elemento, coluna);
        Tabela.Children.Add(elemento);
    }

    private void MesAnterior_Click(object sender, RoutedEventArgs e)
    {
        _mes = _mes.AddMonths(-1);
        Resultado.Text = "";
        Recarregar();
    }

    private void MesSeguinte_Click(object sender, RoutedEventArgs e)
    {
        _mes = _mes.AddMonths(1);
        Resultado.Text = "";
        Recarregar();
    }

    private void Voltar_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Exporta o Relatório mensal do mês exibido.</summary>
    private async void Exportar_Click(object sender, RoutedEventArgs e) =>
        await ExportarAsync("Relatório mensal", () => _ata.Relatorios.Mensal(_mes.Year, _mes.Month));

    /// <summary>
    /// Exporta a Ficha do funcionário do mês exibido: o Empregador escolhe um Funcionário ativo no mês ou Todos.
    /// </summary>
    private async void ExportarFicha_Click(object sender, RoutedEventArgs e)
    {
        var ativosNoMes = _ata.Grade.DoMes(_mes.Year, _mes.Month).Linhas.Select(l => l.Funcionario).ToList();
        if (ativosNoMes.Count == 0)
        {
            Resultado.Foreground = Brushes.Firebrick;
            Resultado.Text = "Nenhum Funcionário ativo neste mês: não há Ficha para exportar.";
            return;
        }
        var escolha = new EscolherFichaWindow(ativosNoMes, _mes) { Owner = this };
        if (escolha.ShowDialog() != true) return;
        await ExportarAsync("Ficha do funcionário", () => _ata.Relatorios.Fichas(_mes.Year, _mes.Month, escolha.FuncionarioId));
    }

    /// <summary>
    /// Gera o documento no núcleo, avisa se há Dias em aberto, pergunta onde salvar e imprime o HTML em PDF.
    /// Nunca lança: chamado de handlers async void, uma falha derrubaria o programa.
    /// </summary>
    private async Task ExportarAsync(string nomeDoDocumento, Func<DocumentoParaImprimir> gerar)
    {
        try
        {
            var documento = gerar();
            if (documento.DiasEmAberto > 0)
            {
                var resposta = MessageBox.Show(this,
                    $"Este mês tem {documento.DiasEmAberto} Dias em aberto. Exportar mesmo assim?",
                    $"Exportar {nomeDoDocumento}", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                if (resposta != MessageBoxResult.Yes) return;
            }

            var salvarComo = new Microsoft.Win32.SaveFileDialog
            {
                Title = $"Salvar {nomeDoDocumento}",
                FileName = documento.NomeSugerido,
                DefaultExt = ".pdf",
                Filter = "PDF (*.pdf)|*.pdf",
            };
            if (salvarComo.ShowDialog(this) != true) return;

            BotaoExportar.IsEnabled = BotaoExportarFicha.IsEnabled = false;
            Resultado.Foreground = Brushes.DimGray;
            Resultado.Text = "Gerando o PDF…";
            await ImpressoraDePdf.ImprimirAsync(documento.Html, documento.Paisagem, salvarComo.FileName);
            Resultado.Foreground = Brushes.DarkGreen;
            Resultado.Text = $"{nomeDoDocumento} salvo em {salvarComo.FileName}";
        }
        catch (Exception ex)
        {
            // Inclui a falta do runtime do WebView2 e arquivo aberto em outro programa: o Empregador precisa ver o motivo.
            Resultado.Foreground = Brushes.Firebrick;
            Resultado.Text = $"Não foi possível gerar o PDF: {ex.Message}";
        }
        finally
        {
            BotaoExportar.IsEnabled = BotaoExportarFicha.IsEnabled = true;
        }
    }
}

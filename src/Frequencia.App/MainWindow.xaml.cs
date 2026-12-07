using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Tela do dia: uma linha por Funcionário ativo na data, para marcar o Registro de dia.
/// Só traduz cliques em chamadas ao núcleo.
/// </summary>
public partial class MainWindow : Window
{

    private readonly Ata _ata;
    private readonly BackupDoPrograma _backup;
    private DateOnly _data;

    /// <summary>Grava a Observação que está com o foco. Fechar a janela não dispara LostFocus.</summary>
    private Action? _observacaoEmEdicao;

    /// <summary>Reavalia o aviso de backup de tempos em tempos: o programa pode ficar aberto por dias.</summary>
    private readonly System.Windows.Threading.DispatcherTimer _relogioDoAviso = new() { Interval = TimeSpan.FromMinutes(30) };

    public MainWindow(Ata ata, BackupDoPrograma backup)
    {
        _ata = ata;
        _backup = backup;
        InitializeComponent();
        IrPara(_ata.Relogio.Hoje);
        MostrarSituacaoDoBackup();
        _relogioDoAviso.Tick += (_, _) =>
        {
            if (BotaoBackup.IsEnabled) MostrarSituacaoDoBackup(); // não atropela o "Fazendo backup…"
        };
        _relogioDoAviso.Start();
        Loaded += async (_, _) => await TentarBackupPendenteAsync();
    }

    private void IrPara(DateOnly data)
    {
        _data = data;
        Erro.Text = "";
        Resultado.Text = "";
        Recarregar();
    }

    private void Recarregar()
    {
        TituloDoDia.Text = _data.ToString("dddd, d 'de' MMMM 'de' yyyy", Aparencia.PtBr);
        Aviso.Text = _data.DayOfWeek == DayOfWeek.Sunday
            ? "Domingo — o dia não fica em aberto, mas aceita registro (por exemplo, de quem trabalhou)."
            : "Marque cada Funcionário. Quem ficar sem marcação vira Dia em aberto.";

        Linhas.Children.Clear();
        var dia = _ata.Registros.ListarDia(_data);
        if (dia.Count == 0)
            Linhas.Children.Add(new TextBlock { Text = "Nenhum Funcionário ativo nesta data.", Foreground = Brushes.DimGray });
        foreach (var linha in dia)
            Linhas.Children.Add(MontarLinha(linha));

        MostrarDiasEmAberto(_ata.Registros.ListarDiasEmAberto());
    }

    private void MostrarDiasEmAberto(IReadOnlyList<DiaEmAberto> diasEmAberto)
    {
        TituloDosDiasEmAberto.Text = $"Dias em aberto ({diasEmAberto.Count})";
        Rodape.Text = diasEmAberto.Count == 0
            ? "Nenhum Dia em aberto."
            : $"Dias em aberto: {diasEmAberto.Count}";

        ListaDeDiasEmAberto.ItemsSource = diasEmAberto
            .Select(d =>
            {
                var item = new ListBoxItem
                {
                    Content = $"{d.Data.ToString("ddd dd/MM/yyyy", Aparencia.PtBr)} — {d.Funcionario.Nome}",
                    Tag = d.Data,
                    FontWeight = d.Data == _data ? FontWeights.SemiBold : FontWeights.Normal,
                };
                // Navega no clique, não na seleção: assim as setas do teclado só percorrem a lista.
                item.PreviewMouseLeftButtonUp += (_, _) => IrPara(d.Data);
                return item;
            })
            .ToList();

        MontarMiniCalendario(diasEmAberto.Select(d => d.Data).ToHashSet());
    }

    /// <summary>O mês da data mostrada, de domingo a sábado, com as datas pendentes em amarelo. Clicar leva ao dia.</summary>
    private void MontarMiniCalendario(HashSet<DateOnly> comPendencia)
    {
        var primeiro = new DateOnly(_data.Year, _data.Month, 1);
        TituloDoMes.Text = primeiro.ToString("MMMM 'de' yyyy", Aparencia.PtBr);
        MiniCalendario.Children.Clear();

        foreach (var letra in new[] { "D", "S", "T", "Q", "Q", "S", "S" })
            MiniCalendario.Children.Add(new TextBlock
            {
                Text = letra, FontSize = 11, Foreground = Brushes.DimGray, HorizontalAlignment = HorizontalAlignment.Center,
            });
        for (var i = 0; i < (int)primeiro.DayOfWeek; i++)
            MiniCalendario.Children.Add(new Border());

        for (var data = primeiro; data.Month == primeiro.Month; data = data.AddDays(1))
        {
            var destino = data;
            var botao = new Button
            {
                Content = data.Day.ToString(Aparencia.PtBr),
                FontSize = 12,
                Margin = new Thickness(1),
                Padding = new Thickness(0, 2, 0, 2),
                Background = comPendencia.Contains(data) ? Aparencia.Pendencia : Brushes.White,
                BorderBrush = data == _data ? Brushes.Black : Brushes.Gainsboro,
                BorderThickness = new Thickness(data == _data ? 2 : 1),
                FontWeight = data == _ata.Relogio.Hoje ? FontWeights.Bold : FontWeights.Normal,
                ToolTip = comPendencia.Contains(data) ? "Tem Dia em aberto" : null,
            };
            botao.Click += (_, _) => IrPara(destino);
            MiniCalendario.Children.Add(botao);
        }
    }

    private void ListaDeDiasEmAberto_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ListaDeDiasEmAberto.SelectedItem is ListBoxItem { Tag: DateOnly data })
            IrPara(data);
    }

    private UIElement MontarLinha(LinhaDoDia linha)
    {
        var (funcionario, registro, emAberto) = linha;
        var grade = new Grid();
        var fundo = new Border
        {
            Child = grade,
            Margin = new Thickness(0, 0, 0, 4),
            Padding = new Thickness(6, 3, 6, 3),
            Background = emAberto ? Aparencia.Pendencia : Brushes.Transparent,
            ToolTip = emAberto ? "Dia em aberto: falta marcar" : null,
        };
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
        foreach (var (tipo, rotulo, cor) in Aparencia.Tipos)
        {
            var escolhido = registro?.Tipo == tipo;
            var botao = new Button
            {
                Content = rotulo,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 4, 0),
                Background = escolhido ? cor : Brushes.WhiteSmoke,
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

        return fundo;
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

    /// <summary>Tempo máximo do backup ao fechar: passado ele, o programa fecha e o backup fica para a próxima abertura.</summary>
    private static readonly TimeSpan TempoDoBackupAoFechar = TimeSpan.FromSeconds(30);

    /// <summary>Tempo máximo da nova tentativa na abertura, para o botão não ficar preso se a rede travar.</summary>
    private static readonly TimeSpan TempoDaNovaTentativa = TimeSpan.FromMinutes(2);

    /// <summary>O backup ao fechar está rodando: outros pedidos de fechar esperam por ele.</summary>
    private bool _fazendoBackupAoFechar;

    /// <summary>O backup ao fechar já rodou (ou não havia o que fazer): o próximo Close fecha de verdade.</summary>
    private bool _podeFechar;

    /// <summary>A janela fechou: o que ainda estiver em segundo plano não mexe mais na tela nem na Ata.</summary>
    private bool _fechada;

    protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_fazendoBackupAoFechar)
        {
            e.Cancel = true; // um segundo clique no X espera o backup terminar (ou o tempo máximo)
            return;
        }
        _observacaoEmEdicao?.Invoke(); // antes da cópia do banco, para a Observação em edição entrar no backup
        base.OnClosing(e);
        if (e.Cancel || _podeFechar || !_backup.Acesso.Configurado) return;

        // Fecha depois do backup. async void: tudo dentro do try, e Close() no finally, para nunca impedir de fechar.
        e.Cancel = true;
        _fazendoBackupAoFechar = true;
        try
        {
            IsEnabled = false;
            Title = "Ata de frequência — fazendo backup antes de fechar…";
            UltimoBackup.Text = "Fazendo backup antes de fechar…";
            await _backup.FazerAsync(TempoDoBackupAoFechar);
        }
        catch
        {
            // O núcleo deixou o backup pendente: ele é tentado de novo na próxima abertura.
        }
        finally
        {
            _fazendoBackupAoFechar = false;
            _podeFechar = true;
            // Pelo Dispatcher: nunca chamar Close de dentro do próprio OnClosing.
            _ = Dispatcher.BeginInvoke(Close);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _fechada = true;
        _relogioDoAviso.Stop();
        base.OnClosed(e);
    }

    /// <summary>Na abertura, em segundo plano: tenta de novo o backup que falhou ou foi interrompido.</summary>
    private async Task TentarBackupPendenteAsync()
    {
        if (!_backup.Acesso.Configurado || !_ata.Backups.Pendente) return;
        try
        {
            BotaoBackup.IsEnabled = false;
            UltimoBackup.Text = "Tentando de novo o backup pendente…";
            await _backup.FazerSePendenteAsync(TempoDaNovaTentativa);
        }
        catch
        {
            // Sem internet ou projeto pausado: continua pendente, e o aviso de 3 dias cuida do resto.
        }
        finally
        {
            if (!_fechada)
            {
                BotaoBackup.IsEnabled = true;
                MostrarSituacaoDoBackup();
            }
        }
    }

    private void DiaAnterior_Click(object sender, RoutedEventArgs e) => IrPara(_data.AddDays(-1));

    private void DiaSeguinte_Click(object sender, RoutedEventArgs e) => IrPara(_data.AddDays(1));

    private void Hoje_Click(object sender, RoutedEventArgs e) => IrPara(_ata.Relogio.Hoje);

    private void Funcionarios_Click(object sender, RoutedEventArgs e)
    {
        new FuncionariosWindow(_ata) { Owner = this }.ShowDialog();
        Recarregar();
    }

    private void GradeDoMes_Click(object sender, RoutedEventArgs e)
    {
        new GradeDoMesWindow(_ata, _data.Year, _data.Month) { Owner = this }.ShowDialog();
        Recarregar();
    }

    private void TodosTrabalharam_Click(object sender, RoutedEventArgs e)
    {
        int? marcados = null;
        Executar(() => marcados = _ata.Lotes.MarcarTodosSemRegistroComoTrabalhado(_data));
        Resultado.Text = marcados is null ? "" : marcados == 0
            ? "Todos os Funcionários ativos já tinham registro nesta data."
            : $"{marcados} Funcionário(s) marcado(s) como Trabalhado.";
    }

    private void FeriadoParaTodos_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new FeriadoParaTodosWindow(_ata, _data) { Owner = this };
        if (dialogo.ShowDialog() != true) return;
        IrPara(dialogo.Data);
        Resultado.Text = dialogo.Mensagem;
    }

    private void FeriasPorPeriodo_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new FeriasPorPeriodoWindow(_ata, _data) { Owner = this };
        if (dialogo.ShowDialog() != true) return;
        IrPara(_data);
        Resultado.Text = dialogo.Mensagem;
    }

    /// <summary>O rodapé com o último backup e, passados 3 dias sem backup, o aviso em destaque com o motivo provável.</summary>
    private void MostrarSituacaoDoBackup()
    {
        UltimoBackup.Text = _ata.Backups.UltimoSucesso is { } quando
            ? $"Último backup: {quando.ToString("dd/MM/yyyy HH:mm", Aparencia.PtBr)}"
            : "Último backup: nenhum ainda";

        var aviso = _ata.Backups.Aviso;
        AvisoDeBackup.Visibility = aviso is null ? Visibility.Collapsed : Visibility.Visible;
        if (aviso is not null)
            TextoDoAvisoDeBackup.Text = TextoDoAviso(aviso);
    }

    private static string TextoDoAviso(AvisoDeBackup aviso)
    {
        var dias = Backups.DiasSemBackupParaAvisar;
        var atraso = aviso.UltimoSucesso is { } ultimo
            ? $"Há mais de {dias} dias sem backup (o último foi em {ultimo.ToString("dd/MM/yyyy 'às' HH:mm", Aparencia.PtBr)})."
            : $"Nenhum backup deu certo ainda, e as tentativas falham há mais de {dias} dias.";
        return aviso.MotivoProvavel switch
        {
            MotivoDaFalhaDoBackup.SemConexao =>
                $"{atraso} Motivo provável: sem internet. Confira a conexão do computador e clique em \"Fazer backup agora\".",
            MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel =>
                $"{atraso} Motivo provável: o projeto do Supabase está pausado (o plano gratuito pausa depois de uma semana sem uso) " +
                "ou fora do ar. Entre em supabase.com/dashboard, abra o projeto, clique em \"Restore project\" e espere ficar " +
                "pronto; depois clique em \"Fazer backup agora\".",
            MotivoDaFalhaDoBackup.AcessoNegado =>
                $"{atraso} Motivo provável: a sessão do usuário de backup expirou. Clique em \"Configurar backup…\" e entre de novo.",
            _ => $"{atraso} Clique em \"Fazer backup agora\" para ver o motivo.",
        };
    }

    /// <summary>O supabase.json lido; se faltar ou estiver errado, mostra o motivo em Erro e devolve nulo.</summary>
    private ConfiguracaoDoSupabase? ConfiguracaoOuMostrarProblema()
    {
        if (_backup.Acesso.Configuracao is null) Erro.Text = _backup.Acesso.ProblemaNaConfiguracao;
        return _backup.Acesso.Configuracao;
    }

    /// <summary>Configurações: configurar e restaurar o backup. Restaurar troca o banco e reinicia o programa.</summary>
    private void Configuracoes_Click(object sender, RoutedEventArgs e)
    {
        Erro.Text = "";
        Resultado.Text = "";
        var configuracoes = new ConfiguracoesWindow(_backup.Acesso, App.CaminhoDoBanco) { Owner = this };
        configuracoes.ShowDialog();
        if (configuracoes.BackupEscolhido is { } backup)
            ((App)Application.Current).RestaurarEReiniciar(backup);
        else
            MostrarSituacaoDoBackup();
    }

    /// <summary>Fecha sem o backup ao fechar: a restauração vai trocar o banco (a cópia local guarda os dados atuais).</summary>
    public void FecharSemBackup()
    {
        _observacaoEmEdicao?.Invoke();
        _podeFechar = true;
        Close();
    }

    /// <summary>Gera a cópia do banco e envia ao Supabase; o rodapé passa a mostrar a data e a hora.</summary>
    private async void FazerBackup_Click(object sender, RoutedEventArgs e)
    {
        // async void: tudo dentro do try, senão uma falha derrubaria o programa.
        try
        {
            Erro.Text = "";
            Resultado.Text = "";
            if (ConfiguracaoOuMostrarProblema() is null) return;
            BotaoBackup.IsEnabled = false;
            UltimoBackup.Text = "Fazendo backup…";
            await _backup.FazerAsync();
            Resultado.Text = "Backup enviado.";
        }
        catch (Exception ex)
        {
            // Sem internet, projeto pausado, sessão expirada: o Empregador precisa ver o motivo.
            Erro.Text = $"O backup não foi feito: {ex.Message}";
        }
        finally
        {
            BotaoBackup.IsEnabled = true;
            MostrarSituacaoDoBackup();
        }
    }
}

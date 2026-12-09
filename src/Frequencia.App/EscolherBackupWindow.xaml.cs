using System.IO;
using System.Windows;
using System.Windows.Controls;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// A lista de backups, do mais recente para o mais antigo. O escolhido é baixado e conferido pelo núcleo;
/// quem abriu a janela faz a troca do banco com <see cref="Baixado"/>.
/// </summary>
public partial class EscolherBackupWindow : Window
{
    private readonly AcessoAoBackup _acesso;
    private readonly string _caminhoDoBanco;
    private readonly IArmazenamentoDeBackup _armazenamento;

    public EscolherBackupWindow(AcessoAoBackup acesso, string caminhoDoBanco)
    {
        _acesso = acesso;
        _caminhoDoBanco = caminhoDoBanco;
        _armazenamento = acesso.NovoArmazenamento();
        InitializeComponent();
        Loaded += async (_, _) => await CarregarAsync();
    }

    /// <summary>O backup escolhido, já baixado e conferido, pronto para substituir o banco.</summary>
    public BackupBaixado? Baixado { get; private set; }

    private async Task CarregarAsync()
    {
        try
        {
            Situacao.Text = "Buscando os backups…";
            var backups = await Restauracao.ListarAsync(_armazenamento);
            foreach (var backup in backups)
                ListaDeBackups.Items.Add(new ListBoxItem
                {
                    Content = backup.FeitoEm.ToString("dddd, dd/MM/yyyy 'às' HH:mm:ss", Aparencia.PtBr),
                    Tag = backup,
                });
            if (backups.Count > 0) ListaDeBackups.SelectedIndex = 0;
            BotaoRestaurar.IsEnabled = backups.Count > 0;
            Situacao.Text = backups.Count == 0 ? "Nenhum backup encontrado." : $"{backups.Count} backup(s).";
        }
        catch (Exception ex)
        {
            Situacao.Text = "";
            Erro.Text = $"Não foi possível listar os backups: {ex.Message}";
        }
    }

    private void ListaDeBackups_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        Restaurar_Click(sender, e);

    private async void Restaurar_Click(object sender, RoutedEventArgs e)
    {
        // async void: tudo dentro do try, senão uma falha derrubaria o programa.
        try
        {
            if ((ListaDeBackups.SelectedItem as ListBoxItem)?.Tag is not BackupDisponivel backup) return;
            var quando = backup.FeitoEm.ToString("dd/MM/yyyy 'às' HH:mm", Aparencia.PtBr);
            if (File.Exists(_caminhoDoBanco) && MessageBox.Show(this,
                    $"Os dados atuais serão substituídos pelos do backup de {quando}.\n\n" +
                    $"Antes, uma cópia do banco atual fica guardada na pasta {Restauracao.PastaDasCopiasLocais}, junto dos dados do programa. " +
                    "Depois, o programa reinicia.\n\nRestaurar?",
                    "Restaurar backup", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            BotaoRestaurar.IsEnabled = false;
            ListaDeBackups.IsEnabled = false;
            Erro.Text = "";
            Situacao.Text = "Baixando e conferindo o backup…";
            Baixado = await Restauracao.BaixarAsync(_armazenamento, backup, _caminhoDoBanco);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Situacao.Text = "";
            Erro.Text = $"Não foi possível restaurar: {ex.Message}";
            BotaoRestaurar.IsEnabled = true;
            ListaDeBackups.IsEnabled = true;
        }
    }
}

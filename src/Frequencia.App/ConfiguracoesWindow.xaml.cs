using System.Windows;
using System.Windows.Media;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Configurações: configurar e restaurar o backup. Restaurar devolve o backup baixado em <see cref="BackupEscolhido"/>;
/// a troca do banco e o reinício ficam com o App, que precisa fechar a Ata antes.
/// </summary>
public partial class ConfiguracoesWindow : Window
{
    private readonly AcessoAoBackup _acesso;
    private readonly string _caminhoDoBanco;

    public ConfiguracoesWindow(AcessoAoBackup acesso, string caminhoDoBanco)
    {
        _acesso = acesso;
        _caminhoDoBanco = caminhoDoBanco;
        InitializeComponent();
    }

    /// <summary>O backup escolhido para restaurar, já baixado e conferido; nulo se o Empregador não restaurou.</summary>
    public BackupBaixado? BackupEscolhido { get; private set; }

    private void MostrarErro(string? texto)
    {
        Mensagem.Foreground = Brushes.Firebrick;
        Mensagem.Text = texto;
    }

    private void ConfigurarBackup_Click(object sender, RoutedEventArgs e)
    {
        if (_acesso.Configuracao is not { } configuracao)
        {
            MostrarErro(_acesso.ProblemaNaConfiguracao);
            return;
        }
        if (new ConfigurarBackupWindow(configuracao, _acesso.Sessao) { Owner = this }.ShowDialog() == true)
        {
            Mensagem.Foreground = Brushes.DarkGreen;
            Mensagem.Text = "Backup configurado.";
        }
    }

    private void RestaurarBackup_Click(object sender, RoutedEventArgs e)
    {
        if (!_acesso.Configurado)
        {
            MostrarErro(_acesso.ProblemaNaConfiguracao ?? "Configure o backup antes de restaurar.");
            return;
        }
        var escolha = new EscolherBackupWindow(_acesso, _caminhoDoBanco) { Owner = this };
        if (escolha.ShowDialog() != true || escolha.Baixado is null) return;
        BackupEscolhido = escolha.Baixado;
        DialogResult = true;
    }
}

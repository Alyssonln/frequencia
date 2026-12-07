using System.Windows;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

/// <summary>
/// Primeira abertura, sem banco: "Começar do zero" (o banco vazio é criado ao abrir a Ata) ou "Restaurar de um
/// backup" (login do usuário de backup, se preciso, lista e restauração). Fechar a janela fecha o programa.
/// </summary>
public partial class PrimeiraAberturaWindow : Window
{
    private readonly AcessoAoBackup _acesso;
    private readonly string _caminhoDoBanco;
    private readonly IRelogio _relogio;

    public PrimeiraAberturaWindow(AcessoAoBackup acesso, string caminhoDoBanco, IRelogio relogio)
    {
        _acesso = acesso;
        _caminhoDoBanco = caminhoDoBanco;
        _relogio = relogio;
        InitializeComponent();
    }

    private void ComecarDoZero_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Restaurar_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Erro.Text = "";
            if (_acesso.Configuracao is not { } configuracao)
            {
                Erro.Text = _acesso.ProblemaNaConfiguracao;
                return;
            }
            if (!_acesso.Sessao.Existe
                && new ConfigurarBackupWindow(configuracao, _acesso.Sessao) { Owner = this }.ShowDialog() != true)
                return;

            var escolha = new EscolherBackupWindow(_acesso, _caminhoDoBanco) { Owner = this };
            if (escolha.ShowDialog() != true || escolha.Baixado is null) return;
            escolha.Baixado.Substituir(_relogio);
            MessageBox.Show(this, $"Backup de {escolha.Baixado.FeitoEm:dd/MM/yyyy HH:mm} restaurado.", "Restaurar de um backup",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Erro.Text = $"Não foi possível restaurar: {ex.Message}";
        }
    }
}

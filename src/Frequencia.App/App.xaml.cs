using System.Diagnostics;
using System.IO;
using System.Windows;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

public partial class App : Application
{
    private Ata? _ata;
    private readonly IRelogio _relogio = new RelogioDoSistema();

    /// <summary>
    /// Avisa o Setup que o programa está aberto (AppMutex do installer\AtaDeFrequencia.iss): o Setup pede para fechá-lo,
    /// e fechar normalmente roda o backup ao fechar. O nome é o mesmo do .iss; não mude um sem o outro.
    /// </summary>
    private static readonly Mutex ProgramaAberto = new(false, "Frequencia.AtaDeFrequencia.Aberta");

    /// <summary>Banco na pasta de dados do usuário, nunca na pasta de instalação.</summary>
    public static string CaminhoDoBanco { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frequencia", "frequencia.db");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        GC.KeepAlive(ProgramaAberto); // cria o mutex logo na abertura
        // Até a janela principal aparecer, fechar um diálogo não pode encerrar o programa.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var acesso = AcessoAoBackup.Padrao();

        if (!File.Exists(CaminhoDoBanco)
            && new PrimeiraAberturaWindow(acesso, CaminhoDoBanco, _relogio).ShowDialog() != true)
        {
            Shutdown();
            return;
        }

        _ata = Ata.Abrir(CaminhoDoBanco, _relogio); // sem banco, "Começar do zero" cria o vazio aqui
        MainWindow = new MainWindow(_ata, new BackupDoPrograma(_ata, acesso));
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
        MainWindow.Activate(); // depois da tela de boas-vindas, a janela principal vem para a frente
    }

    /// <summary>
    /// Troca o banco pelo backup baixado e reinicia o programa: fecha a janela principal sem o backup ao fechar,
    /// fecha a Ata, guarda a cópia local do banco atual (no núcleo), troca o arquivo e abre o programa de novo.
    /// A sessão do Supabase fica fora do banco e não muda.
    /// </summary>
    public void RestaurarEReiniciar(BackupBaixado backup)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        (MainWindow as MainWindow)?.FecharSemBackup();
        _ata?.Dispose();
        _ata = null;
        try
        {
            var copia = backup.Substituir(_relogio);
            MessageBox.Show(
                $"Backup de {backup.FeitoEm:dd/MM/yyyy HH:mm} restaurado." +
                (copia is null ? "" : $"\n\nA cópia dos dados anteriores ficou em:\n{copia}") +
                "\n\nO programa vai abrir de novo.",
                "Restaurar backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível trocar os dados: {ex.Message}\n\nO programa vai abrir de novo com os dados que já tinha.",
                "Restaurar backup", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        try
        {
            Process.Start(Environment.ProcessPath!);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível abrir o programa de novo: {ex.Message}\n\nAbra-o pelo atalho.",
                "Restaurar backup", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ata?.Dispose();
        base.OnExit(e);
    }
}

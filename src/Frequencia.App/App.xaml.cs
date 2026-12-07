using System.IO;
using System.Windows;
using Frequencia.App.Backup;
using Frequencia.Nucleo;

namespace Frequencia.App;

public partial class App : Application
{
    private Ata? _ata;

    /// <summary>Banco na pasta de dados do usuário, nunca na pasta de instalação.</summary>
    public static string CaminhoDoBanco { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frequencia", "frequencia.db");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _ata = Ata.Abrir(CaminhoDoBanco, new RelogioDoSistema());
        MainWindow = new MainWindow(_ata, new BackupDoPrograma(_ata, ConfiguracaoDoSupabase.CaminhoPadrao, SessaoProtegida.Padrao));
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ata?.Dispose();
        base.OnExit(e);
    }
}

using System.Windows;
using Frequencia.App.Backup;

namespace Frequencia.App;

/// <summary>"Configurar backup": login do usuário de backup, feito uma vez. A sessão fica guardada com DPAPI.</summary>
public partial class ConfigurarBackupWindow : Window
{
    private readonly ConfiguracaoDoSupabase _configuracao;
    private readonly SessaoProtegida _sessao;

    public ConfigurarBackupWindow(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao)
    {
        _configuracao = configuracao;
        _sessao = sessao;
        InitializeComponent();
        Situacao.Text = sessao.Existe
            ? "O backup já está configurado. Entre de novo só se quiser trocar de usuário."
            : "O backup ainda não está configurado.";
        CampoEmail.Focus();
    }

    private async void Entrar_Click(object sender, RoutedEventArgs e)
    {
        // async void: tudo dentro do try, senão uma falha derrubaria o programa.
        try
        {
            var email = CampoEmail.Text.Trim();
            if (email.Length == 0 || CampoSenha.Password.Length == 0)
            {
                Erro.Text = "Informe o e-mail e a senha.";
                return;
            }
            BotaoEntrar.IsEnabled = false;
            Erro.Text = "";
            await ArmazenamentoSupabase.EntrarAsync(_configuracao, _sessao, email, CampoSenha.Password);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Erro.Text = ex.Message;
        }
        finally
        {
            BotaoEntrar.IsEnabled = true;
        }
    }
}

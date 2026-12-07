using Frequencia.Nucleo;

namespace Frequencia.App.Backup;

/// <summary>
/// Como chegar ao armazenamento dos backups: o supabase.json, lido uma vez, e a sessão do usuário de backup.
/// Não precisa de Ata: a primeira abertura usa para restaurar antes de existir banco.
/// </summary>
public sealed class AcessoAoBackup
{
    /// <summary>Lê o supabase.json do caminho dado; um problema nele não impede o programa de abrir.</summary>
    public AcessoAoBackup(string caminhoDaConfiguracao, SessaoProtegida sessao)
    {
        Sessao = sessao;
        try
        {
            Configuracao = ConfiguracaoDoSupabase.Carregar(caminhoDaConfiguracao);
            if (Configuracao is null)
                ProblemaNaConfiguracao = $"Backup indisponível: falta o arquivo {caminhoDaConfiguracao} (ver docs/configurar-supabase.md).";
        }
        catch (Exception ex)
        {
            ProblemaNaConfiguracao = $"Backup indisponível: {ex.Message}";
        }
    }

    /// <summary>O do programa: o supabase.json ao lado do .exe e a sessão na pasta de dados.</summary>
    public static AcessoAoBackup Padrao() => new(ConfiguracaoDoSupabase.CaminhoPadrao, SessaoProtegida.Padrao);

    /// <summary>O supabase.json lido; nulo se faltar ou estiver errado (o motivo fica em <see cref="ProblemaNaConfiguracao"/>).</summary>
    public ConfiguracaoDoSupabase? Configuracao { get; }

    /// <summary>Por que o backup está indisponível (falta o supabase.json ou ele está errado), para mostrar ao Empregador.</summary>
    public string? ProblemaNaConfiguracao { get; }

    /// <summary>Onde fica a sessão do usuário de backup (a tela "Configurar backup" grava nela).</summary>
    public SessaoProtegida Sessao { get; }

    /// <summary>Há supabase.json e o Empregador já entrou com o usuário de backup.</summary>
    public bool Configurado => Configuracao is not null && Sessao.Existe;

    /// <summary>Um armazenamento novo, que conecta na primeira operação.</summary>
    public IArmazenamentoDeBackup NovoArmazenamento() =>
        new ArmazenamentoSupabase(Configuracao ?? throw new InvalidOperationException(ProblemaNaConfiguracao), Sessao);
}

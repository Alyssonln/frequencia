namespace Frequencia.Nucleo;

/// <summary>O motivo provável de um backup que falhou, para o aviso dizer ao Empregador o que fazer.</summary>
public enum MotivoDaFalhaDoBackup
{
    /// <summary>Sem internet (ou o endereço do Supabase não responde).</summary>
    SemConexao,

    /// <summary>O Supabase respondeu, mas o projeto está pausado ou fora do ar.</summary>
    ArmazenamentoIndisponivel,

    /// <summary>A sessão do usuário de backup não vale mais: é preciso entrar de novo em "Configurar backup".</summary>
    AcessoNegado,
}

/// <summary>
/// Falha do armazenamento remoto já classificada pelo adaptador. Outras exceções também contam como falha
/// do backup, só que sem motivo provável.
/// </summary>
public sealed class FalhaNoArmazenamentoException(MotivoDaFalhaDoBackup motivo, string mensagem, Exception? causa = null)
    : Exception(mensagem, causa)
{
    /// <summary>O motivo provável, que o núcleo guarda para o aviso.</summary>
    public MotivoDaFalhaDoBackup Motivo { get; } = motivo;
}

/// <summary>
/// Mais de 3 dias sem backup bem-sucedido: o aviso em destaque, com a data do último sucesso (nula se nunca houve) e o motivo provável
/// da última falha (nulo se não se sabe).
/// </summary>
public sealed record AvisoDeBackup(DateTime? UltimoSucesso, MotivoDaFalhaDoBackup? MotivoProvavel);

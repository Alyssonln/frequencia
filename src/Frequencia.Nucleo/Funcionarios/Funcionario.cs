namespace Frequencia.Nucleo;

/// <summary>Pessoa que trabalha para o Empregador e cujos dias são registrados.</summary>
public sealed record Funcionario(int Id, string Nome, string? Cargo, DateOnly Admissao, DateOnly? Desligamento)
{
    /// <summary>Funcionário ativo na data: Admissão ≤ data ≤ Desligamento (se houver), inclusive.</summary>
    public bool AtivoEm(DateOnly data) => Admissao <= data && (Desligamento is null || data <= Desligamento);
}

/// <summary>Dados informados pelo Empregador ao cadastrar ou editar um Funcionário.</summary>
public sealed record DadosDoFuncionario(string Nome, string? Cargo, DateOnly Admissao, DateOnly? Desligamento = null);

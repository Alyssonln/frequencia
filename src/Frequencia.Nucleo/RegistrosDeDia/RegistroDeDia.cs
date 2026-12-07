namespace Frequencia.Nucleo;

/// <summary>A classificação de um Registro de dia.</summary>
public enum TipoDeDia
{
    Trabalhado,
    Folga,
    Falta,
    Atestado,
    Ferias,
    Feriado,
}

/// <summary>O que aconteceu com um Funcionário numa data. Há no máximo um por (Funcionário, data).</summary>
public sealed record RegistroDeDia(int FuncionarioId, DateOnly Data, TipoDeDia Tipo, bool Extra, string? Observacao);

/// <summary>Um Funcionário ativo numa data e o seu Registro de dia nela (nulo se ainda não há).</summary>
public sealed record LinhaDoDia(Funcionario Funcionario, RegistroDeDia? Registro);

/// <summary>O que o Empregador informa ao definir um Registro de dia.</summary>
public sealed record DadosDoRegistro(TipoDeDia Tipo, bool Extra = false, string? Observacao = null);

namespace Frequencia.Nucleo;

/// <summary>O Empregador informou dados que o cadastro não aceita. A mensagem é para exibir a ele.</summary>
public sealed class DadosInvalidosException(string mensagem) : Exception(mensagem);

public sealed class FuncionarioNaoEncontradoException(int id) : Exception($"Funcionário {id} não encontrado.");

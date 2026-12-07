namespace Frequencia.Nucleo;

/// <summary>O Empregador informou dados que o cadastro não aceita. A mensagem é para exibir a ele.</summary>
public sealed class DadosInvalidosException(string mensagem) : Exception(mensagem);

/// <summary>
/// O novo período (Admissão/Desligamento) deixaria Registros de dia de fora. O Empregador precisa limpá-los antes.
/// </summary>
public sealed class RegistrosForaDoPeriodoException(IReadOnlyList<DateOnly> datas) : Exception(
    "Há Registros de dia fora do novo período, em " + string.Join(", ", datas.Select(d => d.ToString("dd/MM/yyyy"))) +
    ". Limpe esses registros antes de alterar as datas.")
{
    public IReadOnlyList<DateOnly> Datas { get; } = datas;
}

public sealed class FuncionarioNaoEncontradoException(int id) : Exception($"Funcionário {id} não encontrado.");

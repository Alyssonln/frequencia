using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>Marcações de vários Registros de dia de uma vez. Cada lote é gravado inteiro ou não é gravado.</summary>
public sealed class Lotes
{
    private readonly FrequenciaDbContext _db;
    private readonly RegistrosDeDia _registros;
    private readonly CadastroDeFuncionarios _funcionarios;

    internal Lotes(FrequenciaDbContext db, RegistrosDeDia registros, CadastroDeFuncionarios funcionarios)
    {
        _db = db;
        _registros = registros;
        _funcionarios = funcionarios;
    }

    /// <summary>
    /// "Todos trabalharam": Dia trabalhado para cada Funcionário ativo na data que ainda não tem registro.
    /// Quem já tem registro não muda. Devolve quantos foram marcados.
    /// </summary>
    public int MarcarTodosSemRegistroComoTrabalhado(DateOnly data) => EmLote(() =>
    {
        var semRegistro = _registros.ListarDia(data).Where(l => l.Registro is null).ToList();
        foreach (var linha in semRegistro)
            _registros.Preparar(linha.Funcionario, data, new DadosDoRegistro(TipoDeDia.Trabalhado));
        return semRegistro.Count;
    });

    /// <summary>
    /// Feriado para todos os Funcionários ativos na data, substituindo o que houver (a Observação anterior não fica).
    /// Devolve quantos foram marcados.
    /// </summary>
    public int FeriadoParaTodos(DateOnly data) => EmLote(() =>
    {
        var dia = _registros.ListarDia(data);
        foreach (var linha in dia)
            _registros.Preparar(linha.Funcionario, data, new DadosDoRegistro(TipoDeDia.Feriado));
        return dia.Count;
    });

    /// <summary>
    /// Férias para o Funcionário em cada data de <paramref name="de"/> a <paramref name="ate"/>, domingos incluídos,
    /// só nas datas em que ele está ativo, substituindo o que houver. Vale para datas futuras.
    /// Devolve quantas datas foram marcadas.
    /// </summary>
    public int FeriasPorPeriodo(int funcionarioId, DateOnly de, DateOnly ate)
    {
        if (ate < de)
            throw new DadosInvalidosException("O fim das Férias não pode ser antes do início.");
        var funcionario = _funcionarios.Obter(funcionarioId);

        return EmLote(() =>
        {
            var marcadas = 0;
            for (var data = de; data <= ate; data = data.AddDays(1))
            {
                if (!funcionario.AtivoEm(data)) continue;
                _registros.Preparar(funcionario, data, new DadosDoRegistro(TipoDeDia.Ferias));
                marcadas++;
            }
            return marcadas;
        });
    }

    /// <summary>Prepara e grava tudo junto; se algo falhar no meio, nada do lote fica pendente.</summary>
    private int EmLote(Func<int> preparar)
    {
        int quantos;
        try
        {
            quantos = preparar();
        }
        catch
        {
            _db.ChangeTracker.Clear();
            throw;
        }
        _db.SalvarOuDescartar();
        return quantos;
    }
}

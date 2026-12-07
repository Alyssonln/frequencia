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

    /// <summary>
    /// Seleção na grade → tipo: substitui o registro de cada célula em que o Funcionário está ativo
    /// (sem extra e sem Observação). Células inativas são ignoradas. Devolve quantas foram alteradas.
    /// </summary>
    public int AplicarTipo(IEnumerable<DiaDoFuncionario> celulas, TipoDeDia tipo) => EmLote(() =>
    {
        var aplicadas = 0;
        foreach (var (funcionario, data) in Ativas(celulas))
        {
            _registros.Preparar(funcionario, data, new DadosDoRegistro(tipo));
            aplicadas++;
        }
        return aplicadas;
    });

    /// <summary>
    /// Seleção na grade → "Mais…": só mexe nas células que já têm registro. O extra só é marcado em Dia trabalhado
    /// (e nunca desmarcado aqui); a Observação só é aplicada se não estiver em branco. Devolve quantas células mudaram de fato.
    /// </summary>
    public int AplicarExtraEObservacao(IEnumerable<DiaDoFuncionario> celulas, bool marcarExtra, string? observacao) => EmLote(() =>
    {
        var novaObservacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim();
        var alteradas = 0;
        foreach (var (funcionario, data) in Ativas(celulas))
        {
            if (_registros.Obter(funcionario.Id, data) is not { } atual) continue;
            var extra = atual.Extra || (marcarExtra && atual.Tipo == TipoDeDia.Trabalhado);
            var observacaoFinal = novaObservacao ?? atual.Observacao;
            if (extra == atual.Extra && observacaoFinal == atual.Observacao) continue;
            _registros.Preparar(funcionario, data, new DadosDoRegistro(atual.Tipo, extra, observacaoFinal));
            alteradas++;
        }
        return alteradas;
    });

    /// <summary>Seleção na grade → "Limpar registros": apaga o registro de cada célula que tem. Devolve quantos foram apagados.</summary>
    public int Limpar(IEnumerable<DiaDoFuncionario> celulas) => EmLote(() =>
    {
        var limpas = 0;
        foreach (var celula in celulas.Distinct())
            if (_registros.PrepararLimpeza(celula.FuncionarioId, celula.Data))
                limpas++;
        return limpas;
    });

    /// <summary>As células distintas do conjunto em que o Funcionário está ativo, com o Funcionário já carregado.</summary>
    private IEnumerable<(Funcionario Funcionario, DateOnly Data)> Ativas(IEnumerable<DiaDoFuncionario> celulas)
    {
        var funcionarios = new Dictionary<int, Funcionario>();
        foreach (var celula in celulas.Distinct())
        {
            if (!funcionarios.TryGetValue(celula.FuncionarioId, out var funcionario))
                funcionarios[celula.FuncionarioId] = funcionario = _funcionarios.Obter(celula.FuncionarioId);
            if (funcionario.AtivoEm(celula.Data))
                yield return (funcionario, celula.Data);
        }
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

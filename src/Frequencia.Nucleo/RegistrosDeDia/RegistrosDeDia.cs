using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>Os Registros de dia da Ata de frequência: obter, definir e limpar um por (Funcionário, data).</summary>
public sealed class RegistrosDeDia
{
    private readonly FrequenciaDbContext _db;
    private readonly CadastroDeFuncionarios _funcionarios;

    internal RegistrosDeDia(FrequenciaDbContext db, CadastroDeFuncionarios funcionarios)
    {
        _db = db;
        _funcionarios = funcionarios;
    }

    /// <summary>Uma linha por Funcionário ativo na data, em ordem alfabética, com o Registro de dia, se houver.</summary>
    public IReadOnlyList<LinhaDoDia> ListarDia(DateOnly data)
    {
        var registros = _db.RegistrosDeDia.Where(r => r.Data == data).ToDictionary(r => r.FuncionarioId, r => r.ParaRegistro());
        return _funcionarios.ListarAtivosEm(data)
            .Select(f => new LinhaDoDia(f, registros.GetValueOrDefault(f.Id)))
            .ToList();
    }

    public RegistroDeDia? Obter(int funcionarioId, DateOnly data) => Buscar(funcionarioId, data)?.ParaRegistro();

    /// <summary>Cria ou substitui o Registro de dia. Extra só é aceito em Dia trabalhado.</summary>
    public RegistroDeDia Definir(int funcionarioId, DateOnly data, DadosDoRegistro dados)
    {
        if (dados.Extra && dados.Tipo != TipoDeDia.Trabalhado)
            throw new DadosInvalidosException("Só um Dia trabalhado pode ser marcado como extra.");

        var funcionario = _funcionarios.Obter(funcionarioId);
        if (!_db.Funcionarios.Where(f => f.Id == funcionarioId).Any(FuncionarioEntidade.AtivoEm(data)))
            throw new DadosInvalidosException(
                $"{funcionario.Nome} não estava na empresa em {data:dd/MM/yyyy}: o registro precisa ficar entre a Admissão e o Desligamento.");

        var observacao = string.IsNullOrWhiteSpace(dados.Observacao) ? null : dados.Observacao.Trim();
        var entidade = Buscar(funcionarioId, data);
        if (entidade is null)
        {
            entidade = new RegistroDeDiaEntidade { FuncionarioId = funcionarioId, Data = data };
            _db.RegistrosDeDia.Add(entidade);
        }
        entidade.Tipo = dados.Tipo;
        entidade.Extra = dados.Extra;
        entidade.Observacao = observacao;
        _db.SalvarOuDescartar();
        return entidade.ParaRegistro();
    }

    /// <summary>
    /// Escolhe o Tipo de dia, mantendo a Observação. Se o tipo mudar, o extra é desmarcado.
    /// </summary>
    public RegistroDeDia DefinirTipo(int funcionarioId, DateOnly data, TipoDeDia tipo)
    {
        var atual = Obter(funcionarioId, data);
        var extra = atual is not null && atual.Tipo == tipo && atual.Extra;
        return Definir(funcionarioId, data, new DadosDoRegistro(tipo, extra, atual?.Observacao));
    }

    /// <summary>Apaga o Registro de dia, se houver. A data volta a não ter registro.</summary>
    public void Limpar(int funcionarioId, DateOnly data)
    {
        if (Buscar(funcionarioId, data) is not { } entidade) return;
        _db.RegistrosDeDia.Remove(entidade);
        _db.SalvarOuDescartar();
    }

    private RegistroDeDiaEntidade? Buscar(int funcionarioId, DateOnly data) =>
        _db.RegistrosDeDia.SingleOrDefault(r => r.FuncionarioId == funcionarioId && r.Data == data);
}

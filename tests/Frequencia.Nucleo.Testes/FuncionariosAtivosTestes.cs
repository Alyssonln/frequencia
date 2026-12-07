namespace Frequencia.Nucleo.Testes;

public sealed class FuncionariosAtivosTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static IEnumerable<string> Nomes(IEnumerable<Funcionario> funcionarios) => funcionarios.Select(f => f.Nome);

    [Fact]
    public void Ativos_numa_data_respeitam_admissao_e_desligamento_inclusive()
    {
        using var ata = _banco.Abrir();
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Fábio Nunes", "Gerente", new DateOnly(2021, 2, 1)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", "Caixa", new DateOnly(2026, 12, 3)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", "Vendedora", new DateOnly(2022, 5, 2), new DateOnly(2026, 12, 4)));

        Assert.Equal(["Elisa Rocha", "Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosEm(new DateOnly(2026, 12, 2))));
        Assert.Equal(["Carla Dias", "Elisa Rocha", "Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosEm(new DateOnly(2026, 12, 3))));
        Assert.Equal(["Carla Dias", "Elisa Rocha", "Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosEm(new DateOnly(2026, 12, 4))));
        Assert.Equal(["Carla Dias", "Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosEm(new DateOnly(2026, 12, 5))));
    }

    [Fact]
    public void Ativos_hoje_usam_a_data_do_relogio()
    {
        using var ata = _banco.Abrir();
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2022, 5, 2), new DateOnly(2026, 12, 4)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Fábio Nunes", null, new DateOnly(2021, 2, 1)));

        _banco.Relogio.Hoje = new DateOnly(2026, 12, 4);
        Assert.Equal(["Elisa Rocha", "Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosHoje()));

        _banco.Relogio.Hoje = new DateOnly(2026, 12, 7);
        Assert.Equal(["Fábio Nunes"], Nomes(ata.Funcionarios.ListarAtivosHoje()));
    }
}

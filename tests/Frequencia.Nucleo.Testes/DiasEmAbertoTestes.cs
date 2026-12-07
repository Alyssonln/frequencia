namespace Frequencia.Nucleo.Testes;

/// <summary>Hoje, nestes testes, é segunda-feira, 07/12/2026. O domingo da semana é 06/12.</summary>
public sealed class DiasEmAbertoTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static IEnumerable<(DateOnly, string)> Pares(IEnumerable<DiaEmAberto> dias) =>
        dias.Select(d => (d.Data, d.Funcionario.Nome));

    [Fact]
    public void Admissao_no_meio_do_mes_abre_de_segunda_a_sabado_ate_hoje_sem_o_domingo()
    {
        using var ata = _banco.Abrir();
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, Dez(3)));

        Assert.Equal(
            [(Dez(3), "Carla Dias"), (Dez(4), "Carla Dias"), (Dez(5), "Carla Dias"), (Dez(7), "Carla Dias")],
            Pares(ata.Registros.ListarDiasEmAberto()));
    }

    [Fact]
    public void Data_futura_nunca_fica_em_aberto_e_registro_no_futuro_nao_conta()
    {
        using var ata = _banco.Abrir();
        var carla = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, Dez(5)));
        ata.Registros.Definir(carla.Id, Dez(9), new DadosDoRegistro(TipoDeDia.Ferias));

        Assert.Equal([(Dez(5), "Carla Dias"), (Dez(7), "Carla Dias")], Pares(ata.Registros.ListarDiasEmAberto()));

        _banco.Relogio.Hoje = Dez(10);
        Assert.Equal(
            [(Dez(5), "Carla Dias"), (Dez(7), "Carla Dias"), (Dez(8), "Carla Dias"), (Dez(10), "Carla Dias")],
            Pares(ata.Registros.ListarDiasEmAberto()));
    }

    [Fact]
    public void Depois_do_desligamento_nao_ha_dia_em_aberto()
    {
        using var ata = _banco.Abrir();
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, Dez(1), Dez(3)));

        Assert.Equal(
            [(Dez(1), "Elisa Rocha"), (Dez(2), "Elisa Rocha"), (Dez(3), "Elisa Rocha")],
            Pares(ata.Registros.ListarDiasEmAberto()));
    }

    [Fact]
    public void Limpar_um_registro_de_segunda_a_sabado_no_passado_volta_a_deixar_a_data_em_aberto()
    {
        using var ata = _banco.Abrir();
        var carla = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, Dez(4)));
        foreach (var dia in new[] { 4, 5, 6, 7 })
            ata.Registros.Definir(carla.Id, Dez(dia), new DadosDoRegistro(TipoDeDia.Trabalhado));
        Assert.Empty(ata.Registros.ListarDiasEmAberto());

        ata.Registros.Limpar(carla.Id, Dez(5));
        ata.Registros.Limpar(carla.Id, Dez(6));

        Assert.Equal([(Dez(5), "Carla Dias")], Pares(ata.Registros.ListarDiasEmAberto()));
    }

    [Fact]
    public void Linha_do_dia_fica_em_aberto_so_sem_registro_de_segunda_a_sabado_ate_hoje()
    {
        using var ata = _banco.Abrir();
        var carla = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, Dez(1)));
        ata.Registros.Definir(carla.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Folga));

        bool EmAberto(DateOnly data) => Assert.Single(ata.Registros.ListarDia(data)).EmAberto;

        Assert.True(EmAberto(Dez(3)));
        Assert.False(EmAberto(Dez(4)));  // tem registro
        Assert.False(EmAberto(Dez(6)));  // domingo
        Assert.True(EmAberto(Dez(7)));   // hoje
        Assert.False(EmAberto(Dez(8)));  // futuro
    }

    [Fact]
    public void Lista_vem_por_data_e_depois_por_nome()
    {
        using var ata = _banco.Abrir();
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Fábio Nunes", null, Dez(5)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Bruno Lima", null, Dez(7)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, Dez(5)));

        Assert.Equal(
            [(Dez(5), "Carla Dias"), (Dez(5), "Fábio Nunes"), (Dez(7), "Bruno Lima"), (Dez(7), "Carla Dias"), (Dez(7), "Fábio Nunes")],
            Pares(ata.Registros.ListarDiasEmAberto()));
    }
}

namespace Frequencia.Nucleo.Testes;

/// <summary>Operações sobre um conjunto de células (Funcionário, data) da grade. Hoje, nestes testes, é 07/12/2026.</summary>
public sealed class SelecaoMultiplaTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static Funcionario Cadastrar(Ata ata, string nome, DateOnly admissao, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, null, admissao, desligamento));

    [Fact]
    public void Aplicar_tipo_substitui_o_registro_de_cada_celula_e_ignora_as_inativas()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        var carla = Cadastrar(ata, "Carla Dias", Dez(3));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Inventário"));

        var aplicadas = ata.Lotes.AplicarTipo(
            [new(ana.Id, Dez(1)), new(ana.Id, Dez(2)), new(carla.Id, Dez(1)), new(carla.Id, Dez(2)), new(carla.Id, Dez(3))],
            TipoDeDia.Folga);

        Assert.Equal(3, aplicadas);
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(1), TipoDeDia.Folga, false, null), ata.Registros.Obter(ana.Id, Dez(1)));
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(2), TipoDeDia.Folga, false, null), ata.Registros.Obter(ana.Id, Dez(2)));
        Assert.Equal(new RegistroDeDia(carla.Id, Dez(3), TipoDeDia.Folga, false, null), ata.Registros.Obter(carla.Id, Dez(3)));
        Assert.Null(ata.Registros.Obter(carla.Id, Dez(1)));
        Assert.Null(ata.Registros.Obter(carla.Id, Dez(2)));
    }

    [Fact]
    public void Mais_marca_extra_so_em_trabalhado_aplica_a_observacao_e_ignora_celulas_sem_registro()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        ata.Registros.Definir(ana.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Folga, Observacao: "Folga pelo sábado"));

        var alteradas = ata.Lotes.AplicarExtraEObservacao(
            [new(ana.Id, Dez(1)), new(ana.Id, Dez(2)), new(ana.Id, Dez(3))], marcarExtra: true, observacao: "  Inventário ");

        Assert.Equal(2, alteradas);
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(1), TipoDeDia.Trabalhado, true, "Inventário"), ata.Registros.Obter(ana.Id, Dez(1)));
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(2), TipoDeDia.Folga, false, "Inventário"), ata.Registros.Obter(ana.Id, Dez(2)));
        Assert.Null(ata.Registros.Obter(ana.Id, Dez(3)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Mais_com_observacao_em_branco_mantem_as_observacoes_existentes(string? observacao)
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        ata.Registros.Definir(ana.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso: chegou 08:10"));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));

        var alteradas = ata.Lotes.AplicarExtraEObservacao([new(ana.Id, Dez(1)), new(ana.Id, Dez(2))], marcarExtra: false, observacao);

        Assert.Equal(0, alteradas);
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(1), TipoDeDia.Trabalhado, false, "Atraso: chegou 08:10"), ata.Registros.Obter(ana.Id, Dez(1)));
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(2), TipoDeDia.Trabalhado, true, null), ata.Registros.Obter(ana.Id, Dez(2)));
    }

    [Fact]
    public void Limpar_em_conjunto_apaga_os_registros_das_celulas_e_ignora_as_vazias()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        var bruno = Cadastrar(ata, "Bruno Lima", Dez(1));
        ata.Registros.Definir(ana.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Falta));
        ata.Registros.Definir(bruno.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Folga));

        var limpas = ata.Lotes.Limpar([new(ana.Id, Dez(1)), new(ana.Id, Dez(2)), new(ana.Id, Dez(3))]);

        Assert.Equal(2, limpas);
        Assert.Null(ata.Registros.Obter(ana.Id, Dez(1)));
        Assert.Null(ata.Registros.Obter(ana.Id, Dez(2)));
        Assert.NotNull(ata.Registros.Obter(bruno.Id, Dez(1)));
    }
}

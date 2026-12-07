using System.Globalization;
using System.Text;

namespace Frequencia.Nucleo;

/// <summary>
/// Um documento pronto para imprimir em PDF: o HTML (já com o CSS de impressão), a orientação da página,
/// o nome sugerido para o arquivo e quantos Dias em aberto o período tem (para o aviso antes de exportar).
/// </summary>
public sealed record DocumentoParaImprimir(string Html, bool Paisagem, string NomeSugerido, int DiasEmAberto);

/// <summary>Gera o HTML dos relatórios da Ata de frequência. O WPF só imprime.</summary>
public sealed class Relatorios
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private const string NotaDeRodape = "Controle interno de frequência — não é registro de ponto.";

    private readonly Grade _grade;
    private readonly IRelogio _relogio;

    internal Relatorios(Grade grade, IRelogio relogio)
    {
        _grade = grade;
        _relogio = relogio;
    }

    /// <summary>
    /// Relatório mensal: A4 paisagem. Página 1, a grade do mês com legenda e totais; página 2, o resumo por
    /// Funcionário e as Observações do mês. Sem nome da empresa.
    /// </summary>
    public DocumentoParaImprimir Mensal(int ano, int mes)
    {
        var grade = _grade.DoMes(ano, mes);
        var titulo = Titulo(ano, mes);
        var geradoEm = GeradoEm();

        var html = InicioDoDocumento(titulo, CssDePagina("A4 landscape", "10mm 10mm 14mm 10mm") + CssDoRelatorioMensal);

        html.Append("<section class=\"folha\" id=\"pagina-1\">");
        Cabecalho(html, "cabecalho-1", titulo, geradoEm);
        Legenda(html);
        GradeDoMes(html, grade);
        html.Append("</section>");

        html.Append("<section class=\"folha\" id=\"pagina-2\">");
        Cabecalho(html, "cabecalho-2", titulo, geradoEm);
        ResumoPorFuncionario(html, grade);
        Observacoes(html, grade);
        html.Append("</section>");

        html.Append("</body></html>");
        var diasEmAberto = grade.Linhas.Sum(l => l.Resumo.EmAberto);
        return new DocumentoParaImprimir(html.ToString(), Paisagem: true, $"Frequencia-{ano:0000}-{mes:00}.pdf", diasEmAberto);
    }

    /// <summary>
    /// Ficha do funcionário: A4 retrato, uma página por Funcionário com seus dias no mês, o resumo e as linhas
    /// de assinatura. Com <paramref name="funcionarioId"/>, só a desse Funcionário; sem ele, a de todos os ativos no mês.
    /// </summary>
    public DocumentoParaImprimir Fichas(int ano, int mes, int? funcionarioId = null)
    {
        var grade = _grade.DoMes(ano, mes);
        var titulo = Titulo(ano, mes);
        var geradoEm = GeradoEm();
        var linhas = funcionarioId is { } id
            ? grade.Linhas.Where(l => l.Funcionario.Id == id).ToList()
            : grade.Linhas.ToList();
        if (funcionarioId is not null && linhas.Count == 0)
            throw new DadosInvalidosException($"O Funcionário não estava ativo em {NomeDoMes(ano, mes)}.");

        var html = InicioDoDocumento(titulo, CssDePagina("A4 portrait", "12mm 12mm 16mm 12mm") + CssDaFicha);
        foreach (var linha in linhas)
        {
            var funcionario = linha.Funcionario;
            html.Append($"<section class=\"folha\" id=\"ficha-{funcionario.Id}\" data-funcionario=\"{EscaparHtml(funcionario.Nome)}\">");
            CabecalhoDaFicha(html, funcionario, titulo, geradoEm);
            DiasDaFicha(html, linha);
            ResumoDaFicha(html, linha);
            html.Append($"<div class=\"assinaturas\" id=\"assinaturas-{funcionario.Id}\">")
                .Append($"<div>Empregador</div><div>{EscaparHtml(funcionario.Nome)}</div></div>");
            html.Append("</section>");
        }
        html.Append("</body></html>");

        var nome = funcionarioId is null
            ? $"Fichas-{ano:0000}-{mes:00}.pdf"
            : $"Ficha-{ParaNomeDeArquivo(linhas[0].Funcionario.Nome)}-{ano:0000}-{mes:00}.pdf";
        return new DocumentoParaImprimir(html.ToString(), Paisagem: false, nome, linhas.Sum(l => l.Resumo.EmAberto));
    }

    /// <summary>Quadro com os totais do mês do Funcionário, na mesma ordem do resumo do Relatório mensal.</summary>
    private static void ResumoDaFicha(StringBuilder html, LinhaDaGrade linha)
    {
        html.Append($"<div class=\"resumo\" id=\"resumo-{linha.Funcionario.Id}\"><h2>Resumo do mês</h2><div class=\"totais\">");
        foreach (var (_, longo, valor) in Totais)
            html.Append($"<span>{longo} <b>{valor(linha.Resumo)}</b></span>");
        html.Append("</div></div>");
    }

    private static readonly string[] DiasDaSemana = ["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"];

    /// <summary>Um dia por linha, só as datas em que o Funcionário estava ativo: data, dia da semana, situação e Observação.</summary>
    private static void DiasDaFicha(StringBuilder html, LinhaDaGrade linha)
    {
        html.Append($"<table id=\"dias-{linha.Funcionario.Id}\" class=\"lista\"><thead><tr>")
            .Append("<th class=\"data\">Data</th><th class=\"dia\">Dia</th><th class=\"situacao\">Situação</th><th>Observação</th>")
            .Append("</tr></thead><tbody>");
        foreach (var celula in linha.Celulas.Where(c => !c.Inativo))
        {
            var domingo = celula.Data.DayOfWeek == DayOfWeek.Sunday;
            var (classe, situacao) = celula switch
            {
                { Tipo: { } tipo } => (Classe(tipo), Situacao(celula)),
                { EmAberto: true } => ("em-aberto", "em aberto"),
                _ => (null, ""),
            };
            html.Append(domingo ? "<tr class=\"domingo\">" : "<tr>")
                .Append($"<td>{celula.Data.ToString("dd'/'MM", PtBr)}</td><td>{DiasDaSemana[(int)celula.Data.DayOfWeek]}</td>")
                .Append(classe is null ? "<td>" : $"<td class=\"{classe}\">").Append($"{situacao}</td>")
                .Append($"<td>{EscaparHtml(celula.Observacao ?? "")}</td></tr>");
        }
        html.Append("</tbody></table>");
    }

    /// <summary>Título e data de geração, com nome, cargo, Admissão e Desligamento do Funcionário.</summary>
    private static void CabecalhoDaFicha(StringBuilder html, Funcionario funcionario, string titulo, string geradoEm)
    {
        var quem = funcionario.Cargo is { } cargo ? $"{funcionario.Nome} — {cargo}" : funcionario.Nome;
        var periodo = $"Admissão: {funcionario.Admissao.ToString("dd'/'MM'/'yyyy", PtBr)}";
        if (funcionario.Desligamento is { } desligamento)
            periodo += $" · Desligamento: {desligamento.ToString("dd'/'MM'/'yyyy", PtBr)}";
        html.Append($"""<header class="cabecalho" id="cabecalho-{funcionario.Id}"><div><h1>{EscaparHtml(titulo)}</h1>""")
            .Append($"""<div class="quem"><b>{EscaparHtml(quem)}</b></div><div class="periodo">{periodo}</div></div>""")
            .Append($"""<span>Gerado em {geradoEm}</span></header>""");
    }

    /// <summary>Tira do nome os caracteres que o Windows não aceita em nome de arquivo.</summary>
    private static string ParaNomeDeArquivo(string nome) =>
        string.Concat(nome.Where(c => !"\\/:*?\"<>|".Contains(c) && !char.IsControl(c))).Trim();

    /// <summary>"dezembro de 2026".</summary>
    private static string NomeDoMes(int ano, int mes) => new DateOnly(ano, mes, 1).ToString("MMMM 'de' yyyy", PtBr);

    /// <summary>O título de todo relatório: "Ata de frequência — dezembro de 2026".</summary>
    private static string Titulo(int ano, int mes) => $"Ata de frequência — {NomeDoMes(ano, mes)}";

    /// <summary>Data e hora de geração, para o cabeçalho.</summary>
    private string GeradoEm() => _relogio.Agora.ToString("dd/MM/yyyy HH:mm", PtBr);

    /// <summary>O início do HTML até a abertura do &lt;body&gt;, com o título e o CSS de impressão.</summary>
    private static StringBuilder InicioDoDocumento(string titulo, string css) => new StringBuilder().Append($"""
        <!DOCTYPE html>
        <html lang="pt-BR"><head><meta charset="utf-8"><title>{EscaparHtml(titulo)}</title>
        <style>{css}</style></head><body>
        """);

    /// <summary>Os Tipos de dia na ordem da legenda e dos totais: classe CSS e rótulo.</summary>
    private static readonly (TipoDeDia Tipo, string Classe, string Rotulo)[] Tipos =
    [
        (TipoDeDia.Trabalhado, "t-trabalhado", "Trabalhado"),
        (TipoDeDia.Folga, "t-folga", "Folga"),
        (TipoDeDia.Falta, "t-falta", "Falta"),
        (TipoDeDia.Atestado, "t-atestado", "Atestado"),
        (TipoDeDia.Ferias, "t-ferias", "Férias"),
        (TipoDeDia.Feriado, "t-feriado", "Feriado"),
    ];

    private static string Rotulo(TipoDeDia tipo) => Tipos.First(t => t.Tipo == tipo).Rotulo;

    private static string Classe(TipoDeDia tipo) => Tipos.First(t => t.Tipo == tipo).Classe;

    /// <summary>A situação de um dia com Registro de dia: o Tipo de dia e "(extra)" se for Dia extra.</summary>
    private static string Situacao(CelulaDaGrade celula) => Rotulo(celula.Tipo!.Value) + (celula.Extra ? " (extra)" : "");

    /// <summary>Os totais do resumo, na ordem das colunas: título curto (grade), título longo (resumo) e valor.</summary>
    private static readonly (string Curto, string Longo, Func<ResumoDoMes, int> Valor)[] Totais =
    [
        ("Trab.", "Trabalhados", r => r.Trabalhados),
        ("Ext.", "Extras", r => r.Extras),
        ("Folg.", "Folgas", r => r.Folgas),
        ("Falt.", "Faltas", r => r.Faltas),
        ("Atest.", "Atestados", r => r.Atestados),
        ("Férias", "Férias", r => r.Ferias),
        ("Feriad.", "Feriados", r => r.Feriados),
        ("Ab.", "Em aberto", r => r.EmAberto),
    ];

    private static readonly string[] LetrasDaSemana = ["D", "S", "T", "Q", "Q", "S", "S"];

    private static void Legenda(StringBuilder html)
    {
        html.Append("<div class=\"legenda\">");
        foreach (var (_, classe, rotulo) in Tipos)
            html.Append($"<span class=\"{classe}\">{rotulo}</span>");
        html.Append("<span class=\"em-aberto\">Dia em aberto</span><span class=\"domingo\">domingo / inativo</span>")
            .Append("<span>¹ Dia extra</span><span>* tem Observação</span></div>");
    }

    /// <summary>Página 1: Funcionários nas linhas, dias nas colunas, células só com cor e os totais do mês.</summary>
    private static void GradeDoMes(StringBuilder html, GradeDoMes grade)
    {
        html.Append("<table class=\"grade\"><thead><tr><th class=\"nome\">Funcionário</th>");
        foreach (var dia in grade.Dias)
            html.Append($"<th>{dia.Day}<br>{LetrasDaSemana[(int)dia.DayOfWeek]}</th>");
        foreach (var (curto, longo, _) in Totais)
            html.Append($"<th class=\"total\" title=\"{longo}\">{curto}</th>");
        html.Append("</tr></thead><tbody>");

        foreach (var linha in grade.Linhas)
        {
            var funcionario = linha.Funcionario;
            html.Append($"<tr class=\"funcionario\" data-funcionario=\"{EscaparHtml(funcionario.Nome)}\"><td class=\"nome\">{EscaparHtml(funcionario.Nome)}");
            if (funcionario.Desligamento is { } desligamento)
                html.Append($" <small>(desl. {desligamento.ToString("dd'/'MM", PtBr)})</small>");
            html.Append("</td>");
            foreach (var celula in linha.Celulas)
                html.Append($"<td class=\"c{(ClasseDaCelula(celula) is { } classe ? " " + classe : "")}\">{Sinais(celula)}</td>");
            foreach (var (_, _, valor) in Totais)
                html.Append($"<td class=\"total\">{valor(linha.Resumo)}</td>");
            html.Append("</tr>");
        }
        html.Append("</tbody></table>");
    }

    /// <summary>Página 2, primeira parte: nome, cargo e os totais do mês de cada Funcionário.</summary>
    private static void ResumoPorFuncionario(StringBuilder html, GradeDoMes grade)
    {
        html.Append("<h2>Resumo por Funcionário</h2><table id=\"resumo\" class=\"lista\"><thead><tr><th>Funcionário</th><th>Cargo</th>");
        foreach (var (_, longo, _) in Totais)
            html.Append($"<th class=\"numero\">{longo}</th>");
        html.Append("</tr></thead><tbody>");
        foreach (var linha in grade.Linhas)
        {
            html.Append($"<tr><td>{EscaparHtml(linha.Funcionario.Nome)}</td><td>{EscaparHtml(linha.Funcionario.Cargo ?? "")}</td>");
            foreach (var (_, _, valor) in Totais)
                html.Append($"<td class=\"numero\">{valor(linha.Resumo)}</td>");
            html.Append("</tr>");
        }
        html.Append("</tbody></table>");
    }

    /// <summary>Página 2, segunda parte: as Observações do mês por data e, na mesma data, pela ordem dos Funcionários.</summary>
    private static void Observacoes(StringBuilder html, GradeDoMes grade)
    {
        var observacoes = grade.Linhas
            .SelectMany((linha, ordem) => linha.Celulas
                .Where(c => c.TemObservacao)
                .Select(c => (Celula: c, linha.Funcionario, Ordem: ordem)))
            .OrderBy(o => o.Celula.Data).ThenBy(o => o.Ordem)
            .ToList();

        html.Append("<h2>Observações</h2><table id=\"observacoes\" class=\"lista\"><thead><tr>")
            .Append("<th class=\"data\">Data</th><th class=\"pessoa\">Funcionário</th><th class=\"situacao\">Situação</th><th>Observação</th>")
            .Append("</tr></thead><tbody>");
        foreach (var (celula, funcionario, _) in observacoes)
            html.Append($"<tr><td>{celula.Data.ToString("dd'/'MM", PtBr)}</td><td>{EscaparHtml(funcionario.Nome)}</td>")
                .Append($"<td>{Situacao(celula)}</td><td>{EscaparHtml(celula.Observacao!)}</td></tr>");
        html.Append("</tbody></table>");
        if (observacoes.Count == 0)
            html.Append("<p class=\"vazio\">Nenhuma Observação neste mês.</p>");
    }

    private static string? ClasseDaCelula(CelulaDaGrade celula) => celula switch
    {
        { Inativo: true } => "inativo",
        { Tipo: { } tipo } => Classe(tipo),
        { EmAberto: true } => "em-aberto",
        _ when celula.Data.DayOfWeek == DayOfWeek.Sunday => "domingo",
        _ => null,
    };

    private static string Sinais(CelulaDaGrade celula) =>
        (celula.Extra ? "<sup>¹</sup>" : "") + (celula.TemObservacao ? "<sup>*</sup>" : "");

    private static void Cabecalho(StringBuilder html, string id, string titulo, string geradoEm) =>
        html.Append($"""<header class="cabecalho" id="{id}"><h1>{EscaparHtml(titulo)}</h1><span>Gerado em {geradoEm}</span></header>""");

    /// <summary>Escapa só o que o HTML exige; acentos ficam como estão (a página é UTF-8).</summary>
    private static string EscaparHtml(string texto) => texto
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    /// <summary>
    /// A regra @page: tamanho e margens da folha, com o rodapé (nota de controle interno e "Página X de Y")
    /// nas margens, igual em todos os relatórios.
    /// </summary>
    private static string CssDePagina(string tamanho, string margens) => $$"""
        @page {
          size: {{tamanho}};
          margin: {{margens}};
          @bottom-left { content: "{{NotaDeRodape}}"; font: 8pt "Segoe UI", Arial, sans-serif; color: #555; }
          @bottom-right { content: "Página " counter(page) " de " counter(pages); font: 8pt "Segoe UI", Arial, sans-serif; color: #555; }
        }
        {{CssComum}}
        """;

    /// <summary>
    /// CSS comum aos relatórios: cores de fundo sempre impressas (a informação está na cor), uma folha por
    /// &lt;section class="folha"&gt;, cabeçalho, cores dos Tipos de dia e tabelas de lista.
    /// </summary>
    private const string CssComum = """
        * { box-sizing: border-box; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
        body { margin: 0; font: 9pt "Segoe UI", Arial, sans-serif; color: #111; }
        .folha { break-after: page; }
        .folha:last-child { break-after: auto; }
        .cabecalho { display: flex; justify-content: space-between; align-items: flex-end; border-bottom: 2px solid #111; padding-bottom: 4px; margin-bottom: 8px; }
        .cabecalho h1 { font-size: 14pt; margin: 0; }
        .cabecalho span { font-size: 8pt; color: #444; }
        h2 { font-size: 11pt; margin: 10px 0 4px; }

        .t-trabalhado { background: #c8ebc8; } .t-folga { background: #c6dff7; } .t-falta { background: #f6c4c4; }
        .t-atestado { background: #fbd9b0; } .t-ferias { background: #ddccf2; } .t-feriado { background: #bfc4ca; }
        .em-aberto { background: repeating-linear-gradient(45deg, #fff3cd 0 3px, #ffd86b 3px 6px); }
        .domingo, .inativo { background: #f1f3f5; }

        table { border-collapse: collapse; width: 100%; }
        table.lista th, table.lista td { border: 1px solid #adb5bd; padding: 2px 5px; text-align: left; font-size: 8.5pt; }
        table.lista th { background: #f1f3f5; }
        table.lista .numero { text-align: center; }
        table.lista tr { break-inside: avoid; }
        .vazio { color: #555; font-style: italic; }
        """;

    /// <summary>Relatório mensal: legenda, grade do mês com células só de cor e as listas da página 2.</summary>
    private const string CssDoRelatorioMensal = """
        .legenda { display: flex; flex-wrap: wrap; gap: 6px; font-size: 8pt; margin: 0 0 6px; }
        .legenda span { padding: 1px 6px; border: 1px solid #868e96; border-radius: 2px; }

        table.grade { border-collapse: separate; border-spacing: 2px; table-layout: fixed; }
        table.grade th { font-size: 7pt; font-weight: 600; line-height: 1.1; }
        table.grade th.nome, table.grade td.nome { width: 34mm; text-align: left; font-size: 8pt; white-space: nowrap; overflow: hidden; }
        table.grade td.nome small { color: #555; font-size: 7pt; }
        table.grade td.c { height: 5.5mm; border: 1px solid #495057; border-radius: 2px; position: relative; padding: 0; }
        table.grade td.c sup { position: absolute; top: 0; right: 1px; font-size: 6.5pt; line-height: 1; font-weight: 700; }
        table.grade td.c sup + sup { right: 6px; }
        table.grade th.total { width: 7.5mm; }
        table.grade td.total { text-align: center; font-size: 8pt; background: #f8f9fa; }

        table.lista th.data { width: 16mm; } table.lista th.pessoa { width: 45mm; } table.lista th.situacao { width: 35mm; }
        """;

    /// <summary>Ficha do funcionário: quem e o período no cabeçalho, lista de dias, quadro de resumo e assinaturas.</summary>
    private const string CssDaFicha = """
        .cabecalho .quem { font-size: 10pt; margin-top: 2px; }
        .cabecalho .periodo { font-size: 8.5pt; color: #444; }
        table.lista th.data { width: 16mm; } table.lista th.dia { width: 12mm; } table.lista th.situacao { width: 38mm; }
        table.lista td { padding-top: 1px; padding-bottom: 1px; }
        .resumo { border: 1px solid #495057; padding: 6px 8px; margin-top: 8px; break-inside: avoid; }
        .resumo h2 { margin: 0 0 4px; }
        .resumo .totais { display: grid; grid-template-columns: repeat(4, 1fr); gap: 3px 14px; font-size: 9pt; }
        .resumo .totais b { float: right; }
        .assinaturas { display: flex; gap: 40px; margin-top: 30px; break-inside: avoid; }
        .assinaturas div { flex: 1; border-top: 1px solid #111; text-align: center; padding-top: 3px; font-size: 9pt; }
        """;
}

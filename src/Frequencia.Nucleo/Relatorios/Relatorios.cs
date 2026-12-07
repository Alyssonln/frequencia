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
        var titulo = $"Ata de frequência — {new DateOnly(ano, mes, 1).ToString("MMMM 'de' yyyy", PtBr)}";
        var geradoEm = _relogio.Agora.ToString("dd/MM/yyyy HH:mm", PtBr);

        var html = new StringBuilder();
        html.Append($"""
            <!DOCTYPE html>
            <html lang="pt-BR"><head><meta charset="utf-8"><title>{EscaparHtml(titulo)}</title>
            <style>{CssDoRelatorioMensal}</style></head><body>
            """);

        html.Append("<section class=\"folha\" id=\"pagina-1\">");
        Cabecalho(html, 1, titulo, geradoEm);
        Legenda(html);
        GradeDoMes(html, grade);
        html.Append("</section>");

        html.Append("<section class=\"folha\" id=\"pagina-2\">");
        Cabecalho(html, 2, titulo, geradoEm);
        ResumoPorFuncionario(html, grade);
        Observacoes(html, grade);
        html.Append("</section>");

        html.Append("</body></html>");
        var diasEmAberto = grade.Linhas.Sum(l => l.Resumo.EmAberto);
        return new DocumentoParaImprimir(html.ToString(), Paisagem: true, $"Frequencia-{ano:0000}-{mes:00}.pdf", diasEmAberto);
    }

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
                .Append($"<td>{Rotulo(celula.Tipo!.Value)}{(celula.Extra ? " (extra)" : "")}</td><td>{EscaparHtml(celula.Observacao!)}</td></tr>");
        html.Append("</tbody></table>");
        if (observacoes.Count == 0)
            html.Append("<p class=\"vazio\">Nenhuma Observação neste mês.</p>");
    }

    private static string? ClasseDaCelula(CelulaDaGrade celula) => celula switch
    {
        { Inativo: true } => "inativo",
        { Tipo: { } tipo } => Tipos.First(t => t.Tipo == tipo).Classe,
        { EmAberto: true } => "em-aberto",
        _ when celula.Data.DayOfWeek == DayOfWeek.Sunday => "domingo",
        _ => null,
    };

    private static string Sinais(CelulaDaGrade celula) =>
        (celula.Extra ? "<sup>¹</sup>" : "") + (celula.TemObservacao ? "<sup>*</sup>" : "");

    private static void Cabecalho(StringBuilder html, int pagina, string titulo, string geradoEm) =>
        html.Append($"""<header class="cabecalho" id="cabecalho-{pagina}"><h1>{EscaparHtml(titulo)}</h1><span>Gerado em {geradoEm}</span></header>""");

    /// <summary>Escapa só o que o HTML exige; acentos ficam como estão (a página é UTF-8).</summary>
    private static string EscaparHtml(string texto) => texto
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    /// <summary>
    /// CSS de impressão: A4 paisagem, cores de fundo sempre impressas (a informação está na cor)
    /// e rodapé com a nota de controle interno e "Página X de Y" nas margens da página.
    /// </summary>
    private const string CssDoRelatorioMensal = $$"""
        @page {
          size: A4 landscape;
          margin: 10mm 10mm 14mm 10mm;
          @bottom-left { content: "{{NotaDeRodape}}"; font: 8pt "Segoe UI", Arial, sans-serif; color: #555; }
          @bottom-right { content: "Página " counter(page) " de " counter(pages); font: 8pt "Segoe UI", Arial, sans-serif; color: #555; }
        }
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

        .legenda { display: flex; flex-wrap: wrap; gap: 6px; font-size: 8pt; margin: 0 0 6px; }
        .legenda span { padding: 1px 6px; border: 1px solid #868e96; border-radius: 2px; }

        table { border-collapse: collapse; width: 100%; }
        table.grade { border-collapse: separate; border-spacing: 2px; table-layout: fixed; }
        table.grade th { font-size: 7pt; font-weight: 600; line-height: 1.1; }
        table.grade th.nome, table.grade td.nome { width: 34mm; text-align: left; font-size: 8pt; white-space: nowrap; overflow: hidden; }
        table.grade td.nome small { color: #555; font-size: 7pt; }
        table.grade td.c { height: 5.5mm; border: 1px solid #495057; border-radius: 2px; position: relative; padding: 0; }
        table.grade td.c sup { position: absolute; top: 0; right: 1px; font-size: 6.5pt; line-height: 1; font-weight: 700; }
        table.grade td.c sup + sup { right: 6px; }
        table.grade th.total { width: 7.5mm; }
        table.grade td.total { text-align: center; font-size: 8pt; background: #f8f9fa; }

        table.lista th, table.lista td { border: 1px solid #adb5bd; padding: 2px 5px; text-align: left; font-size: 8.5pt; }
        table.lista th { background: #f1f3f5; }
        table.lista .numero { text-align: center; }
        table.lista th.data { width: 16mm; } table.lista th.pessoa { width: 45mm; } table.lista th.situacao { width: 35mm; }
        table.lista tr { break-inside: avoid; }
        .vazio { color: #555; font-style: italic; }
        """;
}

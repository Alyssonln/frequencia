# Glossário — Frequência

**Empregador**: a pessoa que mantém o registro de frequência da empresa. É o único usuário do programa.

**Funcionário**: pessoa que trabalha para o Empregador e cujos dias são registrados. Tem nome, cargo (opcional), data de admissão e, quando sai, data de desligamento.

**Registro de dia**: a anotação, feita pelo Empregador, do que aconteceu com um Funcionário em uma data específica.

**Dia trabalhado**: Registro de dia indicando que o Funcionário trabalhou naquela data.

**Folga**: Registro de dia indicando que o Funcionário não trabalhou naquela data por concessão do Empregador.

**Dia em aberto**: data de segunda a sábado, até hoje, em que um Funcionário ativo ainda não tem Registro de dia. Datas futuras nunca ficam em aberto. É uma pendência que o Empregador precisa resolver. Domingo nunca fica em aberto, mas pode receber um Registro de dia (por exemplo, um Dia extra).

**Ata de frequência**: o conjunto dos Registros de dia. É um controle interno do Empregador, não um registro de ponto com valor legal.

**Observação**: texto livre opcional num Registro de dia. É onde o Empregador anota, por exemplo, um atraso e o horário em que o Funcionário chegou. O programa não calcula nada a partir dela.
_Evitar_: "horas trabalhadas", "ponto" — o programa registra o dia, não a jornada em horas.

**Tipo de dia**: a classificação de um Registro de dia. Os tipos são: Dia trabalhado, Folga, Falta, Atestado, Férias e Feriado.

**Falta**: o Funcionário não trabalhou naquela data e não tinha autorização do Empregador.

**Atestado**: o Funcionário não trabalhou naquela data por motivo de saúde.

**Férias**: o Funcionário estava de férias naquela data.

**Feriado**: a data foi feriado e o Funcionário não trabalhou por isso.
_Evitar_: usar Folga para feriado — Folga é uma concessão individual do Empregador.

**Dia extra**: um Dia trabalhado que o Empregador marcou como "a mais", fora do que o Funcionário normalmente trabalharia. Não é um Tipo de dia próprio; é uma marcação sobre o Dia trabalhado.

**Admissão**: primeiro dia em que o Funcionário pertence à empresa e passa a ter Dias em aberto.

**Desligamento**: último dia em que o Funcionário pertence à empresa. A partir do dia seguinte ele deixa de ter Dias em aberto. Seus Registros de dia continuam guardados.

**Relatório mensal**: o PDF da Ata de frequência de um mês para todos os Funcionários: a grade do mês, o resumo por Funcionário e as Observações.

**Ficha do funcionário**: a folha de um mês para um único Funcionário: seus Registros de dia, o resumo e as linhas de assinatura do Empregador e do Funcionário. Pode ser exportada sozinha ou junto com as dos demais Funcionários ativos no mês, num único PDF com uma folha por Funcionário.

**Backup**: cópia da Ata de frequência enviada ao Supabase Storage, com a data e a hora no nome, para recuperar os dados se o PC der problema. "Último backup" é a data e hora do último envio bem-sucedido.

**Backup pendente**: backup que falhou ou foi interrompido e ainda não foi refeito com sucesso. O programa tenta de novo na próxima abertura.

**Retenção**: a regra que decide quais backups ficam guardados: os 30 mais recentes e, para cada um dos últimos 12 meses (o atual e os 11 anteriores), o mais recente daquele mês. Os demais são apagados depois de cada backup bem-sucedido.

**Aviso de backup**: o aviso em destaque quando passam mais de 3 dias sem backup bem-sucedido, com o motivo provável (sem internet, projeto do Supabase pausado ou fora do ar, ou sessão do Usuário de backup expirada). Some no próximo backup bem-sucedido.

**Restauração**: trocar os dados do programa pelos de um Backup escolhido na lista, por data e hora. Na Primeira abertura ou em Configurações; nesse caso o programa reinicia no fim.

**Cópia local**: cópia do banco atual guardada na pasta de dados do programa (copias-locais) antes de cada Restauração, para voltar atrás se o Backup escolhido for o errado.

**Primeira abertura**: abrir o programa num computador sem dados. O Empregador escolhe "Começar do zero" ou "Restaurar de um backup".

**Usuário de backup**: a conta dedicada no Supabase (e-mail e senha) com que o programa envia os backups. Não é um usuário do programa: o Empregador continua sendo o único. A senha é digitada uma vez, em "Configurar backup", e não fica guardada.

**Funcionário ativo** (numa data): Funcionário cuja Admissão é igual ou anterior à data e cujo Desligamento, se houver, é igual ou posterior a ela.

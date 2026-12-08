# Validação no Windows

**Português (Brasil)** · [English](VALIDATION.md)

## Verificações de 8 de dezembro de 2026

Com o painel de sessões, a suíte passou em **174 verificações**. Arquivos sintéticos simularam duas conversas do Codex e uma do Claude Code. A suíte conferiu ordenação, horário do último sinal, deduplicação, destino do clique e do Enter, pausa, troca de idioma, rolagem com uma quarta sessão, desaparecimento após conclusão ou cancelamento, expiração e estado vazio. Os links foram interceptados durante o ensaio de navegação. As capturas dos guias usam somente dados simulados.

A suíte passou em **161 verificações** nesta estação com dois monitores. Foram exercitados o clique real do balão com destino de navegação interceptado, a escolha do ID nativo do Claude Desktop, a recusa de mapeamentos ambíguos e os sinais distintos de conclusão e cancelamento. Os testes avançaram o relógio para verificar os três cochilos, o despertar antecipado e o retorno após tela cheia. Também compararam revisões simuladas e confirmaram que detectar uma mudança oferece a instalação. A coleta e a abertura da janela foram verificadas separadamente do download de atualizações.

## Edição publicada em 7 de dezembro de 2026

A edição com **Aguardando você** passou em **135 verificações** na estação com dois monitores. Em uma área de testes separada, janelas WinForms reais ocuparam cada monitor. A suíte verificou o recolhimento, a restauração na mesma posição, a permanência no outro monitor, a janela comum maximizada e o recolhimento manual. A dica de cada mão foi acionada pelo evento de movimento do mouse, incluindo o caso de cota semanal em 0% com data local de renovação. Registros sintéticos exercitaram a aprovação, pedidos simultâneos, respostas correspondentes, cancelamento e expiração. As doze combinações de mascote e estado foram renderizadas.

A edição com reações de atividade passou em **106 verificações** na estação com dois monitores. Arquivos sintéticos exercitaram entrada de mensagens, retornos de ferramentas, sessões simultâneas, conclusão, cancelamento e expiração. Um teste de ponta a ponta criou um arquivo de sessão do Codex com o mascote em repouso e observou **Recebendo → Processando → Em repouso** na janela. A renderização cobriu as nove combinações de mascote e estado. Os exemplos animados dos guias usam essas amostras sintéticas.

Com os movimentos individuais dos três mascotes, a suíte passou em **79 verificações** na estação com dois monitores. Em cada monitor, o teste conferiu a mesma janela durante o movimento, o desaparecimento, a posição de saída e o retorno ao ponto exato de origem. Para Byte, também conferiu o alinhamento vertical e as marcas de garras. A nave, a lente intensificada e o gato deslizando foram renderizados e inspecionados. O teste confirmou os três ícones, a seleção salva e o robô DUO como padrão. A instalação e a reinstalação por usuário foram executadas no Windows PowerShell, com verificação do destino do atalho no menu Iniciar.

Na sessão interativa, uma segunda abertura do DUO terminou com código zero. Em 55 segundos de amostragem, a contagem máxima foi de uma janela de mascote, com o mesmo identificador. As prévias antigas exibiam janelas WinForms de teste junto com o DUO real, uma explicação possível para avistamentos anteriores. Agora a suíte de prévias desenha e interage em uma área de trabalho Windows separada, sem trocar a área visível do usuário.

A suíte com interface passou em **54 verificações**. Os testes exercitam as mãos de forma independente, a preferência pela cota de 5 h mesmo em 0%, a alternativa semanal e a remoção de uma leitura vencida. O passeio termina na coordenada de partida. O teste de idiomas abre **Sobre** nas quatro traduções, confere o crédito **Iago (bIGboSs) Schlup** e inclui a abertura com o mascote recolhido. A lente vermelha, o ícone e as porcentagens foram conferidos nas renderizações com dados fictícios. O ensaio do executável confirmou instância única, ausência de processos filhos por 11 s e encerramento normal. As medições abaixo registram etapas anteriores do desenvolvimento.

## Testes realizados em 7 de dezembro de 2026

| Verificação | Resultado observado |
| --- | --- |
| Build local | O compilador C# do .NET Framework gerou o executável gráfico com avisos tratados como erros. O cabeçalho PE confirmou subsistema GUI. |
| Codex real, perfil local | A coleta encontrou a última contagem de tokens e uma captura semanal válida. A cota de 5 h ficou indisponível na janela observada. Em uma leitura inicial foram consumidos 1.100.142 bytes de JSONL. O ciclo imediato seguinte releu zero bytes de JSONL. Esse número caracteriza uma amostra desta máquina. |
| Claude real, tempo atual | A pasta existia, mas seus arquivos estavam fora da janela de atividade. O aplicativo exibiu ausência de amostra recente. Nenhuma captura atual de cota Claude estava disponível. |
| Claude real, retrospectivo | Um leitor independente em Node.js percorreu o histórico local. O relógio de teste foi posicionado um milissegundo depois da mensagem elegível mais recente. A soma de cinco horas dele coincidiu com a do coletor C#. A comparação passou apenas horário e total por pipe e não gravou o histórico. |
| Processo gráfico real, atividade simulada | O executável abriu sua janela. Uma segunda execução terminou normalmente. O contador de processos do Job Object permaneceu em um processo total e um ativo durante 11 s de observação sob polling de atividade. Isso detecta inclusive filhos que iniciam e terminam entre as verificações. A janela fechou normalmente por mensagem do Windows. |
| Interface real, dados simulados | Renderização e inspeção visual da janela WinForms, com os dois fornecedores e cotas independentes. Comandos do menu alternaram HUD, animação e posição à frente, gravaram as preferências de teste, recolheram a janela e a restauraram. A captura ilustrativa usa exclusivamente exemplos. |

O teste automatizado com interface completou **24 verificações**, além do ensaio de processo. A suíte cobre leitura dividida entre rodadas, tolerância a registros incompletos, soma dos quatro componentes Claude, atualização de mensagem e duplicata entre arquivos, separação dos baldes Codex, percentual zero, renovação e expiração de cotas, cache, truncamento, linha longa, remoção de arquivo e recuperação das preferências.

## Limites da evidência

A cota Claude de 5 h e 7 dias e a cota Codex de 5 h foram exercitadas com dados sintéticos. Não houve chamada autenticada aos provedores nem consumo de créditos para produzir amostras. A comparação histórica do Claude valida o parser e a soma local, sem confirmar a franquia do plano.

A contagem de processos cobre a execução observada no Windows desta máquina. O subsistema gráfico e a ausência de chamadas para iniciar processo no código de execução estendem essa garantia de desenho aos demais ciclos. Não houve ensaio prolongado, medida de bateria, teste em WSL ou matriz de monitores com DPI misto. Os comandos de recolher e restaurar foram exercitados pelo menu compartilhado com a bandeja. A posição do ícone na área oculta do Explorer depende da configuração do Windows.

## Preparação para publicação

O material do projeto contém código próprio, ícone, documentação e testes com dados fictícios. Os históricos reais, configurações do usuário, registros de autenticação e cópias dos repositórios estudados ficam fora da árvore do DUO. A pasta de build é ignorada pelo Git. O executável local está sem assinatura de distribuição. O uso, a modificação e a distribuição gratuitos seguem a [licença do DUO](../LICENSE.md).

## Revalidação da entrega local em 7 de dezembro de 2026

O build foi refeito na estação. As 24 verificações com amostras sintéticas, a renderização e o ensaio do executável gráfico passaram. No ensaio de 11 s, a segunda abertura terminou e o processo principal permaneceu sem filhos. A soma histórica do Claude coincidiu novamente com a leitura independente em Node.js.

Na coleta real, o Codex forneceu tokens e cota semanal. A cota de 5 h estava ausente. O carregamento inicial leu 7.272.633 bytes e o ciclo imediatamente seguinte leu zero bytes de JSONL. O Claude encontrou a pasta de projetos, sem registro elegível na janela atual ou captura recente de cotas. As duas leituras concluíram sem erro.

Após os testes, o executável portátil foi iniciado na sessão interativa do Windows com as fontes reais. Uma amostra de 15,03 s registrou 0,203 s de CPU do processo e 55,3 MiB de memória residente ao final. São medidas pontuais desta estação.

## Modo compacto e interação

A edição com antenas, painel recolhível e portal passou por 31 verificações automatizadas, pelo ensaio gráfico de 11 s sem processos filhos e pela comparação histórica independente do Claude. O teste abriu o aplicativo em modo compacto, diferenciou clique de arraste, conferiu a posição salva, abriu os detalhes, recolheu pelo botão do painel e exercitou o passeio, o retorno e a desativação da brincadeira. As imagens do manual foram renderizadas com amostras fictícias.

Na estação, a coleta desta edição encontrou tokens e cota semanal do Codex. A leitura inicial consumiu 10.701.414 bytes e a seguinte leu zero bytes de JSONL. A janela de 5 h do Codex e as medições atuais do Claude estavam indisponíveis. Após a inicialização real do mascote, uma amostra de 15,06 s mediu 0,172 s de CPU e 49,5 MiB de memória residente ao final.

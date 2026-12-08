# Arquitetura e análise das referências

**Português (Brasil)** · [English](ARCHITECTURE.md)

## O que foi estudado

As revisões abaixo identificam o código consultado. Os números de desempenho descrevem limites e intervalos presentes no código. Não houve benchmark comparativo de CPU ou memória entre os três aplicativos.

### Codex Pet Desktop

A revisão `c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2` separa o processo principal Electron, o contrato do preload e o renderer React. O processo principal coordena janela translúcida, bandeja, preferências e ciclo de vida. Um montador de snapshots fornece estado à apresentação. O projeto também possui hooks e recursos de controle de sessões, cujo escopo inclui comunicação com o agente. [Árvore da versão estudada](https://github.com/zxy19960316/codex-pet-desktop/tree/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src)

Há dois caminhos para telemetria. O monitor de sessões procura arquivos de hoje e ontem, ordena por modificação, acompanha até dez arquivos e começa nos últimos 512 KiB de cada um. Mantém um cursor por arquivo, retém até 64 KiB de linha parcial e evita sobreposição de consultas. O intervalo padrão do método de inicialização é um segundo. A vantagem é limitar o custo da primeira leitura. O preço é perder um evento fora da cauda ou de um arquivo excluído pela seleção. [Monitor de sessões](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/main/codex-session-monitor.ts)

O segundo caminho usa um app-server por stdio, com processo filho oculto no Windows. O provedor solicita limites da conta e uso diário via RPC. A fonte de sessões extrai tokens e cotas do próprio log. Uma janela de contexto, o total diário e a cota de plano medem grandezas diferentes. Preservamos os rótulos de origem e unidade no DUO. [Provedor RPC](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/core/codex/usage-provider.ts) · [Processo auxiliar](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/core/codex/app-server-process.ts)

### Claude Code Usage Monitor

A revisão `c59a83bf943f329f0e61f1a29c760353ee1860a5` organiza a aplicação Python em descoberta, normalização, análise, orquestração e apresentação de terminal. O leitor percorre JSONL recursivamente, abre cada arquivo selecionado, interpreta eventos, aplica filtros de tempo e deduplica pares de ID de mensagem e requisição quando disponíveis. Separa entrada, saída, criação e leitura de cache. A camada analítica calcula blocos de sessão, ritmo de uso e estimativas conforme o plano e o histórico. A atualização coordenada por thread e o cache temporário do gerenciador reduzem consultas repetidas. Uma reanálise completa ainda pode reler conteúdo antigo. [Leitor](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/data/reader.py) · [Orquestrador](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/monitoring/orchestrator.py) · [Análise](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/data/analysis.py)

O monitor distingue limites calculados, captura da statusline e consulta OAuth experimental opcional. A captura da statusline guarda percentuais, horários de renovação e horário da captura, suficientes para o HUD. Para descoberta de ambientes, o caminho Windows do monitor pode chamar `wsl --list --quiet` e guardar o resultado durante a vida do detector. No código desse caminho, redirecionar a saída não especifica uma opção explícita de criação sem janela. Uma ferramenta relançada por um agendador também pode exibir um console. A causa exata dos flashes da instalação anterior não foi instrumentada. [Statusline](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/output/official.py) · [Consulta opcional](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/output/api_usage.py) · [Descoberta WSL](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/utils/wsl.py)

## Fluxo do DUO

1. **Inicialização.** O executável PE usa o subsistema gráfico do Windows. Um mutex nomeado combina sessão local e identidade do usuário. A segunda abertura sinaliza um evento da primeira e termina, inclusive se a janela estiver recolhida.
2. **Coleta.** Dois leitores trabalham em tarefas de fundo com estado independente. Um temporizador de disparo único agenda a próxima rodada depois de terminar a atual. Eventos de uso recentes acionam intervalo de 2 s. Na inatividade, o intervalo dobra até 60 s. A bandeja impõe piso de 15 s para coleta sem pendências. A carga inicial pendente avança a cada 400 ms. A animação para quando a janela está oculta.
3. **Inventário.** Cada leitor percorre periodicamente os metadados da própria raiz, ignorando pontos de nova análise. Notificações do Windows podem antecipar o inventário quando um arquivo de sessão aparece, muda de nome ou é removido. Com o mascote visível e animado, uma gravação também pode antecipar a leitura entre ciclos. Arquivos Codex modificados nas últimas 24 h podem entrar no acompanhamento, mesmo que a sessão esteja em uma pasta de data antiga. A entrada inicial lê até os 2 MiB finais. Para o Claude, a seleção usa modificação nas últimas 6 h e lê os arquivos selecionados desde o início para a soma móvel de 5 h.
4. **Cache.** O cursor guarda posição em bytes, identificação temporal do arquivo e a linha parcial UTF-8. A leitura admite até 1 MiB por arquivo e 8 MiB por provedor e rodada, com rodízio quando esgota o orçamento. Um filtro de bytes precede a desserialização. Linhas acima de 2 MiB são descartadas até a quebra seguinte. Truncamento, mudança de criação e reescrita do mesmo tamanho com nova data reinicializam o cursor. Crescimento normal lê só o acréscimo. O snapshot de statusline também usa cache por tamanho e modificação.
5. **Agregação.** O Claude guarda horário e contagem por ID em memória e deduplica entre arquivos. Expira registros em cada rodada, mesmo sem gravações. O Codex escolhe os tokens e o snapshot de cotas pelos respectivos horários de evento. Aceita o balde padrão ausente ou `codex` e mapeia durações explícitas de 300 e 10.080 minutos. Um balde de produto adicional não substitui o do Codex. Percentuais fora de 0–100 e capturas vencidas são omitidos.
6. **Apresentação.** A janela WinForms recebe os resultados e pinta o sprite e o HUD. A bandeja compartilha o menu de preferências. O sprite foi desenhado em uma grade com paletas próprias e renderizado em múltiplos inteiros. O desenho do ícone deriva da mesma grade. Apenas preferências são persistidas, com troca atômica de arquivo.

## Limites operacionais

Para o painel de sessões, cada leitor reúne os sinais por identificador de conversa verificado e usa o sinal mais recente quando há cópias do histórico. Quando falta um identificador confiável, o arquivo distingue a linha localmente. A navegação continua exigindo uma identidade verificável. O painel usa a mesma coleta incremental que alimenta as reações do mascote.

O arquivo de cada sessão conserva o horário de conclusão e os prazos das decisões pendentes. O clique no balão monta apenas links com identificadores UUID. Para o Claude Desktop, o índice local precisa relacionar o ID da transcrição a um único registro ativo. A renovação exige duas leituras da mesma duração e uma captura posterior ao prazo anterior. O cochilo usa um prazo UTC nas preferências; ao vencer, a visibilidade ainda segue o modo apresentação.

Para atualizar, o instalador público resolve a revisão de `main`, baixa o arquivo dessa revisão e incorpora o identificador ao executável compilado. A verificação do aplicativo consulta a referência pública do GitHub em segundo plano. Apenas a instalação confirmada inicia um processo auxiliar. Ele prepara o novo binário antes de sinalizar à instância que pode encerrar.

O DUO correlaciona pedidos de decisão e resultados pelo identificador em cada arquivo de sessão. Uma espera explícita tem prioridade sobre a recepção e o processamento. Cada mão reutiliza a cota escolhida para montar a dica de renovação e a área sensível ao ponteiro. O modo apresentação verifica a ordem das janelas visíveis sobre o monitor do mascote, exclui a área de trabalho e as janelas do próprio DUO e distingue recolhimento automático de recolhimento manual.

O coletor guarda os horários de atividade por arquivo de sessão. Assim, uma sessão pode terminar enquanto outra continua processando. O painel prioriza a decisão pendente, seguida da recepção, do processamento e do repouso. As brincadeiras automáticas cedem lugar à atividade. Uma brincadeira iniciada manualmente pode terminar. Tokens e cotas continuam com suas próprias regras de validade.

Na interface compacta, cada mão usa a primeira cota válida de seu provedor, na ordem de 5 horas e 7 dias. A lente direita muda de intensidade com a atividade do Codex. No passeio, a saída do portal fica dentro da área útil do monitor atual e o movimento de retorno termina na posição inicial. O comando manual inicia o passeio no clique. O menu compartilhado também controla o idioma e abre **Sobre** com o crédito do autor e a origem dos dados.

- A coleta local depende dos formatos dos clientes. Logs desativados, pastas sem acesso, perfis diferentes, arquivos arquivados ou medições fora da cauda podem deixar campos vazios. A latência de um novo arquivo inclui o inventário e o intervalo adaptativo.
- A soma Claude descreve o uso registrado pelo cliente naquele perfil. Pode incluir modelos roteados por ferramentas compatíveis. Ignora mensagens sem ID, datas inválidas e linhas fora dos limites de leitura. Históricos muito grandes podem levar várias rodadas para indexar. O custo em memória cresce com o número de arquivos e mensagens recentes.
- Clientes que substituem um arquivo por outro maior, mantendo a data de criação, podem tornar essa substituição indistinguível de um acréscimo. Ao reabrir o DUO, o cache é reconstruído. Registros copiados com data de modificação artificialmente antiga podem ficar fora do inventário.
- A medição Codex mais recente pode pertencer a qualquer sessão local acompanhada. As porcentagens exigem uma medição específica e recente. Não há acesso ao saldo da conta, estimativa de cobrança, detecção de aprovações pendentes, controle dos agentes ou sincronização entre máquinas.
- A ausência de consoles recorrentes é uma propriedade da execução do DUO. Outro monitor ou tarefa previamente instalado tem ciclo de vida próprio. O projeto não altera sua instalação.

## Arquivos principais

| Arquivo | Responsabilidade |
| --- | --- |
| `src/Program.cs` | Entrada gráfica, instância única e reexibição |
| `src/Telemetry.cs` | Descoberta, leitura incremental, normalização e validade |
| `src/Desktop.cs` | HUD, bandeja, configurações, agendamento e interação |
| `src/Alien.cs` e `src/Mascots.cs` | Grade original do DUO, câmera HAL 9000, gato Byte, paletas e estados |
| `src/UiText.cs` | Textos do painel, do menu e da janela Sobre nos quatro idiomas |
| `src/Reactions.cs` | Quadros em pixel art para recepção, processamento e repouso |
| `tests/` | Amostras sintéticas, comparação histórica e testes no Windows |

# DUO — Alien de código

Mascote de mesa para Windows. A metade laranja acompanha o Claude Code e a verde acompanha o Codex. Cada olho reage à atividade de sua própria fonte. O painel reúne tokens locais e cotas de cinco horas e sete dias quando os clientes registram essas medições.

![DUO no modo compacto](docs/duo-compacto.png) ![Painel do DUO com dados ilustrativos](docs/duo-demo.png)

*Captura do aplicativo com valores simulados.*

## Abrir no Windows

1. No pacote portátil, extraia os arquivos e abra **DUO.exe** pelo Explorador em um Windows com .NET Framework 4.8. Se você baixou o código-fonte do GitHub, execute **build.cmd** uma vez e abra **bin\DUO.exe**. O executável é portátil e pode ficar em uma pasta do usuário. Nenhum instalador, privilégio de administrador ou serviço é necessário.
2. O DUO começa só com o alien. A antena laranja indica medição do Claude Code e a verde, do Codex. Cinza indica ausência de amostra ou coleta pausada. Um ponto claro sinaliza atividade nos últimos 90 segundos. Pare o ponteiro sobre o alien para ler os tokens e as cotas disponíveis.
3. Clique uma vez no mascote para abrir os detalhes. O botão **−** recolhe o painel e **Opções** abre as configurações. Arraste o alien ou o painel para escolher sua posição. O DUO salva o ponto onde você o soltar.
4. Em modo compacto, depois de cerca de 45 segundos sem interação, o alien mergulha em um portal. Ele reaparece em outro ponto aleatório do mesmo monitor e corre de volta à posição de onde partiu. Aproxime o ponteiro para interromper o passeio automático. Para experimentar imediatamente, escolha **Opções → Brincar agora**. Nesse passeio manual você pode deixar o ponteiro parado sobre o mascote. Clique ou arraste para interromper. Desmarque **Brincar de esconde-esconde** para desativar as brincadeiras.
5. O botão direito no alien ou no ícone da bandeja também abre as configurações. Com o mascote em foco, **F10** abre o menu. **Esc** fecha o painel aberto ou recolhe o mascote compacto à bandeja. Reabrir o executável ou clicar duas vezes no ícone da bandeja traz o mascote de volta.
6. Em **Opções → Idioma**, escolha **Português (Brasil)**, **English**, **简体中文** (chinês simplificado) ou **Русский**. O painel, os menus, as dicas e a formatação dos dados mudam na hora. O DUO lembra o idioma na próxima abertura.

Use o executável gráfico no dia a dia. Os scripts de compilação e teste abrem um terminal por solicitação do desenvolvedor. Para remover o DUO, use **Sair do DUO** e exclua a cópia portátil. As preferências ficam em `%LOCALAPPDATA%\DuoAlien\preferences.json`. O aplicativo inicia somente quando aberto pelo usuário.

## Como ler o painel

| Campo | Origem e significado |
| --- | --- |
| Claude · tokens nas últimas 5h | Soma móvel dos tokens de entrada, saída, leitura e criação de cache nas mensagens locais do assistente. O DUO considera uma medição por ID de mensagem e usa a atualização mais recente. Reutilizar tokens em cache aumenta esse total. A soma tem unidade de tokens, sem conversão em custo ou porcentagem. |
| Codex · tokens no último uso | Campo `last_token_usage.total_tokens` do evento de contagem mais recente entre os arquivos locais acompanhados. Inclui somente a última amostra. |
| Cota usada · 5 horas / 7 dias | Porcentagem usada informada pela fonte para aquela duração. **0%** é um valor observado. **—** indica ausência de captura utilizável, captura com mais de dez minutos ou janela já renovada. |
| Olhos | Brilho e piscada em repouso. Atividade de tokens nos últimos 90 s anima o olho daquela metade. Uma cota recente a partir de 85% troca o olho por uma exclamação. Pausar a coleta congela o painel e fecha os olhos. |

O HUD indica a indexação inicial e falhas de leitura. Dois clientes podem estar ativos em momentos diferentes. A janela móvel de tokens do Claude e o contador do último uso do Codex têm bases distintas.

## Fontes e diagnóstico

- **Claude Code** lê `%CLAUDE_CONFIG_DIR%\projects\**\*.jsonl`. Na ausência da variável, usa `%USERPROFILE%\.claude\projects`. Abra uma sessão normal do cliente para gerar registros. Uso via navegador ou por outra instalação pode não aparecer.
- **Cotas Claude** usam a captura opcional já existente em `%USERPROFILE%\.claude-monitor\statusline\latest.json`, no formato do monitor de referência. Os tokens funcionam independentemente dessa integração. Se só as porcentagens estiverem vazias, confira a existência e a atualidade dessa captura. A instalação padrão do DUO não configura hooks.
- **Codex** lê `%CODEX_HOME%\sessions\**\*.jsonl`, com padrão em `%USERPROFILE%\.codex\sessions`. As cotas precisam de eventos `token_count` com `rate_limits` da janela correspondente. Versões e planos podem registrar só uma janela ou nenhuma.
- Se os dois lados estiverem vazios, confira as pastas usadas pelos clientes e se o usuário tem acesso de leitura. Novos arquivos são descobertos no ciclo seguinte de inventário. Execute novamente o DUO após mudar variáveis de ambiente. O DUO não procura automaticamente distribuições WSL, perfis de outras pessoas ou instalações remotas.

## Compilar e testar

Use o Prompt de Comando na raiz do projeto. A compilação usa o compilador C# do .NET Framework e bibliotecas do próprio Windows, sem baixar pacotes.

```bat
build.cmd
tests\test.cmd
```

O build gera `bin\DUO.exe`. Os testes geram `bin\DuoChecks.exe`. Nenhuma das etapas instala, distribui, anuncia versões ou inicia o aplicativo em segundo plano de forma permanente.

| Conferência opcional | Comando |
| --- | --- |
| Fontes reais do usuário, com saída agregada sobre disponibilidade | `tests\test.cmd --live` |
| Executável gráfico, instância única, contagem de filhos por 11 s e encerramento | `tests\test.cmd --desktop` |
| Renderização com dados sintéticos e comandos do menu | `tests\test.cmd --preview "%TEMP%\duo-demo.png"` |
| Comparação retrospectiva do Claude com leitor independente em Node.js, após compilar os testes | `node tests\compare-claude.cjs` |

Feche o DUO antes do build e do teste de desktop. Para `--preview`, indique um caminho de imagem que possa ser criado ou substituído. Resultados, limites de cobertura e decisões técnicas estão em [Validação](docs/VALIDACAO.md) e [Arquitetura e referências](docs/ARQUITETURA.md).

## Privacidade e distribuição

A coleta ocorre dentro do executável. O DUO abre os JSONL em modo de leitura compartilhada, descarta o conteúdo das mensagens após o processamento de cada linha e guarda em memória os valores necessários para o HUD. O arquivo de preferências contém somente posição e escolhas de exibição. Sem conexão de rede, instalação de hooks, execução de CLI ou leitura de arquivos de autenticação pelo aplicativo. Dados locais de contas, projetos e conversas não fazem parte do projeto.

Consulte [Direitos do DUO](LICENSE.md) e [Créditos das referências](THIRD_PARTY_NOTICES.md) antes de preparar uma distribuição pública.

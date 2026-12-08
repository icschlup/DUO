# DUO

**Português (Brasil)** · [English](README.en.md)

Mascote de mesa para Windows. A metade laranja acompanha o Claude Code e a verde acompanha o Codex. Cada olho reage à atividade de sua própria fonte. O painel reúne tokens locais e cotas de cinco horas e sete dias quando os clientes registram essas medições.

**Autor:** Iago (bIGboSs) Schlup. A lente vermelha com núcleo âmbar no olho direito é inspirada no HAL 9000. A mão e a antena verdes identificam o Codex.

## Instalar com um comando

Em um **PowerShell** no Windows com .NET Framework 4.8 e seu compilador C#, execute esta linha:

```powershell
& ([scriptblock]::Create((Invoke-RestMethod 'https://raw.githubusercontent.com/icschlup/DUO/main/install.ps1')))
```

O comando baixa e executa o instalador do repositório oficial. Ele compila o código, instala em `%LOCALAPPDATA%\Programs\DUO`, cria **DUO** no menu Iniciar e abre o mascote. A instalação é por usuário, sem privilégios administrativos. Para atualizar, escolha **Sair do DUO** e repita o comando. Para remover a instalação, saia do DUO e exclua essa pasta e o atalho **DUO** do menu Iniciar. Se já tiver o repositório no computador, execute `.\install.ps1` na raiz para instalar a partir dessa cópia. [Ler o instalador](install.ps1)

## Escolher o mascote

Clique com o botão direito no mascote ou no ícone da bandeja e abra **Mascote**. A escolha muda o desenho e o ícone da bandeja na hora e fica salva. Os três mostram as mesmas métricas e têm movimentos próprios.

| Mascote | Brincadeira |
| --- | --- |
| **DUO** (padrão) | O robô desaparece, reaparece pilotando uma nave em outro ponto do monitor e voa de volta ao lugar de onde saiu. |
| **HAL 9000** | A lente vermelha dá um pulso intenso. A câmera desaparece, reaparece em outro ponto e desliza suavemente até a origem. |
| **Byte** | O gato entra no portal e reaparece diretamente acima. Ele finca as garras e escorrega em pequenos trechos, deixando riscos temporários até voltar ao ponto inicial. A altura do salto depende do espaço até a borda superior do monitor. |

![HAL 9000 com dados ilustrativos](docs/hal.png) ![Gato Byte com dados ilustrativos](docs/byte.png)

![DUO no modo compacto](docs/duo-compacto.png) ![Painel do DUO com dados ilustrativos](docs/duo-demo.png)

*Captura do aplicativo com valores simulados.*

## Reações às sessões locais

Ative **Opções → Animar mascote** para ver o que acontece quando Claude Code ou Codex recebe um pedido. O painel resume a atividade dos dois serviços. Passe o ponteiro sobre o mascote para consultar cada um separadamente.

| Mascote | Em repouso | Recebendo | Processando | Aguardando você |
| --- | --- | --- | --- | --- |
| **DUO** | Uma luz percorre o visor. | Um envelope chega pela antena. | Abre um teclado com duas fileiras de teclas e alterna as mãos ao digitar. | Ergue a mão ao lado de um balão de pergunta. |
| **HAL 9000** | Um reflexo passeia pela lente. | A íris se abre. | Um pulso percorre as conexões entre três camadas de nós. | A lente fica âmbar. |
| **Byte** | Enrola a ponta da cauda e pisca devagar. | Levanta uma orelha. | As patas digitam em um teclado lilás e as teclas se iluminam. | Ergue uma pata com a almofadinha à mostra. |

![Os quatro estados de DUO, HAL 9000 e Byte](docs/reacoes.gif)

**Recebendo** aparece por até quatro segundos a partir do evento registrado. No Claude Code, o gatilho é uma mensagem enviada pelo usuário. No Codex, pode ser uma mensagem ou o início de um turno, inclusive automático. O DUO só reage depois do registro local. Ele não acompanha a digitação antes do envio.

**Processando** indica trabalho em andamento. O retorno de uma ferramenta pode manter uma sessão ativa. Quando uma sessão termina ou é cancelada, as demais continuam com seus próprios estados. Se faltar o evento de encerramento, a atividade expira após dez minutos sem novos sinais. As brincadeiras automáticas esperam pelo repouso. Para manter apenas as reações de atividade, deixe **Animar mascote** ligado e desmarque **Brincar de esconde-esconde**.

## Abrir no Windows

### Decisões, conclusão e renovação

- **Abrir a decisão.** Passe o mouse no balão para ver o serviço e há quantos minutos a sessão espera. Clique nele, ou use **Abrir sessão pendente** no menu. Se houver mais de uma conversa, escolha pelo serviço e pelo início do identificador. Se houver uma única janela de terminal com o UUID completo da sessão no título, o DUO tenta trazê-la à frente. No Codex Desktop, usa o link da conversa local. No Claude Desktop, procura a correspondência entre a sessão do Claude Code e o identificador nativo do Desktop. Se o cliente não estiver registrado ou faltar uma correspondência única (por exemplo, uma sessão exclusiva do terminal), o DUO informa como localizar a conversa original. A decisão é sempre respondida no cliente.
- **Tarefa concluída.** Por quatro segundos, DUO faz continência, HAL fecha a íris e Byte se espreguiça. A comemoração acompanha o registro de um turno concluído. Cancelamentos e erros não a disparam, e uma decisão pendente tem prioridade.
- **Cota renovada.** A mão do serviço brilha por seis segundos quando uma leitura posterior ao prazo traz uma nova janela de 5 h ou 7 dias. Apenas atingir a hora indicada no relógio não confirma uma renovação.
- **Cochilar.** No menu do mascote ou da bandeja, escolha **Cochilar → 15, 30 ou 60 min**. O horário de retorno fica salvo e a coleta continua conforme a opção de pausa. **Acordar agora** antecipa o retorno. Se o prazo vencer durante uma apresentação no monitor do mascote, ele espera a tela cheia terminar.

![DUO fazendo continência, HAL fechando a íris e Byte se espreguiçando](docs/completion.gif)

### Atualizações pelo GitHub

O DUO instalado consulta a revisão pública de `icschlup/DUO` cerca de 30 segundos após abrir e depois a cada seis horas. Se o GitHub estiver indisponível, tenta novamente após uma hora. Quando a revisão de `main` muda, inclusive por documentação, aparece **Atualizar agora…** no menu. O aviso da bandeja evita repetir a mesma revisão. Em **Verificar atualizações**, você também pode consultar manualmente. Desmarque **Procurar atualizações automaticamente** se preferir o modo manual.

Após sua confirmação, o instalador baixa e compila a revisão específica antes de fechar o mascote. Ele atualiza a instalação por usuário e reabre o DUO com as preferências existentes. A consulta periódica envia ao GitHub uma solicitação pública de versão. Os registros, identificadores de sessão, prompts, cotas e credenciais ficam fora dessa solicitação. Uma cópia portátil sem revisão identificada oferece a migração para a instalação oficial na consulta manual.

**Aguardando você** tem prioridade enquanto houver uma decisão explícita pendente. No Claude Code, o DUO reconhece as ferramentas de pergunta e aprovação de plano (`AskUserQuestion` e `ExitPlanMode`). No Codex, reconhece pedidos estruturados de aprovação, permissão ou resposta quando o cliente os grava no histórico. A reação termina com o resultado correspondente, o encerramento do turno ou a expiração após dez minutos. Responda no próprio cliente. Algumas versões exibem uma confirmação somente na interface, fora dos arquivos que o DUO acompanha.

**Prazo da cota.** Passe o mouse sobre a mão ou o percentual. A dica identifica o serviço, a porcentagem usada, a janela de **5 horas** ou **7 dias** e a data e hora local da renovação. Ela usa a mesma medição do número exibido, inclusive para 0%. Quando a única medição válida é semanal, a dica mostra o prazo semanal.

**Modo apresentação por monitor.** Esta opção do menu vem ligada. Se um aplicativo ocupa a tela inteira no monitor do mascote, o DUO se recolhe à bandeja e reaparece na posição anterior ao sair da tela cheia. Uma apresentação no outro monitor deixa o mascote visível. Janelas comuns maximizadas mantêm o mascote na tela. Se você escolher **Recolher à bandeja**, ele continua recolhido até você chamar **Mostrar mascote**. Para desativar o modo, clique com o botão direito no ícone da bandeja.

1. No pacote portátil, extraia os arquivos e abra **DUO.exe** pelo Explorador em um Windows com .NET Framework 4.8. Se você baixou o código-fonte do GitHub, execute **build.cmd** uma vez e abra **bin\DUO.exe**. O executável é portátil e pode ficar em uma pasta do usuário. Nenhum instalador, privilégio de administrador ou serviço é necessário.
2. O DUO começa só com o alien. A antena laranja indica medição do Claude Code e a verde, do Codex. Cinza indica ausência de amostra ou coleta pausada. Um ponto claro sinaliza atividade nos últimos 90 segundos. Pare o ponteiro sobre o alien para ler os tokens e as cotas disponíveis.
3. Clique uma vez no mascote para abrir os detalhes. O botão **−** recolhe o painel e **Opções** abre as configurações. Arraste o alien ou o painel para escolher sua posição. O DUO salva o ponto onde você o soltar.
4. Em modo compacto, depois de cerca de 45 segundos sem interação, o mascote faz a sua brincadeira no monitor atual. Aproxime o ponteiro para interromper o passeio automático. Para experimentar imediatamente, escolha **Opções → Brincar agora**. Nesse passeio manual você pode deixar o ponteiro parado sobre o mascote. Clique ou arraste para interromper. Desmarque **Brincar de esconde-esconde** para desativar as brincadeiras.
5. O botão direito no alien ou no ícone da bandeja também abre as configurações. Com o mascote em foco, **F10** abre o menu. **Esc** fecha o painel aberto ou recolhe o mascote compacto à bandeja. Reabrir o executável ou clicar duas vezes no ícone da bandeja traz o mascote de volta.
6. Em **Opções → Idioma**, escolha **Português (Brasil)**, **English**, **简体中文** (chinês simplificado) ou **Русский**. O painel, os menus, as dicas e a formatação dos dados mudam na hora. O DUO lembra o idioma na próxima abertura.

Para manter as piscadas sem o passeio, deixe **Animar mascote** marcado e desmarque **Brincar de esconde-esconde**. **Brincar agora** requer animação, brincadeira e coleta ativas. **Opções → Sobre** mostra a autoria e explica as duas fontes de uso. Esse menu também funciona pela bandeja.

Use o executável gráfico no dia a dia. Os scripts de compilação e teste abrem um terminal por solicitação do desenvolvedor. Para remover o DUO, use **Sair do DUO** e exclua a cópia portátil. As preferências ficam em `%LOCALAPPDATA%\DuoAlien\preferences.json`. O aplicativo inicia somente quando aberto pelo usuário.

## Como ler o painel

### Sessões em andamento

Clique no mascote para expandir o painel. Cada conversa ativa do Codex ou do Claude Code ganha uma linha com o serviço, o final do identificador, o estado e o tempo desde o último sinal. Quando o cliente informa a pasta de trabalho, aparece também o nome da pasta. Conversas **Aguardando você** ficam no topo. Dentro de cada grupo, a mais recente aparece primeiro.

Clique em uma linha para abrir aquela conversa ou selecione-a com o teclado e pressione **Enter**. O DUO usa o mesmo vínculo verificado do balão de decisão. A lista exibe até três linhas de uma vez, com rolagem para as demais. Conclusão, cancelamento ou expiração retiram a conversa da lista. **Pausar coleta** congela a lista e desativa a abertura até a retomada.

![Duas conversas do Codex e uma do Claude Code com dados simulados](docs/sessoes.png)

| Campo | Origem e significado |
| --- | --- |
| Percentuais junto às mãos | O lado laranja mostra a cota usada do Claude e o verde mostra a do Codex. Cada lado prioriza a janela de 5 horas e usa a de 7 dias quando só a semanal está disponível. Sem uma medição válida, a mão fica vazia. Uma medição de 0% aparece normalmente. |
| Claude · tokens nas últimas 5h | Soma móvel dos tokens de entrada, saída, leitura e criação de cache nas mensagens locais do assistente. O DUO considera uma medição por ID de mensagem e usa a atualização mais recente. Reutilizar tokens em cache aumenta esse total. A soma tem unidade de tokens, sem conversão em custo ou porcentagem. |
| Codex · tokens no último uso | Campo `last_token_usage.total_tokens` do evento de contagem mais recente entre os arquivos locais acompanhados. Inclui somente a última amostra. |
| Cota usada · 5 horas / 7 dias | Porcentagem usada informada pela fonte para aquela duração. **0%** é um valor observado. **—** indica ausência de captura utilizável, captura com mais de dez minutos ou janela já renovada. |
| Olhos | Reagem aos turnos em andamento. Uma cota recente a partir de 85% aciona o alerta. A antena ainda sinaliza medições de tokens dos últimos 90 segundos. Pausar a coleta congela o painel. |

O HUD indica a indexação inicial e falhas de leitura. Dois clientes podem estar ativos em momentos diferentes. A janela móvel de tokens do Claude e o contador do último uso do Codex têm bases distintas.

## Fontes e diagnóstico

O login é feito no cliente que você usa. Entre no Codex com sua conta do ChatGPT ou entre no Claude Code e use uma sessão no mesmo perfil do Windows em que o DUO está rodando. O mascote descobre os registros locais automaticamente. Conversas feitas exclusivamente no navegador ficam fora da coleta.

- **Claude Code** lê `%CLAUDE_CONFIG_DIR%\projects\**\*.jsonl`. Na ausência da variável, usa `%USERPROFILE%\.claude\projects`. Abra uma sessão normal do cliente para gerar registros. Uso via navegador ou por outra instalação pode não aparecer.
- **Cotas Claude.** Para habilitar os percentuais, o Claude Code Usage Monitor precisa estar instalado e a linha de status do Claude Code precisa executar `claude-monitor --statusline`. O DUO lê a captura em `%USERPROFILE%\.claude-monitor\statusline\latest.json`. Se só os percentuais estiverem vazios, confira a existência e a atualidade desse arquivo. Os tokens funcionam independentemente dessa integração. [Instruções do monitor](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor#basic-usage)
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

A coleta de uso ocorre dentro do executável e lê os JSONL locais em modo compartilhado. O DUO guarda em memória os dados necessários para o painel e para encontrar uma sessão pendente. O arquivo de preferências guarda as escolhas do usuário, a posição, o prazo do cochilo e o controle dos avisos de atualização. Ao clicar no balão, somente o identificador da sessão é encaminhado ao cliente registrado no Windows. O monitoramento dispensa chamadas aos provedores, instalação de hooks e leitura de arquivos de autenticação.

Qualquer pessoa ou empresa pode usar, modificar e compartilhar gratuitamente o DUO, inclusive para uso interno. A comercialização ou venda do DUO e de versões modificadas é proibida. [Licença do DUO](LICENSE.md) · [Créditos das referências](THIRD_PARTY_NOTICES.md)

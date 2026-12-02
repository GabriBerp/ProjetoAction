# Playtest Log

Registro **append-only** de testes, observações e aprendizados do **ProjetoAction**. Use para validar game feel, legibilidade e regressões. Índice: [[MOC]].

## Como usar
- Adicionar uma entrada datada por sessão (ou por hipótese testada).
- Manter fatos observados separados de interpretações; linkar ações/notas/ADRs quando houver.
- Focar em loops principais: interação, sacola LIFO, uso de itens, combate/percepção e feedback.
- Relacionar achados a [[notes/Feedback-GameFeel]], [[notes/Inventory]], [[notes/Player]], [[notes/Enemy]], [[architecture/Contract-Map]].

## Checklist de smoke test (rápido)

- [ ] **Conexão/Editor:** `node tools/unity-codemode/run.mjs --code "return unity.status()"` OK e `unity.command('editor status')` com `status: ready` (ver [[architecture/Unity-CodeMode-Connection]]).
- [ ] **Compilação:** recompilação sem erros; console sem erros novos relevantes.
- [ ] **Play Mode:** entra/sai sem travar; cena `SampleScene` carrega.
- [ ] **Interação/boca:** foca e pega item no alcance (`E`) com 1 item ativo por vez; não pega 2 simultaneamente.
- [ ] **Sacola LIFO:** guardar (`F`) empilha; recuperar (`F`) devolve o **topo**; sequência A,B,C → C,B,A; sacola cheia/vazia gera resultado claro.
- [ ] **Uso de itens:** usar, falhar (ex.: vazio/cooldown/bloqueio) e recarregar produzem resposta perceptível.
- [ ] **Dano/estado:** dano aplica corretamente; vida baixa e dano têm sinalização visível (jogador/inimigos quando aplicável).
- [ ] **Inimigos:** patrulha/navegação/ataque básicos funcionam sem regressão óbvia.

## Template de entrada

```md
## YYYY-MM-DD — Título curto (build/cena/contexto)
- **Cena/build:** SampleScene / commit ou estado local
- **Objetivo:** o que validar
- **Passos:** ações executadas
- **Esperado:** comportamento/feedback esperado
- **Observado:** o que aconteceu de fato
- **Achados:** bugs, confusões, notas de feel/legibilidade
- **Ações:** ajustes propostos, links ([[architecture/Decisions/ADR-XXXX]], notas, scripts)
- **Status:** aberto | mitigado | resolvido
```

## Entradas

### 2026-11-14 — Conexão Unity Pipeline/MCP confirmada
- **Cena/build:** ProjetoAction, Unity 6000.6.4f1 (PID 24428)
- **Objetivo:** validar acesso via CLI/Pipeline após recarregar pacote com editor em foco.
- **Passos:** `unity status --until-ready`, `unity pipeline list`, `unity command editor status`.
- **Esperado:** servidor pronto e alcançável.
- **Observado:** `7800 ready`, Pipeline 1.0.0 acessível (`Server Reachable: true`), `editor status: ready`, `compiling: false`, `playMode: stopped`, `Main Editor`.
- **Achados:** conexão operacional; recomendável `set_auto_tick` para automação em background.
- **Ações:** estado documentado em [[architecture/Unity-MCP-Connection]] (nota substituída em 2026-11-17).
- **Status:** resolvido

### 2026-11-14 — Baseline de sistemas conhecidos (documental)
- **Cena/build:** estado atual do repositório (`SampleScene`)
- **Objetivo:** registrar baseline antes de novos incrementos de feedback/inventário.
- **Passos:** inspeção de scripts principais (`Health`, `Backpack` LIFO, `PlayerHand`, itens, inimigos).
- **Esperado:** n/a (baseline).
- **Observado:** loop básico de pegar/guardar(LIFO)/recuperar/usar/recarregar/jogar implementado; enums de vocabulário de feedback (`UseResult`, `ItemCategory`, `FeedbackCue`) presentes em `Enuns.cs`; contratos e feedback avançado descritos como evoluções aprovadas em ADRs.
- **Achados:** legibilidade/feedback world-space e sinalização 3D são prioridades aprovadas para validar em próximos playtests.
- **Ações:** acompanhar via [[architecture/Contract-Map]], [[notes/Feedback-GameFeel]], ADR-0001..0004.
- **Status:** aberto (para validação em playtest)

### 2026-11-17 — Integração via Code Mode (substitui MCP)
- **Cena/build:** ProjetoAction, Unity 6000.6.4f1 (PID 14040), Pipeline na porta 7801
- **Objetivo:** validar a conexão com o Editor pela ferramenta única de Code Mode (`tools/unity-codemode`)
- **Passos:** `--describe`; `--search "play mode"`; execução composta com `unity.status()`, `unity.command('editor status')`, `unity.command('scene list_open')` e `unity.consoleStatus()` no mesmo programa; loop + filtro sobre `unity.commands({ query: 'scene' })`; tentativa de `unity.command('asset delete', …)`.
- **Esperado:** declarações e métodos descobertos; uma execução composta devolvendo só o resultado filtrado; comando destrutivo recusado.
- **Observado:** `completed` com `status: ready`, `compiling: false`, `playMode: stopped`, `SampleScene` ativa e não-dirty; 27 comandos de cena encontrados e filtrados; `asset delete` recusado como destrutivo.
- **Achados:** (1) o Pipeline atende um comando por vez — chamadas em `Promise.all` falham com "Editor busy", então o conector serializa na fila; (2) opções do CLI precisam vir antes do nome do comando, pois o que vem depois é interpretado como parâmetro do comando do editor.
- **Ações:** runtime em `tools/unity-codemode`, decisão em [[architecture/Decisions/ADR-0005-codemode-em-vez-de-mcp]], estado em [[architecture/Unity-CodeMode-Connection]].
- **Status:** resolvido
### 2026-11-20 — Combate melee: análise, durabilidade e feedback visual
- **Cena/build:** `SampleScene`, Unity 6000.6.4f1, editor conectado via Code Mode (play mode automatizado com harness temporário)
- **Objetivo:** validar o combate dos dois lados (jogador e inimigo) e validar durabilidade de armas corpo-a-corpo, dano de arremesso e feedback visual de golpe/dano.
- **Passos:** leitura de `PlayerHand`, `SwingWeapon`, `EnemyAttack`, `EnemyNavmesh`, `Defense`, `Health`; harness em play mode (8 asserções por lado) com posicionamento determinístico dos alvos, `SwingWeapon.Use()` e `EnemyAttack.TryAttack()`.
- **Esperado:** golpes aplicando dano via `IDamageable`, durabilidade X por golpe e Y por arremesso, quebra em 0, animação de varredura da arma e flash de dano no inimigo.
- **Observado:** jogador: 4 de dano no inimigo, durabilidade -1, arma variou ~30° durante o golpe, flash detectado no `MaterialPropertyBlock`. Inimigo: passou a ter arma (`EnemyStick`) e atacou com 6 de dano no jogador, durabilidade -1, arma variou ~14°. Arremesso: 6 de dano (Z) e -4 de durabilidade (Y); arremesso com Z=0 não causou dano. Durabilidade 0: arma quebrou, `PlayerHand` liberou a referência e o objeto foi destruído.
- **Achados:** antes deste incremento o inimigo estava **sem arma** (`EnemyAttack.holdPoint`/`startingItem` vazios) e com `targetMask` = 0, então o modo melee nunca acontecia; o prefab também não acertava a layer `Player` (3). A layer do jogador é `Player` (3) e não existe layer de inimigo — a arma do jogador usa `hitMask` ~0.
- **Ações:** `SwingWeapon` (durabilidade + eventos `Swung`/`Broke`), `Pickable.throwDamage` (Z), `ThrownItem`, `WeaponSwingVisual`, `Feedback/DamageFlash`; inimigo da cena equipado com `HoldPoint` + `EnemyStick` e `targetMask` = layer `Player` (também corrigido no prefab).
- **Status:** resolvido (visual não inspecionado em screenshot; validado por medição de rotação e cor de material)

### 2026-11-28 — Fase 1 do plano single/multiplayer: esconderijo diegético
- **Cena/build:** `Assets/Scenes/MainMenu.unity` (gerada por `Assets/Scripts/Menu/Editor/HideoutSceneBuilder.cs`), Unity 6000.6.4f1, editor via Code Mode.
- **Objetivo:** validar o esconderijo com os três objetos diegéticos e o caminho de carga da partida, ainda sem rede.
- **Passos:** menu `ProjetoAction/Fase 1/Construir Esconderijo`; abertura da cena; Play Mode; leitura da hierarquia para os prompts; chamada de `MenuRoom.BeginSinglePlayer` por hook temporário (nenhum input simulado).
- **Esperado:** um prompt `[E]` por vez no objeto sob a mira; a estatueta carrega `SampleScene`; rádio e painel respondem “sem rede/sem salas nesta fase”.
- **Observado:** os três prompts existem, mas só o do rádio fica visível (é o objeto no centro da mira do spawn); `BeginSinglePlayer` trocou para `SampleScene` (34 raízes) com fade; nenhum erro novo no console.
- **Achados:** (1) `UnityEvent` público em componente criado por código vem nulo e quebrava o listener persistente; (2) `SaveScene` recusa gravar por cima de uma cena aberta — o construtor agora regrava a cena no lugar e trata falha de salvamento como erro; (3) foco por objeto permitia dois prompts acesos — passou a existir um único `DiegeticInteractor` no jogador, com um raycast por frame.
- **Ações:** Fase 1 de [[notes/Singleplayer-Multiplayer-LAN]]; hook de teste removido depois da verificação.
- **Status:** resolvido (visual não inspecionado em screenshot; validado por hierarquia, estado dos prompts e troca de cena)

### 2026-11-28 — Fase 2: jogador em prefab de rede e singleplayer como host local
- **Cena/build:** `SampleScene` alterada por `PlayerNetworkBuilder`, prefab `Assets/Prefabs/Player/RatoRede.prefab`, Unity 6000.6.4f1, Netcode for GameObjects 2.14.0 + Multiplayer Play Mode 3.0.0, editor via Code Mode.
- **Objetivo:** extrair o jogador da cena para um prefab de rede e fazer o singleplayer rodar como host local em `127.0.0.1`, com câmera e input por dono.
- **Passos:** instalação dos pacotes; menu **ProjetoAction/Fase 2/Extrair jogador para prefab de rede** (backup da cena, prefab, `REDE`, `Ninho`); recompilação; Play Mode direto na `SampleScene` em três sessões; leitura do console e da hierarquia em play. Nenhum input simulado.
- **Esperado:** host escutando em `127.0.0.1:7777`, jogador spawnado pelo NGO com dono local, sem aviso de prefab no console.
- **Observado:** `[rede] host local em 127.0.0.1:7777 (singleplayer)` e `[rede] jogador 0 spawnado (dono local: True)`; raiz `RatoRede(Clone)` com `NetworkObject`, `NetworkTransform`, `PlayerNetworkGate`, `FallDamage` e `PlayerSkin`; terceira sessão sem erro novo no console.
- **Achados:** (1) registrar o `PlayerPrefab` também por `AddNetworkPrefab` duplica o `GlobalObjectIdHash` e o NGO remove o prefab da lista — o `PlayerPrefab` já se registra sozinho; (2) o NGO move o `NetworkManager` para `DontDestroyOnLoad`, por isso `REDE` não aparece entre as raízes da cena em play; (3) `NetworkTransform` fica em `Unity.Netcode.Components`, não em `Unity.Netcode`; (4) a captura de console do Pipeline perdeu uma linha de log numa das sessões (o spawn ocorreu nas três).
- **Ações:** scripts em `Assets/Scripts/Network/`, prefab em `Assets/Prefabs/Player/RatoRede.prefab`, Fase 2 de [[notes/Singleplayer-Multiplayer-LAN]]; backup da cena em `.backups/` (ignorado no git).
- **Status:** resolvido para single; duas instâncias (MPPM) dependem da Fase 3.

### 2026-11-29 — Fase 3: LAN hospedar/descobrir/entrar com duas instâncias (MPPM)
- **Cena/build:** `MainMenu` (regenerada pelo `HideoutSceneBuilder` com o wiring de rede) → `SampleScene`; cenário temporário de Multiplayer Play Mode (Main Editor + clone em `Library/VP/mppm4744795a`), Unity 6000.6.4f1, Netcode 2.14.0.
- **Objetivo:** provar que duas instâncias se veem e se movem pelo caminho LAN (host anunciando, cliente entrando na sala descoberta).
- **Passos:** recompilação; cenário MPPM com `MainMenu` como cena inicial; host acionado no Main e entrada acionada no clone por menus de editor temporários (nenhum input simulado); leitura dos logs `[rede]`/`[net]` dos dois consoles.
- **Esperado:** host escutando `0.0.0.0:7777`, sala descoberta pelo painel, cliente conectado, os dois jogadores em cada lado, e o deslocamento de um dono aparecendo no outro.
- **Observado:** host `[rede] host em 0.0.0.0:7777 (LAN)`; clone `[teste] sala: PROF-DSY4SN3 127.0.0.1 1/4`; `[rede] cliente 1 conectado`, `[rede] jogador 1 spawnado (dono local: False, pos 0,62,-1,13)` no host e `[rede] jogador 1 spawnado (dono local: True)` no cliente. Cada lado lista os dois jogadores (`ids=(0 1)`). O cliente viu o jogador do host mudando de posição (1,02 / 0,70 / -2,36 …), mas o host manteve o jogador do cliente parado em `0,62,-1,13` mesmo depois de o dono se deslocar até `3,22,8,82`.
- **Achados:** (1) `ConnectionApproval` precisa estar ligada nos dois lados, senão o host responde `possible NetworkConfig mismatch` e derruba o cliente; (2) sem assento por `OwnerClientId` os dois nasciam sobrepostos; (3) aplicar a pose de spawn só no servidor deixava a cópia do cliente na origem do prefab, porque o dono tem autoridade do transform — agora a pose vale em todo lado; (4) o `Play Mode Scenario` precisa de `InitialScene` explícita, senão o clone abre Play numa cena vazia; (5) com cenário ativo não se pode usar `editor.playmode start`; (6) mover durante Play dispara recompilação e trava o Pipeline por minutos.
- **Ações:** Fase 3 de [[notes/Singleplayer-Multiplayer-LAN]]; sondas e cenário de teste removidos depois da verificação.
- **Status:** parcial — hospedar, descobrir, entrar e ver os dois jogadores resolvido; movimento do cliente para o host em aberto (host recebe o spawn na pose certa e depois não acompanha o dono).

### 2026-11-30 — Fase 3: movimento replicado nos dois sentidos (e a causa do "jogador parado")
- **Cena/build:** `MainMenu` → `SampleScene`; cenário temporário de Multiplayer Play Mode (Main Editor + clone em `Library/VP/mppm4744795a`), Unity 6000.6.4f1, Netcode 2.14.0.
- **Objetivo:** descobrir por que o host mantinha o jogador do cliente na pose de spawn no teste anterior e confirmar movimento nos dois sentidos.
- **Passos:** diagnósticos movidos para dentro do `PlayerNetworkGate` (a sonda externa não sobrevivia à troca de cena nem ao Play sem domain reload); cada cópia passou a logar `pos`, `commit` (`NetworkTransform.CanCommitToTransform`) e `kin` a cada 3 s; o cliente andou 2 s em passos de 1,5 m/s a partir dos 20 s de cena; leitura dos dois consoles.
- **Esperado:** autoridade do transform no dono e posição do cliente aparecendo no host.
- **Observado:** dono com `commit=True`/`kin=False` e cópia remota com `commit=False`/`kin=True` nos dois editores; cliente andou de `0,62,-1,13` até `3,65,-1,13` e o host mostrou o mesmo `3,65,-1,13`; na rodada anterior o host moveu o próprio jogador de `-0,08,-1,13` para `0,93,-1,13` e o cliente mostrou o mesmo `0,93,-1,13`.
- **Achados:** (1) o "jogador do cliente parado" era **medição errada**: a sonda externa vinha de sessões de Play empilhadas (sem domain reload), com objetos de jogador antigos e posições impossíveis para o próprio jogador do host (3,55 → -4,45 no mesmo intervalo) — o `NetworkTransform` já estava em `AuthorityMode = Owner` e sempre replicou; (2) `CharacterMotor` sobrescreve `linearVelocity` todo `FixedUpdate`, então um teste de movimento por velocidade é anulado com o motor ligado; (3) `SetPositionAndRotation` no dono não chega ao servidor se a pose só for aplicada no servidor, por isso `PlaceAtSpawn()` agora roda em toda cópia; (4) `PlayModeScenario` criado por CLI exige `--name` e nasce com `InitialScene` vazia, que precisa ser preenchida à mão.
- **Ações:** diagnóstico removido do `PlayerNetworkGate` (ficou só o log de spawn com posição), cenário e menu de teste apagados, recompilação limpa.
- **Status:** resolvido — movimento replicado nos dois sentidos; visual não inspecionado em screenshot.

### 2026-11-30 — Fase 3: IP digitado, recusa por versão e volta ao esconderijo
- **Cena/build:** `MainMenu` regerada pelo `HideoutSceneBuilder` → `SampleScene`; duas instâncias do Multiplayer Play Mode (Main Editor + clone em `Library/VP/mppm4744795a`).
- **Objetivo:** fechar os três casos que faltavam da Fase 3 — entrada manual de IP, sala de versão diferente e queda do host.
- **Passos:** `NetworkVersion` no anúncio e no payload de conexão; painel lendo o teclado em foco; `MenuReturnNotice` no rádio; menus temporários acionando hospedar, discar `127.0.0.1` e derrubar o host; pacote UDP de sala com versão `9` enviado para a 47777 para simular build diferente. Nenhum input simulado.
- **Esperado:** painel recusa sala de versão diferente e entra no IP discado; cliente que perde o host volta ao esconderijo com o motivo no rádio.
- **Observado:** com beacon v9, `visor='127.0.0.1  versao 9' podeUsar=False`; `Dial("127.0.0.1")` levou a `[rede] conectando em 127.0.0.1:7777` e `[rede] conectado ao host (cliente 1)`; o host registrou `[rede] conexao recusada: versao ''` para um pedido sem versão; ao derrubar o host, o cliente logou `[rede] voltando ao esconderijo: Caiu da sala: o host saiu`, a cena ativa voltou a `MainMenu` e o `Radio/Recado` passou a mostrar `Caiu da sala: o host saiu`.
- **Achados:** (1) o painel escolhe a sala mais recente, então um beacon falso só ganha do host real quando este não está anunciando; (2) `ScreenFader` é persistente, então a volta termina mesmo com o `NetworkManager` destruído, mas é preciso `Shutdown()` antes de trocar de cena, senão ele continua tentando reconectar por baixo do esconderijo; (3) o texto digitado precisa ser lido só com o painel em foco, senão as teclas do jogador viram endereço.
- **Ações:** `NetworkVersion.cs`, `MenuReturnNotice.cs`, `RoomPanel` (teclado + IP + versão), `NetworkBootstrap` (payload, recusa, volta), `LanBeacon`/`RoomDirectory` (versão no anúncio), `HideoutNetworkWiring`; menus e cenário de teste removidos.
- **Status:** resolvido — os três casos verificados por log e estado de cena; teclado do painel exercitado pela mesma função que os dígitos usam, não por teclas reais.

### 2026-11-30 — Fase 3: motivo real da recusa no recado do rádio
- **Cena/build:** `SampleScene` (com `maxPlayers` temporariamente em 1 para provocar a recusa) + `MainMenu`; duas instâncias do Multiplayer Play Mode.
- **Objetivo:** o cliente recusado pelo host voltava dizendo "Sem resposta em {ip}" em vez de "Sala cheia"/versão.
- **Passos:** `OnClientDisconnected` passou a ler `NetworkManager.DisconnectReason` antes dos motivos genéricos; hospedagem com sala de 1 vaga e clone discando `127.0.0.1`; leitura dos dois consoles e das plaquinhas no esconderijo.
- **Esperado:** o recado no rádio mostrar o motivo enviado pelo host.
- **Observado:** host `[rede] cliente 1 saiu` sem criar jogador; clone `[rede] voltando ao esconderijo: Sala cheia`, cena ativa `MainMenu` e `Radio/Recado: 'Sala cheia'`; painel mostrou a sala como `1/1`.
- **Achados:** o `DisconnectReason` chega preenchido no cliente quando o host recusa na aprovação; quando o host simplesmente encerra sem motivo, o campo vem vazio e o recado cai no texto genérico.
- **Ações:** `NetworkBootstrap.OnClientDisconnected`; `maxPlayers` restaurado ao valor padrão depois do teste; menu e cenário de teste removidos.
- **Status:** resolvido — "Sala cheia" verificado; recusa por versão confirmada no teste seguinte.
- **Nota:** o clone do MPPM usa `Assets` por symlink (mesmo código), então não existe build com outra versão; para exercitar a recusa por versão o cliente foi forçado a mandar `"9"` numa linha temporária do `StartClient`, revertida logo depois.

### 2026-11-30 — Fase 3: recusa por versão chegando no rádio
- **Cena/build:** `MainMenu` → `SampleScene`; host e clone do Multiplayer Play Mode com o mesmo código, mas o `StartClient` enviando a versão `9` temporariamente (host em `1`).
- **Objetivo:** confirmar que a recusa por versão também chega ao rádio com o motivo real, e não só "Sala cheia".
- **Passos:** hospedar no Main; clone discando `127.0.0.1` pelo painel; leitura dos consoles e das plaquinhas depois da volta.
- **Esperado:** host `conexao recusada: versao '9'` e recado no rádio com o motivo.
- **Observado:** host `[rede] conexao recusada: versao '9'`; clone `[rede] voltando ao esconderijo: Versao diferente (host 1, voce 9)`, cena `MainMenu` e `Radio/Recado: 'Versao diferente (host 1, voce 9)'`; painel seguiu mostrando a sala `127.0.0.1  1/4`.
- **Achados:** o motivo chega inteiro, com as duas versões, e o cliente cai no caminho de volta sem nunca criar jogador.
- **Ações:** linha temporária revertida (`ConnectionData` volta a `NetworkVersion.Value`), menu e cenário de teste apagados.
- **Status:** resolvido.

### 2026-12-01 — Jogador local por processo (prompt e câmera)
- **Cena/build:** `SampleScene` e `MainMenu`; Main + clone `Player 2` do Multiplayer Play Mode.
- **Objetivo:** em rede, cada processo mira, conversa, foca com `[E]` e renderiza pelo **seu** jogador, e não pelo primeiro `PlayerLook`/`Camera.main` da cena.
- **Esperado:** uma câmera e um `AudioListener` ligados por processo; prompt só do que a própria câmera mira; `LocalPlayer.Root` igual ao corpo local.
- **Observado:** no cliente, `LocalPlayer.Camera` ficou na posição do próprio corpo (0,62), `camerasLigadas=1`, `ouvintesLigados=1` e o foco caiu só no alvo criado à frente da sua câmera; no host, antes do ajuste, o `Root` resolvia para a cópia remota.
- **Achados:** (1) `Camera.main` e `FindAnyObjectByType<PlayerLook>()` pegavam a cópia do outro jogador; (2) o host recusava a própria conexão na aprovação (payload de versão vazio), então ficava sem `PlayerObject` local; (3) sem domain reload o resolvedor estático precisa se revalidar ao trocar de cena.
- **Ações:** `LocalPlayer.cs` novo; troca nos consumidores; `PlayerNetworkGate` desliga câmera/ouvinte do corpo remoto; `Approve` aceita a conexão do host; menu e cenário de teste removidos.
- **Status:** cliente verificado; falta um playtest novo para confirmar o corpo local do host — a sessão do MPPM caía antes da medição, e o harness temporário foi apagado.

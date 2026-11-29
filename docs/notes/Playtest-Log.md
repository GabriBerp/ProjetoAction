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

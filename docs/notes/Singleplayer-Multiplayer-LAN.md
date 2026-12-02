# Plano adaptado: Singleplayer e Multiplayer LAN (PVP) com interface diegética

> **Tipo:** plano de execução (nada implementado). **Data:** 2026-11-28.
> **Origem:** adaptação do plano anexo "plano-singleplayer-multiplayer-lan.md" ao estado **real** do projeto — o plano original supõe coisas que ainda não existem (chefe, 3 enigmas fechados, prefab do jogador, telas de interface).
> **Regra transversal:** [[architecture/Decisions/ADR-0006-interface-diegetica]] — **toda** interface é diegética; nada informa estado ancorado na tela.
> Índice: [[MOC]] · Cena: [[notes/World-Scenes]] · Área final: [[notes/Ventilacao-Labirinto]] · Feedback: [[notes/Feedback-GameFeel]].

## 1. O que muda em relação ao plano original

| # | Plano original | Estado real do projeto | Adaptação |
|---|---|---|---|
| 1 | "os mesmos 3 enigmas" | Não existe um conjunto fechado de 3. `PuzzleProgress` só conhece `geladeira` e `fogao`; há 1 `CuboPuzzleManager` + 10 `CuboGrabber`, 2 `IcePuzzle` + 12 `IceCrystal`, 1 `FogaoEnigma` (stub com `Resolve()` manual). O labirinto da Ventilação (4 anéis) está **planejado**, não implementado. | O objetivo de partida passa a ser um **conjunto de flags** (`PuzzleProgress`), não "3 enigmas". Cada enigma entra na rede quando existe; Ventilação entra depois e usa o mesmo contrato. |
| 2 | Boss existe; Fase 6 o replica | **Não existe chefe**: nenhum script/prefab de boss. O `TransitionDoor` com `doorId = chefao` está **sem par** e sem arena. | Fim de partida ancorado no portão `chefao` (vira saída/arena). Boss em rede vira **fase futura** dependente de design e **não bloqueia** as fases 1–5. |
| 3 | "criar a cena MainMenu" (como tela) | Não existe cena de menu, pause, HUD ou qualquer tela. `SampleScene` (39,8 MB) é a única cena e a única em Build Settings. | Menu **diegético** construído do zero, em cena própria, que carrega `SampleScene` como partida. |
| 4 | "converter o prefab do Player" | O jogador **não é prefab**: é um GameObject da cena (1× `CharacterMotor`, `PlayerLook`, `PlayerHand`, `Health`, `PlayerDeathSequence`). | A Fase 2 começa extraindo o jogador para prefab, com a lista de referências que quebram. |
| 5 | Câmera/áudio por jogador | `Camera.main` única + Cinemachine + `AudioListener`; `PlayerLook.Awake` trava o cursor. | Câmera, áudio e input resolvidos por um **resolvedor de jogador local**, não por `Camera.main`. |
| 6 | "replicar estado dos enigmas" | Estado em `static` (`PuzzleProgress`) + eventos de `MonoBehaviour`. | Fase 5 transforma em estado do servidor com espelho local compatível. |
| 7 | "Kill feed simples na tela" | Regra nova: interface diegética. | Kill feed = grito/legenda 3D no corpo + entalhe no quadro de placar. |
| 8 | Stack de rede (instalar se faltar) | `Packages/manifest.json` **não tem** nenhum pacote de rede (nem transport, nem MPPM). | Instalar NGO 2.x + Transport + Multiplayer Play Mode (§4). |

## 2. Fase 0 — Auditoria (resultado: 2026-11-28)

### 2.1 Stack e cena

- Unity **6000.6.4f1**, URP 17.6.0, 3D, primeira pessoa (câmera no rato), Input System 1.20.
- **Nenhuma** stack de rede: sem `com.unity.netcode.gameobjects`, `com.unity.transport`, `com.unity.multiplayer.playmode`, Multiplayer Tools.
- Cena única `Assets/Scenes/SampleScene.unity` (39,8 MB), sozinha em `ProjectSettings/EditorBuildSettings.asset`. Raízes relevantes: `COZINHA`, `AREA_FOGAO`, `AREA_NEVE`, `AREA_VENTILAÇÕES`, `Ratos`.
- Layer `Player` = 3; não existe layer de inimigo. `SwingWeapon.hitMask` ≈ ~0 e `EnemyAttack.targetMask` = Player (ver [[notes/Playtest-Log]] 2026-11-20) — ou seja, **fogo amigo já é tecnicamente possível** hoje.
- 24 `TransitionDoor` na cena, 11 `RatSkinStation`, 1 `VentQuestionTip`, 1 `Canvas` + 1 `EventSystem`.

### 2.2 Jogador, câmera e input

- Componentes do jogador em cena: `CharacterMotor`, `PlayerMoveInput`, `PlayerLook`, `PlayerHand`, `Backpack`, `Health`, `Defense`, `PlayerDeathSequence`, `CameraEffects`, `PlayerAnimationDriver`, mais `MainCamera` / `CameraRoot` / `CinemachineCamera`.
- Input lido direto do dispositivo (`Keyboard.current`, `Mouse.current`) em `PlayerMoveInput`, `PlayerHand`, `PlayerLook`, `DialogueDirector` (Z/X) e `RatSkinStation` (E). O `InputSystem_Actions.inputactions` existe, mas esses scripts **não** passam por ele → sem filtro de dono, duas instâncias brigam pelo mesmo teclado.
- `PlayerLook.Awake` tranca e esconde o cursor; `DialogueDirector` solta o cursor durante a conversa. **Não existe pause**: nenhum script trata `Escape`.

### 2.3 Enigmas (o que existe de verdade)

| Sistema | Na cena | Estado |
|---|---|---|
| Geladeira / cubos | 1 `CuboPuzzleManager` + 10 `CuboGrabber` | Local: `PuzzleCompleted` → `PuzzleFlagEmitter` → `PuzzleProgress.Complete("geladeira")` |
| Gelo / engrenagem | 2 `IcePuzzle` + 12 `IceCrystal` | Local; **não** emite flag em `PuzzleProgress` hoje |
| Fogão | 1 `FogaoEnigma` | Stub: só `Resolve()` por evento/Inspector/`startSolved` |
| Ventilação (4 anéis de alavancas) | 0 | Planejado em [[notes/Ventilacao-Labirinto]] |
| Portas/teleportes | 24 `TransitionDoor` (inclui `chefao` sem par) | Teleporte local; `busy` **static** global |

### 2.4 Estado global que quebra em rede

| Dono | O que guarda | Por que quebra |
|---|---|---|
| `PuzzleProgress` (static) | flags + evento `Completed` | um mundo por processo; cliente não recebe o que o host resolveu |
| `TransitionDoor` (static) | `registry` + `busy` | `busy` trava a transição de **todos**; o teleporte é aplicado só no cliente que colidiu |
| `Health` (static) | `AnyDamaged` / `AnyDied` | feedback de dano vaza entre jogadores |
| `Noise` (static) | `Heard` | som de um jogador acordaria a IA do outro |
| `RatSkinLibrary` (static) | skin escolhida | escolha é global; em rede é por jogador |
| `IcePuzzle` (static) | `PuzzleCompleted` | mesmo problema das flags |
| `ScreenFader.Instance`, `DialogueDirector.Instance` | singletons | assumem um único jogador/câmera |
| `RatSkinStation.playerRoot`, `DialogueFont.cached` | caches | cache de "o jogador" precisa virar "o jogador local" |

### 2.5 Scripts que precisam virar rede (entrega da Fase 0)

| Arquivo | Autoridade alvo |
|---|---|
| `Assets/Scripts/Health.cs` | servidor decide vida/morte; clientes veem |
| `CharacterMotor.cs`, `PlayerMoveInput.cs`, `PlayerLook.cs` | dono (input + movimento); trava e câmera locais |
| `PlayerHand.cs`, `Backpack.cs`, `Pickable.cs`, `Itens/Gun.cs`, `Itens/Flashlight.cs`, `Itens/SwingWeapon.cs` | dono pede, servidor valida (pegar/guardar/usar/arremessar) |
| `Itens/Bullet.cs`, `Itens/ThrownItem.cs` | servidor aplica dano (hoje aplicam local) |
| `Defense.cs`, `FallDamage.cs`, `LavaPool.cs`, `LavaKiller.cs` | servidor |
| `Enemy/EnemyNavmesh.cs`, `EnemyAttack.cs`, `EnemyAnimationDriver.cs` | servidor (IA só no host) |
| `Puzzles/CuboGrabber.cs`, `CuboPuzzleManager.cs`, `IcePuzzle.cs`, `IceCrystal.cs`, `FogaoEnigma.cs`, `PuzzleProgress.cs`, `PuzzleFlagEmitter.cs` | servidor |
| `TransitionDoor.cs` | servidor autoriza o teleporte, por jogador |
| `PlayerDeathSequence.cs` | dono (VFX/câmera) + servidor (respawn) |
| `Dialogue/*`, `ScreenFader.cs`, `CameraEffects.cs`, `Feedback/*` | local (não replicar), com resolvedor de jogador local |
| `Customization/*` | por jogador (skin replicada) |

**Veredito da Fase 0:** o plano original é viável, mas precisa de três correções antes de qualquer código — (a) o objetivo de vitória sai de "3 enigmas + Boss" e passa a ser "flags + portão `chefao`"; (b) o jogador precisa virar prefab antes do primeiro RPC; (c) toda interface a construir é diegética, o que muda menu, LAN, pausa, placar e erros, e descarta kill feed em canto de tela.

> **Gate:** aprovar este relatório e as decisões de §4 antes de iniciar a Fase 1.

## 3. Regra transversal — interface diegética

Decisão registrada em [[architecture/Decisions/ADR-0006-interface-diegetica]] (substitui o "HUD 2D mínimo" do [[architecture/Decisions/ADR-0003-feedback-world-space]]).

### 3.1 Regra

1. Nenhum Canvas em **Screen Space** informa estado de jogo: sem barra de vida de tela, contador, minimapa, toast ou kill feed no canto.
2. Toda informação nasce de um objeto: placa, luz, som, corpo, item na boca.
3. Interação = **olhar + `E`** (padrão `RatSkinStation`/`NpcDialogue`). O cursor do sistema nunca aparece.
4. Escolha = objeto físico: alavanca, botão de painel, plaquinha pendurada, tambor de cofre.
5. Prompt/estado = texto 3D (`DialogueFont.CreateWorldText` / `TextMeshPro`), visível **só** para o jogador local.
6. Exceções permitidas: escurecimento total (`ScreenFader`, lido como "pálpebra"), efeitos de câmera/volume e áudio. Depuração só no Editor, atrás de símbolo, nunca em build.

### 3.2 Onde cada tela do plano vira objeto

| Original | Adaptação diegética | Reaproveita |
|---|---|---|
| MainMenu | **Esconderijo**: o rato anda e mira. Uma bancada com três objetos: estatueta (singleplayer), rádio (hospedar), painel/telefone (entrar). Nome do esconderijo numa plaquinha; quem está na sala numa lousa. | `RatSkinStation` (foco + prompt), `DialogueFont` |
| "Hospedar" | Girar a manivela do rádio; a plaquinha dele acende e mostra o IP local e a contagem de jogadores. | `VentQuestionTip` como base |
| Lista de salas | **Mural de tábuas**: uma plaquinha pendurada por sala (nome · n/max · versão carimbada). Olhar + `E` entra. Campainha/cordinha "atualizar". | `VentQuestionTip` |
| Campo de IP manual | **Painel de cofre**: 4 tambores de dígitos (mira + girar), visor de vidro e uma alavanca que confirma. | novo, ~120 linhas |
| Pausa | **Caderninho na boca**: livro world-space segurado, páginas = continuar / sair. Em multi **não** pausa o mundo. | `DialogueBubble` |
| Placar | **Lousa na parede**: nome, kills PVP, mortes, dano no chefe. | `DialogueFont` |
| Kill feed | Grito/legenda 3D no corpo da vítima (≈2 s) + entalhe na lousa. | novo |
| Erros (sala cheia, versão, host saiu) | Rádio chiando + plaquinha vermelha no objeto que tentou entrar; no esconderijo, estática e luz vermelha. | novo |
| Vida / vida baixa | Já é world-space (flash/tint/vinheta); só garantir que cada um vê a própria. | `DamageFlash`, `CameraEffects` |
| Enigma resolvido | O próprio objeto acende/abre; nada de aviso de tela. | `PuzzleFlagEmitter` |

### 3.3 Impacto de rede da interface diegética

| Elemento | Quem vê | Autoridade |
|---|---|---|
| Prompt de foco | só o dono (raycast local) | local |
| Plaquinhas do mural, painel de IP | só o cliente, no esconderijo | local |
| Lousa de placar | todos | servidor escreve (NetworkVariable/RPC) |
| Legenda de kill | todos | servidor emite, cliente desenha |
| Estado de porta/alavanca | todos | servidor |

## 4. Decisões de arquitetura (propostas — aguardam aprovação)

1. **Singleplayer = host local.** `StartHost()` com `UnityTransport` em `127.0.0.1`, uma conexão (via aprovação: a 2.14 não expõe `MaxConnections`), sem discovery. Um único código de gameplay.
2. **Stack:** Netcode for GameObjects **2.x** (`com.unity.netcode.gameobjects`; a lista de pacotes da 6000.6 oferece a 2.14) + Unity Transport + **Multiplayer Play Mode** para testar. **Não** adotar a linha 3.x agora: desde a 3.0 o pacote traz *Netcode for Entities* como dependência dura (Entities/Burst/Collections), encarecendo build e migração sem benefício aqui.
3. **Autoridade:** movimento e olhar do dono (`NetworkTransform` com autoridade do dono); servidor decide dano, vida, morte, respawn, enigmas, IA e fim de partida.
4. **Cenas:** `SampleScene` continua sendo a cena de partida; criar `Assets/Scenes/MainMenu.unity` + `NetworkBootstrap` persistente. Não fatiar a cozinha agora (39,8 MB de conteúdo): as duas cenas entram em Build Settings e a partida é carregada por `NetworkSceneManager`.
5. **Um resolvedor de jogador local** (`LocalPlayer`) substitui `FindAnyObjectByType<PlayerLook>` / `Camera.main` nos sistemas locais (diálogo, fade, foco, interface diegética).
6. **`PuzzleProgress`** vira fachada espelhada de `NetworkPuzzleState` (servidor); portas continuam perguntando à fachada, compatível com [[architecture/Decisions/ADR-0004-contratos-evolucao-compativel]].
7. **Teto de jogadores:** 10 no `NetworkManager` (decisão original), mas o primeiro teste LAN é com 2 e o playtest com 4 — o mapa (dutos de 5 de largura, salas de 5,25) é o gargalo, não a rede.

## 5. Fases

### Fase 1 — Esconderijo diegético (offline) ✅

> **Estado:** concluída em 2026-11-28. Cena gerada por `Assets/Scripts/Menu/Editor/HideoutSceneBuilder.cs` (menu **ProjetoAction/Fase 1/Construir Esconderijo**) em `Assets/Scenes/MainMenu.unity`, com os três objetos diegéticos e o singleplayer carregando a `SampleScene`. Registro do teste: [[notes/Playtest-Log]] (2026-11-28). Rádio e painel ficam inertes de propósito até a Fase 3.

- Criar `Assets/Scenes/MainMenu.unity` e `Assets/Scripts/Menu/` (≤300 linhas por arquivo):
  - `DiegeticLabel.cs` — superficie de texto world-space (plaquinha, visor, prompt).
  - `DiegeticInteractable.cs` — objeto que responde a `[E]`, com rótulo e eventos.
  - `DiegeticInteractor.cs` — mira única do jogador: um raycast por frame, um foco por vez.
  - `MenuRoom.cs` — dono do esconderijo: `BeginSinglePlayer()` carrega `SampleScene` com fade.
  - `MenuOfflineNotice.cs` — resposta no corpo de rádio e painel enquanto não há rede.
  - `Editor/HideoutProps.cs` + `Editor/HideoutSceneBuilder.cs` — geram a cena (menu **ProjetoAction/Fase 1/Construir Esconderijo**).
- Mural de salas, painel de IP e ligação do rádio ficam para a Fase 3 (a rede ainda não existe).
- **Pronto quando:** dá para iniciar o single pelo esconderijo, sem cursor e sem botão de tela, e a cena carrega como hoje.

### Fase 2 — Base de rede e singleplayer como host ✅ (single pronto; teste de 2 instâncias pendente)

> **Estado:** concluída em 2026-11-28 na parte de single: o jogador saiu da cena para `Assets/Prefabs/Player/RatoRede.prefab` e a partida roda como **host local** em `127.0.0.1:7777`, com câmera e input presos ao dono. O critério de **duas instâncias** ainda não rodou: `NetworkSession.Host/Client`, `NetworkSceneManager` e a escolha de sala no esconderijo são a Fase 3. Registro: [[notes/Playtest-Log]] (2026-11-28).

- Pacotes em `Packages/manifest.json`: `com.unity.netcode.gameobjects` **2.14.0** (traz `com.unity.transport` como dependência) e `com.unity.multiplayer.playmode` **3.0.0** — versões fixadas, conforme §6.5.
- `Assets/Scripts/Network/NetworkSession.cs` — intenção de modo (`Single`, `Host`, `Client`); entrar direto na cena de partida continua sendo single.
- `Assets/Scripts/Network/NetworkBootstrap.cs` — `StartHost` com `SetConnectionData("127.0.0.1", 7777, "127.0.0.1")`, `EnableSceneManagement = false` nesta fase e aprovação de conexão que recusa quem não é o host.
  - O `UnityTransport` da 2.14 **não expõe `MaxConnections`**; o "1 jogador" de §4.1 sai da aprovação (`ConnectedClientsIds.Count >= 1`), que o host não atravessa.
- `Assets/Scripts/Network/PlayerNetworkGate.cs` — `IsOwner` liga `PlayerLook`, `PlayerMoveInput`, `PlayerHand`, `CharacterMotor` e a `CinemachineCamera`; fora do dono o `Rigidbody` fica cinemático e o motor travado. Substitui `LocalPlayer`/`PlayerCameraRig` do plano: a câmera de gameplay **já mora dentro do jogador** (`player → CameraRoot → CinemachineCamera`), então um componente só resolve câmera + input.
- `Assets/Scripts/Network/NetworkSpawnPoint.cs` + objeto `Ninho` (pose do jogador que saiu da cena) — o host posiciona o jogador no spawn; o cliente da Fase 3 só obedece.
- `Assets/Prefabs/Player/RatoRede.prefab` (o plano previa `Rato.prefab`) — cópia do jogador da cena com `NetworkObject`, `NetworkTransform` (`AuthorityMode = Owner`, `Interpolate`), `PlayerNetworkGate`, mais `FallDamage` e `PlayerSkin`, que antes eram criados depois do carregamento e não existiriam num jogador que nasce pela rede. `PlayerHand.cameraTransform`/`holdPoint` apontam para a câmera e o `HoldPoint` do próprio rato.
- `Assets/Scripts/Network/Editor/PlayerNetworkBuilder.cs` — menu **ProjetoAction/Fase 2/Extrair jogador para prefab de rede**: backup da cena em `.backups/`, grava o prefab, refaz os vínculos de mão/câmera, apaga o jogador da cena e cria `REDE` (`NetworkManager` + `UnityTransport` + `NetworkBootstrap`) e `Ninho`. Rodar de novo exige o jogador de volta na cena.
- `PlayerDeathSequence` passou a esconder também o hold point do jogador: o item na mão agora pende do prefab, não mais do `HoldPoint` do `MainCamera`.
- Fora desta fase (Fase 3/5): `NetworkSceneManager`, escolha de sala no esconderijo, `LocalPlayer` para `DialogueDirector`/`RatSkinStation`, `NetworkPuzzleState`.
- **Pronto quando:** duas instâncias (Editor + build, ou MPPM) se veem, se movem, cada uma com sua câmera, sem input duplicado; single sem diferença perceptível. → **Parcial:** single verificado; duas instâncias dependem da Fase 3.

### Fase 3 — LAN: hospedar, descobrir, entrar ✅

> **Estado:** concluída. Implementada em 2026-11-29, fechada em 2026-11-30 com duas instâncias do Multiplayer Play Mode: host escuta a LAN, cliente entra pelo endereço da sala descoberta, os dois veem os dois jogadores e o movimento aparece nos dois sentidos (cliente andando 3 m e o host acompanhando; host andando e o cliente acompanhando). O "jogador do cliente parado" do primeiro teste era medição errada da sonda externa, que lia objetos de sessões antigas acumuladas no Play Mode — dentro do `NetworkObject` a autoridade sempre esteve certa (`CanCommitToTransform = True` no dono, `False` na cópia do servidor). Registro: [[notes/Playtest-Log]] (2026-11-29 e 2026-11-30).

- `Assets/Scripts/Network/NetworkSession.cs` — intenção de sessão (`Mode`, `Address`) com `PlaySingle()`, `PlayHost()` e `PlayClient(address)`; o reset estático roda em `SubsystemRegistration` para sobreviver ao domain reload.
- `Assets/Scripts/Network/NetworkBootstrap.cs` — `Host` abre `SetConnectionData("0.0.0.0", 7777, "0.0.0.0")` (escuta a LAN), `Client` usa o IP recebido, `Single` segue em `127.0.0.1`; `ConnectionApproval` ligada **nos dois lados** (sem isso o pedido do cliente sai sem payload e o host responde `possible NetworkConfig mismatch`), com sala de até 4 e recusa `"Sala cheia"`.
- `Assets/Scripts/Network/LanBeacon.cs` — anúncio UDP 1 Hz (`ProjetoAction/1|{sala}|{versão}|{porta}|{jogadores}|{máximo}`) para `IPAddress.Broadcast` e `127.0.0.1` na porta 47777; roda só no host e atualiza a contagem na aprovação.
- `Assets/Scripts/Menu/RoomDirectory.cs` — escuta a 47777 com `ReuseAddress`, guarda as salas vistas (expiração de 3,5 s) e expõe `Best` (a mais recente).
- `Assets/Scripts/Menu/RoomPanel.cs` — mostra `"{endereço} {jogadores}/{máximo}"` e entra na sala mais recente; sem sala fica travado em `Sem sala na rede`.
- `Assets/Scripts/Menu/MenuRoom.cs` — `BeginSinglePlayer()`, `BeginHost()`, `BeginClient(address)` e `Leave()`, todos com fade; o rádio hospeda, o painel do cofre entra.
- `Assets/Scripts/Menu/Editor/HideoutNetworkWiring.cs` — chamado por `HideoutSceneBuilder` para ligar rádio → `BeginHost`, painel → `RoomPanel`, e criar o `RoomDirectory` na raiz.
- Assento por jogador: `NetworkSpawnPoint.SeatPosition((int)OwnerClientId)` desloca 0,7 m no eixo lateral, em todas as cópias do jogador (o dono tem autoridade do transform e não herdaria a pose aplicada pelo servidor).
- `Assets/Scripts/Network/NetworkVersion.cs` — versão do protocolo, enviada no anúncio e no `NetworkConfig.ConnectionData`; o host recusa pedido de versão diferente (ou sem versão) com o motivo na aprovação.
- Entrada manual de IP: com o painel em foco, os dígitos, o ponto e o Backspace do teclado escrevem no visor; o `[E]` entra no endereço digitado. Sem cursor e sem campo de texto na tela (ADR-0006).
- `Assets/Scripts/Menu/MenuReturnNotice.cs` — quando o host cai (ou a sala não responde), o `NetworkBootstrap` desliga o `NetworkManager`, volta para `MainMenu` com fade e deixa o motivo escrito no rádio, tirado do `NetworkManager.DisconnectReason` quando o host recusou ("Sala cheia", "Versao diferente…"), caindo em `Caiu da sala: o host saiu` (se chegou a entrar) ou `Sem resposta em {ip}` só quando não há motivo.
- `Assets/Scripts/Network/LocalPlayer.cs` — resolvedor do jogador **deste processo**: primeiro o `PlayerObject` do cliente local, depois o corpo da cena carregada (host/single) e, por fim, a cópia com dono local. `DialogueDirector`, `NpcDialogue`, `DiegeticInteractor`, `DiegeticLabel`, `RatSkinStation`, `PlayerSkin`, `RatSkinLibrary`, `WorldSign`, `FeedbackPopups` e `PlayerDeathSequence` deixaram `Camera.main`/`FindAnyObjectByType<PlayerLook>()`, que acertavam "o primeiro" corpo da cena; o `PlayerNetworkGate` desliga câmera e `AudioListener` dos corpos remotos, então cada processo fica com uma câmera e um ouvinte só.
- A aprovação passou a aceitar a **própria** conexão do host: o pedido do host sai sem payload de versão e a recusa o deixava sem `PlayerObject` local (o NGO só avisa no console que não dá para recusar o host).
- **Pronto quando:** PC A hospeda, PC B vê a plaquinha e entra; IP manual funciona; sala cheia e versão diferente são recusadas. → **Cumprido em duas instâncias:** hospedar, descobrir, entrar, mover nos dois sentidos, IP digitado no painel, sala de versão diferente recusada e volta ao esconderijo com o motivo no rádio. IP manual testado pela mesma função que os dígitos usam (sem teclas reais).

### Fase 4 — Vida, dano e PVP

- `IDamageable` ganha caminho de rede sem quebrar o contrato atual (`ReceberDano(int)` continua).
- `Health` publica a vida em `NetworkVariable<int>` (leitura) e recebe pedido de dano por `ServerRpc`.
- `SwingWeapon`, `Bullet`, `ThrownItem`, `LavaKiller`, `FallDamage` passam a chamar o **servidor** (nada de dano no cliente).
- PVP sempre ligado; morte e respawn no servidor; `PlayerDeathSequence` como apresentação local; proteção de spawn (10 s contados do movimento, como hoje).
- **Pronto quando:** A mata B, B renasce, a vida fica idêntica nos dois; morte por queda/lava também é autoritativa.

### Fase 5 — Enigmas sincronizados

- `NetworkPuzzleState` (servidor) com as flags (`geladeira`, `fogao`, mais `gelo` quando existir; `vent_q1/q4/q3` quando a Ventilação entrar).
- `CuboGrabber`/`CuboPuzzleManager`/`IcePuzzle`/`FogaoEnigma`: encaixe e conclusão no servidor; cliente só pede ("encaixei X em Y").
- Late join recebe o estado atual ao spawn.
- `TransitionDoor`: teleporte autorizado pelo servidor e aplicado **por jogador**; `busy` deixa de ser global.
- **Pronto quando:** A resolve e B vê resolvido; quem entra depois vê o estado; porta com requisito recusa para todos igual.

### Fase 6 — Fim de partida (sem chefe)

- `MatchState` (servidor): `Exploring`, `Endgame`, `Finished`.
- Gatilho: o portão `chefao` (hoje sem par) vira a saída — porta de metal/luz que só abre com as flags exigidas; atravessar = `Finished`.
- Single: fim volta ao esconderijo. Multi: mesma porta, estado igual para todos.
- **Pronto quando:** partida completa (flags → portão → fim) funciona em single e em 2 jogadores.

### Fase 7 — Rede do chefe (bloqueada por design)

- Só começa quando existir chefe (script/prefab/arena).
- Itens já definidos: `NetworkObject` no chefe, IA no servidor, alvo mais próximo trocando a cada N s, vida em `NetworkVariable` escalada pelo número de jogadores no spawn, dano por jogador registrado para a lousa, ataques em área sem distinção de alvo.
- **Pronto quando:** 2 jogadores lutam, ele troca de alvo, a vida cai igual nos dois.

### Fase 8 — Placar, encerramento diegético e testes

- Lousa de placar (kills PVP, mortes, dano no chefe), legenda de kill no corpo, entalhes.
- Host saiu → clientes no esconderijo com o rádio explicando.
- Checklist de §7.

## 6. Riscos e decisões abertas

1. **Extrair o jogador para prefab** é a mudança mais arriscada (referências em `DialogueDirector`, `RatSkinLibrary`, `RatSkinStation`, `PlayerDeathSequence`, câmera). Fazer sozinha, com o single rodando, antes do primeiro RPC.
2. **Cena de 39,8 MB**: carregar por `NetworkSceneManager` é lento. Se passar de ~10 s, reavaliar separar menu/partida — decisão futura, não desta fase.
3. **Interface diegética custa cena**: cada tela exige objeto, prompt e legibilidade sob a câmera do rato (escala 0,2–0,3 m). Sem isso, "diegético" vira ilegível; reaproveitar `DialogueFont` e superfícies escuras.
4. **PVP sempre ligado** num jogo cooperativo de enigmas: é decisão do plano original; manter, registrando que griefing é intencional e que o fim depende das flags, não de todos vivos.
5. **Versão do NGO**: fixar a versão instalada no `manifest.json` (evita atualização silenciosa quebrando RPC).
6. **Ventilação** ([[notes/Ventilacao-Labirinto]]) é a maior dependência de conteúdo: as 16 alavancas e os 19–20 portais devem nascer já pensando em servidor.
7. **10 jogadores** é teto técnico; o mapa não foi desenhado para isso. Primeiro teste com 2, playtest com 4.

## 7. Checklist de teste

- [ ] Single completo (flags → portão → fim) sem regressão.
- [ ] Esconderijo diegético: nenhum cursor, nenhum Canvas em Screen Space no build.
- [ ] 2 jogadores: entrar, ver, mover; câmera e áudio corretos em cada um; sem input duplicado.
- [ ] A mata B; B renasce; vida igual nos dois.
- [ ] Enigma resolvido por A aparece para B; late join recebe o estado.
- [ ] Porta com requisito recusa e informa no mundo.
- [ ] Cliente sai no meio: host segue sem erro.
- [ ] Host sai: clientes voltam ao esconderijo com o motivo no rádio.
- [ ] Sala cheia e versão diferente recusadas.
- [ ] Lousa de placar escrita pelo servidor bate com os eventos.
- [ ] Nenhum `NullReference` e nenhum aviso de `NetworkObject` no console.

## 8. Fluxo

```mermaid
flowchart TD
    E[Esconderijo diegético] -->|estatueta| S[Host local 127.0.0.1]
    E -->|rádio: manivela| H[Host LAN 0.0.0.0 + discovery]
    E -->|mural: plaquinha / painel de IP| C[Cliente]
    S --> G[SampleScene carregada pelo NetworkSceneManager]
    H --> G
    C --> G
    G --> P[Flags de PuzzleProgress no servidor]
    P --> D[Portão chefao: saída]
    D --> F[Finished: lousa de placar e volta ao esconderijo]
```

## 9. Regras de execução

1. **Pausa obrigatória:** Fase 0 apresentada (§2) e decisões de §4 aprovadas antes da Fase 1.
2. **Uma fase por vez.** Ao fim de cada fase, rodar o critério de pronto, relatar e só então seguir.
3. **Nenhum arquivo de código com mais de 300 linhas** — dividir por responsabilidade (menu, bootstrap, descoberta, vida, enigmas, placar).
4. **Não quebrar o que funciona.** Alterações mínimas em scripts existentes; listar tudo o que mudou.
5. **Servidor decide, cliente pede.** Dano, enigma, porta e fim calculados no cliente são erro.
6. **Interface diegética sempre** ([[architecture/Decisions/ADR-0006-interface-diegetica]]): nenhuma tela, cursor ou HUD informando estado — nem "temporária".
7. **Comentários só para o "porquê"** (autoridade, ordem de spawn, workaround).
8. **Limite de 3 tentativas** no mesmo erro; na terceira, parar, mostrar o log e pedir orientação.
9. **Perguntar antes de assumir** mudança de arquitetura (outra stack, mover a cozinha de cena, mudar comportamento dos enigmas).

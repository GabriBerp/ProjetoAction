# ADR-0006: Interface diegética (nenhuma informação ancorada na tela)

- **Status:** Aceito
- **Data:** 2026-11-28
- **Substitui (parcialmente):** [[architecture/Decisions/ADR-0003-feedback-world-space]] — o "HUD 2D mínimo" deixa de valer; o resto do ADR continua válido.
- **Relacionado:** [[MOC]], [[notes/Singleplayer-Multiplayer-LAN]], [[notes/Feedback-GameFeel]], [[notes/Player]], [[notes/World-Scenes]], [[architecture/Contract-Map]]

## Contexto
O projeto caminha para singleplayer e multiplayer LAN, o que traz menus, escolha de modo, lista de salas, entrada de IP, pausa, placar e avisos de conexão. Até aqui a direção registrada ([[architecture/Decisions/ADR-0003-feedback-world-space]]) pedia "HUD 2D mínimo", o que ainda deixava espaço para painéis ancorados na tela. Ao mesmo tempo, o jogo já comunica praticamente tudo no mundo: `RatSkinStation` (plaquinha + anel + prompt de mira), `DialogueBubble`/`DialogueDirector` (texto 3D e câmera cinematográfica), `VentQuestionTip` (placa de porta trancada) e `DialogueFont` (texto 3D padrão). Adicionar menus de tela agora criaria duas linguagens visuais e quebraria a leitura em primeira pessoa — o jogador é um rato, com a câmera colada no corpo.

## Decisão
**Toda interface do projeto é diegética.** Nenhum elemento ancorado na tela informa estado ou pede ação:

- Proibido em build: Canvas em `Screen Space` informando jogo, HUD de vida, contador, minimapa, toast, kill feed em canto de tela, botão de tela, cursor do sistema, campo de texto em painel.
- Toda informação nasce de um objeto do mundo (placa, luz, som, corpo, item) ou do corpo do próprio rato (item na boca).
- Interação é **olhar + `E`**, o mesmo padrão de `RatSkinStation`/`NpcDialogue`, com prompt world-space no objeto e visível só para o jogador local.
- Escolha é objeto físico: alavanca, botão de painel, plaquinha pendurada, tambor de cofre.
- Números e listas (IP, placar, jogadores) aparecem em superfícies legíveis sob a câmera do jogo, com `TextMeshPro` world-space e a fonte de `DialogueFont`.
- **Exceções permitidas** (não são interface, são percepção): escurecimento total do `ScreenFader` (lido como "pálpebra"), efeitos de câmera/volume, áudio, e sobreposições de depuração **somente no Editor**, atrás de símbolo, nunca em build.

## Alternativas consideradas
- **HUD 2D completo (uGUI):** mais rápido de montar, mas quebra a imersão de rato, cria segunda linguagem visual e conflita com o feedback world-space já implementado.
- **Híbrido (menu 2D + jogo diegético):** rejeitado por experiência — o híbrido vira HUD no primeiro aperto de prazo, e o menu 2D define a expectativa errada do jogo inteiro.

## Consequências
### Positivas
- Uma linguagem visual só; menus ensinam a gramática do jogo (olhar, mirar, `E`).
- Reaproveita componentes existentes em vez de criar um sistema de UI paralelo.
- Escala bem para multiplayer: prompt e foco já são naturalmente "por jogador".

### Negativas / Riscos
- **Custo de cena maior:** cada tela exige objeto, colisão, prompt e posicionamento; nenhuma é "arrastar um botão".
- **Legibilidade:** na escala do rato (0,2–0,3 m de altura de texto), fonte pequena ou superfície clara some. Exige contraste em material escuro e teste de pé-direito/câmera.
- **Acessibilidade:** sem opção de escala de HUD; a compensação é áudio (sons distintos), cor/luz redundante e texto grande por padrão.
- **Tentação de exceção:** "só um painelzinho de erro" precisa ser recusado — a regra é o padrão.

## Impacto técnico
- **Reaproveitar:** `Assets/Scripts/Customization/RatSkinStation.cs` (foco + prompt), `Assets/Scripts/Dialogue/DialogueBubble.cs` e `DialogueFont.cs` (texto 3D), `Assets/Scripts/Ventilacao/VentQuestionTip.cs` (placa de estado), `Assets/Scripts/Feedback/DamageFlash.cs` (dano no corpo).
- **A construir:** `Assets/Scripts/Menu/` (`DiegeticInteractable`, `MenuRoom`, `RoomBoard`, `RoomPlaque`, `KeypadPanel`, `ConnectionRadio`) e a lousa de placar — plano em [[notes/Singleplayer-Multiplayer-LAN]].
- **Zona cinzenta documentada:** `ScreenFader` (`ScreenSpaceOverlay`, preto) permanece por ser bloqueio de imagem, não informação; qualquer texto ou ícone novo nele seria violação.
- **Regra para o multiplayer:** elementos diegéticos de estado compartilhado (lousa, portas, alavancas) têm o servidor como autoridade; prompts e murais de menu são locais.

## Plano de validação
- Checklist de [[notes/Singleplayer-Multiplayer-LAN]] §7: em build, nenhum Canvas `Screen Space` informando estado; cursor nunca visível; toda ação possível tem prompt no objeto; single e LAN completos sem interface de tela.
- Revisão de código: nenhum `Canvas` novo em `ScreenSpaceOverlay` fora do `ScreenFader`; nenhum `EventSystem`/`Button`/`InputField` de uGUI.

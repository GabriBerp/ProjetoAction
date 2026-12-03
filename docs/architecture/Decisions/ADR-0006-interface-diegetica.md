# ADR-0006: Interface diegética (nenhuma informação ancorada na tela)

- **Status:** Aceito
- **Data:** 2026-11-28 (revisado em 2026-12-02)
- **Substitui (parcialmente):** [[architecture/Decisions/ADR-0003-feedback-world-space]] — o "HUD 2D mínimo" deixa de valer; o resto do ADR continua válido.
- **Relacionado:** [[MOC]], [[notes/Feedback-GameFeel]], [[notes/Player]], [[notes/World-Scenes]], [[architecture/Contract-Map]]

## Contexto
O jogo comunica praticamente tudo no mundo: `RatSkinStation` (plaquinha + anel + prompt de mira), `DialogueBubble`/`DialogueDirector` (texto 3D e câmera cinematográfica), `VentQuestionTip` (placa de porta trancada) e `DialogueFont` (texto 3D padrão). A direção anterior ([[architecture/Decisions/ADR-0003-feedback-world-space]]) pedia "HUD 2D mínimo", o que ainda deixava espaço para painéis ancorados na tela. Adicionar menus de tela criaria duas linguagens visuais e quebraria a leitura em primeira pessoa — o jogador é um rato, com a câmera colada no corpo.

## Decisão
**Toda interface do projeto é diegética.** Nenhum elemento ancorado na tela informa estado ou pede ação:

- Proibido em build: Canvas em `Screen Space` informando jogo, HUD de vida, contador, minimapa, toast, kill feed em canto de tela, botão de tela, cursor do sistema durante a partida, campo de texto em painel.
- Toda informação nasce de um objeto do mundo (placa, luz, som, corpo, item) ou do corpo do próprio rato (item na boca).
- Interação **no jogo** é **olhar + `E`**, o mesmo padrão de `RatSkinStation`/`NpcDialogue`, com prompt world-space no objeto e visível só para o jogador local.
- Escolha é objeto físico: alavanca, botão de painel, plaquinha pendurada, tambor de cofre.
- Números e listas aparecem em superfícies legíveis sob a câmera do jogo, com `TextMeshPro` world-space e a fonte de `DialogueFont`.
- **Exceções permitidas** (não são interface, são percepção): escurecimento total do `ScreenFader` (lido como "pálpebra"), efeitos de câmera/volume, áudio, e sobreposições de depuração **somente no Editor**, atrás de símbolo, nunca em build.

### Revisão 2026-12-02 — menu do esconderijo
A tela de entrada é um cômodo do mundo (a toca do rato), vista por uma câmera fixa num canto que se desloca de leve quando o mouse chega perto da borda. Nesse único lugar o **mouse escolhe objetos**: passar por cima acende uma borda branca e clicar aciona. Continua valendo o essencial do ADR — sem HUD, sem `Canvas` em `Screen Space`, sem botão de tela, sem texto ancorado; o foco e a borda são do objeto, não da tela. O rato do meio leva ao canto das skins; o X de tábuas pendurado no canto alto fecha o jogo.

## Alternativas consideradas
- **HUD 2D completo (uGUI):** mais rápido de montar, mas quebra a imersão de rato, cria segunda linguagem visual e conflita com o feedback world-space já implementado.
- **Híbrido (menu 2D + jogo diegético):** rejeitado por experiência — o híbrido vira HUD no primeiro aperto de prazo, e o menu 2D define a expectativa errada do jogo inteiro.

## Consequências
### Positivas
- Uma linguagem visual só; menus ensinam a gramática do jogo (olhar, mirar, interagir).
- Reaproveita componentes existentes em vez de criar um sistema de UI paralelo.
- O esconderijo usa o próprio mundo como menu: cada opção é um objeto que o jogador reconhece depois na partida.

### Negativas / Riscos
- **Custo de cena maior:** cada tela exige objeto, colisão, prompt e posicionamento; nenhuma é "arrastar um botão".
- **Legibilidade:** na escala do rato (0,2–0,3 m de altura de texto), fonte pequena ou superfície clara some. Exige contraste em material escuro e teste de pé-direito/câmera.
- **Acessibilidade:** sem opção de escala de HUD; a compensação é áudio (sons distintos), cor/luz redundante e texto grande por padrão.
- **Tentação de exceção:** "só um painelzinho de erro" precisa ser recusado — a regra é o padrão.

## Impacto técnico
- **Reaproveitar:** `Assets/Scripts/Customization/RatSkinStation.cs` (foco + prompt), `Assets/Scripts/Dialogue/DialogueBubble.cs` e `DialogueFont.cs` (texto 3D), `Assets/Scripts/Ventilacao/VentQuestionTip.cs` (placa de estado), `Assets/Scripts/Feedback/DamageFlash.cs` (dano no corpo).
- **Construído:** `Assets/Scripts/Menu/` (`MenuButton`, `MenuPointer`, `MenuOutline`, `MenuCamera`, `RatStatue`, `HideoutMenu`) e a cena `Assets/Scenes/MainMenu.unity`, gerada por `Assets/Scripts/Menu/Editor/HideoutSceneBuilder.cs` (menu **ProjetoAction/Menu/Construir Esconderijo**).
- **Zona cinzenta documentada:** `ScreenFader` (`ScreenSpaceOverlay`, preto) permanece por ser bloqueio de imagem, não informação; qualquer texto ou ícone novo nele seria violação.

## Plano de validação
- Em build, nenhum Canvas `Screen Space` informando estado.
- Durante a partida o cursor nunca aparece; toda ação possível tem prompt no objeto.
- No esconderijo, o mouse acende a borda branca de um objeto por vez e o clique executa a ação daquele objeto.
- Singleplayer completo sem interface de tela.
- Revisão de código: nenhum `Canvas` novo em `ScreenSpaceOverlay` fora do `ScreenFader`; nenhum `EventSystem`/`Button`/`InputField` de uGUI.

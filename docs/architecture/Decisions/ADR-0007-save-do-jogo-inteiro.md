# ADR-0007: Save do jogo inteiro com estação diegética na mesa

- **Status:** Aceito
- **Data:** 2026-12-02
- **Relacionado:** [[architecture/Decisions/ADR-0006-interface-diegetica]], [[architecture/Decisions/ADR-0001-inventario-sacola-lifo]], [[TransitionDoor]], [[MOC]]

## Contexto
O jogo não tinha persistência. Morrer reiniciava apenas o jogador no ponto de spawn: inimigos mortos continuavam mortos, portas de enigma continuavam abertas, itens continuavam onde caíram. Não havia como voltar a um progresso anterior, nem como gravar o progresso manualmente.

## Decisão

**1. Um save é um retrato do jogo inteiro, não do jogador.**
`SaveSystem.Capture` percorre um índice de objetos rastreáveis da cena (caminho na hierarquia como id) e grava:

- jogador (posição, yaw, vida, item na boca, sacola LIFO na ordem base→topo);
- `Health` de inimigos, caixas e portas quebráveis (posição, rotação, ativo, vida, morto);
- `Pickable` (posição, rotação, ativo, suporte: solto, em `CuboGrabber` ou na mão de um inimigo);
- `DoorPuzzle` (aberta/fechada), `CuboPuzzleManager` e `IcePuzzle` (concluído/restante);
- objetos destruídos no caminho (caixas, cristais) e as portas-chave já registradas.

**2. Carregar = recarregar a cena + reaplicar o snapshot.**
`SaveLoader` (DontDestroyOnLoad) segura o `ScreenFader` no preto, recarrega a cena ativa e aplica o snapshot um frame depois. Recarregar é o que faz objetos **destruídos** voltarem e a IA reiniciar limpa; reaplicar sem recarregar deixaria buracos impossíveis de reconstruir.

**3. Auto-save na primeira passagem pelas portas-chave.**
`TransitionDoor` chama `SaveSystem.TryAutoSave` logo depois de colocar o jogador no `ArrivalPoint` do destino. Só ids **exatos** `geladeira`, `fogao`, `ventilacao` e `chefao` (normalizados sem acento) disparam — `ventilacao1`, `ventilacao3`… não. Cada porta salva uma vez por caminhada; carregar um save restaura o conjunto de portas já registradas.

**4. Morrer volta o último save.**
`PlayerDeathSequence` mantém a sequência de câmera/fade; no preto, se existe save, pede `SaveLoader.Load(0)`. Sem save, o respawn antigo continua valendo (o jogo não muda para quem nunca passou por uma porta-chave).

**5. A estação de registro é diegética; só a lista é de tela.**
`SaveStation` nasce sozinha sobre a mesa da cozinha (bounds do `Mesa`, tampo em y = 11,5): caderno, pena, tinteiro e vela com luz. Olhar + `E` grava o jogo e carimba "REGISTRADO" na página — 100% no mundo. O `[Tab]` abre o `SavePanel`, a **única** exceção ao ADR-0006: lista dos 5 últimos registros (automáticos e manuais), clique para voltar. Essa exceção é intencional e limitada a ver/escolher um save; gravar nunca acontece na tela.

**6. Cinco registros, os mais recentes.**
`Application.persistentDataPath/ProjetoAction/saves.json`, lista ordenada do mais novo para o mais antigo, cortada em 5 ao gravar (`manual` e `automático` competem pelas mesmas 5 posições).

## Alternativas consideradas
- **Só o jogador (posição/vida):** barato, mas não cumpre "o jogo inteiro" — inimigos e enigmas voltariam errados.
- **Reaplicar sem recarregar a cena:** evita o load, mas não ressuscita objetos destruídos nem reinicia a IA.
- **Menu 2D completo para salvar:** viola o ADR-0006 na parte que o design pediu diegética. A lista de saves é o único ponto onde o mouse aparece no jogo.
- **Save por objeto (`ISaveable` em cada script):** mais idiomático, mas exige tocar dezenas de componentes; o índice central cobre o que existe hoje sem mudar contratos.

## Consequências
### Positivas
- Morrer tem custo real e previsível: volta ao último caderno/porta, com mundo, itens e enigmas coerentes.
- A estação reusa a gramática existente (olhar + `E`, `DialogueFont`, prompt billboard).
- Save automático não depende de o jogador lembrar de salvar.

### Negativas / Riscos
- Ids por caminho de hierarquia: renomear/mover objetos na cena invalida saves antigos (aceitável enquanto o layout está em construção).
- Objetos instanciados em runtime (projéteis, efeitos) não entram no snapshot.
- A lista de 5 é a única UI de tela no jogo; qualquer texto novo nela precisa respeitar esse limite.
- `JsonUtility` não versiona esquema: mudanças de campo em `SaveSlotData` pedem migração ou descarte dos saves antigos.

## Plano de validação
- Compilação limpa (0 erros) e bootstrap em play mode: `EstacaoDeRegistro` criada em (0 / 11,51 / −6,80) sobre o tampo.
- Passar por `geladeira`, `fogao`, `ventilacao` e `chefao` na primeira vez grava 1 registro cada; `ventilacao1`/`ventilacao3` não gravam.
- Matar o jogador depois de um registro: cena recarrega, inimigos/itens/enigmas voltam ao retrato, jogador no `ArrivalPoint` salvo.
- `[Tab]` na mesa lista os 5 registros; clicar num antigo devolve o mundo àquele ponto.

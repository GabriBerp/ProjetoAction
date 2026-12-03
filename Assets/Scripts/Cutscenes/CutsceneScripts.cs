using UnityEngine;

// Os quatro roteiros do jogo. Cada cena é uma lista de passos: planos (Cinemachine),
// falas/narração, fades, elenco e deslocamentos do jogador.
//
// Offsets de câmera são em ALTURAS do foco: (0, 1.7, -3.6) = 1.7 corpos acima e 3.6
// corpos atrás de quem está em quadro. Assim o mesmo roteiro funciona com o rato
// (pequeno) e com o Donald Gatt (grande).
public static class CutsceneScripts
{
    // ---------- Helpers ----------

    private static Shot Cam(CutsceneActorKind focus, Vector3 offset, float duration,
        Vector3 drift = default, float fov = 52f, Vector3 look = default)
    {
        return new Shot { focus = focus, offset = offset, duration = duration, drift = drift, fov = fov, lookOffset = look };
    }

    private static Say N(string text) => new Say { speaker = CutsceneActorKind.Center, label = "", text = text, hold = 0.5f };

    private static Say S(CutsceneActorKind who, string label, string text, float hold = 0.8f) =>
        new Say { speaker = who, label = label, text = text, hold = hold };

    private static Fade Black(float seconds = 0.9f) => new Fade { toBlack = true, seconds = seconds };
    private static Fade Light(float seconds = 0.9f) => new Fade { toBlack = false, seconds = seconds };

    // ---------- Cutscene 1: A LIBERTAÇÃO (fim do puzzle da geladeira) ----------

    public static Cutscene Fridge()
    {
        var scene = new Cutscene("geladeira");

        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Rats });
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.0f, -4.4f), 9f, new Vector3(0f, 0.1f, 0.7f)));

        scene.steps.Add(N("Assim que a última camada de gelo se quebra, as engrenagens começam a girar novamente."));
        scene.steps.Add(N("Um barulho mecânico alto ecoa pelo ambiente, acompanhado de luzes que voltam a piscar."));

        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Bystanders });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau1, action = ActorAction.Flee });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau2, action = ActorAction.Flee });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau3, action = ActorAction.Flee });

        scene.steps.Add(N("Alguns Miautriotas, assustados com o funcionamento repentino das máquinas, começam a fugir desesperadamente pelas passagens."));
        scene.steps.Add(N("Enquanto isso, os ratos normais que estavam escondidos começam a sair de seus esconderijos."));

        scene.steps.Add(Cam(CutsceneActorKind.Rat1, new Vector3(0.8f, 1.5f, -2.4f), 7f, new Vector3(0.3f, 0f, -0.2f)));
        scene.steps.Add(N("No centro do ambiente, vários ratinhos formam um círculo ao redor do jogador, pulando e comemorando alegremente."));

        scene.steps.Add(new Act { who = CutsceneActorKind.Rat1, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat2, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat3, action = ActorAction.Hop });

        scene.steps.Add(S(CutsceneActorKind.Rat1, "RATO 1", "FUNCIONOU! FUNCIONOU!!"));
        scene.steps.Add(S(CutsceneActorKind.Rat2, "RATO 2", "FINALMENTE! EU NÃO AGUENTAVA MAIS AQUELE FRIO EXTREMO!"));
        scene.steps.Add(S(CutsceneActorKind.Rat3, "RATO 3", "VIVA! AS ENGRENAGENS VOLTARAM!"));

        scene.steps.Add(N("Os ratinhos continuam comemorando por alguns segundos, até que um deles toma a frente, aproximando-se do jogador. Ele parece particularmente animado."));

        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Leader });
        scene.steps.Add(Cam(CutsceneActorKind.Leader, new Vector3(0f, 1.5f, -2.5f), 9f, new Vector3(0.25f, 0f, -0.35f)));
        scene.steps.Add(new Act { who = CutsceneActorKind.Leader, action = ActorAction.FacePlayer });

        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Ei! Você aí!"));
        scene.steps.Add(new Wait { seconds = 0.7f });
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Em nome de todo mundo daqui, muito obrigado! Você não faz ideia do quanto a gente tava precisando disso!"));

        scene.steps.Add(N("O rato olha rapidamente para as engrenagens, depois volta sua atenção ao jogador."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Mas olha... já que você resolveu essa bagunça toda, será que não poderia dar uma mãozinha com outro probleminha?"));

        scene.steps.Add(N("Ele aponta para a passagem que leva em direção a saída."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Acontece que uns Miautriotas foram mexer nos núcleos do fogão... e, bem... trocaram tudo de lugar!"));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Agora aquilo tá funcionando completamente maluco! Ta tão quente que ta com Lava dentro dele, acredita? LAVA!"));

        scene.steps.Add(N("Ele suspira."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Se continuar daquele jeito, daqui a pouco a gente vai ter uma cozinha inteira explodindo!"));

        scene.steps.Add(N("Ele volta a olhar para o jogador, com uma expressão esperançosa."));
        scene.steps.Add(Cam(CutsceneActorKind.Player, new Vector3(0.7f, 1.3f, -2.6f), 5f, new Vector3(0.2f, 0f, -0.2f)));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "E então? Acha que consegue ajudar a gente mais uma vez?"));

        // CENA 02 — DESPEDIDA
        scene.steps.Add(N("O jogador permanece diante do rato enquanto os demais continuam comemorando ao fundo."));
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.2f, -4.0f), 5f, new Vector3(0f, 0.8f, -3.0f), 56f));
        scene.steps.Add(N("A câmera começa a se afastar lentamente."));

        scene.steps.Add(Black(1.1f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(new Move { target = MoveTarget.FridgeExit });
        scene.steps.Add(new FirstPerson());
        scene.steps.Add(new Wait { seconds = 0.25f });
        scene.steps.Add(Light(0.9f));
        scene.steps.Add(N("O jogador agora está do lado de fora da geladeira, próximo à passagem que leva ao próximo ambiente."));

        return scene;
    }

    // ---------- Cutscene 2: O ÚLTIMO FUGITIVO (fim do puzzle do fogão) ----------

    public static Cutscene Stove()
    {
        var scene = new Cutscene("fogao");

        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Bystanders });
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.0f, -4.4f), 9f, new Vector3(0f, 0.1f, 0.6f)));

        scene.steps.Add(N("Assim que o último núcleo é colocado em seu devido lugar, o fogão começa a funcionar normalmente."));
        scene.steps.Add(N("As chamas se estabilizam, as engrenagens voltam a girar e o ambiente finalmente deixa de parecer uma catástrofe culinária."));
        scene.steps.Add(N("Alguns Miautriotas começam a fugir desesperadamente pelas passagens."));

        scene.steps.Add(new Act { who = CutsceneActorKind.Miau1, action = ActorAction.Flee });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau2, action = ActorAction.Flee });
        scene.steps.Add(new Prop { kind = PropKind.DropPaper });
        scene.steps.Add(N("Durante a fuga, um deles acaba deixando cair um pequeno pedaço de papel, sem perceber."));

        scene.steps.Add(Cam(CutsceneActorKind.Player, new Vector3(1.0f, 1.5f, -2.6f), 7f, new Vector3(0.4f, 0f, -0.2f)));
        scene.steps.Add(N("O jogador se aproxima e pega o papel."));
        scene.steps.Add(new Prop { kind = PropKind.PickupPaper });
        scene.steps.Add(N("A câmera permanece posicionada de maneira que não seja possível visualizar o conteúdo do documento."));
        scene.steps.Add(N("O jogador fica alguns segundos analisando o que está escrito. Sua postura muda levemente, como se tivesse encontrado algo importante."));
        scene.steps.Add(new Wait { seconds = 1.4f });

        scene.steps.Add(new Prop { kind = PropKind.ThrowPaper });
        scene.steps.Add(N("Após terminar de ler, ele amassa o papel e o joga diretamente na lava próxima."));
        scene.steps.Add(N("Sem dizer uma palavra, o jogador se vira e sai correndo do ambiente do fogão."));

        // CENA 02 — UMA NOVA DESCOBERTA
        scene.steps.Add(Black(1.1f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(new Move { target = MoveTarget.Table });
        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.RatsAndLeader });
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 1.9f, -3.8f), 10f, new Vector3(0f, 0.15f, 0.3f)));
        scene.steps.Add(Light(0.9f));

        scene.steps.Add(N("LOCAL: MESA — REUNIÃO COM OS RATOS"));
        scene.steps.Add(N("O jogador aparece sobre a mesa, reunido com alguns ratos que acompanharam os acontecimentos anteriores. O grupo parece estar conversando sobre a recente confusão no fogão."));
        scene.steps.Add(N("O jogador toma a palavra."));

        scene.steps.Add(S(CutsceneActorKind.Player, "VOCÊ", "Então... tem uma coisa que eu percebi."));
        scene.steps.Add(N("Os ratos interrompem a conversa e olham para ele."));
        scene.steps.Add(S(CutsceneActorKind.Player, "VOCÊ", "Esses Miautriotas parecem estar escondendo alguma coisa dentro das ventilações. Não sei exatamente o quê, mas aquele papel que um deles deixou cair me fez pensar que tem algo acontecendo por lá."));

        scene.steps.Add(Cam(CutsceneActorKind.Rat1, new Vector3(0.9f, 1.5f, -2.5f), 8f, new Vector3(0.2f, 0f, -0.2f)));
        scene.steps.Add(N("Um dos ratos se aproxima, demonstrando preocupação."));
        scene.steps.Add(S(CutsceneActorKind.Rat1, "RATO 1", "Nas ventilações?! Você não tá falando sério, né?"));
        scene.steps.Add(S(CutsceneActorKind.Rat2, "RATO 2", "Aquilo é um labirinto! Tem passagem pra todo lado, bifurcação, buraco... É muito fácil acabar se perdendo lá dentro!"));
        scene.steps.Add(S(CutsceneActorKind.Rat3, "RATO 3", "Já teve rato que entrou pra procurar uma saída e nunca mais encontrou o caminho de volta!"));
        scene.steps.Add(N("O grupo começa a murmurar, demonstrando preocupação com a ideia."));

        scene.steps.Add(Cam(CutsceneActorKind.Player, new Vector3(-0.7f, 1.4f, -2.5f), 10f, new Vector3(-0.2f, 0f, -0.2f)));
        scene.steps.Add(S(CutsceneActorKind.Player, "VOCÊ", "Eu entendo, mas não podemos simplesmente continuar consertando tudo que eles destroem."));
        scene.steps.Add(N("O jogador olha na direção de uma das entradas de ventilação."));
        scene.steps.Add(S(CutsceneActorKind.Player, "VOCÊ", "Eles estão espalhando caos por todo lugar. Se tem alguma coisa escondida lá dentro, eu vou descobrir o que é."));
        scene.steps.Add(new Wait { seconds = 0.6f });
        scene.steps.Add(S(CutsceneActorKind.Player, "VOCÊ", "E dessa vez, vou colocar um fim nisso."));

        scene.steps.Add(N("Os ratos trocam olhares por alguns instantes. Então, um deles começa a bater palmas."));
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat1, action = ActorAction.Hop });
        scene.steps.Add(S(CutsceneActorKind.Rat1, "RATO 1", "É ISSO AÍ!"));
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat2, action = ActorAction.Hop });
        scene.steps.Add(S(CutsceneActorKind.Rat2, "RATO 2", "VAMOS ACABAR COM ESSES MIÁUTRIOTAS!"));
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat3, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Leader, action = ActorAction.Hop });
        scene.steps.Add(N("O grupo inteiro começa a comemorar, pulando e gritando em apoio ao jogador."));

        // CENA 03 — O CAMINHO PARA AS VENTILAÇÕES
        scene.steps.Add(Black(1.0f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 1.9f, -3.8f), 6f, new Vector3(0f, 0.2f, -0.5f)));
        scene.steps.Add(new Wait { seconds = 0.2f });
        scene.steps.Add(Light(0.9f));

        scene.steps.Add(N("A câmera retorna à mesma posição na mesa. Entretanto, agora não há mais nenhum rato por perto. O ambiente está silencioso e aparentemente todos voltaram às suas atividades."));
        scene.steps.Add(N("O jogador permanece sozinho sobre a mesa, com a entrada das ventilações visível ao fundo."));

        return scene;
    }

    // ---------- Cutscene 3: O ESCONDERIJO (entrada na sala do boss) ----------

    public static Cutscene BossRoom()
    {
        var scene = new Cutscene("chefe");

        scene.steps.Add(new BossAct { action = BossAction.Lock });
        scene.steps.Add(new StageAt { who = CutsceneActorKind.Gatt });
        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Bystanders });
        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(0f, 1.9f, -3.8f), 8f, new Vector3(0f, 0.1f, 0.6f)));

        scene.steps.Add(N("O jogador atravessa a última passagem das ventilações e chega a uma enorme sala escondida."));
        scene.steps.Add(N("O ambiente parece ter sido improvisado como um esconderijo: há restos de comida, pequenos colchões, suprimentos e alguns Miautriotas espalhados pelo local."));
        scene.steps.Add(N("No centro da sala, de costas para a entrada, está uma figura que parece estar recebendo a atenção dos demais."));
        scene.steps.Add(N("Assim que o jogador entra, todos os Miautriotas presentes percebem sua presença."));

        scene.steps.Add(Cam(CutsceneActorKind.Miau1, new Vector3(0.8f, 1.5f, -2.6f), 6f, new Vector3(0.2f, 0f, -0.2f)));
        scene.steps.Add(S(CutsceneActorKind.Miau1, "MIAUTRIOTA 1", "AAAAH! UM INTRUSO!"));
        scene.steps.Add(S(CutsceneActorKind.Miau2, "MIAUTRIOTA 2", "COMO ELE CONSEGUIU CHEGAR AQUI?!"));
        scene.steps.Add(S(CutsceneActorKind.Miau3, "MIAUTRIOTA 3", "PROTEJAM O LÍDER! UM DOS RATOS TRAIDORES DA PÁTRIA ENTROU!"));
        scene.steps.Add(N("Os Miautriotas começam a se agitar, alguns correndo para perto da figura central."));

        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(0f, 1.6f, -3.2f), 9f, new Vector3(0f, 0f, -0.4f)));
        scene.steps.Add(S(CutsceneActorKind.Miau1, "MIAUTRIOTA 1", "CAMARADA GATT! CAMARADA GATT! TEMOS UM PROBLEMA!"));

        scene.steps.Add(N("A figura, que até então estava tranquilamente de costas, dá um pulo assustado ao ouvir os gritos."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "MAS QUE PORCARIA É ESSA?!"));
        scene.steps.Add(new BossAct { action = BossAction.FacePlayer });
        scene.steps.Add(N("Ele se vira lentamente, revelando finalmente sua identidade: Donald Gatt, o antigo líder dos Miautriotas, desaparecido desde sua derrota nas eleições."));
        scene.steps.Add(N("Ele olha diretamente para o jogador, reconhecendo imediatamente que não se trata de um dos seus seguidores."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "VOCÊ?!"));
        scene.steps.Add(N("Ele dá alguns passos para trás."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Não... não, não, não! Você não deveria estar aqui!"));
        scene.steps.Add(N("Os Miautriotas se posicionam ao redor de seu líder, tentando protegê-lo."));

        // CENA 02 — SEM SAÍDA
        scene.steps.Add(N("Subitamente, um barulho mecânico pesado ecoa atrás do jogador."));
        scene.steps.Add(N("A passagem por onde ele entrou começa a se fechar. Uma grande estrutura metálica desce, bloqueando completamente a saída."));

        scene.steps.Add(Cam(CutsceneActorKind.Player, new Vector3(0.9f, 1.4f, 2.4f), 6f, new Vector3(0.2f, 0f, -0.3f)));
        scene.steps.Add(N("O jogador olha brevemente para trás. A passagem está completamente bloqueada."));

        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(0f, 1.5f, -2.8f), 7f, new Vector3(0f, 0.05f, -0.5f)));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "HAHAHAHAHAHA!"));
        scene.steps.Add(N("Donald começa a rir, primeiro de maneira nervosa, depois com uma expressão cada vez mais convencida."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Olha só que maravilha! Parece que você acabou de ficar preso aqui comigo!"));
        scene.steps.Add(N("Ele caminha alguns passos em direção ao jogador, recuperando sua postura arrogante."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Não existe outra saída. Ninguém entra aqui sem a minha autorização, e ninguém sai daqui sem a minha permissão!"));
        scene.steps.Add(N("Ele abre os braços, observando o ambiente ao redor."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Passei tanto tempo escondido neste lugar... protegido, alimentado e cuidado pelos meus verdadeiros apoiadores..."));
        scene.steps.Add(N("Sua expressão muda levemente, ficando mais séria."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "E agora você aparece para acabar com tudo isso?"));
        scene.steps.Add(N("Ele começa a rir novamente."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Pois muito bem! Se é aqui que tudo termina, então que termine aqui!"));
        scene.steps.Add(N("Donald abre um sorriso exagerado."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Se eu não posso sair daqui... ENTÃO VOCÊ TAMBÉM NÃO VAI!"));

        // CENA 03 — O CONFRONTO
        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(0.9f, 1.8f, -3.4f), 8f, new Vector3(0f, 0.2f, -0.6f), 56f));
        scene.steps.Add(N("A câmera começa a se afastar lentamente de Donald, enquadrando o jogador e o antigo líder dos Miautriotas frente a frente."));
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau1, action = ActorAction.StepAside });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau2, action = ActorAction.StepAside });
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau3, action = ActorAction.StepAside });
        scene.steps.Add(N("Os Miautriotas recuam, abrindo espaço no centro da sala."));
        scene.steps.Add(N("Donald permanece encarando o jogador, ainda com aquele sorriso arrogante."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Vamos ver se você é tão corajoso quanto parece, seu rato traidor!"));

        // TRANSIÇÃO
        scene.steps.Add(new FirstPerson());
        scene.steps.Add(Black(1.0f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(new BossAct { action = BossAction.FacePlayer });
        scene.steps.Add(Light(0.9f));
        scene.steps.Add(N("Donald Gatt está agora em posição de combate. Os Miautriotas se afastam para as laterais da arena. A passagem permanece bloqueada."));
        scene.steps.Add(new Title { title = "DONALD GATT", subtitle = "O LÍDER DOS MIAUTRIOTAS", seconds = 4.5f });
        scene.steps.Add(new BossAct { action = BossAction.Unlock });

        return scene;
    }

    // ---------- Cutscene 4: O FIM DE UM LÍDER (boss derrotado) ----------

    public static Cutscene BossDefeat()
    {
        var scene = new Cutscene("chefeDerrotado");

        scene.steps.Add(new BossAct { action = BossAction.Lock });
        scene.steps.Add(new StageAt { who = CutsceneActorKind.Gatt });
        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.Bystanders });
        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(0f, 1.5f, -3.0f), 10f, new Vector3(0f, 0.1f, -0.4f)));

        scene.steps.Add(N("Após receber o último golpe, Donald Gatt cambaleia para trás. Sua postura arrogante finalmente desaparece."));
        scene.steps.Add(N("Ele tenta se manter de pé, mas acaba caindo de joelhos no centro da arena."));
        scene.steps.Add(N("Os Miautriotas que antes gritavam palavras de apoio ficam em completo silêncio."));

        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Não... Não, não, NÃO!"));
        scene.steps.Add(N("Ele olha para as próprias mãos, incrédulo."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Isso... isso não pode estar acontecendo..."));
        scene.steps.Add(N("Ele ergue a cabeça e encara o jogador."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Eu sou Donald Gatt! EU SOU O LEGÍTIMO LÍDER DESTE LUGAR!"));
        scene.steps.Add(N("Sua voz ecoa pela sala, mas ninguém responde."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Vocês não entendem?! Eu fiz tudo isso pelo povo! EU FIZ ISSO PELO MEU POVO!"));

        scene.steps.Add(Cam(CutsceneActorKind.Miau1, new Vector3(0.8f, 1.5f, -2.6f), 6f, new Vector3(0.2f, 0f, -0.2f)));
        scene.steps.Add(N("Um dos Miautriotas, que estava próximo dele, dá um pequeno passo para trás."));
        scene.steps.Add(S(CutsceneActorKind.Miau1, "MIAUTRIOTA 1", "Senhor Gatt... acabou."));

        scene.steps.Add(Cam(CutsceneActorKind.Gatt, new Vector3(-0.6f, 1.4f, -2.6f), 8f, new Vector3(-0.2f, 0f, -0.3f)));
        scene.steps.Add(N("Donald olha lentamente para o seguidor."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Cale a boca..."));
        scene.steps.Add(N("Ele volta sua atenção ao jogador."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "Você... seu rato miserável..."));
        scene.steps.Add(N("Donald solta uma última risada, agora muito mais fraca."));
        scene.steps.Add(S(CutsceneActorKind.Gatt, "DONALD GATT", "HAHA... HAHAHA..."));
        scene.steps.Add(N("Ele finalmente desaba no chão, derrotado."));

        // CENA 02 — A LIBERTAÇÃO
        scene.steps.Add(N("Um silêncio toma conta da sala."));
        scene.steps.Add(N("Os Miautriotas olham uns para os outros, sem saber exatamente o que fazer. Alguns começam a abandonar o esconderijo, enquanto outros simplesmente ficam parados."));
        scene.steps.Add(N("Um deles se aproxima de Donald, olha para seu antigo líder caído e depois encara o jogador."));
        scene.steps.Add(S(CutsceneActorKind.Miau2, "MIAUTRIOTA 2", "Então... acabou mesmo?"));
        scene.steps.Add(N("O jogador permanece em silêncio."));
        scene.steps.Add(N("O Miautriota olha para os demais."));
        scene.steps.Add(S(CutsceneActorKind.Miau2, "MIAUTRIOTA 2", "Ele não vai mais mandar na gente?"));
        scene.steps.Add(N("Alguns segundos se passam."));
        scene.steps.Add(N("Um dos Miautriotas começa a comemorar timidamente."));
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau3, action = ActorAction.Hop });
        scene.steps.Add(S(CutsceneActorKind.Miau3, "MIAUTRIOTA 3", "ESTAMOS LIVRES!"));
        scene.steps.Add(new Act { who = CutsceneActorKind.Miau1, action = ActorAction.Hop });
        scene.steps.Add(S(CutsceneActorKind.Miau1, "MIAUTRIOTA 1", "ACABOU! ACABOU!"));
        scene.steps.Add(N("Em poucos instantes, toda a sala começa a comemorar. Alguns Miautriotas jogam os objetos que carregavam para o alto, enquanto outros começam a sair pelas passagens."));

        // CENA 03 — O HERÓI DA COZINHA
        scene.steps.Add(Black(1.2f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(new Move { target = MoveTarget.Table });
        scene.steps.Add(new CastSpawn { kind = CastSpawnKind.RatsAndLeader });
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.0f, -4.0f), 12f, new Vector3(0f, 0.1f, 0.4f)));
        scene.steps.Add(Light(1.0f));

        scene.steps.Add(N("LOCAL: MESA — COZINHA"));
        scene.steps.Add(N("O jogador aparece novamente sobre a mesa, no mesmo local onde havia se reunido com os ratos anteriormente."));
        scene.steps.Add(N("Dessa vez, porém, o ambiente está completamente diferente."));
        scene.steps.Add(N("Vários ratos estão reunidos, comemorando a derrota de Donald Gatt. Alguns estão carregando pequenos pedaços de comida, outros improvisaram uma espécie de festa."));
        scene.steps.Add(N("Quando percebem a chegada do jogador, todos começam a gritar e comemorar ainda mais."));

        scene.steps.Add(new Act { who = CutsceneActorKind.Rat1, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat2, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Rat3, action = ActorAction.Hop });
        scene.steps.Add(new Act { who = CutsceneActorKind.Leader, action = ActorAction.Hop });

        scene.steps.Add(S(CutsceneActorKind.Rat1, "RATO 1", "ELE VOLTOU!"));
        scene.steps.Add(S(CutsceneActorKind.Rat2, "RATO 2", "É ELE! É ELE!"));
        scene.steps.Add(S(CutsceneActorKind.Rat3, "RATO 3", "ELE CONSEGUIU! O DONALD GATT FOI DERROTADO!"));

        scene.steps.Add(Cam(CutsceneActorKind.Leader, new Vector3(0f, 1.6f, -2.6f), 10f, new Vector3(0.25f, 0f, -0.4f)));
        scene.steps.Add(N("O rato líder que havia agradecido pela primeira vez ao jogador se aproxima."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "HAHAHAHA! Eu sabia que você conseguiria!"));
        scene.steps.Add(N("Ele olha ao redor, observando os outros ratos comemorando."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Olha só pra isso! A geladeira voltou ao normal, o fogão tá funcionando e aqueles malucos não vão mais ficar infernizando a nossa vida!"));
        scene.steps.Add(N("Ele volta a olhar para o jogador."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Você não tem ideia do quanto ajudou a gente. Sério mesmo... obrigado."));
        scene.steps.Add(N("Os outros ratos começam a se aproximar, formando um círculo ao redor do jogador."));
        scene.steps.Add(S(CutsceneActorKind.Leader, "RATO LÍDER", "Hoje é dia de comemorar! E você, meu caro, é o convidado de honra!"));
        scene.steps.Add(N("Os ratos começam a pular e festejar."));

        // CENA 04 — O FIM (OU QUASE ISSO)
        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.4f, -4.2f), 10f, new Vector3(0f, 3.4f, -2.0f), 58f));
        scene.steps.Add(N("A câmera começa a subir lentamente, mostrando toda a mesa tomada pela comemoração."));
        scene.steps.Add(N("A música cresce, acompanhada pelos gritos e festejos dos ratos."));
        scene.steps.Add(N("Por alguns segundos, tudo parece estar finalmente em paz."));

        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(1.1f, 1.7f, 2.6f), 8f, new Vector3(0.1f, 0.3f, 0.4f), 46f));
        scene.steps.Add(N("Então, a câmera para brevemente em uma pequena entrada de ventilação ao fundo."));
        scene.steps.Add(N("Um barulho quase imperceptível pode ser ouvido vindo de dentro dela."));
        scene.steps.Add(new Prop { kind = PropKind.DropObject });
        scene.steps.Add(N("Um pequeno objeto cai da abertura."));
        scene.steps.Add(N("Um dos ratos olha na direção do barulho, mas logo volta a comemorar."));

        scene.steps.Add(Cam(CutsceneActorKind.Center, new Vector3(0f, 2.4f, -4.4f), 7f, new Vector3(0f, 0.4f, -0.6f)));
        scene.steps.Add(N("A câmera retorna ao plano geral da festa."));

        scene.steps.Add(Black(1.2f));
        scene.steps.Add(new CastClear());
        scene.steps.Add(new Card { text = "FIM!", seconds = 3.5f });
        scene.steps.Add(new Credits());

        return scene;
    }
}

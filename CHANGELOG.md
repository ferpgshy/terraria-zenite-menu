# O que mudou

## 2.9.18: mapa de volta em monitores 1080p

- **Mapa de volta em monitores 1080p:** desde a 2.9.13 o minimapa e o mapa do **M** sumiam para quem joga em monitor de até 1920×1200, ou com o Suporte 4K desligado. Nesses casos o Terraria roda no modo **Reach** do XNA, que só aceita imagens até 2048 px, e o Zênite pedia imagens de mapa de 2400. Agora a decisão é na tela inicial, pelo modo em que o jogo realmente está: no Reach ficam os 2000 do jogo. Em monitores maiores, com o Suporte 4K ligado, o mapa do Colossal continua inteiro.

## 2.9.17: o mapa diz por que desligou

- **Mapa:** quando o próprio jogo desliga o mapa (ele faz isso sem avisar quando não consegue criar as imagens do mapa ou da tela, e nesse caso ainda muda a iluminação para Branco), o Zênite agora avisa no chat e anota o motivo no `ZeniteMenu.log`: a placa de vídeo, a resolução, a memória e o erro exato. E ao abrir o jogo ele continua religando o mapa.

## 2.9.16: mapa religado

- **Mapa religado:** quando o jogo não consegue criar uma imagem do mapa, ele desliga o mapa e grava isso nas configurações (`MapEnabled` no `config.json`). Foi o que a 2.9.13 causou em placas de vídeo mais simples, e o mapa continuava desligado mesmo depois de atualizar, e até no jogo sem o mod. Agora o Zênite religa o mapa uma vez ao abrir o jogo.

## 2.9.15: mapa online de volta

- **Mapa online:** ao entrar num servidor, o Zênite reservava de cara o espaço do maior mundo possível (o Colossal), uns 400 MB a mais num jogo que não passa de 4 GB. Em alguns PCs não sobrava memória para as imagens do mapa, e o jogo desligava o minimapa e o mapa do **M**. Agora ele espera o servidor dizer o tamanho do mundo e reserva só o necessário, e ainda devolve a memória que sobrou de um mundo grande jogado antes.

## 2.9.14: mapa de volta em toda placa de vídeo

- **Mapa de volta:** na 2.9.13, em placas de vídeo mais simples (que rodam o jogo no modo Reach do XNA), o minimapa e o mapa do **M** sumiam. As imagens do mapa de 2400 de largura passam do limite delas (2048), e o jogo desligava o mapa. Nessas placas o mapa volta aos 2000 do jogo; nelas o mapa do Colossal mostra até 10000 blocos.
- **Guia:** a dica de um item aparecia duas vezes (o cartão do Zênite e a do jogo por trás). Agora é só o cartão, como no catálogo.

## 2.9.13: mapa do Colossal inteiro e barra de construir

- **Mapa do Colossal inteiro:** o mapa de mundos com mais de 10000 blocos de largura voltava a ser cortado na direita quando outro mundo tinha sido aberto antes na mesma sessão. O tamanho das imagens do mapa agora é definido uma vez, quando o jogo abre, e vale para todos os mundos.
- **Construir fácil:** com o HUD Zênite, a barra da ferramenta fica acima da barra rápida e do nome do item, sem cobrir a barra nem as caixas de munição e moedas.

## 2.9.12: aviso de versão nova mais rápido

- **Atualização mais rápida:** com o jogo aberto, o Zênite confere se saiu versão nova a cada **2 minutos** (antes eram 30). Ele lê a página de versões do GitHub, que não tem o limite de consultas da API, então vários amigos na mesma internet não atrapalham uns aos outros.

## 2.9.11: mundos grandes sem travar

- **Mundos grandes:** abrir um mundo Colossal (ou Mega) podia fechar o jogo com um erro em `MapRenderer.checkMap`. O jogo às vezes desenha o mapa antes da primeira atualização do mundo, quando o Zênite ainda não tinha alargado as imagens do mapa.
- **Criar um mundo depois de um Colossal** travava em "Liberando recursos não utilizados 1%": o jogo tentava limpar os blocos do mundo anterior fora do espaço novo, que era menor.
- A lista de mundos agora sempre devolve o espaço do maior mundo dela antes de abrir um, mesmo logo depois de criar um mundo menor.

## 2.9.10: baús mais limpos

- **Pilha Rápida:** com o mouse em cima de um baú, ele ganha quatro cantinhos na cor da categoria, no lugar do retângulo inteiro. O retângulo dobrava com o destaque do próprio jogo e passava por cima dos baús do lado.

## 2.9.9: botões que respondem

- Os botões embaixo do **Jogar**, nas telas de personagem e de mundo, agora respondem ao mouse: acendem com a borda dourada, o ícone sobe e eles afundam ao clicar.
- **Favorito** e **Nuvem** mostram se estão ligados: ícone aceso e "Favorito" / "Na nuvem" quando ligados; ícone apagado e "Favoritar" / "No PC" quando não.
- O botão **Seed** mostra "Copiada!" depois do clique (a seed vai para a área de transferência, pronta para colar).
- Os **cartões** de personagem e de mundo ganharam selos "Favorito" e "Na nuvem", e a bandeira do mundo agora diz o que é: "Você já jogou aqui" ou "Novo".
- Os cartões se destacam com a borda roxa quando o mouse passa em cima.

## 2.9.8: Minúsculo sem travar

- O mundo **Minúsculo** agora tem **2200 × 600** blocos. Com 2000 × 500, algumas seeds faziam a criação dar erro ou travar em "Redefinindo objetos do jogo 100%", porque o jogo não tinha espaço para sortear o lugar da masmorra. O tamanho novo passou em todas as seeds testadas.
- Com a altura maior, o céu do Minúsculo também não deve mais ficar preto. Mundos Minúsculos criados antes continuam com o tamanho antigo.

## 2.9.7: minérios, tamanhos e mundos grandes online

- **Forja de Mundos: os dois minérios.** Cada par (Cobre ou Estanho, Ferro ou Chumbo, Prata ou Tungstênio, Ouro ou Platina) ganhou a opção **Os dois**, que já vem marcada: metade dos veios do mundo vira o outro minério do par.
- **Tamanhos novos de mundo:** **Minúsculo** (2000 × 500, o menor que o jogo consegue fazer) e **Colossal** (12000 × 4200, o maior que ele aguenta: o Terraria é um programa de 32 bits e não passa de 4 GB de memória, por mais RAM que o PC tenha).
- **Mundos grandes online:** Imenso, Mega e Colossal funcionam hospedando no Criar e Jogar, com todos do lobby usando o Zênite.
- O **mapa** de mundos com mais de 10000 blocos de largura agora aparece inteiro.
- Criar um mundo depois de jogar num mundo grande não trava mais no primeiro passo.
- **Guia → Minérios:** um livro novo com todos os minérios: onde ficam, a picareta que precisam (comparada com a sua), como aparecem, a barra que viram e quais o seu mundo tem.
- Na lista de mundos para **hospedar**, nas opções do host e na Oficina, os tamanhos do Zênite aparecem com o nome certo (Mundo Miúdo, Mundo Colossal…), e não mais como "Mundo Desconhecido".
- A **coroa** de mundo com o Senhor da Lua derrotado não aparece mais solta entre os cartões da lista de mundos.

## 2.9.6: roda, proteção e barra de construir

- A **roda do mouse** no baú, na lista da Criação e nas Configurações rola só a lista, sem trocar o item da barra.
- **Proteção da base:** uma etiqueta "Base protegida" por base, em cima do bloco protegido mais alto, em vez de uma em cada pedaço da área.
- **Construir fácil:** a barra ficou sólida (o nome do item e a barra de itens não aparecem mais por trás), e o botão das Missões sai de cima dela enquanto a ferramenta está aberta.

## 2.9.5: Favoritos no lugar

- O **Quebrar fácil** e a **Abertura rápida** voltaram para os seus grupos nos **Favoritos**, com o botão de tecla. Na 2.9.4 eles caíam num grupo "Outros".

## 2.9.4: Essencial e Absoluto

- As edições ganharam nomes novos: o **Light** agora é o **Zênite Essencial** (grátis) e o **Full** é o **Zênite Absoluto** (pago). Nada muda na instalação, e os ajustes de cada um continuam guardados.
- **Modo Essencial** no Absoluto: um botão no menu deixa só as funções do Essencial, com os limites do Absoluto, e desliga o resto (teclas e comandos de chat também) até você clicar em **Voltar ao Absoluto**, que liga tudo de novo como estava. O modo fica guardado de um jogo para o outro. Os dois últimos espaços de acessório e pular a espera para renascer continuam, porque são do programa do jogo.
- O **Essencial** só troca para o Absoluto pelo launcher.
- **Launcher** no visual 2.0: o roxo da noite das telas novas, com o dourado do Absoluto ou o verde do Essencial, e os nomes novos.

## 2.9.3: o resto no visual 2.0

- **Tela de compra do Full** nova: o preço grande, os 3 passos numerados, o código da máquina com Copiar, a chave com Ativar e o QR do PIX ao lado.
- **Construir fácil:** a barra, as formas e o tamanho da área no visual novo.
- **Etiquetas dos baús** da Pilha Rápida em selos redondos com a cor da categoria, e o nome numa pílula com o mouse em cima.
- **Controles, Conquistas, Bestiário e Emotes** com as cores das telas novas. As Conquistas no jogo ganham o progresso e os botões de categoria.
- **Proteção da base:** o contorno ganha um brilho na cor do time e um selo "Base protegida", e o aviso do Modo obra vira uma pílula.
- **Equipamento:** cada espaço vazio mostra a figura do que vai nele (capacete, acessório, tinta, pet, gancho…) e o nome com o mouse em cima, com títulos em cima das colunas.
- **Missões:** a janela ficou maior, sem cortar a recompensa.
- A **busca do menu Zênite** voltou a funcionar, com o cursor piscando enquanto você digita.
- **Forja de Mundos:** a tela de criar mundo é nova, com uma prévia viva do mundo (céu na hora escolhida, biomas, infecção, camadas e o tamanho em escala), começos rápidos (Aventura, Primeira vez, Construtor, Desafio, Lendário e Surpresa) e escolhas que o jogo nunca deu: os **minérios** de cada par, a **lua**, a **hora** em que o mundo começa e um **baú inicial** ao lado do spawn (Explorador, Construtor ou Pescador).
- **Ateliê de Heróis:** a tela de criar personagem é nova, com o personagem grande num pedestal (vira de lado e anda), um provador de armaduras, 8 estilos prontos com miniatura (Aventureiro, Maga, Guerreiro, Arqueira, Sombra, Construtora, Druida e Zênite), todas as roupas e cabelos mostrados no próprio personagem, cores com barras de tom, intensidade e brilho, paleta, tons de pele e código para copiar e colar, e uma ficha com dificuldade, voz e um **kit inicial** por classe (Guerreiro, Mago, Arqueiro, Ninja, Explorador ou Construtor).
- **Lista de personagens e mundos:** ao rolar, os cartões não passam mais por cima do título.
- **Menu principal todo no 2.0:** personagens, mundos, criação de personagem, Multijogador, Conquistas e Oficina em roxo, com cantos arredondados, e nenhuma tela por cima do logo.
- **Configurações no menu principal** na mesma janela de dentro do jogo, com busca e uma categoria nova de **Idioma**.
- **Gerando, carregando e salvando** mundo num cartão com barra de progresso, a etapa atual e dicas.
- **Morte:** um cartão com a contagem para voltar, as moedas que ficaram no chão e a distância até o spawn.
- **Configurações** no inventário vira um botão do 2.0, e o chat sai de cima dos botões do Equipamento.
- **Barra de chefe, slots e painéis do jogo** nas cores do Zênite.
- **Esc** fecha o menu Zênite mesmo com a busca ativa.
- O minimapa do jogo não aparece mais pela beirada com o inventário Zênite aberto.
- **Equipamento:** o personagem da prévia aparece com as cores dele, sem a luz do mundo atrás (o cabelo ficava preto), e a armadura de relíquia não pisca mais.

### Criaturas e relíquias Zênite

- **30 criaturas novas**, cada uma num bioma, com jeito próprio de lutar e desenho próprio: Brotolho e Lampejo (floresta), Corvo-Relógio (noite), Escaravelho Solar e Miragem (deserto), Geadeiro e Floco Errante (neve), Cipó-Laço, Sapo-Trovão e Orquídea Mordaz (selva), Caranguejo-Farol e Polvo Tinteiro (praia e mar), Toupeira-Broca, Geodo Vivo, Eco Sombrio e Tecelã de Vidro (subsolo e cavernas), Esporângio (cogumelos), Vazio Rastejante, Larva Eclipsada, Coração Errante e Sanguessuga Cantora (Corrupção e Carmim), Prisma Andante e Bolha Sonhadora (Sagrado), Grimório Voador e Castiçal Assombrado (Masmorra), Salamandra de Brasa e Golem de Escória (Submundo), Arraia Celeste (céu), Astrolarva (meteorito) e Lamentador (cemitério e Lua de Sangue). Ficam mais fortes conforme o mundo avança.
- **30 relíquias**, uma para cada criatura: 15 armas, 4 ferramentas, 8 acessórios e o conjunto **Forjacinza** (elmo, couraça e grevas, com bônus das 3 peças), vestido e desenhado pelo próprio jogo como qualquer armadura: segue cada passo do corpo, aparece na prévia do equipamento e fica sob as roupas do Visual. Os ícones das 3 peças são recortados do próprio desenho vestido, como os do jogo (elmo com crista de brasas e viseira, couraça com ombreiras e veios de lava, grevas com as pontas em brasa), e a Capa da Arraia ganhou um ícone de capa.
- Funcionam sozinho e no multijogador: cada jogador vê as criaturas que nascem em volta de si, e o que elas deixam cai para todos. Quem tem o mod vê nos outros jogadores a armadura, a arma na mão e os tiros e efeitos das relíquias.
- **Saves seguros:** cada relíquia é guardada como um item do próprio jogo. Sem o mod, o personagem e o mundo abrem normalmente e ela vira um item comum. Num mundo hospedado com o **servidor Zênite**, as relíquias continuam relíquias em baús, molduras, suportes e manequins (o servidor agora prepara os números delas antes de carregar o mundo). Num servidor sem o mod, guarde-as no inventário ou nos cofres: num baú, viram item comum quando o servidor reinicia.
- As dicas dos itens voltaram a mostrar a **linha de dano**.
- Os avisos de item pego, à esquerda da tela, mostram o nome e o desenho da relíquia, e não o do item comum dela.
- O **Lixo automático** nunca joga fora uma relíquia, mesmo com o item comum dela na lista, e só junta no lixo itens iguais de verdade (mesmo prefixo).
- Liga, desliga e muda a frequência em **Ajustes → Criaturas e relíquias**. O **Guia** ganhou o livro **Zênite** com todas elas.

### Baús grandes

- **Baús maiores conforme o tipo:** os comuns e os feitos de madeira ficam com 40 espaços; os de ouro, da masmorra, do céu, da água, de granito, mármore, meteorito, teia, hera, gelo, aranha, lesão e outros achados guardam **80**; os de bioma (e os trancados), o Sombrio, o do Templo, o Marciano e o do Deserto da masmorra, **120**; o de Cristal e os 4 lunares, **160**. Os baús que você já tem ganham os espaços novos sozinhos.
- Usa o tamanho de baú do próprio jogo: o mundo salva, carrega e sincroniza como sempre, e a **Pilha rápida**, o **Depositar**, o **Organizar** e a criação usam todos os espaços. Um baú com qualquer item, até nos espaços novos, não pode ser quebrado.
- No inventário Zênite, o baú mostra todos os espaços com uma barra para rolar (arraste, clique ou use a roda do mouse) e as linhas que estão à vista. O **Organizar** dos baús grandes tem a mesma ordem do jogo, e um botão do baú que falhar avisa no chat em vez de desligar o inventário Zênite.
- Online, funciona quando o anfitrião joga no **servidor Zênite** (Criar e Jogar com o mod). Liga e desliga em **Itens → Inventário → Baús grandes**.

### Menu e instalador

- **Pegar itens** e **Invocar** (Full) ganharam uma aba **Zênite**: as 30 relíquias vão direto para a bolsa e as criaturas nascem perto de você, sozinho ou online. A busca por nome também acha as relíquias.
- A dica de um item no catálogo agora é um cartão só, o do Zênite, sem as linhas de prefixo que não existem.
- O selo **"só solo"** virou **"só host"**: essas funções valem sozinho e para quem hospeda o mundo com o mod.
- O instalador instala o **XNA 4.0** sozinho quando falta no Windows (acontecia com quem instalava o mod antes de abrir o Terraria pela primeira vez, e o patch falhava).

## 2.9.2: tudo no visual 2.0

- **Menu Zênite** no visual novo, igual no Light e no Full: o ZÊNITE e as categorias na lateral, com a busca, Perfil e Desligar tudo, e as funções em cartões com chaves, teclas e controles deslizantes arredondados. As abas não cortam mais os nomes.
- **Conversa com morador** nova: o rosto, o nome e o humor do morador, a fala inteira e um botão para cada coisa que dá para fazer com ele (Loja, Felicidade, Curar, missão do Pescador e as outras).
- **Loja** dentro do inventário Zênite, no lugar do baú: os itens com o preço embaixo, o humor do morador nos preços e as suas moedas.
- **Missões** no visual novo, com etiquetas de **Recompensa!** e **Feita** e os detalhes em seções.
- **Lixo automático:** marcar os itens agora é dentro do inventário Zênite, com Confirmar e Cancelar no painel da direita.
- **Pilha Rápida, proteção da base e escolha de baús** com a cara das telas novas.
- **Minimapa:** os botões de aproximar, afastar e voltar ao normal voltaram, na moldura nova.
- **Marcadores do mapa:** dá para trocar o nome, pelo botão **Renomear** no cartão do marcador.
- Sair de **Controles** ou **Conquistas** volta para as configurações.

## 2.9.1: marcadores do mapa

- O cartão de um marcador no mapa agora fica aberto enquanto o mouse vai do pino até os botões **Trocar cor** e **Apagar**. Antes ele sumia no caminho, e não dava para apagar.

## 2.9.0: Terraria Zênite 2.0

O Terraria inteiro ganhou a cara do Zênite, nas duas edições (Light e Full). Cada tela nova pode ser desligada em **Ajustes**, e qualquer erro numa delas volta sozinho para a tela do jogo.

**Menu do jogo**

- **Tela inicial nova:** o logo com ZÊNITE e a espada girando, um céu de entardecer, os botões em painéis, **Continuar** (volta direto para o último personagem e mundo) e o que há de novo na sua edição.
- **Personagens e mundos:** lista com cartões grandes, vida e mana de verdade (com a vida e a mana extra do mod) e uma prévia com tudo do personagem ou do mundo.
- **Criar personagem, Conquistas, Oficina, Configurações e Créditos** no mesmo visual. As configurações viraram uma barra lateral que muda com cada página.
- Acabou a piscada da tela antiga ao abrir as telas novas.

**Dentro do mundo**

- **HUD:** um cartão com o rosto, a vida, a mana e a defesa; os buffs embaixo dele (o que está acabando fica vermelho); a **barra rápida embaixo**, maior, com o nome e o dano da arma, a munição e as moedas; o **minimapa** com o bioma, a profundidade e a hora; a missão e os "ligados" embaixo dele; e o que você pega aparece em avisos à esquerda.
- **Inventário:** o personagem no meio do equipamento (Armadura, Visual, Tintas e Outros, mais os 3 conjuntos), a mochila com busca, a **criação** com busca, categorias e botão Criar, o **baú ao lado** e um painel com os detalhes do item. Clicar numa bancada, bigorna ou fornalha abre a criação só com o que ela faz, e a ajuda do **Guia** e as **Casas** dos moradores também estão nele.
- **Dica do item** no mesmo visual, com a borda na cor da raridade.
- **Mapa:** barra com o nome e o tipo do mundo e a hora, os jogadores, os moradores (com humor) e os seus **marcadores**, o quanto do mundo já foi explorado, o mundo inteiro em miniatura e o zoom.
- **Configurações:** categorias com busca, cada opção com o que faz, e os botões Menu Zênite, Menu clássico e Salvar e sair.

**Criar mundo do seu jeito**

A tela de criar mundo do próprio jogo ganhou mais opções, com os mesmos botões (dá para voltar à tela original em Ajustes → Tela de criar mundo):

- **Nomes curtos** em português, como "Vale Sereno" ou "Ilha Dourada", também no dado ao lado do nome.
- **Seed:** Aleatória, Digitar ou **Famosas e secretas**, que abre o menu do jogo com as seeds famosas e **todas as 38 secretas**, com a explicação de cada uma.
- **Tamanhos:** Miúdo, Pequeno, Médio, Grande, **Imenso** e **Mega** (os dois últimos experimentais, ver Requisitos). O mapa desses mundos agora aparece inteiro.
- **Dificuldades:** Jornada, **Tranquilo**, Clássico, Perito, Mestre e **Lendário**.
- **Infecção:** Aleatória, Corrupção, Carmim, **Mesclado**, **Sem infecção**, **Sagrado** e **Tudo infectado**.
- Cada opção tem um ícone próprio, e o que precisa do Zênite ou de mais RAM está escrito nela e na seção **Requisitos** do README.

**Também**

- Os botões de **compartilhar pelo chat** (Pilha Rápida, proteção, lixo) saíram: o **Modo Zênite**, na aba Time, já deixa tudo igual para o time sozinho.

## 2.8.3: trocar a base e o mundo volta ao normal

- **Construir fácil → Trocar o que já existe → Só a base protegida** (Full): selecione uma área e segure o bloco ou a parede nova. Só os blocos (ou as paredes) da base protegida são trocados pelo que você segura, sem precisar ligar o Modo obra; o resto da área e os móveis ficam como estão.
- **O mundo volta ao normal** (Full): num mundo que não é Jornada, o tempo congelado, a velocidade do tempo, a chuva e o vento travados e a infecção parada voltam ao normal sozinhos assim que nenhuma opção pede por eles. Antes podiam ficar presos no mundo, por exemplo depois de usar o Menu do modo Jornada ou de hospedar com a Velocidade do tempo ligada, sem jeito de voltar.
- **Menu do modo Jornada:** liga e desliga na hora, sem reiniciar o jogo.
- **Corações com a Vida máxima extra** (Full): com milhares de vida a mais, a segunda fileira de corações ficava apagada mesmo com a vida cheia (uma conta do próprio jogo, feita para pouca vida extra). Agora a vida se divide igual entre até 20 corações, e eles enchem e esvaziam certinho.
- **Quartos e andares na medida certa:** a área cresce de sala em sala enquanto você arrasta, então com Altura livre 6 e Largura livre 10 todas as salas têm exatamente 10 × 6 por dentro. Os andares têm sempre o mesmo vão, com piso em cima e embaixo. Antes, o espaço era dividido em salas parecidas, mas não iguais.

## 2.8.2: só o launcher no release

- O release agora tem só o **`Zenite-Launcher.exe`**. O launcher e o "Atualizar agora" do jogo baixam o código da versão, que já traz as pastas **Light** e **Full** prontas para instalar.
- Na tela de compra do Full, **Baixar o Light** leva ao launcher.
- Quem está numa versão anterior e vê o download falhar: clique em **Baixar pelo site** e use o launcher novo uma vez.

## 2.8.1: tudo pelo launcher, sem janela preta

- **Sem console:** instalar, atualizar e trocar de edição pelo launcher não abrem mais a janela preta do PowerShell. O launcher pede o "Sim" do Windows, roda o instalador escondido e mostra o andamento na própria janela ("Aplicando o patch…", "77 plugins copiados…").
- **Atualizar agora, dentro do jogo,** abre o launcher: o jogo salva e fecha, o launcher atualiza e abre o jogo de novo.
- Depois de uma atualização da Steam, o conserto do mod também pede o "Sim" pelo launcher, sem janela preta.

## 2.8.0: o launcher é a porta de entrada

- **Zênite Launcher para baixar sozinho:** o `Zenite-Launcher.exe`, com ícone próprio. Na primeira vez, o Windows pode pedir **Mais informações → Executar assim mesmo**, porque ele não tem assinatura digital paga.
- O launcher **acha o Terraria** em qualquer biblioteca da Steam, ou pede a pasta, e mostra o **Light** e o **Full** lado a lado: se cada um está instalado, a versão, e se o **Full está liberado neste PC** (a compra continua dentro do jogo). O visual muda com a edição escolhida.
- Um botão faz o que precisa: **Instalar**, **Atualizar e jogar**, **Trocar para o Light/Full** ou **Jogar**.

## 2.7.0: Construir fácil invertido

- **Invertido** (Light e Full): no Construir fácil, marca o contrário da forma. No retângulo, círculo, oval, arco, triângulo e losango, é o miolo dentro da borda, na grossura escolhida. Nos quartos, o dentro de cada quarto; nos andares, o vão entre eles; no xadrez, as outras casas; na escada, o espaço acima dela. Vale para construir e para quebrar: dá para cavar o miolo de uma área e deixar as paredes, ou encher só por dentro.
- **Só um material** (Full): ao trocar o que já existe ou ao quebrar, mexe só no que for do mesmo material do bloco onde você começou a arrastar. Trocar toda a terra de uma área por pedra, por exemplo, e deixar o resto como está. A área marcada já mostra só esses blocos.

## 2.6.0: o time vê o que você liga

- **Modo Zênite:** o que o menu muda em você e antes só aparecia na sua tela agora aparece para quem também está no Modo Zênite: a **lanterna** no personagem e no cursor, a **arma maior**, os **golpes mais rápidos** (da velocidade de uso e dos ajustes de item) e o **movimento** (velocidade, atravessar blocos, voo sem fim), que o jogo dos outros desenhava travando. Funciona no Light e no Full: quem está no Light vê o que o amigo do Full ligou. Quem não tem o Zênite continua vendo como o jogo normal mostra.

## 2.5.1: base protegida por inteiro

- **Proteção da base:** colocar um bloco, plataforma, móvel ou parede num espaço vazio da área protegida também fica travado, e o Construir fácil pula esses espaços. Agora a base protegida fica exatamente como está até você ligar o **Modo obra**.

## 2.5.0: launcher Zênite

**Novo**
- **Launcher Zênite** (Light e Full): o atalho **Zênite**, na Área de Trabalho e no Menu Iniciar, abre uma janela com a cara da sua edição (o céu e o ouro do Full, a floresta do Light). Ela mostra a versão instalada e a mais nova, as novidades e o botão **Jogar**. Se tiver versão nova, o botão vira **Atualizar e jogar**: baixa, instala e abre o jogo, sem precisar abrir o jogo velho antes. Também tem **Trocar para o Light/Full**, a pasta do jogo, o Discord e o GitHub. Ele é feito no seu próprio PC na instalação, como o Jogar.exe, e por isso o Windows não reclama dele. Substitui o atalho "Terraria com mod".

**Corrigido**
- **Proteção da base:** com o zoom do jogo acima de 100%, o contorno sumia no lado direito e embaixo da tela, e aparecia só perto do personagem. Agora ele aparece na tela toda, em qualquer zoom.

## 2.4.1: sempre na versão nova

- **Atualização obrigatória com um clique** (Light e Full): o Zênite confere no GitHub, ao abrir o jogo e a cada meia hora, se saiu versão nova. Numa versão antiga, as funções ficam desligadas e, ao entrar num mundo, abre a janela **Atualizar agora**. Ela baixa a mesma edição, salva e fecha o jogo, instala e abre o jogo de novo. Sem internet, nada é bloqueado.
- Uma versão antiga também não entra na sala do Modo Zênite.

## 2.4.0: Modo Zênite

**Novo**
- **Modo Zênite** (aba **Time**, Light e Full): entra na sala do mundo em que você está, no servidor do Zênite, e mostra quem está nela. Você escolhe o que seguir (proteção da base, baús da Pilha Rápida e lista do Lixo automático), e qualquer um que mexer muda para todos na hora, inclusive para quem entrar depois. Funciona no solo também, e a sala do mundo continua lá quando você hospedar. Se a conexão cair, ele volta sozinho e manda o que você mudou nesse meio tempo. Liga também com `/zenite`.
- **Ir até alguém:** um botão para cada jogador no mundo. No Light, só quem é do seu time, como a Poção do Buraco de Minhoca; no Full, qualquer um.
- **Voltar onde morri** (Light e Full): leva para perto do lugar da sua última morte, longe de lava e de blocos. Tem tecla própria e o comando `/morte`.
- O código do servidor está no repositório, na pasta `servidor`.

## 2.3.1: correções da proteção e do lixo

**Novo**
- **Lixo automático → Marcar no inventário:** abre o inventário e você clica nos itens para pôr ou tirar da lista. Ao confirmar, os marcados que estão no inventário já vão para o lixo. A lista de antes continua lá, e mudar ela também já limpa o inventário ao sair.

**Corrigido**
- **Proteção da base:** os controles agora ficam dentro do painel Zênite (Marcar blocos, Enviar para a partida, Tirar toda a proteção e Usar/Juntar/Ignorar), e não numa janela atrás dele.
- **Proteção da base:** colocar um bloco, plataforma ou parede por cima de um protegido trocava ele (a troca de blocos do jogo). Agora também fica travado. Colocar em espaço vazio da área continua liberado.
- **Proteção da base:** o contorno não passa mais por cima do minimapa, do inventário nem das janelas do jogo.
- **Busca do menu:** acha também as opções dentro das funções (como "Gastar mana"), os botões e o nome das seções.
- **Lixo automático:** se o item está na barra, o que você pega completa o monte da barra, e o resto e as cópias no inventário vão para o lixo.

## 2.3.0: Full à venda

- **O Full agora é vendido** por US$ 2,00 (R$ 11,38), pago uma vez pelo PIX. A tela de senha virou uma **tela de compra**, com o QR do PIX, o **código da máquina**, o botão para falar no Discord e o campo da **chave**.
- A chave é feita para um computador só e vale para sempre nele, inclusive depois de atualizar o mod. Num outro computador ela não funciona.
- Quem já tinha liberado o Full com a senha continua liberado.

## 2.2.8: proteção da base

**Novo**
- **Proteção da base** (Light e Full): em Construir → Proteção da base, marque blocos protegidos arrastando uma área ou clicando num bloco; o botão direito tira. Nada protegido quebra (picareta, machado, martelo, Minerar o veio, Quebrar fácil e as trocas do Construir fácil) até você ligar o **Modo obra**, que tem tecla própria. Um contorno na cor do seu time, ou cinza sem time, mostra o que está protegido.
- **Compartilhar** a proteção da base e a lista do Lixo automático com a partida, como a Pilha Rápida. Quem recebe escolhe **Usar**, **Juntar** ou **Ignorar** dentro da janela de cada um.

**Corrigido**
- A janela de **Missões** fecha com o Esc.
- A missão **"Uma casa para o Guia"** completava sozinha: contava o Velho da porta do Calabouço, que o jogo cria com casa. Agora só vale o Guia numa casa que você fez.

## 2.2.7: o lixo respeita a barra de atalhos

- **Lixo automático:** nunca mais mexe na barra de atalhos nem na munição. "Jogar fora os que já tenho" só pega o inventário, e um item da lista que você tem na barra (como tochas) soma ao monte da barra em vez de ir para o lixo.
- **Pilha Rápida:** os ícones em cima dos baús somem durante a conversa com um morador, uma placa ou as configurações, em vez de ficar por cima delas.


## 2.2.6: compartilhar a Pilha Rápida

- **Enviar para a partida:** no multiplayer, um botão na janela da Pilha Rápida manda as categorias dos seus baús pelo chat. Quem tem o Zênite não vê código nenhum: recebe um aviso e, na Pilha Rápida, os botões **Usar** e **Ignorar**. Usar troca o setup daquele mundo pelo que foi enviado. Quem não tem o mod vê uma linha de código no chat.


## 2.2.5: mapa no Light e Favoritos organizados

- **Localizar no mapa no Light:** mostra no mapa os ícones de minérios, gemas, baús e outras coisas, com a distância até você. No Light não tem o "ir até lá": o caminho é seu.
- **Favoritos por aba:** em vez de uma lista só, cada favorito aparece sob a aba de onde veio (Jogador, Combate, Itens, Construir…), em duas colunas.


## 2.2.4: menu volta a abrir

- **Corrigido:** na 2.2.2 e na 2.2.3, o menu fechava ao entrar no mundo com *"O menu teve um erro e foi fechado"*. O livro de Receitas, que passou a abrir em "Todos os itens", lia a lista de filtros antes de ela existir. Agora o Guia e os sete livros foram abertos no código do próprio jogo antes de publicar.


## 2.2.3: instalador em qualquer PC

- **Corrigido:** em alguns PCs o instalador parava com *"Não foi possível carregar arquivo ou assembly ... TerrariaPatcher.exe ... Operação sem suporte (0x80131515)"*. O Windows marca como "baixado da internet" os arquivos extraídos de um zip baixado, e o .NET não carrega um programa marcado assim. Agora o instalador tira essa marca do pacote antes de começar.


## 2.2.2: Pilha Rápida no multiplayer e Guia completo

**Novo**
- **Barra de atalhos limpa** (Light e Full, já ligada): o que você pega do chão vai para o inventário, nunca para um espaço vazio da barra de atalhos. Dá para desligar em Itens → Inventário.
- No livro de Receitas, a **estação de trabalho** de uma receita agora é um link: clique na Serraria, por exemplo, para ver a receita dela.

**Corrigido**
- **Pilha Rápida no multiplayer:** os baús não falham mais com "alguém está com eles abertos, ou a área ainda não carregou". O jogo fechava, do seu lado, todo baú fora do alcance da mão antes de o mod conseguir encher. Agora cada baú é cheio no instante em que chega, sem a espera de 1,5 s, e funciona até com baús em áreas que ainda não carregaram. Um baú aberto com outra pessoa é tentado de novo no final, e abrir os baús não faz mais barulho.
- **Pilha Rápida:** girassóis, abóboras e plantas estranhas agora vão para Plantas. As mensagens dizem o que ficou sem baú e lembram que a barra de atalhos e os favoritos nunca são guardados.
- **Bestiário do Guia:** mostra as 546 criaturas do Bestiário do jogo. Antes eram 472, porque as variantes com o mesmo nome (zumbis, esqueletos, geleias, vespas…) sumiam. Agora elas aparecem numeradas.
- **Livro de Receitas:** abre em "Todos os itens", então itens que não se fabricam, como a Pelúcia do Spiffo, aparecem de cara.
- **Full, invocar criaturas:** entraram as 65 variantes que faltavam, como a Geleia Verde, a Geleia Roxa e o Rosado.
- **Instalador:** um erro inesperado não fecha mais a janela sem dizer nada. Agora ele aparece numa caixa de aviso, com o caminho do registro. Se o próprio Windows impedir o instalador de rodar, a janela fica aberta com a mensagem.



## 2.2.1: Full com senha

- **O Full agora pede uma senha** na primeira vez que o menu abre. Depois ela fica guardada naquele computador. Enquanto ele não é liberado, todas as funções do Full ficam desligadas, as missões não dão recompensa e a Pilha Rápida não guarda sozinha.
- Quem não tem a senha vê, na mesma tela, um botão que abre o download do **Light**, que é livre, e outro que copia o link.
- O código guarda só um resumo (hash) da senha, nunca a senha escrita.

## 2.2.0: Zênite

O projeto ganhou nome, cara e instalador próprios.

**Novo**
- **Visual novo em cada edição.** O Full ficou *Divino*: céu noturno, moldura de ouro, as cores dos quatro Pilares Celestiais e abas em forma de slot. O Light ficou *Floresta*: o painel azul do jogo numa moldura de madeira, com as abas em cima como placas. Os títulos têm o contorno preto do próprio jogo. Cada edição tem as suas cores para escolher.
- **Missões:** 67 missões, da primeira casa até o Senhor da Lua, numa janela com o visual do jogo. Ela abre pelo livro ao lado da barra de itens. São três formatos: história e paralelas, só a história ou lista livre. No Full, as missões dão recompensas.
- **Pilha Rápida:** 14 categorias de itens, os baús de cada uma escolhidos no mundo, e um botão ao lado da lixeira que guarda tudo e organiza os baús. O Light guarda nos baús a até uns 37 blocos de você. O Full guarda de qualquer lugar e pode guardar sozinho o que você pega.
- **Instalador automático:** é só rodar o `Instalar ou atualizar.bat`. Ele acha o jogo em qualquer disco, faz cópia dos salvos, aplica o patch e deixa o botão Jogar da Steam abrindo o jogo com o mod. Também cria o atalho **Terraria com mod**.
- **Segue as atualizações da Steam:** se a Steam tirar o mod, ele volta sozinho ao clicar em Jogar. Numa versão nova do Terraria, tudo é testado numa cópia antes.
- **Light e Full com ajustes separados:** trocar de edição guarda os ajustes, as missões e os baús de cada uma.
- **Janela de criação:** o inventário abre com a janela de criação nova do jogo. Dá para desligar.
- **Ir até um aliado,** no multiplayer, nas duas edições.
- **Ícones** ao lado dos nomes em todas as listas com busca.

**Light**
- Ficou mais fiel ao jogo. Os limites foram recalculados para nunca dar mais do que um item ou poção do jogo daria: alcance de 1 a 10 blocos, puxar itens de 1 a 9 e veio de 10 a 60, sempre dentro do alcance e gastando mana.
- Não cria nenhum item, inimigo ou morador. O único teletransporte é voltar para casa, voltar onde saiu e ir até um aliado.
- Saíram a lanterna do personagem, as informações na tela, ver fios e blocos ocultos, parar a infecção, moradores chegam rápido e o atalho antigo da Pilha Rápida.
- As abas foram juntadas em cinco: Construir, Itens, Jogador, Guia e Ajustes.

**Projeto**
- O repositório passou a se chamar `terraria-zenite-menu`, e os pacotes viraram `terraria-zenite-menu-light.zip` e `terraria-zenite-menu-full.zip`.
- A licença do projeto agora é a GPL-3.0. Os avisos MIT do TerrariaPatcher e dos outros projetos continuam em `THIRD-PARTY-NOTICES.md`.

## 2.1.0: Guia e lixo automático

- A aba **Guia**, com sete livros: Receitas, Bestiário, Progressão, Poções, Pesca, Moradores e Equipamentos.
- **Lixo automático:** os itens da sua lista vão direto para o lixo quando você pega.

## 2.0.0: Light e Full

- Duas edições geradas do mesmo código, para o Terraria 1.4.6.2.
- Menu em português com busca, favoritos, perfis, cores e teclas para cada função.

## 1.0.0

- A primeira versão, para o Terraria 1.4.6.1, com duas funções: alcance para construir e minerar o veio inteiro.

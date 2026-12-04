# Terraria Mod Menu

Um mod menu em português para o **Terraria 1.4.6.2** da Steam, sem tModLoader. Vem em duas versões:

| | **Light** | **Full** |
|---|---|---|
| Para quem quer | Facilitar sem estragar o jogo | Todas as opções |
| O que tem | Construção, veios inteiros, alcance, lixo automático, o Guia do jogo, informações na tela e atalhos | Tudo do Light, mais combate, sobrevivência, itens, movimento, teletransporte, eventos e chefes |
| Dá poder, itens ou dinheiro? | Não | Sim |
| Plugins | 16 | 70 |
| Baixar | ⬇️ [**Light**](https://github.com/ferpgshy/terraria-mod-menu-lite/releases/latest/download/terraria-mod-menu-lite.zip) | ⬇️ [**Full**](https://github.com/ferpgshy/terraria-mod-menu-lite/releases/latest/download/terraria-mod-menu-full.zip) |

Escolha **uma** das duas. Na primeira vez, **todas as trapaças do menu começam desligadas**, e você liga só o que quiser. No Full, duas opções do instalador já vêm marcadas (veja o passo 5).

O mod usa o [TerrariaPatcher](https://github.com/TerrariaPatcher/TerrariaPatcher), que prepara o Terraria que você já tem. **Nenhum arquivo do jogo vem nos pacotes.**

## O que você precisa

- Windows 10 ou 11.
- Terraria **1.4.6.2** da Steam. A versão aparece na tela inicial do jogo. Em outras versões, o mod pode não funcionar.
- [.NET Framework 4.8.1](https://dotnet.microsoft.com/pt-br/download/dotnet-framework/net481). Se o programa não abrir, instale o "Runtime".

## Como instalar

**Já usa este mod ou outro menu do TerrariaPatcher?** Leia primeiro [Atualizar ou trocar de versão](#atualizar-ou-trocar-de-versão).

1. **Feche o Terraria e faça uma cópia dos seus personagens e mundos.** Os salvos no PC ficam em `Documentos\My Games\Terraria`. Os que estão na nuvem da Steam não ficam nessa pasta.
2. **Baixe a versão que você escolheu** e extraia o `.zip` numa pasta comum, como a Área de Trabalho. **Não extraia dentro da pasta do Terraria.**
3. Entre na pasta `TerrariaPatcher` e abra o **`TerrariaPatcher.exe`**. O Windows vai pedir permissão de administrador, porque o programa precisa alterar a pasta do jogo.
   - Se aparecer um aviso de que existe uma versão nova (*"... is available. Would you like to automatically update?"*), clique em **Não**. Essa atualização troca os plugins deste menu pelos originais.
   - Se o Windows ou o antivírus mostrar um alerta, leia [Segurança](#segurança) antes de continuar.
4. Em **Terraria's location**, veja se o caminho termina em `Terraria.exe`. O programa costuma achar sozinho. Se o caminho estiver vazio, ou se depois aparecer *Terraria path needs to point at a valid executable.*, clique no botão ao lado do caminho e escolha o `Terraria.exe` na pasta do jogo. O caminho normal é:
   ```
   C:\Program Files (x86)\Steam\steamapps\common\Terraria\Terraria.exe
   ```
5. **Não mude as opções.** Elas já vêm prontas:
   - **Light:** só **Plugin support** marcado.
   - **Full:** **Plugin support** e mais duas opções, que você pode desmarcar. **Unlock All Accessory Slots** libera todos os espaços de acessório. **Always Allow Respawn Skip** deixa pular a espera para renascer, mesmo com perigo por perto.
6. Clique em **Patch & Save**. Na janela que abrir, deixe a pasta do Terraria e o nome `Terraria.exe` e clique em **Salvar**.
7. Responda às perguntas que aparecerem:

   | Pergunta | Resposta |
   |---|---|
   | *Would you like to restore your backup before patching?* | **Sim**, para partir do jogo original. Mas se a pergunta tiver um **WARNING**, clique em **Não**: o backup é de outra versão do jogo, e restaurar ele mudaria a versão do seu Terraria. |
   | *Would you like to backup the existing file?* | **Sim.** Guarda o jogo atual como `Terraria.exe.bak`. |

8. Na janela **Plugins**, deixe tudo marcado e clique em **Sync**.
   - *Delete ...?* quer dizer que você já tinha outro plugin instalado. Se ele não for seu, clique em **Sim** para apagar.
9. Quando aparecer **Done.**, feche o programa e abra o Terraria pela Steam.

## Como usar

Entre em um mundo e aperte **Insert** para abrir ou fechar o menu. Se preferir, digite `/menu` no chat.

- Ligue as funções no switch. Algumas têm opções embaixo, e cada uma tem uma explicação curta.
- Para ligar uma função com uma tecla, clique no **+** ao lado dela e aperte a tecla. **Esc** remove a tecla.
- Clique na estrela para pôr uma função nos **Favoritos**. Em **Ajustes**, dá para salvar perfis, mudar a cor e trocar a tecla do menu.
- Tudo fica salvo.

### Construir fácil (Light e Full)

1. Segure um bloco, uma plataforma ou uma parede e ligue **Construir → Construir fácil**.
2. Escolha a forma na barra de baixo: livre, balde, retângulo, círculo, escada, andares, quartos e outras. O **balde** marca um espaço fechado inteiro, bom para colocar parede no fundo.
3. Arraste com o botão esquerdo para marcar. **Verde** é onde vai entrar bloco e **roxo** é parede. O que está em **amarelo** fica como está.
4. Clique na área marcada para construir. O botão direito limpa a marcação ou cancela enquanto você arrasta.
5. **Desfazer** tira o que você construiu por último e devolve os itens. No Full, o que foi trocado com **Trocar o que já existe** não volta.

Cada bloco gasta um item seu, e você não precisa estar perto. Em servidores de outras pessoas, a construção é lenta para você não ser expulso.

### Guia (Light e Full)

A aba **Guia** do menu tem sete livros, com busca e categorias, que leem os dados do próprio jogo:

| Livro | O que mostra |
|---|---|
| **Receitas** | Todos os itens, com a receita, a estação, para que mais servem e de onde mais vêm |
| **Bestiário** | Vida, defesa, dano, onde aparece e o que cada criatura solta, com a chance |
| **Progressão** | Chefes e eventos na ordem, o que já foi vencido neste mundo, como chamar cada um e o próximo passo |
| **Poções** | Poções, frascos e comidas: o efeito, quanto dura, o tempo que falta e como fazer |
| **Pesca** | Onde pescar cada item e a raridade, o seu poder de pesca e o peixe que o Pescador quer hoje |
| **Moradores** | Como trazer cada um, do que gosta e o que odeia, se está feliz agora e o que vende agora |
| **Equipamentos** | Armaduras, asas e acessórios, com a defesa, o que fazem e o bônus do conjunto |

Clique em qualquer item para ver a receita dele. Também dá para digitar `/receita` e o nome do item no chat, ou escolher uma tecla que abre a receita do item embaixo do mouse.

## O que tem no Light

| Aba | Funções |
|---|---|
| **Construir** | Construir fácil, blocos e paredes instantâneos, alcance para construir (1 a 300 blocos a mais), puxar itens de longe (até 15 blocos a mais), minerar o veio inteiro e uso automático |
| **Jogador** | Lanterna no cursor e no personagem, com força e tamanho, informações na tela (as do Telefone Celular) e ver fios e blocos ocultos |
| **Itens** | Lixo automático (os itens da sua lista vão direto para o lixo quando você pega), Guia portátil e Dríade com todas as sementes |
| **Combate** | Explosões sem estragos (não quebram blocos) e Arma de Areia sem sujeira |
| **Mundo** *(só singleplayer)* | Moradores chegam rápido e parar a infecção |
| **Viagem** | Voltar onde saí |
| **Ajustes** | Voltar para casa com o seu espelho ou poção, Pilha Rápida, trocar armadura, acessórios e munição, perfis, cor do menu e abertura rápida |

O alcance também vale para baús, portas e moradores.

## O que tem no Full

Tudo do Light, sem os limites dele, e mais:

| Aba | Exemplos |
|---|---|
| **Jogador** | Invencível, imortal, menos dano, vida e mana extras, regeneração, bônus sem poção, imunidade a efeitos e luz total |
| **Movimento** | Velocidade, voo infinito, pulos, sem dano de queda, atravessar blocos e andar sobre líquidos |
| **Combate** | Multiplicar dano, sempre crítico, mais tiros, tiros teleguiados, armas maiores, munição infinita, lacaios e sentinelas extras |
| **Itens** | Pegar qualquer item, itens infinitos, itens raros garantidos, criação livre, duplicar itens, melhores prefixos e preços menores |
| **Construir** | Quebrar fácil, trocar blocos e paredes com o Construir fácil, quebrar com um golpe (picareta, machado e martelo) e velocidade máxima |
| **Mundo** | Hora do dia, clima, eventos, invasões, moradores imortais, plantas rápidas e menu do modo Jornada |
| **Inimigos** | Hit kill, aura da morte, vida e velocidade dos inimigos, dificuldade, menos inimigos e invocar criaturas |
| **Chefes** | 30 chefes: invocar no lugar e na hora certos, ou só ir até lá |
| **Viagem** | Ir até o cursor, revelar o mapa, localizar minérios e outras coisas no mapa, e mais destinos no Telefone Celular |

### Antes de usar o Full

- **Comece com um personagem e um mundo de teste.** Muitas funções não dão para desfazer, como quebrar uma área, começar eventos e vencer chefes.
- **Quebrar fácil:** os itens vão para o inventário. Baús e o que guarda itens sempre ficam. Com **Blocos protegidos** desligado, também ficam o Calabouço, o Templo, as colmeias, placas, lápides, sensores e blocos que seguram lava.
- **Localizar no mapa:** para ir até um ícone, clique nele com o botão direito no mapa em tela cheia.
- **Chefes:** desligue a **Aura da morte** antes, porque ela mata o chefe na hora. Vencer a **Parede de Carne** começa o Modo Difícil para sempre. **Não use teletransporte nessa luta**, pois pode matar você na hora. Vencer o **Cultista** traz as quatro colunas.

## No multiplayer

- O mod só muda o seu jogo, e os outros jogadores não precisam instalar. Mesmo assim, o que você constrói, quebra ou invoca muda o mundo de todos.
- **Criar e Jogar conta como multiplayer.** No menu, **só solo** quer dizer que a função só funciona no singleplayer, e **parcial** quer dizer que no multiplayer ela faz só uma parte do que faz no singleplayer. Fazer as funções só solo valerem para o host precisa de um patch no servidor do jogo, que ainda não vem nos pacotes.
- Alguns pedidos ao servidor mudam o jogo de **todo mundo**. No Full, é o caso da hora do dia, da chuva, dos eventos e dos chefes que precisam da noite.
- Nas funções com **cuidado**, leia a explicação antes de ligar. Algumas podem fazer você ser expulso de servidores com `secure=1`.
- Em servidores de outras pessoas, **pergunte antes** se pode usar. Servidores com proteção própria, como os de TShock, podem bloquear funções ou expulsar você.

## Atualizar ou trocar de versão

Faça isto antes de instalar para atualizar o mod ou trocar entre Light e Full:

1. Feche o Terraria.
2. Na pasta do jogo, apague a pasta **`Plugins`**. Se você usa outros plugins, guarde uma cópia deles. Seus ajustes ficam em outro arquivo e continuam salvos.
3. Na Steam, verifique a integridade dos arquivos do Terraria, como no passo 2 de [Como remover](#como-remover). Depois, apague o `Terraria.exe.bak` da pasta do jogo, se existir. Assim a instalação começa do jogo original, e não de um que já tem patch.
4. Siga o [passo a passo](#como-instalar) com a nova versão.

**Se você usava o Lite antigo, de duas funções:** ligue de novo o **Alcance para construir** em **Construir**. Agora ele passa mesmo do limite de 20 blocos do jogo. O veio continua como estava.

## Quando o Terraria atualizar

A atualização troca o `Terraria.exe`, e o menu para de abrir. **Não use este pacote em uma versão diferente da 1.4.6.2.** Veja se já saiu uma versão nova aqui ou espere sair.

Se a Steam restaurar os arquivos e o jogo continuar na **1.4.6.2**, é só instalar de novo.

## Como remover

1. Feche o Terraria.
2. Na Steam, clique com o botão direito no Terraria e vá em **Propriedades → Arquivos instalados → Verificar integridade dos arquivos do jogo**. A Steam baixa o `Terraria.exe` original.
3. Na pasta do Terraria, apague a pasta `Plugins` e os arquivos `PluginLoader.XNA.dll`, `PluginLoader.log`, `Plugins.ini`, `ZeniteMenu.ini`, `ZeniteMenu.log`, `ItemConfig.ini` e `Terraria.exe.bak`, se existirem. Se você usa outros plugins do TerrariaPatcher, eles também serão removidos.
4. Se quiser, apague também a pasta `%LOCALAPPDATA%\TerrariaPatcher`. É onde o carregador de plugins guarda cópias de dois arquivos do jogo.

## Se algo der errado

| Problema | O que fazer |
|---|---|
| *An error occurred, you possibly have already patched this exe or it is an incompatible version.* | Confira se o jogo está na 1.4.6.2. Se estiver, verifique a integridade dos arquivos pela Steam e instale de novo. |
| *Do not run TerrariaPatcher from within your Terraria installation folder.* | Coloque a pasta extraída fora da pasta do Terraria. |
| *... is in use. Please close Terraria then hit OK.* | Feche o Terraria e clique em **OK**. |
| O menu não abre com **Insert** | Entre em um mundo e digite `/menu` no chat. Se não abrir, confira se o Terraria atualizou, repita a instalação e veja o passo 8. |
| Uma função não faz nada | Veja se ela tem a marca **só solo** e se o menu pede para reiniciar o jogo. |
| *Your Terraria\Plugins folder is missing.* | Abra o `TerrariaPatcher.exe`, clique em **Sync Plugins Only** e depois em **Sync**. |
| *These plugins failed to compile and were skipped* | Faça o que está em [Atualizar ou trocar de versão](#atualizar-ou-trocar-de-versão) e instale de novo. Se a mensagem voltar, envie o `PluginLoader.log` como na linha abaixo. |
| Uma mensagem manda ver o `ZeniteMenu.log` ou o `PluginLoader.log` | Abra esse arquivo na pasta do Terraria e envie o texto em [Issues](https://github.com/ferpgshy/terraria-mod-menu-lite/issues). Antes, apague qualquer informação pessoal, como o seu nome de usuário do Windows. |

## Segurança

Os programas da pasta `TerrariaPatcher` são cópias sem alteração do [pacote oficial 1.4.0.2](https://github.com/TerrariaPatcher/TerrariaPatcher/blob/9003fb2713a88cd819929dfac2c92ed4ae1833a1/TerrariaPatcher.public.zip), feito para a 1.4.6.1. Aqui, ele também aplicou o patch na 1.4.6.2 sem erros. Só o `TerrariaPatcher.ini` e os plugins foram preparados para estas versões.

Os plugins são arquivos de texto, e você pode ler o código todo: [`Light`](https://github.com/ferpgshy/terraria-mod-menu-lite/tree/main/Light/TerrariaPatcher/Plugins) e [`Full`](https://github.com/ferpgshy/terraria-mod-menu-lite/tree/main/Full/TerrariaPatcher/Plugins).

No Full, o **Menu do modo Jornada** muda uma parte do jogo na memória enquanto ele roda, e só quando você liga essa função. Alguns antivírus podem desconfiar disso.

Para conferir os programas, abra o PowerShell na pasta `TerrariaPatcher`, rode o comando abaixo e compare com a tabela:

```powershell
Get-FileHash *.exe, *.dll | Format-Table Hash, @{ n = 'Arquivo'; e = { Split-Path $_.Path -Leaf } } -AutoSize
```

| Arquivo | SHA-256 |
|---|---|
| `TerrariaPatcher.exe` | `D687E6FE94384BE45F27662E6B154BA91A7044D60C8EDD5E6A88F9A8B8045ED4` |
| `PluginLoader.XNA.dll` | `D4F549AB167CBB55ECABD379FD460C17884E1F822BA2E767E8CD739B98C6DD94` |
| `Mono.Cecil.dll` | `C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B` |
| `Mono.Cecil.Rocks.dll` | `842E09959084EDA733AAB1A5354D7AF79E29594F4D8B91C8792103E5C755ED9B` |

Se algum código for diferente, **não abra o programa** e baixe de novo. Se os códigos baterem e ainda houver um alerta, você decide se quer continuar. Não desative o antivírus.

## Créditos e licença

- **[TerrariaPatcher](https://github.com/TerrariaPatcher/TerrariaPatcher):** criado por Doug. Dele vêm o instalador, o carregador de plugins e a base do menu. Veja também o [tópico oficial](https://forums.terraria.org/index.php?threads/1-4-6-1-terrariapatcher-plugins-and-more.151043/).
- **Plugins originais:** criados por várias pessoas. Os autores de cada um estão em [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **[Mono.Cecil](https://github.com/jbevain/cecil):** criado por Jb Evain e usado pelo instalador.
- **Nestas versões:** menu em português, funções novas, correções, opções já configuradas e tutorial.

O TerrariaPatcher tem um arquivo de licença MIT, que está em [LICENSE](LICENSE). As outras licenças e os créditos estão em [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Este é um projeto feito por fã, sem ligação com a Re-Logic. Terraria é uma marca da Re-Logic, e você precisa ter o jogo para usar o mod.

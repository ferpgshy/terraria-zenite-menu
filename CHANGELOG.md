# O que mudou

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

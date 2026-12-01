# Terraria Mod Menu Lite

Um mod menu pequeno e em português para o Terraria, com só duas funções:

- **Minerar o veio inteiro:** quebre um bloco de minério ou gema, e o resto do veio vai junto.
- **Alcance para construir:** minere e construa de mais longe. Você escolhe quantos blocos a mais, de 1 a 300.

Não precisa de tModLoader. O mod é uma versão reduzida do [TerrariaPatcher](https://github.com/TerrariaPatcher/TerrariaPatcher), que prepara o Terraria que você já tem. **Nenhum arquivo do jogo vem neste pacote.**

## ⬇️ [Baixar o mod](https://github.com/ferpgshy/terraria-mod-menu-lite/releases/latest/download/terraria-mod-menu-lite.zip)

## O que você precisa

- Windows 10 ou 11.
- Terraria **1.4.6.1** da Steam. A versão aparece na tela inicial do jogo. Este pacote foi feito para essa versão e pode não funcionar em outras.
- [.NET Framework 4.8.1](https://dotnet.microsoft.com/pt-br/download/dotnet-framework/net481). Se o programa não abrir, instale o "Runtime".

## Como instalar

1. **Feche o Terraria.** Se quiser, copie a pasta `Documentos\My Games\Terraria` para outro lugar. É onde ficam os personagens e mundos salvos no PC. Os que estão na nuvem da Steam não ficam nela.
2. **Baixe o mod** no link acima e extraia o `.zip` numa pasta comum, como a Área de Trabalho. **Não extraia dentro da pasta do Terraria**, porque o programa não abre de lá.
3. Entre na pasta `TerrariaPatcher` e abra o **`TerrariaPatcher.exe`**. O Windows vai pedir permissão de administrador, porque o programa precisa alterar a pasta do jogo.
   - Se aparecer um aviso de que existe uma versão nova (*"... is available. Would you like to automatically update?"*), clique em **Não**. Essa atualização baixa todos os plugins, e o menu deixa de ser o lite.
   - Se o Windows ou o antivírus mostrar um alerta, leia [Segurança](#segurança) antes de continuar.
4. Em **Terraria's location**, veja se o caminho termina em `Terraria.exe`. O programa costuma achar sozinho. O caminho normal é:
   ```
   C:\Program Files (x86)\Steam\steamapps\common\Terraria\Terraria.exe
   ```
5. **Não mude as outras opções.** Elas já vêm prontas: só **Plugin support** fica marcado. As outras são trapaças que não fazem parte do lite.
6. Clique em **Patch & Save**. Na janela que abrir, deixe a pasta do Terraria e o nome `Terraria.exe`, clique em **Salvar** e confirme que quer substituir.
7. Responda às perguntas, se aparecerem:

   | Pergunta | Resposta |
   |---|---|
   | *Would you like to backup the existing file?* | **Sim.** Guarda o jogo atual como `Terraria.exe.bak`. |
   | *Would you like to restore your backup before patching?* | Só aparece se já existir um backup. **Sim**, para partir do jogo original. Se a pergunta tiver um **WARNING**, o backup é de outra versão: clique em **Não**. |

8. Na janela **Plugins**, deixe `BuildReach`, `SettingsMenu` e `VeinMiner` marcados e clique em **Sync**.
   - Se aparecer *Delete ...?*, você já tinha outros plugins instalados. **Sim** apaga o plugin mostrado. Para o menu ficar só com as duas funções, clique em **Sim** em todos.
9. Quando aparecer **Done.**, feche o programa e abra o Terraria pela Steam.

## Como usar

Entre em um mundo e aperte **Insert** para abrir ou fechar o menu. Se preferir, digite `/menu` no chat. Na primeira vez, as duas funções já vêm ligadas.

| Onde | O que dá para fazer |
|---|---|
| **Construir → Minerar o veio inteiro** | Ligar ou desligar, escolher o máximo de blocos por veio, minerar só até o seu alcance, gastar mana e escolher quais blocos valem. |
| **Construir → Alcance para construir** | Ligar ou desligar e escolher quantos blocos a mais você alcança. |
| **Ajustes** | Mudar a cor do menu e a tecla que abre e fecha. |

Para ligar uma função com uma tecla, clique no **+** ao lado do switch e aperte a tecla. **Esc** remove a tecla. Tudo fica salvo.

### No multiplayer

O mod só muda o seu jogo, e os outros jogadores não precisam instalar. Segundo o TerrariaPatcher, as duas funções também funcionam em servidores. No multiplayer, o veio é minerado mais devagar para o servidor não achar que é spam. Em servidores de outras pessoas, pergunte antes se pode usar.

## Quando o Terraria atualizar

A atualização substitui o `Terraria.exe`, e o mod para de funcionar. **Não use este pacote em uma versão diferente da 1.4.6.1.** Espere este repositório ou o TerrariaPatcher oficial ser atualizado.

Se a Steam restaurar os arquivos e o jogo continuar na **1.4.6.1**, é só instalar de novo.

## Como remover

1. Feche o Terraria.
2. Na Steam, clique com o botão direito no Terraria e vá em **Propriedades → Arquivos instalados → Verificar integridade dos arquivos do jogo**. A Steam baixa o `Terraria.exe` original.
3. Na pasta do Terraria, apague a pasta `Plugins` e os arquivos `PluginLoader.XNA.dll`, `Plugins.ini`, `ZeniteMenu.ini` e `Terraria.exe.bak`, se existirem. Se você usa outros plugins do TerrariaPatcher, eles também serão removidos.

## Se algo der errado

| Problema | O que fazer |
|---|---|
| *An error occurred, you possibly have already patched this exe or it is an incompatible version.* | Confira se o jogo está na 1.4.6.1. Se estiver, verifique a integridade dos arquivos pela Steam e instale de novo. |
| *Do not run TerrariaPatcher from within your Terraria installation folder.* | Coloque a pasta extraída fora da pasta do Terraria. |
| *... is in use. Please close Terraria then hit OK.* | Feche o Terraria e clique em **OK**. |
| O menu não abre com **Insert** | Entre em um mundo e digite `/menu` no chat. Se também não abrir, repita a instalação e confira o passo 8. |
| *O menu teve um erro e foi fechado* | Abra o arquivo `ZeniteMenu.log` na pasta do Terraria e envie o texto em [Issues](https://github.com/ferpgshy/terraria-mod-menu-lite/issues). Antes, apague qualquer informação pessoal, como o seu nome de usuário do Windows. |

## Segurança

Os programas da pasta `TerrariaPatcher` são cópias sem alteração do [pacote oficial 1.4.0.2](https://github.com/TerrariaPatcher/TerrariaPatcher/blob/9003fb2713a88cd819929dfac2c92ed4ae1833a1/TerrariaPatcher.public.zip). Só o `TerrariaPatcher.ini` e os plugins foram preparados para esta versão. Os plugins são arquivos de texto, e o código todo está em [`TerrariaPatcher/Plugins`](TerrariaPatcher/Plugins).

Para conferir os programas, abra o PowerShell na pasta `TerrariaPatcher`, rode o comando abaixo e compare com a tabela:

```powershell
Get-FileHash *.exe, *.dll | Format-Table Hash, @{ n = 'Arquivo'; e = { Split-Path $_.Path -Leaf } } -AutoSize
```

| Arquivo | SHA-256 |
|---|---|
| `TerrariaPatcher.exe` | `d687e6fe94384be45f27662e6b154ba91a7044d60c8edd5e6a88f9a8b8045ed4` |
| `PluginLoader.XNA.dll` | `d4f549ab167cbb55ecabd379fd460c17884e1f822ba2e767e8cd739b98c6dd94` |
| `Mono.Cecil.dll` | `c41bdb9ffd3c5f6e17d2382c1012d73703e035e3f1100245fdd4e08c8dc6eb5b` |
| `Mono.Cecil.Rocks.dll` | `842e09959084eda733aab1a5354d7af79e29594f4d8b91c8792103e5c755ed9b` |

Se algum código for diferente, **não abra o programa** e baixe de novo. Se os códigos baterem e ainda houver um alerta, você decide se quer continuar. Não desative o antivírus.

## Créditos e licença

- **[TerrariaPatcher](https://github.com/TerrariaPatcher/TerrariaPatcher):** criado por Doug. Dele vêm o instalador, o carregador de plugins, o `VeinMiner`, a função de alcance e a base do menu. Veja também o [tópico oficial](https://forums.terraria.org/index.php?threads/1-4-6-1-terrariapatcher-plugins-and-more.151043/).
- **[Mono.Cecil](https://github.com/jbevain/cecil):** criado por Jb Evain e usado pelo instalador.
- **Nesta versão:** menu em português e só com as duas funções, opções já configuradas e tutorial.

O TerrariaPatcher usa a licença MIT, que está em [LICENSE](LICENSE). A licença do Mono.Cecil está em [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Este é um projeto feito por fã, sem ligação com a Re-Logic. Terraria é uma marca da Re-Logic, e você precisa ter o jogo para usar o mod.

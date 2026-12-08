# Instala ou atualiza o mod menu sem cliques: acha o Terraria da Steam, guarda uma cópia dos personagens, dos mundos
# e dos plugins antigos, parte do Terraria.exe original, aplica o patch com o código do próprio TerrariaPatcher desta
# pasta, copia os plugins e abre o jogo. Trocando entre o Light e o Full, cada um fica com os seus ajustes, missões e
# baús: os da versão que sai são guardados e os da que entra voltam.
#   -Jogo <pasta>    usa esta pasta do Terraria em vez de procurar
#   -Salvos <pasta>  a pasta dos personagens e mundos (a de quem abriu, mesmo que outra conta autorize o administrador)
#   -SemSteam        não pede nada à Steam: nem verificar os arquivos, nem abrir o jogo (para testes)
#   -SemPerguntas    não espera Enter no fim (para testes)
#   -Jogar           o atalho "Terraria com mod": abre o jogo e, se a Steam tirou o mod numa atualização, põe de volta
#   -AreaDeTrabalho <pasta>  onde criar esse atalho (a de quem abriu)
#   -SemAbrir        não abre o jogo no fim (quem pediu abre)
#   -PastaSteam <pasta>  a pasta da Steam, para as opções de inicialização (para testes)
#   -JogoPodeEstarAberto  não espera o Terraria fechar (para testes em cópias, com o jogo de verdade aberto)
#   -EsperarJogo     espera até 2 minutos o Terraria fechar sozinho antes de pedir (a atualização feita de dentro do jogo)
#   o resto          o %command% das opções de inicialização da Steam: o jogo que ela abriria
# Numa versão do Terraria diferente da testada, o patch e todos os plugins são testados numa cópia antes de instalar.
# Nenhuma janela fica esperando: o que der errado aparece numa caixa de aviso do Windows.
# Só o %command% da Steam vem solto; o resto sempre pelo nome.
[CmdletBinding(PositionalBinding = $false)]
param([string]$Jogo, [string]$Salvos, [switch]$SemSteam, [switch]$SemPerguntas, [switch]$Jogar, [string]$AreaDeTrabalho,
    [switch]$SemAbrir, [string]$PastaSteam, [switch]$JogoPodeEstarAberto, [switch]$EsperarJogo, [Parameter(ValueFromRemainingArguments = $true)] [string[]]$Comando)

$ErrorActionPreference = 'Stop'

# Os acentos certos em qualquer janela de console.
try { [Console]::OutputEncoding = [Text.Encoding]::UTF8 } catch { }

Add-Type -AssemblyName System.Windows.Forms

if ($PSVersionTable.PSVersion.Major -lt 5)
{
    [System.Windows.Forms.MessageBox]::Show('Este instalador precisa do Windows 10 ou 11. Instale pelo TerrariaPatcher.exe, como no README.',
        'Mod menu do Terraria') | Out-Null
    exit 2
}

# A versão do Terraria para a qual estes plugins foram feitos.
$Versao = '1.4.6.2'
$SteamApp = 105600

# Quantos pontos do jogo o patch liga ao carregador de plugins. Menos que isso numa versão nova quer dizer que o jogo
# mudou onde o patch mexe.
$GanchosEsperados = 35

$aqui = $PSScriptRoot
$patcher = Join-Path $aqui 'TerrariaPatcher'

# O Windows marca como "baixado da internet" tudo que sai de um .zip baixado, e o .NET se recusa a carregar o
# TerrariaPatcher.exe marcado assim (0x80131515, "Operação sem suporte"). A marca sai de tudo que veio no pacote.
try { Get-ChildItem -LiteralPath $aqui -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue } catch { }


function Dizer([string]$texto, [string]$cor = 'Gray')
{
    Write-Host $texto -ForegroundColor $cor
    try { Add-Content -LiteralPath (Join-Path $env:TEMP 'terraria-mod-menu-atualizar.log') -Value $texto -Encoding UTF8 } catch { }
}

# Uma caixa de aviso do Windows, que some no OK. Assim nenhuma janela de console fica aberta esperando.
function Avisar([string]$texto, [string]$tipo = 'Information')
{
    if ($SemPerguntas) { return }
    [System.Windows.Forms.MessageBox]::Show($texto, 'Mod menu do Terraria', 'OK', $tipo) | Out-Null
}

# O jogo que a Steam pediu pelas opções de inicialização, se foi ela quem chamou.
function Jogo-Da-Steam
{
    if ($Comando -and $Comando.Count -gt 0 -and $Comando[0] -like '*.exe' -and (Test-Path -LiteralPath $Comando[0])) { return $Comando[0] }
    return $null
}

function Abrir-Jogo
{
    if ($SemSteam -or $SemAbrir) { return }

    $pedido = Jogo-Da-Steam
    if ($pedido)
    {
        # Abre o próprio jogo, sem passar pela Steam de novo, e espera ele fechar, escondido, para a Steam contar o
        # tempo de jogo como sempre.
        $abrir = @{ FilePath = $pedido; WorkingDirectory = (Split-Path -Parent $pedido); PassThru = $true }
        $resto = @($Comando | Select-Object -Skip 1)
        if ($resto.Count -gt 0) { $abrir.ArgumentList = $resto }

        $processo = Start-Process @abrir
        $processo.WaitForExit()
        return
    }

    Dizer 'Abrindo o Terraria pela Steam...'
    Start-Process -FilePath 'explorer.exe' -ArgumentList ('steam://rungameid/' + $SteamApp)
}

function Parar([string]$texto)
{
    Dizer $texto 'Red'

    # Quem queria jogar joga, mesmo sem o mod.
    if ($Jogar) { $texto += "`n`nO Terraria vai abrir sem o mod." }
    Avisar $texto 'Error'

    if ($Jogar) { Abrir-Jogo }
    exit 2
}

# Um erro que ninguém previu também aparece numa caixa de aviso, com o que foi e em que linha, em vez de a janela
# sumir sem mostrar nada. O código 1 fica para quando o próprio PowerShell não consegue rodar este arquivo, e aí o
# .bat segura a janela aberta.
trap
{
    $onde = ''
    if ($_.InvocationInfo -and $_.InvocationInfo.ScriptLineNumber -gt 0) { $onde = ' (linha ' + $_.InvocationInfo.ScriptLineNumber + ')' }

    $registro = Join-Path $env:TEMP 'terraria-mod-menu-atualizar.log'
    Dizer ('Erro inesperado: ' + $_.Exception.Message + $onde) 'Red'
    try { Dizer ($_ | Out-String) } catch { }

    try
    {
        Avisar ("Algo deu errado na instalação:`n`n" + $_.Exception.Message + $onde + "`n`nO passo a passo fica em " +
            $registro + '. Mande esse arquivo para quem te passou o mod.') 'Error'
    }
    catch { }

    if ($Jogar) { try { Abrir-Jogo } catch { } }
    exit 3
}

# O TerrariaPatcher é um programa de 32 bits, e o Windows só deixa usar o código dele de um PowerShell de 32 bits.
$ps32 = Join-Path $env:windir 'SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path -LiteralPath $ps32)) { $ps32 = Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe' }

function Repetir([switch]$ComoAdmin, [string]$pasta)
{
    $lista = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + $PSCommandPath + '"'))
    if ($pasta) { $lista += @('-Jogo', ('"' + $pasta + '"')) }
    if ($Salvos) { $lista += @('-Salvos', ('"' + $Salvos + '"')) }
    if ($SemSteam) { $lista += '-SemSteam' }
    if ($SemPerguntas) { $lista += '-SemPerguntas' }
    if ($Jogar) { $lista += '-Jogar' }
    if ($AreaDeTrabalho) { $lista += @('-AreaDeTrabalho', ('"' + $AreaDeTrabalho + '"')) }
    if ($PastaSteam) { $lista += @('-PastaSteam', ('"' + $PastaSteam + '"')) }
    if ($JogoPodeEstarAberto) { $lista += '-JogoPodeEstarAberto' }
    if ($EsperarJogo) { $lista += '-EsperarJogo' }

    if ($ComoAdmin)
    {
        # Para jogar, a instalação como administrador só põe o mod de volta, e o jogo abre daqui, como a pessoa.
        if ($Jogar -or $SemAbrir) { $lista += '-SemAbrir' }

        try
        {
            # O launcher ao lado, quando já existe, pede o "Sim" e roda isto escondido, sem janela de console.
            $ajudante = Join-Path (Split-Path -Parent $PSCommandPath) 'Zenite.exe'
            if (Test-Path -LiteralPath $ajudante)
            {
                $andamento = Join-Path $env:TEMP 'zenite-andamento.txt'
                $pelo = @('--admin', ('"' + $andamento + '"')) + @($lista | Select-Object -Skip 4)
                $processo = Start-Process -FilePath $ajudante -ArgumentList $pelo -Verb RunAs -PassThru
            }
            else
            {
                $processo = Start-Process -FilePath $ps32 -ArgumentList $lista -Verb RunAs -PassThru
            }

            if ($Jogar) { $processo.WaitForExit() }
        }
        catch
        {
            Parar 'Sem permissão de administrador, não dá para mudar a pasta do Terraria. Rode de novo e clique em Sim.'
        }

        if ($Jogar) { Abrir-Jogo }
        exit 0
    }

    if ($SemAbrir) { $lista += '-SemAbrir' }
    foreach ($parte in $Comando) { $lista += ('"' + $parte + '"') }

    $processo = Start-Process -FilePath $ps32 -ArgumentList $lista -NoNewWindow -Wait -PassThru
    exit $processo.ExitCode
}

if ([IntPtr]::Size -ne 4) { Repetir -pasta $Jogo }

Dizer 'Mod menu do Terraria: instalar ou atualizar' 'Cyan'
Dizer ''

if (-not (Test-Path -LiteralPath (Join-Path $patcher 'TerrariaPatcher.exe')))
{
    Parar 'Não achei a pasta TerrariaPatcher ao lado deste arquivo. Extraia o .zip inteiro e rode de novo.'
}

# Onde a Steam pôs o Terraria.
function Achar-Jogo
{
    $bibliotecas = New-Object System.Collections.Generic.List[string]

    $steam = $null
    try { $steam = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath } catch { }

    if ($steam)
    {
        $steam = $steam -replace '/', '\'
        $bibliotecas.Add($steam)

        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf)
        {
            foreach ($achado in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"'))
            {
                $bibliotecas.Add(($achado.Groups[1].Value -replace '\\\\', '\'))
            }
        }
    }

    # Onde o instalador da Steam diz que ela está, para todos os usuários do PC.
    foreach ($chave in 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam')
    {
        try { $bibliotecas.Add((Get-ItemProperty -Path $chave -ErrorAction Stop).InstallPath) } catch { }
    }

    $bibliotecas.Add((Join-Path ${env:ProgramFiles(x86)} 'Steam'))
    $bibliotecas.Add((Join-Path $env:ProgramFiles 'Steam'))

    # As bibliotecas que as pessoas costumam criar em outros discos.
    foreach ($disco in [IO.DriveInfo]::GetDrives())
    {
        if ($disco.DriveType -ne 'Fixed' -or -not $disco.IsReady) { continue }

        foreach ($nome in 'SteamLibrary', 'Steam', 'Games\Steam', 'Program Files (x86)\Steam', 'Program Files\Steam')
        {
            $bibliotecas.Add((Join-Path $disco.RootDirectory.FullName $nome))
        }
    }

    foreach ($biblioteca in $bibliotecas)
    {
        if (-not $biblioteca) { continue }
        $pasta = Join-Path $biblioteca 'steamapps\common\Terraria'
        if (Test-Path -LiteralPath (Join-Path $pasta 'Terraria.exe')) { return (Resolve-Path -LiteralPath $pasta).Path }
    }

    return $null
}

if (-not $Jogo -and (Jogo-Da-Steam)) { $Jogo = Split-Path -Parent (Jogo-Da-Steam) }
if (-not $Jogo) { $Jogo = Achar-Jogo }

if (-not $Jogo -or -not (Test-Path -LiteralPath (Join-Path $Jogo 'Terraria.exe')))
{
    Dizer 'Não achei o Terraria da Steam sozinho.' 'Yellow'
    if ($SemPerguntas) { Parar 'Sem a pasta do Terraria, não dá para continuar.' }

    $escolha = New-Object System.Windows.Forms.FolderBrowserDialog
    $escolha.Description = 'Não achei o Terraria sozinho. Escolha a pasta do Terraria (a que tem o Terraria.exe).'
    if ($escolha.ShowDialog() -ne 'OK') { Parar 'Sem a pasta do Terraria, não dá para continuar.' }

    $Jogo = $escolha.SelectedPath
    if (-not (Test-Path -LiteralPath (Join-Path $Jogo 'Terraria.exe'))) { Parar 'Essa pasta não tem o Terraria.exe.' }
}

$Jogo = (Resolve-Path -LiteralPath $Jogo).Path
Dizer ('Terraria em: ' + $Jogo)

# A cópia que o atalho usa fica na pasta do jogo, em "Mod menu", e só ela pode rodar de lá.
$copiaDoAtalho = Join-Path $Jogo 'Mod menu'
$daCopia = $aqui.TrimEnd('\') -eq $copiaDoAtalho.TrimEnd('\')

if (-not $daCopia -and ($aqui.TrimEnd('\') + '\').StartsWith($Jogo.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase))
{
    Parar 'Esta pasta está dentro da pasta do Terraria. Extraia o .zip em outro lugar, como a Área de Trabalho, e rode de lá.'
}

[Reflection.Assembly]::LoadFrom((Join-Path $patcher 'Mono.Cecil.dll')) | Out-Null
$codigo = [Reflection.Assembly]::LoadFrom((Join-Path $patcher 'TerrariaPatcher.exe'))

# A versão de um Terraria.exe e se ele já tem o patch.
function Ler-Exe([string]$caminho)
{
    $exe = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($caminho)
    try
    {
        $comPatch = @($exe.MainModule.AssemblyReferences | Where-Object { $_.Name -like 'PluginLoader*' }).Count -gt 0
        return [pscustomobject]@{ Versao = $exe.Name.Version.ToString(); ComPatch = $comPatch }
    }
    finally
    {
        $exe.Dispose()
    }
}

# Lê as mesmas opções que o TerrariaPatcher.exe usaria.
function Ler-Ini([string]$caminho)
{
    $ini = @{}
    $secao = ''

    foreach ($linha in (Get-Content -LiteralPath $caminho))
    {
        $linha = $linha.Trim()
        if ($linha -match '^\[(.+)\]$') { $secao = $Matches[1]; $ini[$secao] = [ordered]@{}; continue }
        if ($secao -and $linha -match '^([^=]+)=(.*)$') { $ini[$secao][$Matches[1].Trim()] = $Matches[2].Trim() }
    }

    return $ini
}

$ini = Ler-Ini (Join-Path $patcher 'TerrariaPatcher.ini')
$tipo = $codigo.GetType('TerrariaPatcher.TerrariaDetails')
$opcoes = $tipo.GetConstructor([Type[]]@()).Invoke(@())

# Os nomes do arquivo e os do código não são sempre iguais.
$nomes = @{
    DisplayTime = 'DisplayTime'; RemoveRodOfDiscordBuff = 'RemoveDiscordBuff'; RemovePotionSickness = 'RemovePotionSickness'
    RemoveManaCosts = 'RemoveManaCost'; RemoveAnglerQuestLimit = 'RemoveAnglerQuestLimit'; RemoveDrowning = 'RemoveDrowning'
    AlwaysAllowRespawnSkip = 'AlwaysAllowRespawnSkip'; OneHitKill = 'OneHitKill'; InfiniteAmmo = 'InfiniteAmmo'
    PermanentWings = 'PermanentWings'; InfiniteCloudJumps = 'InfiniteCloudJumps'; FunctionalSocialSlots = 'FunctionalSocialSlots'
    UnlockAllAccessorySlots = 'UnlockAllAccessorySlots'; MaxCraftingRange = 'MaxCraftingRange'; SteamFixEnabled = 'SteamFix'
    Plugins = 'Plugins'
}

foreach ($par in $nomes.GetEnumerator())
{
    if ($ini['General'] -and $ini['General'].Contains($par.Key))
    {
        $tipo.GetField($par.Value).SetValue($opcoes, [bool]::Parse($ini['General'][$par.Key]))
    }
}

if ($ini['Spawning'])
{
    if ($ini['Spawning'].Contains('SpawnRateVoodoo')) { $tipo.GetField('SpawnRateVoodoo').SetValue($opcoes, [int]$ini['Spawning']['SpawnRateVoodoo']) }
    if ($ini['Spawning'].Contains('TreasureBagsDropAll')) { $tipo.GetField('BossBagsDropAllLoot').SetValue($opcoes, [bool]::Parse($ini['Spawning']['TreasureBagsDropAll'])) }
}

if ($ini['Healing'])
{
    $cultura = [Globalization.CultureInfo]::InvariantCulture
    if ($ini['Healing'].Contains('VampiricKnivesHealingRate')) { $tipo.GetField('VampiricHealing').SetValue($opcoes, [float]::Parse($ini['Healing']['VampiricKnivesHealingRate'], $cultura)) }
    if ($ini['Healing'].Contains('SpectreHealingRate')) { $tipo.GetField('SpectreHealing').SetValue($opcoes, [float]::Parse($ini['Healing']['SpectreHealingRate'], $cultura)) }
}

if ($ini['PermanentBuffs'] -and $ini['PermanentBuffs']['List'])
{
    $buffs = $tipo.GetField('PermanentBuffs').GetValue($opcoes)
    foreach ($buff in ($ini['PermanentBuffs']['List'] -split ',')) { if ($buff.Trim()) { $buffs.Add([int]$buff.Trim()) } }
}

if (-not $tipo.GetField('Plugins').GetValue($opcoes)) { Parar 'O TerrariaPatcher.ini deste pacote está sem os plugins. Baixe o pacote de novo.' }

# O código do patch procura o PluginLoader.XNA.dll na pasta atual e mostra os erros numa janela.
[IO.Directory]::SetCurrentDirectory($patcher)
$programa = $codigo.GetType('TerrariaPatcher.Program')
$programa.GetField('AssemblyName', [Reflection.BindingFlags]'Static,NonPublic,Public').SetValue($null, 'TerrariaPatcher')

# Os pontos do jogo que um Terraria.exe com patch liga ao carregador de plugins.
function Contar-Ganchos([string]$caminho)
{
    $exe = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($caminho)
    try
    {
        $nomes = @{}
        foreach ($membro in $exe.MainModule.GetMemberReferences())
        {
            if ($membro.DeclaringType -and $membro.DeclaringType.FullName -eq 'PluginLoader.Loader') { $nomes[$membro.Name] = $true }
        }

        return $nomes.Count
    }
    finally
    {
        $exe.Dispose()
    }
}

# Faz numa pasta temporária o que o jogo faria: aplica o patch numa cópia do Terraria.exe e compila todos os plugins
# contra ela, como o carregador de plugins faz ao abrir o jogo. Devolve o que deu errado, ou nada se passou.
function Testar-Versao([string]$original)
{
    $pasta = Join-Path $env:TEMP ('mod-menu-teste-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $pasta | Out-Null

    try
    {
        $copia = Join-Path $pasta 'Original.exe'
        $saida = Join-Path $pasta 'Terraria.exe'
        Copy-Item -LiteralPath $original -Destination $copia

        try
        {
            $codigo.GetType('TerrariaPatcher.Terraria').GetMethod('Patch').Invoke($null,
                [object[]]@([string]$copia, [string]$saida, $opcoes.PSObject.BaseObject)) | Out-Null
        }
        catch
        {
            return ('o patch deu erro (' + $_.Exception.GetBaseException().Message + ')')
        }

        if (-not (Test-Path -LiteralPath $saida)) { return 'o patch não terminou' }

        $ganchos = Contar-Ganchos $saida
        if ($ganchos -lt $GanchosEsperados)
        {
            return ('o patch só achou ' + $ganchos + ' dos ' + $GanchosEsperados + ' pontos do jogo que ele usa')
        }

        # Duas bibliotecas que o jogo leva dentro dele, e que os plugins usam.
        $dentro = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($copia)
        try
        {
            foreach ($par in @(@('Terraria.Libraries.ReLogic.ReLogic.dll', 'ReLogic.dll'),
                               @('Terraria.Libraries.JSON.NET.Newtonsoft.Json.dll', 'Newtonsoft.Json.dll')))
            {
                $recurso = $dentro.MainModule.Resources | Where-Object { $_.Name -eq $par[0] } | Select-Object -First 1
                if (-not $recurso) { return ('o jogo não traz mais a biblioteca ' + $par[1]) }
                [IO.File]::WriteAllBytes((Join-Path $pasta $par[1]), $recurso.GetResourceData())
            }
        }
        finally
        {
            $dentro.Dispose()
        }

        # O XNA, que a Steam instala junto com o Terraria.
        $gac = Join-Path $env:windir 'Microsoft.NET\assembly\GAC_32'
        $xna = @(Get-ChildItem -LiteralPath $gac -Recurse -Filter 'Microsoft.Xna.Framework*.dll' -ErrorAction SilentlyContinue |
            ForEach-Object { $_.FullName })
        if ($xna.Count -eq 0) { return 'faltam as bibliotecas do XNA no Windows, que a Steam instala com o Terraria' }

        $referencias = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll',
            'Microsoft.CSharp.dll', $saida, (Join-Path $patcher 'PluginLoader.XNA.dll'), (Join-Path $pasta 'ReLogic.dll'),
            (Join-Path $pasta 'Newtonsoft.Json.dll')) + $xna

        $origem = Join-Path $patcher 'Plugins'
        $fontes = @(Get-ChildItem -LiteralPath (Join-Path $origem 'Shared') -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })
        foreach ($arquivo in Get-ChildItem -LiteralPath $origem -Filter '*.cs' -File)
        {
            $nome = $arquivo.BaseName
            if ($ini['ActivePlugins'] -and $ini['ActivePlugins'].Contains($nome) -and $ini['ActivePlugins'][$nome] -ne 'True') { continue }
            $fontes += $arquivo.FullName
        }

        # O mesmo compilador de C# do Windows que o carregador de plugins usa dentro do jogo.
        $compilador = New-Object Microsoft.CSharp.CSharpCodeProvider
        $parametros = New-Object System.CodeDom.Compiler.CompilerParameters
        $parametros.GenerateExecutable = $false
        $parametros.GenerateInMemory = $false
        $parametros.OutputAssembly = Join-Path $pasta 'Plugins.dll'
        $parametros.CompilerOptions = '/optimize /platform:x86'
        foreach ($referencia in $referencias) { [void]$parametros.ReferencedAssemblies.Add($referencia) }

        $resultado = $compilador.CompileAssemblyFromFile($parametros, [string[]]$fontes)
        $erros = @($resultado.Errors | Where-Object { -not $_.IsWarning })

        if ($erros.Count -gt 0)
        {
            foreach ($erro in ($erros | Select-Object -First 5))
            {
                try { Add-Content -LiteralPath (Join-Path $env:TEMP 'terraria-mod-menu-atualizar.log') -Encoding UTF8 -Value (
                    [IO.Path]::GetFileName($erro.FileName) + '(' + $erro.Line + '): ' + $erro.ErrorText) } catch { }
            }

            $primeiro = $erros[0]
            return ('os plugins não compilam nele: ' + $erros.Count + ' erro(s), o primeiro em ' +
                    [IO.Path]::GetFileName($primeiro.FileName) + ': ' + $primeiro.ErrorText)
        }

        return $null
    }
    finally
    {
        [IO.Directory]::SetCurrentDirectory($patcher)
        try { Remove-Item -LiteralPath $pasta -Recurse -Force -ErrorAction Stop } catch { }
    }
}

# Pelo atalho: com o mod no lugar, só abre o jogo, sem pedir nada.
if ($Jogar)
{
    $estado = $null
    try { $estado = Ler-Exe (Join-Path $Jogo 'Terraria.exe') } catch { }

    if ($estado -and $estado.ComPatch -and (Test-Path -LiteralPath (Join-Path $Jogo 'PluginLoader.XNA.dll')) -and
        (Test-Path -LiteralPath (Join-Path $Jogo 'Plugins')))
    {
        Abrir-Jogo
        exit 0
    }

    Dizer 'A Steam atualizou o Terraria e o mod saiu. Colocando de volta...' 'Yellow'
}

# Os personagens, os mundos e a Área de Trabalho são os de quem abriu, e não os da conta que autorizar o administrador.
if (-not $Salvos) { $Salvos = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games\Terraria' }
if (-not $AreaDeTrabalho) { $AreaDeTrabalho = [Environment]::GetFolderPath('Desktop') }

# A pasta da Steam fica em Arquivos de Programas, que só um administrador pode mudar.
$teste = Join-Path $Jogo ('.mod-menu-teste-' + [guid]::NewGuid().ToString('N'))
try
{
    [IO.File]::WriteAllText($teste, '')
    Remove-Item -LiteralPath $teste -Force
}
catch
{
    Dizer 'Pedindo permissão de administrador para mudar a pasta do Terraria...' 'Yellow'
    Repetir -ComoAdmin -pasta $Jogo
}

# O jogo não pode estar aberto. Pedida de dentro do jogo, a atualização espera ele salvar e fechar.
if ($EsperarJogo -and -not $JogoPodeEstarAberto)
{
    Dizer 'Esperando o Terraria fechar...' 'Yellow'
    $limite = (Get-Date).AddMinutes(2)
    while ((Get-Process -Name 'Terraria', 'TerrariaServer' -ErrorAction SilentlyContinue) -and (Get-Date) -lt $limite) { Start-Sleep -Milliseconds 500 }
}

while (-not $JogoPodeEstarAberto -and (Get-Process -Name 'Terraria', 'TerrariaServer' -ErrorAction SilentlyContinue))
{
    if ($SemPerguntas) { Parar 'O Terraria está aberto. Feche e rode de novo.' }

    $resposta = [System.Windows.Forms.MessageBox]::Show('O Terraria está aberto. Feche o jogo e clique em OK.',
        'Mod menu do Terraria', 'OKCancel', 'Warning')
    if ($resposta -ne 'OK') { exit 2 }

}

$exe = Join-Path $Jogo 'Terraria.exe'
$bak = $exe + '.bak'

# O patch sempre parte do Terraria.exe original, sem patch.
$atual = Ler-Exe $exe
$original = $null

if (-not $atual.ComPatch)
{
    $original = $exe
}
elseif (Test-Path -LiteralPath $bak)
{
    # Só serve a cópia da mesma versão do jogo que está instalado.
    try { $copia = Ler-Exe $bak } catch { $copia = $null }
    if ($copia -and -not $copia.ComPatch -and $copia.Versao -eq $atual.Versao) { $original = $bak }
}

if (-not $original)
{
    if ($SemSteam) { Parar 'O Terraria.exe já tem patch e não há uma cópia original certa. Seria preciso verificar os arquivos pela Steam.' }

    Dizer ''
    Dizer 'O Terraria.exe já tem patch. Pedindo à Steam para baixar o original (verificar integridade dos arquivos)...' 'Yellow'
    Dizer 'Se a Steam mostrar uma janela, deixe ela terminar.'
    Start-Process -FilePath 'explorer.exe' -ArgumentList ('steam://validate/' + $SteamApp)

    $limite = (Get-Date).AddMinutes(20)
    $tamanho = -1
    $igual = 0

    while ($true)
    {
        if ((Get-Date) -gt $limite) { Parar 'A Steam não trouxe o Terraria.exe original em 20 minutos. Verifique a integridade pela Steam e rode de novo.' }
        Start-Sleep -Seconds 3

        try
        {
            $agora = Ler-Exe $exe
            $novo = (Get-Item -LiteralPath $exe).Length
        }
        catch
        {
            continue
        }

        if ($agora.ComPatch) { continue }

        # Espera o arquivo parar de mudar antes de usar.
        if ($novo -eq $tamanho) { $igual++ } else { $igual = 0; $tamanho = $novo }
        if ($igual -lt 3) { continue }

        $original = $exe
        break
    }

    Dizer 'A Steam trouxe o original.' 'Green'
}

# O XNA 4.0, que o Terraria usa e o patch precisa ler. A Steam só o instala quando o jogo abre pela primeira vez, então
# quem instala o mod antes de abrir o jogo fica sem ele. O instalador dele vem na pasta do jogo.
function Tem-Xna
{
    $gac = Join-Path $env:windir 'Microsoft.NET\assembly\GAC_32\Microsoft.Xna.Framework.Graphics'
    return @(Get-ChildItem -LiteralPath $gac -Recurse -Filter 'Microsoft.Xna.Framework.Graphics.dll' -ErrorAction SilentlyContinue).Count -gt 0
}

if (-not (Tem-Xna))
{
    $msi = Join-Path $Jogo 'xnafx40_redist.msi'
    if (-not (Test-Path -LiteralPath $msi))
    {
        Parar ('Falta o XNA 4.0 no Windows, que o Terraria precisa. Abra o Terraria uma vez pela Steam (ela instala) ' +
               'e rode o instalador do mod de novo. O jogo não foi mudado.')
    }

    Dizer ''
    Dizer 'Falta o XNA 4.0 no Windows, que o Terraria precisa. Instalando o que vem na pasta do jogo...' 'Yellow'
    Dizer 'Se o Windows pedir permissão, clique em Sim.' 'Yellow'

    try
    {
        Start-Process -FilePath (Join-Path $env:windir 'System32\msiexec.exe') -ArgumentList @('/package', ('"' + $msi + '"'), '/passive') -Verb RunAs -Wait
    }
    catch
    {
    }

    if (-not (Tem-Xna))
    {
        Parar ('O XNA 4.0 não foi instalado. Abra o Terraria uma vez pela Steam, ou rode o arquivo xnafx40_redist.msi ' +
               'da pasta do jogo, e depois rode o instalador do mod de novo. O jogo não foi mudado.')
    }

    Dizer 'XNA 4.0 instalado.' 'Green'
}

$versaoJogo = (Ler-Exe $original).Versao

# Numa versão do Terraria que este pacote não conhece, tudo é testado numa cópia antes de mexer no jogo.
if ($versaoJogo -ne $Versao)
{
    Dizer ''
    Dizer ('O seu Terraria está na versão ' + $versaoJogo + ', e este pacote foi testado na ' + $Versao + '.') 'Yellow'
    Dizer 'Testando se o mod funciona nela, numa cópia. Leva até um minuto...' 'Yellow'

    $problema = Testar-Versao $original
    if ($problema)
    {
        Parar ('O mod ainda não funciona no Terraria ' + $versaoJogo + ': ' + $problema +
               '. O jogo não foi mudado e abre normal, sem o menu. Espere sair uma versão nova do mod.')
    }

    Dizer ('Funciona! O patch e todos os plugins passaram no Terraria ' + $versaoJogo + '.') 'Green'
}

# Qual versão do mod este pacote é, e qual está instalada. Só o Full tem o GodMode.cs. Uma instalação antiga, de
# antes da marca, é reconhecida pelos plugins que deixou.
function Edicao-Dos-Plugins([string]$pasta)
{
    if (-not (Test-Path -LiteralPath $pasta)) { return $null }
    if (Test-Path -LiteralPath (Join-Path $pasta 'GodMode.cs')) { return 'Full' }
    if (@(Get-ChildItem -LiteralPath $pasta -Filter '*.cs' -File).Count -gt 0) { return 'Light' }
    return $null
}

$edicao = Edicao-Dos-Plugins (Join-Path $patcher 'Plugins')
if (-not $edicao) { Parar 'A pasta TerrariaPatcher deste pacote está sem os plugins. Baixe o pacote de novo.' }

$marca = Join-Path $Jogo 'ZeniteEdicao.txt'
$instalada = $null
if (Test-Path -LiteralPath $marca) { $instalada = (Get-Content -LiteralPath $marca -TotalCount 1).Trim() }
if ($instalada -ne 'Light' -and $instalada -ne 'Full') { $instalada = Edicao-Dos-Plugins (Join-Path $Jogo 'Plugins') }

Dizer ('Instalando o mod ' + $edicao + ($(if ($instalada -and $instalada -ne $edicao) { ' no lugar do ' + $instalada } else { '' })) + '.')

# Guarda os personagens, os mundos e os plugins antigos antes de mexer em qualquer coisa.
$documentos = if ($Salvos) { $Salvos } else { Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'My Games\Terraria' }
$guardar = Join-Path $documentos ('Backup do mod menu\' + (Get-Date -Format 'yyyy-MM-dd HH-mm-ss'))
New-Item -ItemType Directory -Force -Path $guardar | Out-Null

foreach ($pasta in 'Players', 'Worlds')
{
    $de = Join-Path $documentos $pasta
    if (Test-Path -LiteralPath $de) { Copy-Item -LiteralPath $de -Destination $guardar -Recurse -Force }
}

$plugins = Join-Path $Jogo 'Plugins'
if (Test-Path -LiteralPath $plugins)
{
    Copy-Item -LiteralPath $plugins -Destination (Join-Path $guardar 'Plugins antigos') -Recurse -Force
}

Dizer ('Cópia dos personagens, mundos e plugins antigos em: ' + $guardar) 'Green'

# O original fica como Terraria.exe.bak, de onde o patch é feito.
if ($original -ne $bak) { Copy-Item -LiteralPath $original -Destination $bak -Force }

Dizer ''
Dizer 'Aplicando o patch...'

try
{
    $codigo.GetType('TerrariaPatcher.Terraria').GetMethod('Patch').Invoke($null, [object[]]@([string]$bak, [string]$exe, $opcoes.PSObject.BaseObject)) | Out-Null
}
catch
{
    Copy-Item -LiteralPath $bak -Destination $exe -Force
    Parar ('O patch deu erro, e o Terraria voltou ao original: ' + $_.Exception.GetBaseException().Message)
}

$pronto = Ler-Exe $exe
if (-not $pronto.ComPatch -or $pronto.Versao -ne $versaoJogo)
{
    Copy-Item -LiteralPath $bak -Destination $exe -Force
    Parar 'O patch não ficou certo, e o Terraria voltou ao original. Tente instalar pelo TerrariaPatcher.exe, como no README.'
}

Dizer 'Patch aplicado.' 'Green'

# O carregador de plugins vai ao lado do jogo. Cópias antigas destes dois arquivos atrapalham o jogo.
foreach ($velho in 'Newtonsoft.Json.dll', 'ReLogic.dll')
{
    $caminho = Join-Path $Jogo $velho
    if (Test-Path -LiteralPath $caminho) { Remove-Item -LiteralPath $caminho -Force }
}

Copy-Item -LiteralPath (Join-Path $patcher 'PluginLoader.XNA.dll') -Destination $Jogo -Force

# Plugins novos no lugar dos antigos. Na mesma versão, os ajustes do Plugins.ini e do ZeniteMenu.ini não mudam.
if (Test-Path -LiteralPath $plugins) { Remove-Item -LiteralPath $plugins -Recurse -Force }
New-Item -ItemType Directory -Path $plugins | Out-Null

$origem = Join-Path $patcher 'Plugins'
Copy-Item -LiteralPath (Join-Path $origem 'Shared') -Destination $plugins -Recurse -Force

$quantos = 0
foreach ($arquivo in Get-ChildItem -LiteralPath $origem -Filter '*.cs' -File)
{
    $nome = $arquivo.BaseName
    if ($ini['ActivePlugins'] -and $ini['ActivePlugins'].Contains($nome) -and $ini['ActivePlugins'][$nome] -ne 'True') { continue }

    Copy-Item -LiteralPath $arquivo.FullName -Destination $plugins -Force
    $pasta = Join-Path $origem $nome
    if (Test-Path -LiteralPath $pasta) { Copy-Item -LiteralPath $pasta -Destination $plugins -Recurse -Force }
    $quantos++
}

Dizer ($quantos.ToString() + ' plugins copiados.') 'Green'

# Os ajustes de cada versão: o que está ligado, o menu, as missões e os baús da Pilha Rápida.
$ajustes = @('Plugins.ini', 'ZeniteMenu.ini', 'ItemConfig.ini')
$guardados = Join-Path $Jogo 'Ajustes do mod'

if ($instalada -and $instalada -ne $edicao)
{
    $saida = Join-Path $guardados $instalada
    New-Item -ItemType Directory -Force -Path $saida | Out-Null

    foreach ($nome in $ajustes)
    {
        $atual = Join-Path $Jogo $nome
        $copia = Join-Path $saida $nome

        if (Test-Path -LiteralPath $atual)
        {
            Copy-Item -LiteralPath $atual -Destination $copia -Force
            Remove-Item -LiteralPath $atual -Force
        }
        elseif (Test-Path -LiteralPath $copia)
        {
            Remove-Item -LiteralPath $copia -Force
        }
    }

    Dizer ('Os ajustes do ' + $instalada + ' ficaram guardados para quando você voltar para ele.') 'Green'

    $volta = Join-Path $guardados $edicao
    if (Test-Path -LiteralPath $volta)
    {
        foreach ($nome in $ajustes)
        {
            $copia = Join-Path $volta $nome
            if (Test-Path -LiteralPath $copia) { Copy-Item -LiteralPath $copia -Destination (Join-Path $Jogo $nome) -Force }
        }

        Dizer ('Os ajustes do ' + $edicao + ' voltaram como você deixou.') 'Green'
    }
    else
    {
        Dizer ('Primeira vez do ' + $edicao + ' aqui: ele começa com tudo desligado.') 'Green'
    }
}

Set-Content -LiteralPath $marca -Value $edicao -Encoding ASCII

# Uma cópia deste instalador na pasta do jogo, para o atalho, que assim não depende do .zip baixado.
if (-not $daCopia)
{
    # O launcher pode estar aberto, esperando esta instalação: o Zenite.exe dele fica, e é trocado mais abaixo.
    if (Test-Path -LiteralPath $copiaDoAtalho)
    {
        Get-ChildItem -LiteralPath $copiaDoAtalho -Force | Where-Object { $_.Name -notlike 'Zenite*.exe' } |
            ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force }
    }
    else
    {
        New-Item -ItemType Directory -Path $copiaDoAtalho | Out-Null
    }

    Copy-Item -LiteralPath $patcher -Destination $copiaDoAtalho -Recurse -Force
    Copy-Item -LiteralPath $PSCommandPath -Destination $copiaDoAtalho -Force
    foreach ($nome in 'Instalar ou atualizar.bat', 'Zenite.cs', 'Zenite.ico')
    {
        $arquivo = Join-Path $aqui $nome
        if (Test-Path -LiteralPath $arquivo) { Copy-Item -LiteralPath $arquivo -Destination $copiaDoAtalho -Force }
    }
}

# O Jogar.exe: um programa sem console, feito aqui com o compilador de C# do Windows, que chama esta cópia sem janela
# nenhuma, qualquer que seja o terminal padrão do Windows, e fecha na hora. A Steam e o atalho usam ele.
$lancador = Join-Path $copiaDoAtalho 'Jogar.exe'

function Criar-Lancador
{
    $fonte = @'
using System;
using System.Diagnostics;
using System.IO;
using System.Text;

static class Jogar
{
    // Chama o atualizar.ps1 ao lado, sem janela, com o que a Steam passou (o %command%), e fecha.
    [STAThread]
    static int Main(string[] args)
    {
        var aqui = AppDomain.CurrentDomain.BaseDirectory;
        var windows = Environment.GetEnvironmentVariable("windir");
        var powershell = Path.Combine(windows, @"SysWOW64\WindowsPowerShell\v1.0\powershell.exe");
        if (!File.Exists(powershell)) powershell = Path.Combine(windows, @"System32\WindowsPowerShell\v1.0\powershell.exe");

        var linha = new StringBuilder("-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(aqui, "atualizar.ps1") + "\" -Jogar");
        foreach (var parte in args) linha.Append(" \"").Append(parte.Replace("\"", "\\\"")).Append('"');

        var inicio = new ProcessStartInfo(powershell, linha.ToString());
        inicio.UseShellExecute = false;
        inicio.CreateNoWindow = true;
        inicio.WorkingDirectory = aqui;
        Process.Start(inicio);
        return 0;
    }
}
'@

    $compilador = New-Object Microsoft.CSharp.CSharpCodeProvider
    $parametros = New-Object System.CodeDom.Compiler.CompilerParameters
    $parametros.GenerateExecutable = $true
    $parametros.GenerateInMemory = $false
    $parametros.OutputAssembly = $lancador
    $parametros.CompilerOptions = '/target:winexe /optimize'
    [void]$parametros.ReferencedAssemblies.Add('System.dll')

    $resultado = $compilador.CompileAssemblyFromSource($parametros, $fonte)
    return (@($resultado.Errors | Where-Object { -not $_.IsWarning }).Count -eq 0 -and (Test-Path -LiteralPath $lancador))
}

$temLancador = Test-Path -LiteralPath $lancador
if (-not $temLancador)
{
    try { $temLancador = Criar-Lancador } catch { $temLancador = $false }
    if (-not $temLancador) { Dizer 'Não deu para criar o Jogar.exe. O atalho e a Steam vão abrir uma janela rápida ao jogar.' 'Yellow' }
}

# O launcher Zênite: a janela com a versão, as novidades e o botão Jogar. Feito aqui, como o Jogar.exe, a partir do
# Zenite.cs do pacote, para o Windows não estranhar um programa baixado. Refeito a cada instalação, que pode trazer
# um novo; se ele estiver aberto (foi ele que pediu esta atualização), o antigo só muda de nome e some depois.
$zenite = Join-Path $copiaDoAtalho 'Zenite.exe'

function Criar-Zenite
{
    $fonte = Join-Path $copiaDoAtalho 'Zenite.cs'
    if (-not (Test-Path -LiteralPath $fonte)) { return $false }

    Get-ChildItem -LiteralPath $copiaDoAtalho -Filter 'Zenite.old-*.exe' -ErrorAction SilentlyContinue |
        ForEach-Object { try { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction Stop } catch { } }

    if (Test-Path -LiteralPath $zenite)
    {
        try { Remove-Item -LiteralPath $zenite -Force -ErrorAction Stop }
        catch { Rename-Item -LiteralPath $zenite -NewName ('Zenite.old-' + [guid]::NewGuid().ToString('N') + '.exe') }
    }

    # O ícone do Zênite, que vem no pacote, ou o do próprio Terraria.
    $icone = Join-Path $copiaDoAtalho 'Zenite.ico'
    if (-not (Test-Path -LiteralPath $icone)) { try
    {
        Add-Type -AssemblyName System.Drawing
        $imagem = [System.Drawing.Icon]::ExtractAssociatedIcon($exe)
        $saida = [IO.File]::Create($icone)
        try { $imagem.Save($saida) } finally { $saida.Close() }
    }
    catch { $icone = $null } }

    $compilador = New-Object Microsoft.CSharp.CSharpCodeProvider
    $parametros = New-Object System.CodeDom.Compiler.CompilerParameters
    $parametros.GenerateExecutable = $true
    $parametros.GenerateInMemory = $false
    $parametros.OutputAssembly = $zenite
    $parametros.CompilerOptions = '/target:winexe /optimize'
    if ($icone) { $parametros.CompilerOptions += ' /win32icon:"' + $icone + '"' }
    foreach ($referencia in 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.IO.Compression.dll',
        'System.IO.Compression.FileSystem.dll') { [void]$parametros.ReferencedAssemblies.Add($referencia) }

    $resultado = $compilador.CompileAssemblyFromFile($parametros, $fonte)
    return (@($resultado.Errors | Where-Object { -not $_.IsWarning }).Count -eq 0 -and (Test-Path -LiteralPath $zenite))
}

$temZenite = $false
try { $temZenite = Criar-Zenite } catch { $temZenite = $false }
if (-not $temZenite) { Dizer 'Não deu para criar o launcher Zênite. O atalho "Terraria com mod" abre o jogo direto.' 'Yellow' }

if ($temZenite)
{
    $lugares = @()
    if ($AreaDeTrabalho -and (Test-Path -LiteralPath $AreaDeTrabalho)) { $lugares += $AreaDeTrabalho }
    # O Menu Iniciar é o de quem está nesta conta, e fica de fora nos testes.
    $programas = [Environment]::GetFolderPath('Programs')
    if (-not $SemSteam -and $programas -and (Test-Path -LiteralPath $programas)) { $lugares += $programas }

    foreach ($lugar in $lugares)
    {
        try
        {
            $atalho = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $lugar 'Zênite.lnk'))
            $atalho.TargetPath = $zenite
            $atalho.Arguments = ''
            $atalho.WorkingDirectory = $copiaDoAtalho
            $atalho.IconLocation = $zenite + ',0'
            $atalho.Description = 'O launcher do Zênite: a versão, as novidades e o botão Jogar.'
            $atalho.Save()
        }
        catch { }
    }

    # O atalho antigo faz o mesmo que o Jogar do launcher.
    if ($AreaDeTrabalho)
    {
        $antigo = Join-Path $AreaDeTrabalho 'Terraria com mod.lnk'
        if (Test-Path -LiteralPath $antigo) { Remove-Item -LiteralPath $antigo -Force -ErrorAction SilentlyContinue }
    }

    Dizer 'Atalho "Zênite" criado na Área de Trabalho e no Menu Iniciar. Use ele para jogar.' 'Green'
}

# Sem o launcher, o atalho "Terraria com mod": abre o jogo e, depois de uma atualização da Steam, põe o mod de volta antes.
if (-not $temZenite -and $AreaDeTrabalho -and (Test-Path -LiteralPath $AreaDeTrabalho))
{
    try
    {
        $atalho = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $AreaDeTrabalho 'Terraria com mod.lnk'))

        if ($temLancador)
        {
            $atalho.TargetPath = $lancador
            $atalho.Arguments = ''
        }
        else
        {
            $atalho.TargetPath = $ps32
            $atalho.Arguments = '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "' + (Join-Path $copiaDoAtalho 'atualizar.ps1') + '" -Jogar'
        }

        $atalho.WorkingDirectory = $copiaDoAtalho
        $atalho.IconLocation = $exe + ',0'
        $atalho.Description = 'Abre o Terraria com o mod menu e põe o mod de volta se a Steam atualizar o jogo.'
        $atalho.Save()
        Dizer 'Atalho "Terraria com mod" criado na Área de Trabalho. Use ele para jogar.' 'Green'
    }
    catch
    {
        Dizer 'Não deu para criar o atalho na Área de Trabalho. O mod está instalado mesmo assim.' 'Yellow'
    }
}

# As opções de inicialização da Steam: com elas, até o botão Jogar da Steam passa por aqui e põe o mod de volta
# depois de uma atualização. A linha chama o Jogar.exe, e o %command% é o jogo que a Steam abriria.
if ($temLancador)
{
    $linhaDaSteam = '"' + $lancador + '" %command%'
}
else
{
    $linhaDaSteam = '"' + $ps32 + '" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "' +
                    (Join-Path $copiaDoAtalho 'atualizar.ps1') + '" -Jogar %command%'
}

# Põe a linha nas opções do Terraria num localconfig.vdf. Devolve ok, outra (já havia outras opções, deixadas como
# estavam) ou sem (o arquivo não tem a lista de jogos).
function Gravar-Opcao([string]$arquivo)
{
    $texto = [IO.File]::ReadAllText($arquivo)
    $partes = [regex]::Matches($texto, '"((?:[^"\\]|\\.)*)"|\{|\}')

    $pilha = New-Object System.Collections.Generic.List[string]
    $chave = $null
    $temChave = $false
    $listaAbre = -1; $listaNivel = -1
    $jogoAbre = -1; $jogoNivel = -1; $jogoFechou = $false
    $valor = $null

    foreach ($parte in $partes)
    {
        if ($parte.Value -eq '{')
        {
            $pilha.Add($chave)
            $temChave = $false
            $caminho = ($pilha -join '/').ToLowerInvariant()

            if ($caminho -eq 'userlocalconfigstore/software/valve/steam/apps') { $listaAbre = $parte.Index; $listaNivel = $pilha.Count }
            elseif ($caminho -eq 'userlocalconfigstore/software/valve/steam/apps/' + $SteamApp) { $jogoAbre = $parte.Index; $jogoNivel = $pilha.Count }
            continue
        }

        if ($parte.Value -eq '}')
        {
            if ($pilha.Count -eq $jogoNivel) { $jogoFechou = $true }
            if ($pilha.Count -gt 0) { $pilha.RemoveAt($pilha.Count - 1) }
            $temChave = $false
            continue
        }

        if (-not $temChave)
        {
            $chave = $parte.Groups[1].Value
            $temChave = $true
            continue
        }

        if ($jogoAbre -ge 0 -and -not $jogoFechou -and $pilha.Count -eq $jogoNivel -and $chave -ieq 'LaunchOptions') { $valor = $parte }
        $temChave = $false
    }

    $escrita = $linhaDaSteam.Replace('\', '\\').Replace('"', '\"')

    if ($valor)
    {
        $atual = $valor.Groups[1].Value.Replace('\"', '"').Replace('\\', '\')
        if ($atual.Trim() -and $atual -notlike '*atualizar.ps1*' -and $atual -notlike '*Mod menu*Jogar.exe*') { return 'outra' }
        $novo = $texto.Substring(0, $valor.Index) + '"' + $escrita + '"' + $texto.Substring($valor.Index + $valor.Length)
    }
    elseif ($jogoAbre -ge 0)
    {
        $novo = $texto.Insert($jogoAbre + 1, "`n`t`t`t`t`t`t`"LaunchOptions`"`t`t`"" + $escrita + '"')
    }
    elseif ($listaAbre -ge 0)
    {
        $novo = $texto.Insert($listaAbre + 1, "`n`t`t`t`t`t`"" + $SteamApp + "`"`n`t`t`t`t`t{`n`t`t`t`t`t`t`"LaunchOptions`"`t`t`"" +
                $escrita + "`"`n`t`t`t`t`t}")
    }
    else
    {
        return 'sem'
    }

    $guarda = $arquivo + '.antes-do-mod'
    if (-not (Test-Path -LiteralPath $guarda)) { Copy-Item -LiteralPath $arquivo -Destination $guarda }

    [IO.File]::WriteAllText($arquivo, $novo, (New-Object Text.UTF8Encoding $false))
    return 'ok'
}

# Quando não dá para gravar, a linha vai para a área de transferência, com o caminho para colar.
function Ensinar-Opcao([string]$motivo)
{
    if (-not $SemPerguntas) { try { Set-Clipboard -Value $linhaDaSteam } catch { } }

    Dizer ('Opções de inicialização da Steam: ' + $motivo + '. A linha foi copiada para você colar.') 'Yellow'
    Avisar ('Falta um passo para o botão Jogar da Steam pôr o mod de volta sozinho depois das atualizações (' + $motivo + ').' +
            "`n`nNa Steam: botão direito no Terraria > Propriedades > Geral > Opções de inicialização > cole com Ctrl+V." +
            "`n`nA linha já está copiada. Enquanto isso, o atalho `"Zênite`" na Área de Trabalho faz o mesmo.")
}

function Configurar-Steam
{
    $steam = $PastaSteam
    if (-not $steam) { try { $steam = ((Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath) -replace '/', '\' } catch { } }
    if (-not $steam) { try { $steam = (Get-ItemProperty -Path 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -ErrorAction Stop).InstallPath } catch { } }

    $usuarios = if ($steam) { Join-Path $steam 'userdata' } else { $null }
    if (-not $usuarios -or -not (Test-Path -LiteralPath $usuarios)) { Ensinar-Opcao 'não achei as configurações da Steam'; return }

    # A Steam regrava as configurações quando fecha, por cima do que se mudar com ela aberta. Então ela fecha antes,
    # se a pessoa deixar, e abre de novo no fim.
    $reabrir = $false
    if (-not $PastaSteam -and (Get-Process -Name 'steam' -ErrorAction SilentlyContinue))
    {
        if ($Jogar -or $SemPerguntas) { Ensinar-Opcao 'a Steam estava aberta'; return }

        $resposta = [System.Windows.Forms.MessageBox]::Show(
            "Para o botão Jogar da Steam pôr o mod de volta sozinho depois das atualizações, a Steam precisa fechar por " +
            "alguns segundos enquanto eu configuro. Ela abre de novo sozinha.`n`nFechar e reabrir a Steam agora?",
            'Mod menu do Terraria', 'YesNo', 'Question')
        if ($resposta -ne 'Yes') { Ensinar-Opcao 'você preferiu não fechar a Steam agora'; return }

        Dizer 'Fechando a Steam por alguns segundos...'
        try { Start-Process -FilePath (Join-Path $steam 'steam.exe') -ArgumentList '-shutdown' } catch { }

        $limite = (Get-Date).AddSeconds(60)
        while ((Get-Process -Name 'steam' -ErrorAction SilentlyContinue) -and (Get-Date) -lt $limite) { Start-Sleep -Milliseconds 500 }

        if (Get-Process -Name 'steam' -ErrorAction SilentlyContinue) { Ensinar-Opcao 'a Steam não fechou a tempo'; return }

        # Ela termina de gravar as próprias configurações ao sair.
        Start-Sleep -Seconds 2
        $reabrir = $true
    }

    $feitos = 0
    $outras = 0

    foreach ($usuario in Get-ChildItem -LiteralPath $usuarios -Directory)
    {
        $arquivo = Join-Path $usuario.FullName 'config\localconfig.vdf'
        if (-not (Test-Path -LiteralPath $arquivo)) { continue }

        try
        {
            $resultado = Gravar-Opcao $arquivo
            if ($resultado -eq 'ok') { $feitos++ }
            elseif ($resultado -eq 'outra') { $outras++ }
        }
        catch
        {
            Dizer ('Não deu para mudar ' + $arquivo + ': ' + $_.Exception.Message) 'Yellow'
        }
    }

    if ($feitos -gt 0) { Dizer 'Opções de inicialização da Steam prontas: o botão Jogar da Steam também põe o mod de volta.' 'Green' }
    if ($outras -gt 0) { Ensinar-Opcao 'o Terraria já tinha outras opções de inicialização, que eu não troquei' }
    elseif ($feitos -eq 0) { Ensinar-Opcao 'não achei o Terraria nas configurações da Steam' }

    # Pelo Explorer, a Steam abre como a pessoa, e não como administrador.
    if ($reabrir)
    {
        Dizer 'Abrindo a Steam de novo...'
        Start-Process -FilePath 'explorer.exe' -ArgumentList 'steam://open/main'
    }
}

# Pelo botão Jogar ou pelo atalho, a linha já está lá, e a Steam fica como está.
if ((-not $SemSteam -or $PastaSteam) -and -not $Jogar) { Configurar-Steam }

# Só as 5 cópias mais novas dos personagens e mundos ficam.
$copias = Join-Path $documentos 'Backup do mod menu'
if (Test-Path -LiteralPath $copias)
{
    Get-ChildItem -LiteralPath $copias -Directory | Sort-Object Name -Descending | Select-Object -Skip 5 |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }
}
Dizer ''
Dizer 'Pronto! No jogo, entre num mundo e aperte Insert para abrir o menu.' 'Cyan'

if (-not $SemSteam -and -not $SemAbrir)
{
    Start-Sleep -Seconds 2
    Abrir-Jogo
}

exit 0

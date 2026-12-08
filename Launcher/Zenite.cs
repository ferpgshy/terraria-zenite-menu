// O launcher do Zênite, a porta de entrada do mod. Vai pronto no release (Zenite-Launcher.exe), e o instalador também o
// compila no próprio PC, em "Mod menu", dentro da pasta do jogo, para o atalho "Zênite". Ele acha o Terraria, mostra o Light e o Full, o que está instalado,
// se o Full está liberado neste PC, a versão mais nova e as novidades, e instala, atualiza, troca de edição ou abre o
// jogo. A compra do Full continua dentro do jogo: aqui só se diz se ele está liberado.
//   --atualizar      aberto pelo jogo: espera ele salvar e fechar, atualiza e abre de novo
//   --admin <andamento> <script> [argumentos]   como administrador e sem janela nenhuma, roda o instalador e escreve o
//                    que ele diz no arquivo de andamento, que o launcher (ou o Jogar.exe) mostra
//   --jogo <pasta>   usa esta pasta do Terraria (para testes)
//   --foto <png>     desenha a janela numa imagem e fecha (para testes); --full escolhe o Full nela

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Programa
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "--admin") return Admin(args);

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string jogo = null, foto = null;
        bool full = false, atualizar = false;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--jogo" && i + 1 < args.Length) jogo = args[i + 1];
            if (args[i] == "--foto" && i + 1 < args.Length) foto = args[i + 1];
            if (args[i] == "--full") full = true;
            if (args[i] == "--atualizar") atualizar = true;
        }

        var janela = new Launcher(jogo, atualizar);

        if (foto != null)
        {
            janela.Foto(foto, full);
            return 0;
        }

        Application.Run(janela);
        return 0;
    }

    /// <summary>
    /// Já como administrador: roda o instalador num PowerShell sem janela e guarda cada linha que ele diz no arquivo de
    /// andamento. Devolve o código de saída dele.
    /// </summary>
    static int Admin(string[] args)
    {
        var andamento = args[1];
        var script = args[2];

        var linha = new StringBuilder("-NoProfile -ExecutionPolicy Bypass -File " + Aspas(script));
        for (var i = 3; i < args.Length; i++) linha.Append(' ').Append(Aspas(args[i]));

        try
        {
            using (var escrita = new StreamWriter(new FileStream(andamento, FileMode.Create, FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false)))
            {
                escrita.AutoFlush = true;
                var trava = new object();
                DataReceivedEventHandler guardar = (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(e.Data)) return;
                    lock (trava) escrita.WriteLine(e.Data);
                };

                var inicio = new ProcessStartInfo(Launcher.PowerShell32(), linha.ToString())
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = Path.GetDirectoryName(script)
                };

                using (var processo = Process.Start(inicio))
                {
                    processo.OutputDataReceived += guardar;
                    processo.ErrorDataReceived += guardar;
                    processo.BeginOutputReadLine();
                    processo.BeginErrorReadLine();
                    processo.WaitForExit();
                    return processo.ExitCode;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("A instalação do Zênite não começou: " + ex.Message, "Zênite", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 9;
        }
    }

    /// <summary>
    /// Um argumento entre aspas, como o Windows lê: uma barra antes da aspa final a escaparia.
    /// </summary>
    public static string Aspas(string texto)
    {
        return "\"" + (texto ?? "").TrimEnd('\\').Replace("\"", "\\\"") + "\"";
    }
}

sealed class Launcher : Form
{
    const string Repositorio = "ferpgshy/terraria-zenite-menu";
    const string Discord = "https://discord.com/users/539517063673282591";
    const int Largura = 1000, Altura = 680, Raio = 18;

    enum Estado { Conferindo, Pronto, SemInternet, Trabalhando }

    readonly string pastaMod;
    readonly List<PointF> estrelas = new List<PointF>();
    readonly List<float> brilhos = new List<float>();
    readonly Dictionary<string, Rectangle> botoes = new Dictionary<string, Rectangle>();
    readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer();

    string jogo;
    string instaladaEdicao, instaladaVersao, versaoTerraria;
    bool fullLiberado;
    bool escolhidoFull;

    volatile Estado estado = Estado.Conferindo;
    volatile string maisNova, aviso;
    volatile int porcento = -1;
    volatile bool jogoAberto;
    List<string> novidades = new List<string>();
    string sobre;
    string emCima;
    bool atualizarSozinho;

    Cores cor
    {
        get { return escolhidoFull ? Cores.Divino : Cores.Floresta; }
    }

    public Launcher(string pastaDoJogo, bool atualizar = false)
    {
        atualizarSozinho = atualizar;
        pastaMod = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        jogo = pastaDoJogo ?? AcharJogo();
        LerInstalacao();
        escolhidoFull = instaladaEdicao == "Full" || instaladaEdicao == null && fullLiberado;

        Text = "Zênite";
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch (Exception)
        {
            // O ícone padrão.
        }

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Largura, Altura);
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Region = new Region(Arredondado(new Rectangle(0, 0, Largura, Altura), Raio));

        var sorteio = new Random(7);
        for (var i = 0; i < 170; i++)
        {
            estrelas.Add(new PointF((float) sorteio.NextDouble() * Largura, (float) sorteio.NextDouble() * Altura));
            brilhos.Add(0.25f + (float) sorteio.NextDouble() * 0.75f);
        }

        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType) 3072;
        }
        catch (Exception)
        {
            // O download diz o porquê.
        }

        relogio.Interval = 500;
        relogio.Tick += (s, e) =>
        {
            jogoAberto = Process.GetProcessesByName("Terraria").Length > 0;
            Seguir();
            Invalidate();
        };

        jogoAberto = Process.GetProcessesByName("Terraria").Length > 0;
        new Thread(Conferir) { IsBackground = true }.Start();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        relogio.Start();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            // A sombra do Windows em volta da janela sem borda.
            var parametros = base.CreateParams;
            parametros.ClassStyle |= 0x20000;
            return parametros;
        }
    }

    #region Onde está o jogo e o que tem nele

    static string Lembrado
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Zenite\pasta.txt"); }
    }

    /// <summary>
    /// A pasta do Terraria: a de cima, se este é o launcher de "Mod menu"; a escolhida antes; ou a da Steam, em qualquer
    /// biblioteca dela.
    /// </summary>
    string AcharJogo()
    {
        if (File.Exists(Path.Combine(Path.GetDirectoryName(pastaMod) ?? "", "Terraria.exe"))) return Path.GetDirectoryName(pastaMod);

        try
        {
            if (File.Exists(Lembrado))
            {
                var lembrada = File.ReadAllText(Lembrado).Trim();
                if (File.Exists(Path.Combine(lembrada, "Terraria.exe"))) return lembrada;
            }
        }
        catch (Exception)
        {
            // Procura de novo.
        }

        var steams = new List<string>();
        foreach (var chave in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam" })
        {
            foreach (var nome in new[] { "SteamPath", "InstallPath" })
            {
                try
                {
                    var valor = Registry.GetValue(chave, nome, null) as string;
                    if (!string.IsNullOrEmpty(valor)) steams.Add(valor.Replace('/', '\\'));
                }
                catch (Exception)
                {
                    // Outra chave.
                }
            }
        }

        steams.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));

        var bibliotecas = new List<string>(steams);
        foreach (var steam in steams)
        {
            try
            {
                var lista = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(lista)) continue;
                foreach (Match achou in Regex.Matches(File.ReadAllText(lista), "\"path\"\\s*\"([^\"]+)\""))
                    bibliotecas.Add(achou.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch (Exception)
            {
                // Outra Steam.
            }
        }

        foreach (var disco in DriveInfo.GetDrives())
        {
            if (disco.DriveType != DriveType.Fixed) continue;
            bibliotecas.Add(Path.Combine(disco.Name, "SteamLibrary"));
            bibliotecas.Add(Path.Combine(disco.Name, @"Program Files (x86)\Steam"));
        }

        foreach (var biblioteca in bibliotecas)
        {
            var pasta = Path.Combine(biblioteca, @"steamapps\common\Terraria");
            if (File.Exists(Path.Combine(pasta, "Terraria.exe"))) return pasta;
        }

        return null;
    }

    void LerInstalacao()
    {
        instaladaEdicao = null;
        instaladaVersao = null;
        versaoTerraria = null;
        fullLiberado = false;
        if (jogo == null) return;

        try
        {
            var marca = Path.Combine(jogo, "ZeniteEdicao.txt");
            var plugins = Path.Combine(jogo, "Plugins");
            if (File.Exists(marca)) instaladaEdicao = File.ReadAllText(marca).Trim() == "Full" ? "Full" : "Light";
            else if (File.Exists(Path.Combine(plugins, "SettingsMenu.cs")))
                instaladaEdicao = File.Exists(Path.Combine(plugins, "GodMode.cs")) ? "Full" : "Light";

            var versao = Path.Combine(plugins, @"Shared\UI\ModUpdate.cs");
            if (instaladaEdicao != null && File.Exists(versao))
            {
                var achou = Regex.Match(File.ReadAllText(versao), "const string Version = \"([0-9.]+)\"");
                if (achou.Success) instaladaVersao = achou.Groups[1].Value;
            }

            var exe = Path.Combine(jogo, "Terraria.exe");
            if (File.Exists(exe))
            {
                var info = FileVersionInfo.GetVersionInfo(exe);
                versaoTerraria = info.FileMajorPart + "." + info.FileMinorPart + "." + info.FileBuildPart + "." + info.FilePrivatePart;
            }
        }
        catch (Exception)
        {
            // O que deu para ler.
        }

        // O Full guarda a liberação nos ajustes dele: na pasta do jogo, ou guardados lá dentro enquanto o Light está.
        foreach (var arquivo in new[] { Path.Combine(jogo, "ZeniteMenu.ini"), Path.Combine(jogo, @"Ajustes do mod\Full\ZeniteMenu.ini") })
            if (Liberacao.Liberado(arquivo)) fullLiberado = true;
    }

    void EscolherPasta()
    {
        using (var dialogo = new FolderBrowserDialog { Description = "Escolha a pasta do Terraria (a que tem o Terraria.exe).", ShowNewFolderButton = false })
        {
            if (jogo != null) dialogo.SelectedPath = jogo;
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;

            if (!File.Exists(Path.Combine(dialogo.SelectedPath, "Terraria.exe")))
            {
                aviso = "Essa pasta não tem o Terraria.exe.";
                Invalidate();
                return;
            }

            jogo = dialogo.SelectedPath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Lembrado));
                File.WriteAllText(Lembrado, jogo);
            }
            catch (Exception)
            {
                // Só não fica lembrada.
            }

            LerInstalacao();
            aviso = null;
            Invalidate();
        }
    }

    #endregion

    #region O que há de novo

    void Conferir()
    {
        try
        {
            using (var cliente = new WebClient())
            {
                cliente.Encoding = Encoding.UTF8;
                cliente.Headers[HttpRequestHeader.UserAgent] = "Zenite-launcher";
                cliente.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                var texto = cliente.DownloadString("https://api.github.com/repos/" + Repositorio + "/releases/latest");

                var tag = Regex.Match(texto, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                var corpo = Regex.Match(texto, "\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                var titulo = Regex.Match(texto, "\"name\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"\\s*,\\s*\"draft\"");

                if (!tag.Success) throw new Exception("resposta sem versão");

                maisNova = tag.Groups[1].Value;
                novidades = corpo.Success ? Novidades(Desescapar(corpo.Groups[1].Value)) : new List<string>();
                sobre = titulo.Success ? Desescapar(titulo.Groups[1].Value) : null;
            }

            estado = Estado.Pronto;
        }
        catch (Exception)
        {
            estado = Estado.SemInternet;
        }

        Redesenhar();
    }

    static string Desescapar(string texto)
    {
        return Regex.Unescape(texto.Replace("\\/", "/"));
    }

    /// <summary>
    /// As notas do release em linhas simples: títulos e itens, sem tabelas, avisos, emojis nem a parte de baixar.
    /// </summary>
    static List<string> Novidades(string markdown)
    {
        var linhas = new List<string>();

        foreach (var crua in markdown.Replace("\r", "").Split('\n'))
        {
            var linha = SemEmoji(crua).Trim();
            if (linha.Length == 0 || linha.StartsWith("|") || linha.StartsWith(">") || linha.StartsWith("Feche o Terraria") ||
                linha.StartsWith("Já tem")) continue;
            if (linha.StartsWith("#") && linha.Contains("Baixar")) break;

            linha = Regex.Replace(linha, @"\[([^\]]+)\]\([^)]+\)", "$1");
            linha = linha.Replace("**", "").Replace("`", "");

            if (linha.StartsWith("#")) linha = "#" + linha.TrimStart('#').Trim();
            else if (linha.StartsWith("- ")) linha = "•  " + linha.Substring(2);
            else if (linha.StartsWith("  - ")) linha = "      ◦  " + linha.Substring(4);

            linhas.Add(linha);
        }

        return linhas;
    }

    /// <summary>
    /// Os emojis dos títulos viram quadrados na fonte do Windows.
    /// </summary>
    static string SemEmoji(string texto)
    {
        var limpo = new StringBuilder();
        foreach (var letra in texto)
        {
            if (char.IsSurrogate(letra) || letra == '\uFE0F' || letra == '\u200D' || (letra >= '\u2600' && letra <= '\u27BF')) continue;
            limpo.Append(letra);
        }

        return limpo.ToString();
    }

    static int Comparar(string a, string b)
    {
        var x = (a ?? "").Split('.');
        var y = (b ?? "").Split('.');

        for (var i = 0; i < Math.Max(x.Length, y.Length); i++)
        {
            int n = 0, m = 0;
            if (i < x.Length) int.TryParse(x[i], out n);
            if (i < y.Length) int.TryParse(y[i], out m);
            if (n != m) return n.CompareTo(m);
        }

        return 0;
    }

    #endregion

    /// <summary>
    /// Aberto pelo jogo para atualizar: assim que ele fecha e a versão nova é conhecida, atualiza e abre de novo.
    /// </summary>
    void Seguir()
    {
        if (!atualizarSozinho) return;

        if (jogoAberto)
        {
            aviso = "Esperando o Terraria salvar e fechar…";
            return;
        }

        if (estado == Estado.Conferindo) return;

        atualizarSozinho = false;
        aviso = null;
        if (Proxima == Acao.Atualizar) Principal();
    }

    #region O que o botão faz

    enum Acao { EscolherPasta, Instalar, Trocar, Atualizar, Jogar, Esperar }

    string Escolhida
    {
        get { return escolhidoFull ? "Full" : "Light"; }
    }

    Acao Proxima
    {
        get
        {
            if (estado == Estado.Trabalhando || jogoAberto) return Acao.Esperar;
            if (jogo == null) return Acao.EscolherPasta;
            if (instaladaEdicao == null) return maisNova == null ? Acao.Esperar : Acao.Instalar;
            if (instaladaEdicao != Escolhida) return maisNova == null ? Acao.Esperar : Acao.Trocar;
            if (maisNova != null && (instaladaVersao == null || Comparar(maisNova, instaladaVersao) > 0)) return Acao.Atualizar;
            return Acao.Jogar;
        }
    }

    string TextoDoBotao()
    {
        if (jogoAberto) return "JOGO ABERTO";
        if (estado == Estado.Trabalhando) return porcento >= 0 ? "BAIXANDO…" : "INSTALANDO…";

        switch (Proxima)
        {
            case Acao.EscolherPasta: return "ACHAR O TERRARIA";
            case Acao.Instalar: return "INSTALAR O " + Escolhida.ToUpperInvariant();
            case Acao.Trocar: return "TROCAR PARA O " + Escolhida.ToUpperInvariant();
            case Acao.Atualizar: return "ATUALIZAR E JOGAR";
            case Acao.Jogar: return "JOGAR";
            default: return estado == Estado.SemInternet ? "SEM INTERNET" : "CONFERINDO…";
        }
    }

    void Clicou(string botao)
    {
        switch (botao)
        {
            case "fechar":
                Close();
                return;
            case "minimizar":
                WindowState = FormWindowState.Minimized;
                return;
            case "light":
            case "full":
                if (estado == Estado.Trabalhando) return;
                escolhidoFull = botao == "full";
                aviso = null;
                Invalidate();
                return;
            case "jogar":
                Principal();
                return;
            case "pasta":
                if (jogo == null) EscolherPasta();
                else Abrir(jogo);
                return;
            case "outra":
                EscolherPasta();
                return;
            case "discord":
                Abrir(Discord);
                return;
            case "github":
                Abrir("https://github.com/" + Repositorio + "/releases/latest");
                return;
        }
    }

    void Principal()
    {
        switch (Proxima)
        {
            case Acao.EscolherPasta:
                EscolherPasta();
                return;
            case Acao.Instalar:
            case Acao.Atualizar:
                Trabalhar(Escolhida, Proxima == Acao.Atualizar);
                return;
            case Acao.Trocar:
                var texto = escolhidoFull
                    ? (fullLiberado
                        ? "Trocar para o Zênite Full? Ele já está liberado neste PC.\n\nOs ajustes do Light ficam guardados e voltam se você trocar de novo."
                        : "Trocar para o Zênite Full?\n\nO Full custa US$ 2,00 (R$ 11,38). Depois de instalar, a tela de compra abre no jogo, ao apertar Insert. Os ajustes do Light ficam guardados.")
                    : "Trocar para o Zênite Light, que é grátis?\n\nOs ajustes, as missões e os baús do Full ficam guardados e voltam se você trocar de novo.";
                if (MessageBox.Show(this, texto, "Zênite", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Trabalhar(Escolhida, false);
                return;
            case Acao.Jogar:
                AbrirJogo();
                return;
        }
    }

    /// <summary>
    /// Baixa o pacote da edição, roda o instalador dele como administrador e espera terminar.
    /// </summary>
    void Trabalhar(string edicao, bool jogarDepois)
    {
        estado = Estado.Trabalhando;
        porcento = 0;
        aviso = "Baixando o Zênite " + edicao + " " + maisNova + "…";
        Invalidate();

        var versao = maisNova;
        var pastaDoJogo = jogo;
        new Thread(() =>
        {
            try
            {
                var pasta = Path.Combine(Path.GetTempPath(), "Zenite atualizacao", versao + "-" + edicao);
                if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
                Directory.CreateDirectory(pasta);

                var zip = Path.Combine(pasta, "pacote.zip");
                // O release só tem o launcher: as edições vêm do código daquela versão, cujas pastas Light e Full são os
                // próprios pacotes.
                var url = "https://github.com/" + Repositorio + "/archive/refs/tags/v" + versao + ".zip";

                using (var cliente = new WebClient())
                using (var pronto = new ManualResetEvent(false))
                {
                    Exception falha = null;
                    cliente.Headers[HttpRequestHeader.UserAgent] = "Zenite-launcher";
                    cliente.DownloadProgressChanged += (s, e) =>
                    {
                        // O GitHub nem sempre diz o tamanho do código antes: aí a barra anda pelo que já chegou.
                        porcento = e.TotalBytesToReceive > 0 ? e.ProgressPercentage : (int) Math.Min(99, e.BytesReceived / 30000);
                        Redesenhar();
                    };
                    cliente.DownloadFileCompleted += (s, e) =>
                    {
                        falha = e.Error;
                        pronto.Set();
                    };
                    cliente.DownloadFileAsync(new Uri(url), zip);
                    pronto.WaitOne();
                    if (falha != null) throw falha;
                }

                porcento = -1;
                aviso = "Instalando… clique em Sim no Windows.";
                Redesenhar();

                var aberto = Path.Combine(pasta, "pacote");
                ZipFile.ExtractToDirectory(zip, aberto);
                var instalador = Array.FindAll(Directory.GetFiles(aberto, "atualizar.ps1", SearchOption.AllDirectories),
                    arquivo => Path.GetFileName(Path.GetDirectoryName(arquivo)) == edicao);
                if (instalador.Length == 0) throw new Exception("o pacote veio sem o instalador do " + edicao);

                var documentos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"My Games\Terraria");
                var area = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var andamento = Path.Combine(pasta, "andamento.txt");

                // O próprio launcher pede o "Sim" e roda o instalador escondido; o que ele diz aparece aqui.
                var processo = Process.Start(new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    Arguments = "--admin " + Programa.Aspas(andamento) + " " + Programa.Aspas(instalador[0]) + " -Jogo " +
                                Programa.Aspas(pastaDoJogo) + " -Salvos " + Programa.Aspas(documentos) + " -AreaDeTrabalho " +
                                Programa.Aspas(area) + " -SemAbrir",
                    UseShellExecute = true,
                    Verb = "runas"
                });

                while (!processo.WaitForExit(400))
                {
                    var dito = UltimaLinha(andamento);
                    if (dito == null) continue;

                    // Um caminho comprido não cabe na janela.
                    var dois = dito.IndexOf(": ", StringComparison.Ordinal);
                    if (dito.Length > 90 && dois > 0) dito = dito.Substring(0, dois) + ".";
                    if (dito.Length > 90) dito = dito.Substring(0, 88) + "…";

                    aviso = dito;
                    Redesenhar();
                }

                if (processo.ExitCode != 0)
                {
                    Falhou(processo.ExitCode == 2 ? "A instalação parou. Veja o aviso que apareceu." : "A instalação não terminou.");
                    return;
                }

                Invoke((Action) (() =>
                {
                    LerInstalacao();
                    estado = Estado.Pronto;
                    aviso = "Zênite " + instaladaEdicao + " " + instaladaVersao + " instalado. O atalho Zênite está na Área de Trabalho.";
                    Invalidate();
                    if (jogarDepois) AbrirJogo();
                }));
            }
            catch (Win32Exception ex)
            {
                Falhou(ex.NativeErrorCode == 1223 ? "Precisa clicar em Sim no Windows para instalar." : ex.Message);
            }
            catch (Exception ex)
            {
                Falhou("Não deu: " + ex.Message);
            }
        }) { IsBackground = true }.Start();
    }

    /// <summary>
    /// O que o instalador disse por último, sem atrapalhar quem está escrevendo.
    /// </summary>
    static string UltimaLinha(string arquivo)
    {
        try
        {
            if (!File.Exists(arquivo)) return null;

            using (var leitura = new StreamReader(new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8))
            {
                string linha, ultima = null;
                while ((linha = leitura.ReadLine()) != null)
                    if (linha.Trim().Length > 0) ultima = linha.Trim();

                return ultima;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }

    void Falhou(string texto)
    {
        aviso = texto;
        estado = Estado.Pronto;
        porcento = -1;
        Redesenhar();
    }

    /// <summary>
    /// Abre o jogo pelo Jogar.exe da pasta do jogo, que põe o mod de volta se a Steam tirou, e fecha o launcher.
    /// </summary>
    void AbrirJogo()
    {
        try
        {
            var mod = Path.Combine(jogo, "Mod menu");
            var jogar = Path.Combine(mod, "Jogar.exe");
            if (File.Exists(jogar))
                Process.Start(new ProcessStartInfo(jogar) { WorkingDirectory = mod, UseShellExecute = false });
            else
                Process.Start(new ProcessStartInfo(PowerShell32(), "-NoProfile -ExecutionPolicy Bypass -File \"" +
                                                                   Path.Combine(mod, "atualizar.ps1") + "\" -Jogar")
                {
                    UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = mod
                });

            aviso = "Abrindo o Terraria…";
            Invalidate();

            var fim = new System.Windows.Forms.Timer { Interval = 2500 };
            fim.Tick += (s, e) => Close();
            fim.Start();
        }
        catch (Exception ex)
        {
            aviso = "Não deu para abrir o jogo: " + ex.Message;
            Invalidate();
        }
    }

    public static string PowerShell32()
    {
        var windows = Environment.GetEnvironmentVariable("windir");
        var caminho = Path.Combine(windows, @"SysWOW64\WindowsPowerShell\v1.0\powershell.exe");
        return File.Exists(caminho) ? caminho : Path.Combine(windows, @"System32\WindowsPowerShell\v1.0\powershell.exe");
    }

    void Abrir(string endereco)
    {
        try
        {
            Process.Start(new ProcessStartInfo(endereco) { UseShellExecute = true });
        }
        catch (Exception)
        {
            aviso = "Não deu para abrir " + endereco;
            Invalidate();
        }
    }

    void Redesenhar()
    {
        try
        {
            if (IsHandleCreated) BeginInvoke((Action) Invalidate);
        }
        catch (Exception)
        {
            // Fechando.
        }
    }

    #endregion

    #region Mouse

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr janela, int mensagem, IntPtr w, IntPtr l);

    string BotaoEm(Point ponto)
    {
        foreach (var par in botoes)
            if (par.Value.Contains(ponto)) return par.Key;

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var agora = BotaoEm(e.Location);
        Cursor = agora != null && Ativo(agora) ? Cursors.Hand : Cursors.Default;
        if (agora == emCima) return;

        emCima = agora;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        emCima = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        var botao = BotaoEm(e.Location);
        if (botao != null)
        {
            if (Ativo(botao)) Clicou(botao);
            return;
        }

        // Arrastar a janela por qualquer lugar vazio.
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr) 2, IntPtr.Zero);
    }

    bool Ativo(string botao)
    {
        if (botao == "jogar") return Proxima != Acao.Esperar;
        if (botao == "light" || botao == "full" || botao == "outra") return estado != Estado.Trabalhando;
        return true;
    }

    #endregion

    #region Desenho

    public void Foto(string arquivo, bool full)
    {
        for (var i = 0; i < 100 && estado == Estado.Conferindo; i++) Thread.Sleep(100);
        escolhidoFull = full;

        using (var imagem = new Bitmap(Largura, Altura))
        {
            using (var g = Graphics.FromImage(imagem)) Desenhar(g);
            imagem.Save(arquivo, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Desenhar(e.Graphics);
    }

    void Desenhar(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        botoes.Clear();

        Fundo(g, new Rectangle(0, 0, Largura, Altura));

        using (var fonte = new Font("Segoe UI Semibold", 10f))
        using (var pincel = new SolidBrush(cor.Fraco))
            g.DrawString("ZÊNITE  ·  LAUNCHER", fonte, pincel, 26, 20);

        BotaoJanela(g, "minimizar", new Rectangle(Largura - 96, 14, 36, 30), "—");
        BotaoJanela(g, "fechar", new Rectangle(Largura - 54, 14, 36, 30), "✕");

        var meio = Largura / 2f;
        Titulo(g, "ZÊNITE", meio, 46, 74f);

        Cartao(g, "light", new Rectangle((int) meio - 330, 150, 318, 138));
        Cartao(g, "full", new Rectangle((int) meio + 12, 150, 318, 138));

        Versoes(g, meio, 306);

        var jogar = new Rectangle((int) meio - 190, 352, 380, 68);
        BotaoGrande(g, jogar);

        var embaixo = jogar.Bottom + 12;
        if (estado == Estado.Trabalhando && porcento >= 0)
        {
            var barra = new Rectangle((int) meio - 220, embaixo, 440, 8);
            using (var fundo = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(fundo, Arredondado(barra, 4));
            var cheio = new Rectangle(barra.X, barra.Y, Math.Max(8, barra.Width * porcento / 100), barra.Height);
            using (var pincel = new LinearGradientBrush(barra, cor.Destaque, cor.DestaqueClaro, 0f)) g.FillPath(pincel, Arredondado(cheio, 4));
            embaixo += 14;
        }

        var mensagem = aviso ?? Situacao();
        if (mensagem != null)
            using (var fonte = new Font("Segoe UI", 10.5f))
            using (var pincel = new SolidBrush(cor.Fraco))
                Centralizado(g, mensagem, fonte, pincel, meio, embaixo);

        NovidadesQuadro(g, new Rectangle((int) meio - 330, 466, 660, 132));
        Rodape(g);

        using (var borda = new Pen(cor.Moldura, escolhidoFull ? 2f : 8f))
            g.DrawPath(borda, Arredondado(new Rectangle(escolhidoFull ? 1 : 4, escolhidoFull ? 1 : 4, Largura - (escolhidoFull ? 3 : 9),
                Altura - (escolhidoFull ? 3 : 9)), Raio));

        if (!escolhidoFull) Pregos(g);
    }

    string Situacao()
    {
        if (jogoAberto) return "O Terraria está aberto. Feche para instalar ou trocar.";

        switch (Proxima)
        {
            case Acao.EscolherPasta: return "Não achei o Terraria da Steam. Mostre a pasta dele.";
            case Acao.Instalar:
                return escolhidoFull && !fullLiberado
                    ? "O Full é pago: depois de instalar, aperte Insert no jogo para ver a tela de compra."
                    : "O Zênite ainda não está neste Terraria.";
            case Acao.Trocar: return "Você está com o " + instaladaEdicao + ". Os ajustes de cada edição ficam guardados.";
            case Acao.Atualizar: return "Saiu a " + maisNova + ": ela é instalada antes de jogar.";
            case Acao.Esperar: return estado == Estado.SemInternet ? "Sem conexão com o GitHub agora." : "Conferindo a versão mais nova…";
            default: return null;
        }
    }

    void Fundo(Graphics g, Rectangle tudo)
    {
        using (var degrade = new LinearGradientBrush(tudo, cor.FundoTopo, cor.FundoBase, 90f)) g.FillRectangle(degrade, tudo);

        if (escolhidoFull)
        {
            for (var i = 0; i < estrelas.Count; i++)
            {
                var tamanho = brilhos[i] > 0.9f ? 2.4f : brilhos[i] > 0.6f ? 1.7f : 1.1f;
                using (var pincel = new SolidBrush(Color.FromArgb((int) (brilhos[i] * 200), 255, 248, 225)))
                    g.FillEllipse(pincel, estrelas[i].X, estrelas[i].Y, tamanho, tamanho);
            }

            // As cores dos quatro Pilares, no alto.
            var pilares = new[] { Color.FromArgb(255, 122, 26), Color.FromArgb(47, 214, 195), Color.FromArgb(255, 90, 209), Color.FromArgb(111, 182, 255) };
            for (var i = 0; i < 4; i++)
                using (var pincel = new SolidBrush(pilares[i]))
                    g.FillRectangle(pincel, i * Largura / 4, 0, Largura / 4 + 1, 4);
        }
        else
        {
            // A grama da superfície, no pé da janela.
            var grama = new Rectangle(0, Altura - 18, Largura, 18);
            using (var pincel = new LinearGradientBrush(grama, Color.FromArgb(95, 174, 58), Color.FromArgb(52, 110, 30), 90f))
                g.FillRectangle(pincel, grama);
            using (var terra = new SolidBrush(Color.FromArgb(120, 61, 39, 16))) g.FillRectangle(terra, 0, Altura - 8, Largura, 8);
        }

        using (var caminho = new GraphicsPath())
        {
            caminho.AddEllipse(Largura / 2f - 380, -60, 760, 360);
            using (var brilho = new PathGradientBrush(caminho))
            {
                brilho.CenterColor = Color.FromArgb(escolhidoFull ? 70 : 50, cor.Destaque);
                brilho.SurroundColors = new[] { Color.FromArgb(0, cor.Destaque) };
                g.FillPath(brilho, caminho);
            }
        }
    }

    void Titulo(Graphics g, string texto, float meio, float topo, float tamanho)
    {
        using (var familia = new FontFamily("Segoe UI Black"))
        using (var caminho = new GraphicsPath())
        {
            caminho.AddString(texto, familia, (int) FontStyle.Regular, tamanho, new PointF(0, 0), StringFormat.GenericTypographic);
            var caixa = caminho.GetBounds();
            using (var mover = new Matrix())
            {
                mover.Translate(meio - caixa.Width / 2f - caixa.X, topo - caixa.Y);
                caminho.Transform(mover);
            }

            caixa = caminho.GetBounds();

            using (var sombra = (GraphicsPath) caminho.Clone())
            using (var mover = new Matrix())
            {
                mover.Translate(0, 5);
                sombra.Transform(mover);
                using (var pincel = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillPath(pincel, sombra);
            }

            using (var contorno = new Pen(Color.FromArgb(220, 10, 6, 20), 6f) { LineJoin = LineJoin.Round }) g.DrawPath(contorno, caminho);
            using (var degrade = new LinearGradientBrush(caixa, cor.DestaqueClaro, cor.Destaque, 90f)) g.FillPath(degrade, caminho);
        }
    }

    /// <summary>
    /// Um cartão de edição: o nome, a ideia, o preço e como ela está neste PC.
    /// </summary>
    void Cartao(Graphics g, string nome, Rectangle area)
    {
        botoes[nome] = area;

        var full = nome == "full";
        var dele = full ? Cores.Divino : Cores.Floresta;
        var escolhido = full == escolhidoFull;
        var luz = emCima == nome && !escolhido;
        var forma = Arredondado(area, 14);

        if (escolhido)
            using (var brilho = new Pen(Color.FromArgb(90, dele.DestaqueClaro), 8f)) g.DrawPath(brilho, forma);

        using (var fundo = new LinearGradientBrush(area, Color.FromArgb(escolhido ? 235 : 170, dele.FundoTopo), Color.FromArgb(escolhido ? 235 : 170, dele.FundoBase), 90f))
            g.FillPath(fundo, forma);
        using (var borda = new Pen(escolhido ? dele.DestaqueClaro : Color.FromArgb(luz ? 200 : 110, dele.Moldura), escolhido ? 2.5f : 1.5f))
            g.DrawPath(borda, forma);

        var x = area.X + 20;
        using (var titulo = new Font("Segoe UI Black", 20f))
        using (var pincel = new SolidBrush(dele.DestaqueClaro))
            g.DrawString(full ? "FULL" : "LIGHT", titulo, pincel, x - 2, area.Y + 10);

        using (var preco = new Font("Segoe UI Semibold", 10.5f))
        using (var pincel = new SolidBrush(dele.Texto))
        {
            var texto = full ? "US$ 2,00 · R$ 11,38" : "Grátis";
            var tamanho = g.MeasureString(texto, preco);
            g.DrawString(texto, preco, pincel, area.Right - 20 - tamanho.Width, area.Y + 20);
        }

        using (var fonte = new Font("Segoe UI", 9.5f))
        using (var pincel = new SolidBrush(dele.Fraco))
            g.DrawString(full ? "Poder absoluto: tudo do Light, sem limites, e muito mais." : "Tire a chatice, não o desafio: nada além do que o jogo daria.",
                fonte, pincel, new RectangleF(x, area.Y + 50, area.Width - 40, 40));

        // Como ela está neste PC.
        var linhas = new List<KeyValuePair<string, Color>>();
        if (instaladaEdicao == (full ? "Full" : "Light"))
            linhas.Add(new KeyValuePair<string, Color>("●  Instalado" + (instaladaVersao != null ? " · " + instaladaVersao : ""), Color.FromArgb(120, 225, 130)));
        else
            linhas.Add(new KeyValuePair<string, Color>("○  Não instalado", dele.Fraco));

        if (full)
            linhas.Add(fullLiberado
                ? new KeyValuePair<string, Color>("✓  Liberado neste PC", Color.FromArgb(255, 231, 106))
                : new KeyValuePair<string, Color>("Não liberado: a compra é no jogo", Color.FromArgb(240, 170, 120)));

        using (var fonte = new Font("Segoe UI Semibold", 9.5f))
        {
            var y = area.Bottom - 22 * linhas.Count - 8;
            foreach (var linha in linhas)
            {
                using (var pincel = new SolidBrush(linha.Value)) g.DrawString(linha.Key, fonte, pincel, x, y);
                y += 22;
            }
        }
    }

    void Versoes(Graphics g, float meio, int topo)
    {
        var pedacos = new List<KeyValuePair<string, Color>>
        {
            new KeyValuePair<string, Color>("Instalado  " + (instaladaEdicao == null ? "nenhum" : instaladaEdicao + " " + (instaladaVersao ?? "antigo")), cor.Texto),
            new KeyValuePair<string, Color>("Mais nova  " + (maisNova ?? "…"), cor.Texto)
        };

        string etiqueta;
        Color tom;
        if (estado == Estado.SemInternet)
        {
            etiqueta = "Sem internet";
            tom = cor.Fraco;
        }
        else if (maisNova == null)
        {
            etiqueta = "Conferindo…";
            tom = cor.Fraco;
        }
        else if (instaladaEdicao == null)
        {
            etiqueta = "★  Pronto para instalar";
            tom = cor.DestaqueClaro;
        }
        else if (instaladaVersao == null || Comparar(maisNova, instaladaVersao) > 0)
        {
            etiqueta = "★  Atualização disponível";
            tom = cor.DestaqueClaro;
        }
        else
        {
            etiqueta = "✓  Atualizado";
            tom = Color.FromArgb(110, 220, 120);
        }

        pedacos.Add(new KeyValuePair<string, Color>(etiqueta, tom));

        using (var fonte = new Font("Segoe UI Semibold", 10.5f))
        {
            var larguras = new List<float>();
            var total = 0f;
            foreach (var pedaco in pedacos)
            {
                var largura = g.MeasureString(pedaco.Key, fonte).Width + 28;
                larguras.Add(largura);
                total += largura + 10;
            }

            var x = meio - (total - 10) / 2f;
            for (var i = 0; i < pedacos.Count; i++)
            {
                var caixa = new RectangleF(x, topo, larguras[i], 32);
                var ultimo = i == pedacos.Count - 1;
                using (var fundo = new SolidBrush(ultimo ? Color.FromArgb(40, pedacos[i].Value) : Color.FromArgb(110, cor.Cartao)))
                    g.FillPath(fundo, Arredondado(Rectangle.Round(caixa), 16));
                using (var borda = new Pen(ultimo ? Color.FromArgb(160, pedacos[i].Value) : Color.FromArgb(70, cor.Moldura)))
                    g.DrawPath(borda, Arredondado(Rectangle.Round(caixa), 16));
                using (var pincel = new SolidBrush(pedacos[i].Value))
                    g.DrawString(pedacos[i].Key, fonte, pincel, caixa.X + 14, caixa.Y + 6);
                x += larguras[i] + 10;
            }
        }
    }

    void BotaoGrande(Graphics g, Rectangle area)
    {
        botoes["jogar"] = area;

        var ativo = Ativo("jogar");
        var luz = ativo && emCima == "jogar";
        var texto = TextoDoBotao();
        var forma = Arredondado(area, 14);

        using (var sombra = new SolidBrush(Color.FromArgb(ativo ? 110 : 50, 0, 0, 0)))
        {
            var embaixo = area;
            embaixo.Offset(0, 5);
            g.FillPath(sombra, Arredondado(embaixo, 14));
        }

        var claro = ativo ? (luz ? Clarear(cor.DestaqueClaro, 0.25f) : cor.DestaqueClaro) : Color.FromArgb(90, 90, 100);
        var escuro = ativo ? (luz ? Clarear(cor.Destaque, 0.15f) : cor.Destaque) : Color.FromArgb(60, 60, 70);
        using (var degrade = new LinearGradientBrush(area, claro, escuro, 90f)) g.FillPath(degrade, forma);
        using (var borda = new Pen(Color.FromArgb(200, cor.Borda), 2f)) g.DrawPath(borda, forma);

        var reflexo = new Rectangle(area.X + 6, area.Y + 4, area.Width - 12, area.Height / 2 - 4);
        using (var pincel = new LinearGradientBrush(reflexo, Color.FromArgb(ativo ? 70 : 20, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            g.FillPath(pincel, Arredondado(reflexo, 10));

        using (var fonte = new Font("Segoe UI Black", texto.Length > 12 ? 17f : 22f))
        using (var pincel = new SolidBrush(ativo ? cor.SobreDestaque : Color.FromArgb(170, 170, 180)))
        {
            var tamanho = g.MeasureString(texto, fonte);
            g.DrawString(texto, fonte, pincel, area.X + (area.Width - tamanho.Width) / 2f, area.Y + (area.Height - tamanho.Height) / 2f + 1);
        }
    }

    void NovidadesQuadro(Graphics g, Rectangle area)
    {
        using (var fundo = new SolidBrush(Color.FromArgb(escolhidoFull ? 150 : 170, cor.Cartao))) g.FillPath(fundo, Arredondado(area, 12));
        using (var borda = new Pen(Color.FromArgb(80, cor.Moldura))) g.DrawPath(borda, Arredondado(area, 12));

        var assunto = sobre != null && sobre.Contains(":") ? sobre.Substring(sobre.IndexOf(':') + 1).Trim() : null;
        var titulo = maisNova == null ? "Novidades" : "Novidades da " + maisNova + (assunto != null ? "  ·  " + assunto : "");

        using (var fonteTitulo = new Font("Segoe UI Semibold", 11.5f))
        using (var pincelTitulo = new SolidBrush(cor.DestaqueClaro))
            g.DrawString(titulo, fonteTitulo, pincelTitulo, area.X + 18, area.Y + 10);

        var y = area.Y + 36f;
        var limite = area.Bottom - 10;

        using (var fonte = new Font("Segoe UI", 9.5f))
        using (var forte = new Font("Segoe UI Semibold", 9.5f))
        using (var pincel = new SolidBrush(cor.Texto))
        using (var fraco = new SolidBrush(cor.Fraco))
        {
            if (novidades.Count == 0)
            {
                g.DrawString(estado == Estado.SemInternet ? "As novidades aparecem quando houver internet." : "Carregando…", fonte, fraco, area.X + 18, y);
                return;
            }

            foreach (var linha in novidades)
            {
                var ehTitulo = linha.StartsWith("#");
                var texto = ehTitulo ? linha.Substring(1) : linha;
                if (ehTitulo && assunto != null && string.Equals(texto, assunto, StringComparison.OrdinalIgnoreCase)) continue;

                var caixa = new RectangleF(area.X + 18, y, area.Width - 36, limite - y);
                var altura = g.MeasureString(texto, ehTitulo ? forte : fonte, (int) caixa.Width).Height;

                if (y + altura > limite)
                {
                    g.DrawString("…", fonte, fraco, area.X + 18, y - 4);
                    break;
                }

                g.DrawString(texto, ehTitulo ? forte : fonte, ehTitulo ? (Brush) pincel : fraco, caixa);
                y += altura + (ehTitulo ? 2 : 1);
            }
        }
    }

    void Rodape(Graphics g)
    {
        var nomes = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("pasta", jogo == null ? "Achar o Terraria" : "Pasta do jogo"),
            new KeyValuePair<string, string>("discord", "Discord"),
            new KeyValuePair<string, string>("github", "GitHub")
        };
        if (jogo != null) nomes.Insert(1, new KeyValuePair<string, string>("outra", "Outra pasta"));

        using (var fonte = new Font("Segoe UI Semibold", 10f))
        {
            var larguras = new float[nomes.Count];
            var total = 0f;
            for (var i = 0; i < nomes.Count; i++)
            {
                larguras[i] = g.MeasureString(nomes[i].Value, fonte).Width + 30;
                total += larguras[i] + 10;
            }

            var x = Largura / 2f - (total - 10) / 2f;
            for (var i = 0; i < nomes.Count; i++)
            {
                var area = new Rectangle((int) x, Altura - 70, (int) larguras[i], 32);
                botoes[nomes[i].Key] = area;
                var ativo = Ativo(nomes[i].Key);
                var luz = ativo && emCima == nomes[i].Key;

                using (var fundo = new SolidBrush(Color.FromArgb(luz ? 200 : 120, cor.Cartao))) g.FillPath(fundo, Arredondado(area, 16));
                using (var borda = new Pen(Color.FromArgb(luz ? 200 : 90, cor.Moldura))) g.DrawPath(borda, Arredondado(area, 16));
                using (var pincel = new SolidBrush(ativo ? (luz ? cor.DestaqueClaro : cor.Texto) : Color.FromArgb(120, cor.Fraco)))
                    g.DrawString(nomes[i].Value, fonte, pincel, area.X + 15, area.Y + 6);

                x += larguras[i] + 10;
            }
        }

        using (var fonte = new Font("Segoe UI", 8.5f))
        using (var pincel = new SolidBrush(escolhidoFull ? Color.FromArgb(150, cor.Fraco) : Color.FromArgb(220, 255, 255, 255)))
        {
            var texto = jogo == null ? "Terraria não encontrado" : (versaoTerraria == null ? "" : "Terraria " + versaoTerraria + "   ·   ") + Encurtar(jogo, 60);
            var tamanho = g.MeasureString(texto, fonte);
            g.DrawString(texto, fonte, pincel, Largura - tamanho.Width - 26, Altura - (escolhidoFull ? 24 : 34));
        }
    }

    static string Encurtar(string texto, int maximo)
    {
        return texto.Length <= maximo ? texto : "…" + texto.Substring(texto.Length - maximo + 1);
    }

    void BotaoJanela(Graphics g, string nome, Rectangle area, string simbolo)
    {
        botoes[nome] = area;
        var luz = emCima == nome;

        if (luz)
            using (var fundo = new SolidBrush(nome == "fechar" ? Color.FromArgb(200, 200, 50, 60) : Color.FromArgb(60, 255, 255, 255)))
                g.FillPath(fundo, Arredondado(area, 8));

        using (var fonte = new Font("Segoe UI", 11f))
        using (var pincel = new SolidBrush(luz ? Color.White : cor.Fraco))
        {
            var tamanho = g.MeasureString(simbolo, fonte);
            g.DrawString(simbolo, fonte, pincel, area.X + (area.Width - tamanho.Width) / 2f, area.Y + (area.Height - tamanho.Height) / 2f);
        }
    }

    void Pregos(Graphics g)
    {
        foreach (var ponto in new[] { new Point(18, 18), new Point(Largura - 24, 18), new Point(18, Altura - 24), new Point(Largura - 24, Altura - 24) })
        {
            using (var pincel = new SolidBrush(Color.FromArgb(240, 192, 96))) g.FillEllipse(pincel, ponto.X, ponto.Y, 7, 7);
            using (var caneta = new Pen(Color.FromArgb(61, 39, 16))) g.DrawEllipse(caneta, ponto.X, ponto.Y, 7, 7);
        }
    }

    static void Centralizado(Graphics g, string texto, Font fonte, Brush pincel, float meio, float topo)
    {
        var tamanho = g.MeasureString(texto, fonte);
        g.DrawString(texto, fonte, pincel, meio - tamanho.Width / 2f, topo);
    }

    static Color Clarear(Color cor, float quanto)
    {
        return Color.FromArgb(cor.A, (int) (cor.R + (255 - cor.R) * quanto), (int) (cor.G + (255 - cor.G) * quanto),
            (int) (cor.B + (255 - cor.B) * quanto));
    }

    static GraphicsPath Arredondado(Rectangle area, int raio)
    {
        var caminho = new GraphicsPath();
        var d = raio * 2;
        caminho.AddArc(area.X, area.Y, d, d, 180, 90);
        caminho.AddArc(area.Right - d, area.Y, d, d, 270, 90);
        caminho.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
        caminho.AddArc(area.X, area.Bottom - d, d, d, 90, 90);
        caminho.CloseFigure();
        return caminho;
    }

    #endregion
}

/// <summary>
/// Se o Full está liberado neste PC, conferido como o próprio Full confere: a chave é a assinatura do código desta
/// máquina, ou a senha antiga. Aqui só se lê; a compra é no jogo.
/// </summary>
static class Liberacao
{
    const string ChavePublica = "RUNTMSAAAABvEpa7nuexqIia7sO5m0KyRKbAhq1wSy8p1/x3/BI8hBsYIkVLVDYsLJcoK5SSn77b0P3oocYbMU1233m41KAy";
    const string SenhaAntiga = "a05b2bd8b56aa482e078335d4194590216c3a5245e67a388ec78c9f22b3f48f4";
    const string Letras = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static bool Liberado(string ini)
    {
        try
        {
            if (!File.Exists(ini)) return false;

            string chave = null, liberado = null, secao = null;
            foreach (var crua in File.ReadAllLines(ini))
            {
                var linha = crua.Trim();
                if (linha.StartsWith("[")) secao = linha.Trim('[', ']');
                else if (secao == "Menu" && linha.StartsWith("Chave=")) chave = linha.Substring(6);
                else if (secao == "Menu" && linha.StartsWith("Liberado=")) liberado = linha.Substring(9);
            }

            return liberado != null && Resumo(liberado) == SenhaAntiga || chave != null && Boa(chave);
        }
        catch (Exception)
        {
            return false;
        }
    }

    static bool Boa(string digitada)
    {
        var chave = Limpar(digitada);
        if (chave.StartsWith("ZF1")) chave = chave.Substring(3);
        if (chave.Length == 0) return false;

        var assinatura = DeBase32(chave);
        if (assinatura == null || assinatura.Length < 64) return false;
        Array.Resize(ref assinatura, 64);

        var codigo = Limpar(CodigoDaMaquina());
        if (codigo.StartsWith("ZM")) codigo = codigo.Substring(2);

        using (var publica = CngKey.Import(Convert.FromBase64String(ChavePublica), CngKeyBlobFormat.EccPublicBlob))
        using (var ecdsa = new ECDsaCng(publica))
        {
            ecdsa.HashAlgorithm = CngAlgorithm.Sha256;
            return ecdsa.VerifyData(Encoding.ASCII.GetBytes("ZF1:" + codigo), assinatura);
        }
    }

    static string CodigoDaMaquina()
    {
        string id = null;
        try
        {
            using (var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var chave = raiz.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                id = chave == null ? null : chave.GetValue("MachineGuid") as string;
        }
        catch (Exception)
        {
            // Os nomes abaixo.
        }

        if (string.IsNullOrEmpty(id)) id = Environment.MachineName + "|" + Environment.UserName;

        byte[] resumo;
        using (var sha = SHA256.Create()) resumo = sha.ComputeHash(Encoding.UTF8.GetBytes("zenite-maquina:" + id.ToLowerInvariant()));

        var corpo = ParaBase32(resumo).Substring(0, 16);
        return "ZM-" + corpo.Substring(0, 4) + "-" + corpo.Substring(4, 4) + "-" + corpo.Substring(8, 4) + "-" + corpo.Substring(12, 4);
    }

    static string Limpar(string texto)
    {
        var limpo = new StringBuilder();
        foreach (var letra in (texto ?? "").ToUpperInvariant())
        {
            if (letra == '-' || char.IsWhiteSpace(letra)) continue;
            limpo.Append(letra == 'O' ? '0' : letra == 'I' || letra == 'L' ? '1' : letra == 'U' ? 'V' : letra);
        }

        return limpo.ToString();
    }

    static string ParaBase32(byte[] bytes)
    {
        var texto = new StringBuilder();
        int guardado = 0, bits = 0;
        foreach (var b in bytes)
        {
            guardado = (guardado << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                texto.Append(Letras[(guardado >> bits) & 31]);
            }

            guardado &= (1 << bits) - 1;
        }

        if (bits > 0) texto.Append(Letras[(guardado << (5 - bits)) & 31]);
        return texto.ToString();
    }

    static byte[] DeBase32(string texto)
    {
        var saida = new List<byte>();
        int guardado = 0, bits = 0;
        foreach (var letra in texto)
        {
            var valor = Letras.IndexOf(letra);
            if (valor < 0) return null;

            guardado = (guardado << 5) | valor;
            bits += 5;
            if (bits < 8) continue;

            bits -= 8;
            saida.Add((byte) ((guardado >> bits) & 255));
            guardado &= (1 << bits) - 1;
        }

        return saida.ToArray();
    }

    static string Resumo(string texto)
    {
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto ?? ""));
            var hex = new StringBuilder();
            foreach (var b in bytes) hex.Append(b.ToString("x2"));
            return hex.ToString();
        }
    }
}

/// <summary>
/// As cores de cada edição, as mesmas do menu: o Divino do Full e a Floresta do Light.
/// </summary>
sealed class Cores
{
    public Color FundoTopo, FundoBase, Cartao, Moldura, Borda, Texto, Fraco, Destaque, DestaqueClaro, SobreDestaque;

    public static readonly Cores Divino = new Cores
    {
        FundoTopo = Color.FromArgb(10, 8, 28), FundoBase = Color.FromArgb(34, 26, 84), Cartao = Color.FromArgb(26, 22, 64),
        Moldura = Color.FromArgb(212, 169, 42), Borda = Color.FromArgb(92, 70, 16), Texto = Color.FromArgb(244, 240, 255),
        Fraco = Color.FromArgb(169, 159, 224), Destaque = Color.FromArgb(201, 162, 39), DestaqueClaro = Color.FromArgb(255, 231, 106),
        SobreDestaque = Color.FromArgb(42, 28, 0)
    };

    public static readonly Cores Floresta = new Cores
    {
        FundoTopo = Color.FromArgb(47, 63, 122), FundoBase = Color.FromArgb(28, 40, 86), Cartao = Color.FromArgb(37, 51, 106),
        Moldura = Color.FromArgb(122, 79, 36), Borda = Color.FromArgb(61, 39, 16), Texto = Color.FromArgb(255, 255, 255),
        Fraco = Color.FromArgb(184, 196, 238), Destaque = Color.FromArgb(95, 174, 58), DestaqueClaro = Color.FromArgb(155, 224, 90),
        SobreDestaque = Color.FromArgb(15, 42, 5)
    };
}

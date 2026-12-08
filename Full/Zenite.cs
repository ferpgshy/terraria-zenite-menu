// O launcher do Zênite. O instalador compila este arquivo no próprio PC (como o Jogar.exe), em "Mod menu", dentro da
// pasta do jogo, e o atalho "Zênite" da Área de Trabalho abre ele. Mostra a edição e a versão instalada, a mais nova
// do GitHub e as novidades dela, atualiza antes de jogar quando precisa, troca entre Light e Full, e abre o jogo pelo
// Jogar.exe, que também põe o mod de volta depois de uma atualização da Steam.
//   --jogo <pasta>   usa esta pasta do Terraria (para testes)
//   --foto <png>     desenha a janela numa imagem e fecha (para testes)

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
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Programa
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string jogo = null, foto = null;
        for (var i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "--jogo") jogo = args[i + 1];
            if (args[i] == "--foto") foto = args[i + 1];
        }

        var janela = new Launcher(jogo);

        if (foto != null)
        {
            janela.Foto(foto);
            return;
        }

        Application.Run(janela);
    }
}

sealed class Launcher : Form
{
    const string Repositorio = "ferpgshy/terraria-zenite-menu";
    const string Discord = "https://discord.com/users/539517063673282591";
    const int Largura = 980, Altura = 640, Raio = 18;

    enum Estado { Conferindo, Pronto, Desatualizado, SemInternet, Trabalhando }

    readonly string jogo, pastaMod;
    readonly bool full;
    readonly Cores cor;
    readonly List<PointF> estrelas = new List<PointF>();
    readonly List<float> brilhos = new List<float>();
    readonly Dictionary<string, Rectangle> botoes = new Dictionary<string, Rectangle>();
    readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer();

    volatile Estado estado = Estado.Conferindo;
    volatile string instalada, maisNova, aviso;
    volatile int porcento = -1;
    volatile bool jogoAberto;
    List<string> novidades = new List<string>();
    string versaoTerraria, sobre;
    string emCima;

    public Launcher(string pastaDoJogo)
    {
        pastaMod = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        jogo = pastaDoJogo ?? Path.GetDirectoryName(pastaMod);
        full = LerEdicao() == "Full";
        cor = full ? Cores.Divino : Cores.Floresta;
        instalada = LerVersao();

        try
        {
            var exe = Path.Combine(jogo, "Terraria.exe");
            if (File.Exists(exe))
            {
                Icon = Icon.ExtractAssociatedIcon(exe);
                var info = FileVersionInfo.GetVersionInfo(exe);
                versaoTerraria = info.FileMajorPart + "." + info.FileMinorPart + "." + info.FileBuildPart + "." + info.FilePrivatePart;
            }
        }
        catch (Exception)
        {
            // Sem ícone nem versão do jogo.
        }

        Text = "Zênite";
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

        relogio.Interval = 1000;
        relogio.Tick += (s, e) =>
        {
            jogoAberto = Process.GetProcessesByName("Terraria").Length > 0;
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

    #region O que está instalado e o que há de novo

    string LerEdicao()
    {
        try
        {
            var marca = Path.Combine(jogo, "ZeniteEdicao.txt");
            if (File.Exists(marca)) return File.ReadAllText(marca).Trim() == "Full" ? "Full" : "Light";
        }
        catch (Exception)
        {
            // Olha os plugins.
        }

        return File.Exists(Path.Combine(jogo, @"Plugins\GodMode.cs")) ? "Full" : "Light";
    }

    /// <summary>
    /// A versão do mod instalado, que fica escrita no próprio código dos plugins.
    /// </summary>
    string LerVersao()
    {
        try
        {
            var arquivo = Path.Combine(jogo, @"Plugins\Shared\UI\ModUpdate.cs");
            if (!File.Exists(arquivo)) return null;

            var achou = Regex.Match(File.ReadAllText(arquivo), "const string Version = \"([0-9.]+)\"");
            return achou.Success ? achou.Groups[1].Value : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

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

            estado = instalada == null || Comparar(maisNova, instalada) > 0 ? Estado.Desatualizado : Estado.Pronto;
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
            if (linha.Length == 0 || linha.StartsWith("|") || linha.StartsWith(">") || linha.StartsWith("Feche o Terraria")) continue;
            if (linha.StartsWith("#") && linha.Contains("Baixar")) break;

            linha = Regex.Replace(linha, @"\[([^\]]+)\]\([^)]+\)", "$1");
            linha = linha.Replace("**", "").Replace("`", "");

            if (linha.StartsWith("#")) linha = "#" + linha.TrimStart('#').Trim();
            else if (linha.StartsWith("- ")) linha = "•  " + linha.Substring(2);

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
            if (char.IsSurrogate(letra) || letra == '️' || letra == '‍' || (letra >= '☀' && letra <= '➿')) continue;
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

    #region Jogar e atualizar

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
            case "jogar":
                Jogar();
                return;
            case "trocar":
                Trocar();
                return;
            case "pasta":
                Abrir(jogo);
                return;
            case "discord":
                Abrir(Discord);
                return;
            case "github":
                Abrir("https://github.com/" + Repositorio + "/releases/latest");
                return;
        }
    }

    void Jogar()
    {
        if (estado == Estado.Trabalhando || estado == Estado.Conferindo || jogoAberto) return;

        if (estado == Estado.Desatualizado)
        {
            Trabalhar(full ? "Full" : "Light", true);
            return;
        }

        AbrirJogo();
    }

    void Trocar()
    {
        if (estado == Estado.Trabalhando || maisNova == null || jogoAberto) return;

        var outra = full ? "Light" : "Full";
        var texto = full
            ? "Trocar para o Zênite Light, que é grátis?\n\nOs ajustes, as missões e os baús do Full ficam guardados e voltam se você trocar de novo."
            : "Trocar para o Zênite Full?\n\nO Full é pago (US$ 2,00 · R$ 11,38): depois de instalar, a tela de compra aparece no jogo. Os ajustes do Light ficam guardados.";

        if (MessageBox.Show(this, texto, "Zênite", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        Trabalhar(outra, false);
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
        new Thread(() =>
        {
            try
            {
                var pasta = Path.Combine(Path.GetTempPath(), "Zenite atualizacao", versao + "-" + edicao);
                if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
                Directory.CreateDirectory(pasta);

                var zip = Path.Combine(pasta, "pacote.zip");
                var url = "https://github.com/" + Repositorio + "/releases/download/v" + versao + "/terraria-zenite-menu-" +
                          edicao.ToLowerInvariant() + ".zip";

                using (var cliente = new WebClient())
                using (var pronto = new ManualResetEvent(false))
                {
                    Exception falha = null;
                    cliente.Headers[HttpRequestHeader.UserAgent] = "Zenite-launcher";
                    cliente.DownloadProgressChanged += (s, e) =>
                    {
                        porcento = e.ProgressPercentage;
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
                var instalador = Directory.GetFiles(aberto, "atualizar.ps1", SearchOption.AllDirectories);
                if (instalador.Length == 0) throw new Exception("o pacote veio sem o instalador");

                var documentos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"My Games\Terraria");
                var area = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var processo = Process.Start(new ProcessStartInfo
                {
                    FileName = PowerShell32(),
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + instalador[0] + "\" -Jogo \"" + jogo +
                                "\" -Salvos \"" + documentos + "\" -AreaDeTrabalho \"" + area + "\" -SemAbrir",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                });
                processo.WaitForExit();

                if (processo.ExitCode != 0)
                {
                    Falhou(processo.ExitCode == 2 ? "A instalação parou. Veja o aviso que apareceu." : "A instalação não terminou.");
                    return;
                }

                instalada = LerVersao();
                if (LerEdicao() != (full ? "Full" : "Light"))
                {
                    // Outra edição: o launcher novo, com a cara dela, já foi instalado.
                    Invoke((Action) (() =>
                    {
                        Process.Start(Path.Combine(pastaMod, "Zenite.exe"));
                        Close();
                    }));
                    return;
                }

                estado = Estado.Pronto;
                aviso = "Zênite " + instalada + " instalado.";
                Redesenhar();

                if (jogarDepois) Invoke((Action) AbrirJogo);
            }
            catch (Win32Exception ex)
            {
                Falhou(ex.NativeErrorCode == 1223 ? "Precisa clicar em Sim no Windows para instalar." : ex.Message);
            }
            catch (Exception ex)
            {
                Falhou("Não deu para atualizar: " + ex.Message);
            }
        }) { IsBackground = true }.Start();
    }

    void Falhou(string texto)
    {
        aviso = texto;
        estado = instalada == null || Comparar(maisNova, instalada) > 0 ? Estado.Desatualizado : Estado.Pronto;
        porcento = -1;
        Redesenhar();
    }

    /// <summary>
    /// Abre o jogo pelo Jogar.exe, que põe o mod de volta se a Steam tirou, e fecha o launcher.
    /// </summary>
    void AbrirJogo()
    {
        try
        {
            var jogar = Path.Combine(pastaMod, "Jogar.exe");
            if (File.Exists(jogar))
                Process.Start(new ProcessStartInfo(jogar) { WorkingDirectory = pastaMod, UseShellExecute = false });
            else
                Process.Start(new ProcessStartInfo(PowerShell32(), "-NoProfile -ExecutionPolicy Bypass -File \"" +
                                                                   Path.Combine(pastaMod, "atualizar.ps1") + "\" -Jogar")
                {
                    UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = pastaMod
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

    static string PowerShell32()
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
        if (botao == "jogar") return estado != Estado.Trabalhando && estado != Estado.Conferindo && !jogoAberto;
        if (botao == "trocar") return estado != Estado.Trabalhando && maisNova != null && !jogoAberto;
        return true;
    }

    #endregion

    #region Desenho

    public void Foto(string arquivo)
    {
        for (var i = 0; i < 100 && estado == Estado.Conferindo; i++) Thread.Sleep(100);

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

        var tudo = new Rectangle(0, 0, Largura, Altura);
        Fundo(g, tudo);

        // O topo: a marca pequena e os botões da janela.
        using (var fonte = new Font("Segoe UI Semibold", 10f))
        using (var pincel = new SolidBrush(cor.Fraco))
            g.DrawString("ZÊNITE  ·  " + (full ? "FULL" : "LIGHT"), fonte, pincel, 26, 20);

        BotaoJanela(g, "minimizar", new Rectangle(Largura - 96, 14, 36, 30), "—");
        BotaoJanela(g, "fechar", new Rectangle(Largura - 54, 14, 36, 30), "✕");

        // O título.
        var meio = Largura / 2f;
        Titulo(g, "ZÊNITE", meio, 72);

        using (var fonte = new Font("Segoe UI", 13f))
        using (var pincel = new SolidBrush(cor.Fraco))
        {
            var lema = full ? "Full  ·  Poder absoluto" : "Light  ·  Tire a chatice, não o desafio";
            Centralizado(g, lema, fonte, pincel, meio, 172);
        }

        Versoes(g, meio, 214);

        // O botão de jogar.
        var jogar = new Rectangle((int) meio - 170, 270, 340, 70);
        BotaoGrande(g, jogar);

        var embaixo = jogar.Bottom + 14;
        if (estado == Estado.Trabalhando && porcento >= 0)
        {
            var barra = new Rectangle((int) meio - 220, embaixo, 440, 8);
            using (var fundo = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(fundo, Arredondado(barra, 4));
            var cheio = new Rectangle(barra.X, barra.Y, Math.Max(8, barra.Width * porcento / 100), barra.Height);
            using (var pincel = new LinearGradientBrush(barra, cor.Destaque, cor.DestaqueClaro, 0f)) g.FillPath(pincel, Arredondado(cheio, 4));
            embaixo += 16;
        }

        var mensagem = aviso ?? Situacao();
        if (mensagem != null)
            using (var fonte = new Font("Segoe UI", 10.5f))
            using (var pincel = new SolidBrush(cor.Fraco))
                Centralizado(g, mensagem, fonte, pincel, meio, embaixo);

        Novidades(g, new Rectangle((int) meio - 330, 392, 660, 170));
        Rodape(g);

        // A moldura.
        using (var borda = new Pen(cor.Moldura, full ? 2f : 8f))
            g.DrawPath(borda, Arredondado(new Rectangle(full ? 1 : 4, full ? 1 : 4, Largura - (full ? 3 : 9), Altura - (full ? 3 : 9)), Raio));

        if (!full) Pregos(g);
    }

    string Situacao()
    {
        if (jogoAberto) return "O Terraria já está aberto.";

        switch (estado)
        {
            case Estado.Conferindo: return "Conferindo a versão mais nova…";
            case Estado.Desatualizado: return "Saiu uma versão nova: ela é instalada antes de jogar.";
            case Estado.SemInternet: return "Sem conexão com o GitHub agora. Dá para jogar assim mesmo.";
            default: return null;
        }
    }

    void Fundo(Graphics g, Rectangle tudo)
    {
        using (var degrade = new LinearGradientBrush(tudo, cor.FundoTopo, cor.FundoBase, 90f)) g.FillRectangle(degrade, tudo);

        if (full)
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

        // Um brilho atrás do título.
        using (var caminho = new GraphicsPath())
        {
            caminho.AddEllipse(Largura / 2f - 360, -40, 720, 380);
            using (var brilho = new PathGradientBrush(caminho))
            {
                brilho.CenterColor = Color.FromArgb(full ? 70 : 50, cor.Destaque);
                brilho.SurroundColors = new[] { Color.FromArgb(0, cor.Destaque) };
                g.FillPath(brilho, caminho);
            }
        }
    }

    void Titulo(Graphics g, string texto, float meio, float topo)
    {
        using (var familia = new FontFamily("Segoe UI Black"))
        using (var caminho = new GraphicsPath())
        {
            caminho.AddString(texto, familia, (int) FontStyle.Regular, 92f, new PointF(0, 0), StringFormat.GenericTypographic);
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

    void Versoes(Graphics g, float meio, int topo)
    {
        var pedacos = new List<KeyValuePair<string, Color>>
        {
            new KeyValuePair<string, Color>("Instalado  " + (instalada ?? "?"), cor.Texto),
            new KeyValuePair<string, Color>("Mais nova  " + (maisNova ?? "…"), cor.Texto)
        };

        string etiqueta;
        Color tom;
        switch (estado)
        {
            case Estado.Pronto:
                etiqueta = "✓  Atualizado";
                tom = Color.FromArgb(110, 220, 120);
                break;
            case Estado.Desatualizado:
                etiqueta = "★  Atualização disponível";
                tom = cor.DestaqueClaro;
                break;
            case Estado.SemInternet:
                etiqueta = "Sem internet";
                tom = cor.Fraco;
                break;
            case Estado.Trabalhando:
                etiqueta = "Atualizando…";
                tom = cor.DestaqueClaro;
                break;
            default:
                etiqueta = "Conferindo…";
                tom = cor.Fraco;
                break;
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
        var texto = jogoAberto ? "JOGO ABERTO" :
            estado == Estado.Trabalhando ? "ATUALIZANDO…" :
            estado == Estado.Conferindo ? "CONFERINDO…" :
            estado == Estado.Desatualizado ? "ATUALIZAR E JOGAR" : "JOGAR";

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

        // O brilho de cima do botão.
        var reflexo = new Rectangle(area.X + 6, area.Y + 4, area.Width - 12, area.Height / 2 - 4);
        using (var pincel = new LinearGradientBrush(reflexo, Color.FromArgb(ativo ? 70 : 20, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
            g.FillPath(pincel, Arredondado(reflexo, 10));

        using (var fonte = new Font("Segoe UI Black", texto.Length > 10 ? 17f : 22f))
        using (var pincel = new SolidBrush(ativo ? cor.SobreDestaque : Color.FromArgb(170, 170, 180)))
        {
            var tamanho = g.MeasureString(texto, fonte);
            g.DrawString(texto, fonte, pincel, area.X + (area.Width - tamanho.Width) / 2f, area.Y + (area.Height - tamanho.Height) / 2f + 1);
        }
    }

    void Novidades(Graphics g, Rectangle area)
    {
        using (var fundo = new SolidBrush(Color.FromArgb(full ? 150 : 170, cor.Cartao))) g.FillPath(fundo, Arredondado(area, 12));
        using (var borda = new Pen(Color.FromArgb(80, cor.Moldura))) g.DrawPath(borda, Arredondado(area, 12));

        var assunto = sobre != null && sobre.Contains(":") ? sobre.Substring(sobre.IndexOf(':') + 1).Trim() : null;
        var titulo = maisNova == null ? "Novidades" : "Novidades da " + maisNova + (assunto != null ? "  ·  " + assunto : "");

        using (var fonteTitulo = new Font("Segoe UI Semibold", 11.5f))
        using (var pincelTitulo = new SolidBrush(cor.DestaqueClaro))
            g.DrawString(titulo, fonteTitulo, pincelTitulo, area.X + 18, area.Y + 12);

        var y = area.Y + 40f;
        var limite = area.Bottom - 12;

        using (var fonte = new Font("Segoe UI", 10f))
        using (var forte = new Font("Segoe UI Semibold", 10f))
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

                // O primeiro título costuma repetir o nome da versão, que já está em cima.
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
        var nomes = new[]
        {
            new KeyValuePair<string, string>("pasta", "Pasta do jogo"),
            new KeyValuePair<string, string>("trocar", full ? "Trocar para o Light" : "Trocar para o Full"),
            new KeyValuePair<string, string>("discord", "Discord"),
            new KeyValuePair<string, string>("github", "GitHub")
        };

        using (var fonte = new Font("Segoe UI Semibold", 10f))
        {
            var larguras = new float[nomes.Length];
            var total = 0f;
            for (var i = 0; i < nomes.Length; i++)
            {
                larguras[i] = g.MeasureString(nomes[i].Value, fonte).Width + 30;
                total += larguras[i] + 10;
            }

            var x = Largura / 2f - (total - 10) / 2f;
            for (var i = 0; i < nomes.Length; i++)
            {
                var area = new Rectangle((int) x, Altura - 66, (int) larguras[i], 32);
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
        using (var pincel = new SolidBrush(full ? Color.FromArgb(150, cor.Fraco) : Color.FromArgb(220, 255, 255, 255)))
        {
            var texto = (versaoTerraria == null ? "" : "Terraria " + versaoTerraria + "   ·   ") + "Zênite " + (full ? "Full" : "Light");
            var tamanho = g.MeasureString(texto, fonte);
            g.DrawString(texto, fonte, pincel, Largura - tamanho.Width - 26, Altura - (full ? 24 : 34));
        }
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

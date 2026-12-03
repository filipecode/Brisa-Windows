using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using DrawingColor = System.Drawing.Color;

namespace Brisa;

public partial class MainWindow : Window
{
    private const string Site = "https://www.youtube.com";
    private const string AbaInicial = "/feed/subscriptions";
    private const string AbaMusica = "https://music.youtube.com/";

    private sealed record Secao(string Nome, string Caminho);

    private static readonly Secao[] Secoes =
    [
        new("Inscrições", "/feed/subscriptions"),
        new("Assistir mais tarde", "/playlist?list=WL"),
        new("Indicações", "/"),
        new("Histórico", "/feed/history"),
        new("Playlists", "/feed/playlists"),
        new("Canais", "/feed/channels"),
        new("Música", AbaMusica),
    ];

    private static readonly string[] HostsPermitidos =
    [
        "youtube.com",
        "google.com",
        "google.com.br",
        "gstatic.com",
        "googleusercontent.com",
        "youtube-nocookie.com",
        "ytimg.com",
        "googlevideo.com",
        "gg.google.com"
    ];

    private static readonly string[] HostsAvatarPermitidos =
    [
        "googleusercontent.com",
        "ggpht.com",
        "gstatic.com",
        "ytimg.com"
    ];

    private sealed class TabEntry
    {
        public required string Caminho { get; init; }
        public required WebView2 View { get; init; }
        public string? ScriptIdYouTube { get; set; }
        public string? ScriptIdMusic { get; set; }
        public bool Initialized { get; set; }
        public bool IsLoading { get; set; }
        public bool Crashed { get; set; }
    }

    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    })
    {
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 512 * 1024
    };

    private readonly AppConfig _config;
    private readonly string _estiloCss;
    private readonly string _telaJs;

    private CoreWebView2Environment? _env;
    private readonly Dictionary<string, TabEntry> _paginas = new();
    private string _abaAtual = AbaInicial;
    private TabEntry? _atual;

    private readonly Queue<string> _filaPre = new();
    private TabEntry? _carregandoPre;
    private bool _comecouPre;
    private readonly DispatcherTimer _timerAtualizar;
    private DispatcherTimer? _timerPreTimeout;

    private bool _cinema;
    private bool _telaCheiaUsuario;
    private bool _telaCheiaElemento;
    private WindowState _estadoAntesTelaCheia = WindowState.Normal;
    private string _ultimoAvisoLayout = "";
    private string _fotoContaUrl = "";

    private Idioma IdiomaAtual => Textos.ResolverIdioma(_config.Idioma);
    private string Tr(string pt) => Textos.Tr(pt, IdiomaAtual);

    private IEnumerable<Secao> AbasVisiveis =>
        Secoes.Where(s => s.Caminho == AbaInicial || !_config.AbasOcultas.Contains(s.Caminho));

    private static string EnderecoDaAba(string caminho) =>
        caminho.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? caminho : Site + caminho;

    private static bool HostDeDentro(string? host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        var h = host.ToLowerInvariant();
        foreach (var permitido in HostsPermitidos)
        {
            if (h == permitido || h.EndsWith("." + permitido, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static bool HostDeAvatar(string? host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        var h = host.ToLowerInvariant();
        foreach (var permitido in HostsAvatarPermitidos)
        {
            if (h == permitido || h.EndsWith("." + permitido, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    // Abre apenas links web (http/https) no navegador padrão; nunca arquivos locais nem outros programas/protocolos.
    private static void AbrirForaDoApp(Uri uri)
    {
        if (uri.IsFile || uri.IsUnc || string.IsNullOrWhiteSpace(uri.Host)) return;
        var esquema = uri.Scheme.ToLowerInvariant();
        if (esquema is not ("http" or "https")) return;
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ignora erro caso não haja navegador configurado
        }
    }

    private static string LerRecurso(string sufixo)
    {
        var asm = Assembly.GetExecutingAssembly();
        var nome = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(sufixo, StringComparison.OrdinalIgnoreCase));
        if (nome == null) return "";
        using var stream = asm.GetManifestResourceStream(nome);
        if (stream == null) return "";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public MainWindow()
    {
        InitializeComponent();

        _config = AppConfig.Load();
        _estiloCss = LerRecurso("estilo.css");
        _telaJs = LerRecurso("tela.js");

        // Restaura tamanho e posição da janela
        Width = Math.Clamp(_config.WindowWidth, MinWidth, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(_config.WindowHeight, MinHeight, SystemParameters.VirtualScreenHeight);
        if (_config.WindowLeft.HasValue && _config.WindowTop.HasValue)
        {
            var left = _config.WindowLeft.Value;
            var top = _config.WindowTop.Value;
            if (left > SystemParameters.VirtualScreenLeft - Width + 100 &&
                left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
                top > SystemParameters.VirtualScreenTop - 50 &&
                top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top = top;
            }
        }
        if (_config.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }

        CarregarAvatarSalvo();
        MontarAbas();
        AtualizarTextosInterface();
        AplicarTemaNaJanela();

        // A cada 10 min, atualiza abas pré-carregadas que estão paradas em sua página inicial
        _timerAtualizar = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        _timerAtualizar.Tick += (_, _) => AtualizarAbasPorTras();
        _timerAtualizar.Start();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        AtualizarMargemMaximizada();
        AplicarTemaNaJanela();

        try
        {
            Directory.CreateDirectory(AppConfig.WebViewDataDir);
            _env = await CoreWebView2Environment.CreateAsync(null, AppConfig.WebViewDataDir);
        }
        catch (Exception ex)
        {
            var msg = IdiomaAtual == Idioma.Pt
                ? $"Não foi possível iniciar o Microsoft Edge WebView2.\n\nVerifique se o WebView2 Runtime está instalado.\n\nDetalhes: {ex.Message}"
                : string.Format(Tr("ErroWebView2"), ex.Message);
            MessageBox.Show(msg, "Brisa", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        var inicial = await CriarOuObterPaginaAsync(AbaInicial, navegarAgora: false);
        _atual = inicial;
        _abaAtual = AbaInicial;
        MostrarAba(inicial);
        await AvisarIdiomaAoYouTubeAsync(inicial);
        inicial.View.CoreWebView2.Navigate(EnderecoDaAba(AbaInicial));
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _timerAtualizar.Stop();
        _timerPreTimeout?.Stop();

        if (WindowState == WindowState.Normal)
        {
            _config.WindowWidth = Width;
            _config.WindowHeight = Height;
            _config.WindowLeft = Left;
            _config.WindowTop = Top;
            _config.WindowMaximized = false;
        }
        else if (WindowState == WindowState.Maximized && !_telaCheiaUsuario && !_telaCheiaElemento)
        {
            _config.WindowWidth = RestoreBounds.Width;
            _config.WindowHeight = RestoreBounds.Height;
            _config.WindowLeft = RestoreBounds.Left;
            _config.WindowTop = RestoreBounds.Top;
            _config.WindowMaximized = true;
        }
        _config.Save();

        foreach (var entry in _paginas.Values)
        {
            try { entry.View.Dispose(); } catch { }
        }
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        AtualizarMargemMaximizada();
        AtualizarIconeMaximizar();
        _ = AvisarLayoutDaPaginaAsync();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _ = AvisarLayoutDaPaginaAsync();
    }

    private void AtualizarMargemMaximizada()
    {
        bool emTelaCheia = _telaCheiaUsuario || _telaCheiaElemento;
        if (WindowState == WindowState.Maximized && !emTelaCheia)
        {
            RootGrid.Margin = new Thickness(7);
        }
        else
        {
            RootGrid.Margin = new Thickness(0);
        }
        NativeWindow.ApplyCornerPreference(this, WindowState == WindowState.Normal && !emTelaCheia);
    }

    private void AtualizarIconeMaximizar()
    {
        if (WindowState == WindowState.Maximized)
        {
            MaximizeIconPath.Data = Geometry.Parse("M4 6 H12 V14 H4 Z M6 6 V4 H14 V12 H12");
            BtnMaximize.ToolTip = Tr("Restaurar");
        }
        else
        {
            MaximizeIconPath.Data = Geometry.Parse("M4 4 H14 V14 H4 Z");
            BtnMaximize.ToolTip = Tr("Maximizar");
        }
    }

    // ---------- Scripts injetados no documento ----------

    private string ModoRecAtual => _config.ModoRecomendacoes is "todas" or "inscritos" or "desligadas"
        ? _config.ModoRecomendacoes
        : (_config.SemRecomendacoes ? "desligadas" : "inscritos");

    private string MontarScriptYouTube()
    {
        var claroJs = _config.TemaClaro ? "true" : "false";
        var modoRec = ModoRecAtual;
        var semRecJs = modoRec == "desligadas" ? "true" : "false";
        var modoRecJson = JsonSerializer.Serialize(modoRec);
        var textosJson = JsonSerializer.Serialize(Textos.TextosDaPagina(IdiomaAtual));
        var cssJson = JsonSerializer.Serialize(_estiloCss);

        return
            "(function(){\n" +
            "if (window.top !== window.self) return;\n" +
            "if (/(^|\\.)youtube\\.com$/.test(location.hostname) && location.hostname !== 'music.youtube.com') {\n" +
            $"const TELA_CLARO = {claroJs};\n" +
            $"const TELA_SEM_REC = {semRecJs};\n" +
            $"const TELA_MODO_REC = {modoRecJson};\n" +
            $"const TELA_TEXTOS = {textosJson};\n" +
            $"const TELA_CSS = {cssJson};\n" +
            _telaJs + "\n}\n})();";
    }

    private static string MontarScriptMusica() =>
        """
        (function(){
          if (window.top !== window.self || location.hostname !== 'music.youtube.com') return;
          const aplicar = () => {
            if (document.getElementById('brisa-musica-scroll')) return;
            const alvo = document.head || document.documentElement;
            if (!alvo) return;
            const s = document.createElement('style');
            s.id = 'brisa-musica-scroll';
            s.textContent = 'html, body, * { scrollbar-width: none !important; } ::-webkit-scrollbar { display: none !important; width: 0 !important; height: 0 !important; }';
            alvo.appendChild(s);
          };
          if (document.documentElement) aplicar();
          else {
            const obs = new MutationObserver(() => { if (document.documentElement) { obs.disconnect(); aplicar(); } });
            obs.observe(document, { childList: true });
            document.addEventListener('DOMContentLoaded', aplicar, { once: true });
          }
        })();
        """;

    private async Task AtualizarScriptsDeInjecaoAsync(TabEntry entry)
    {
        if (!entry.Initialized || entry.View.CoreWebView2 == null) return;
        var core = entry.View.CoreWebView2;

        if (!string.IsNullOrEmpty(entry.ScriptIdYouTube))
            core.RemoveScriptToExecuteOnDocumentCreated(entry.ScriptIdYouTube);
        if (!string.IsNullOrEmpty(entry.ScriptIdMusic))
            core.RemoveScriptToExecuteOnDocumentCreated(entry.ScriptIdMusic);

        entry.ScriptIdYouTube = await core.AddScriptToExecuteOnDocumentCreatedAsync(MontarScriptYouTube());
        entry.ScriptIdMusic = await core.AddScriptToExecuteOnDocumentCreatedAsync(MontarScriptMusica());
    }

    private async Task AtualizarScriptsEmTodasAbasAsync()
    {
        foreach (var entry in _paginas.Values.ToList())
        {
            await AtualizarScriptsDeInjecaoAsync(entry);
        }
    }

    // ---------- Criação e gerenciamento de abas WebView2 ----------

    private DrawingColor CorFundoWebView(string caminho)
    {
        if (caminho == AbaMusica) return DrawingColor.Black;
        return _config.TemaClaro
            ? DrawingColor.FromArgb(245, 245, 247)
            : DrawingColor.FromArgb(10, 10, 13);
    }

    private CoreWebView2PreferredColorScheme EsquemaCorWebView(string caminho)
    {
        if (caminho == AbaMusica || !_config.TemaClaro)
            return CoreWebView2PreferredColorScheme.Dark;
        return CoreWebView2PreferredColorScheme.Light;
    }

    private async Task<TabEntry> CriarOuObterPaginaAsync(string caminho, bool navegarAgora = true)
    {
        if (_paginas.TryGetValue(caminho, out var existente))
            return existente;

        var wv = new WebView2
        {
            Visibility = Visibility.Collapsed,
            DefaultBackgroundColor = CorFundoWebView(caminho),
            ZoomFactor = _config.Zoom
        };

        var entry = new TabEntry { Caminho = caminho, View = wv };
        _paginas[caminho] = entry;
        TabHost.Children.Add(wv);

        await wv.EnsureCoreWebView2Async(_env);
        entry.Initialized = true;

        var core = wv.CoreWebView2;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = true;
        core.Profile.PreferredColorScheme = EsquemaCorWebView(caminho);

        await AtualizarScriptsDeInjecaoAsync(entry);

        // Blindagem: impede o WebView2 de acionar protocolos externos do Windows, downloads ou permissões sensíveis
        core.LaunchingExternalUriScheme += (_, args) => { args.Cancel = true; };
        core.DownloadStarting += (_, args) => { args.Cancel = true; args.Handled = true; };
        core.PermissionRequested += (_, args) => { args.State = CoreWebView2PermissionState.Deny; };

        core.NavigationStarting += (_, args) => OnNavigationStarting(entry, args);
        core.ContentLoading += (_, _) => _ = AvisarLayoutDaPaginaAsync(forcar: true, apenas: entry);
        core.NavigationCompleted += (_, _) => OnNavigationCompleted(entry);
        core.SourceChanged += (_, _) =>
        {
            if (entry == _atual)
            {
                MarcarSecao();
                AtualizarSetas();
            }
        };
        core.HistoryChanged += (_, _) =>
        {
            if (entry == _atual) AtualizarSetas();
        };
        core.NewWindowRequested += (_, args) => OnNewWindowRequested(entry, args);
        core.WebMessageReceived += (_, args) => OnWebMessageReceived(entry, args);
        core.ContainsFullScreenElementChanged += (_, _) => OnContainsFullScreenChanged(entry);
        core.ProcessFailed += (_, _) => OnProcessFailed(entry);

        if (navegarAgora)
        {
            entry.IsLoading = true;
            core.Navigate(EnderecoDaAba(caminho));
        }

        return entry;
    }

    private void MostrarAba(TabEntry alvo)
    {
        foreach (var entry in _paginas.Values)
        {
            entry.View.Visibility = entry == alvo ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnNavigationStarting(TabEntry entry, CoreWebView2NavigationStartingEventArgs args)
    {
        if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri))
        {
            args.Cancel = true;
            return;
        }
        var esquema = uri.Scheme.ToLowerInvariant();
        if (esquema is "about" or "blob" or "data") return;

        // Bloqueia qualquer protocolo que não seja web (file://, mailto:, ms-msdt:, shell:, etc.)
        if (esquema is not ("http" or "https"))
        {
            args.Cancel = true;
            return;
        }

        // Link de fora que passa pelo /redirect do YouTube: abre destino web no navegador padrão
        if (HostDeDentro(uri.Host) && uri.AbsolutePath == "/redirect")
        {
            args.Cancel = true;
            var destino = ExtrairParametroQuery(uri.Query, "q");
            if (!string.IsNullOrEmpty(destino) && Uri.TryCreate(destino, UriKind.Absolute, out var fora))
            {
                AbrirForaDoApp(fora);
            }
            return;
        }

        // Shorts abre como vídeo normal
        if (HostDeDentro(uri.Host) && uri.AbsolutePath.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase))
        {
            var resto = uri.AbsolutePath["/shorts/".Length..];
            var id = resto.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            bool valido = !string.IsNullOrEmpty(id) &&
                          id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_');
            args.Cancel = true;
            var novaUrl = Site + (valido ? "/watch?v=" + id : AbaInicial);
            entry.View.CoreWebView2.Navigate(novaUrl);
            return;
        }

        // Links externos web abrem no navegador padrão
        if (!HostDeDentro(uri.Host))
        {
            args.Cancel = true;
            AbrirForaDoApp(uri);
            return;
        }

        entry.IsLoading = true;
    }

    private void OnNavigationCompleted(TabEntry entry)
    {
        entry.IsLoading = false;
        _ = GarantirScriptInjetadoAsync(entry);
        _ = AvisarLayoutDaPaginaAsync(forcar: true, apenas: entry);

        if (entry == _atual)
        {
            MarcarSecao();
            AtualizarSetas();
            AgendarAtualizacaoFotoConta();
        }

        if (!_comecouPre && entry.Caminho == AbaInicial)
        {
            _comecouPre = true;
            ComecarPreCarregamento();
        }
        else if (entry == _carregandoPre)
        {
            _carregandoPre = null;
            _timerPreTimeout?.Stop();
            _ = ProximaPreAsync();
        }
    }

    private async Task GarantirScriptInjetadoAsync(TabEntry entry)
    {
        if (!entry.Initialized || entry.View.CoreWebView2 == null) return;
        try
        {
            if (entry.Caminho == AbaMusica)
            {
                await entry.View.ExecuteScriptAsync(MontarScriptMusica());
            }
            else
            {
                var ok = await entry.View.ExecuteScriptAsync("!!(window.__tela && document.getElementById('tela-estilo'))");
                if (ok != "true")
                {
                    await entry.View.ExecuteScriptAsync("window.__tela = false;");
                    await entry.View.ExecuteScriptAsync(MontarScriptYouTube());
                }
            }
        }
        catch { }
    }

    private void OnNewWindowRequested(TabEntry entry, CoreWebView2NewWindowRequestedEventArgs args)
    {
        args.Handled = true;
        if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri)) return;
        var esquema = uri.Scheme.ToLowerInvariant();
        if (esquema is not ("http" or "https")) return;

        if (HostDeDentro(uri.Host))
        {
            entry.View.CoreWebView2.Navigate(uri.AbsoluteUri);
        }
        else
        {
            AbrirForaDoApp(uri);
        }
    }

    private void OnWebMessageReceived(TabEntry entry, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (entry != _atual) return;
        // Só aceita mensagens vindas de páginas HTTPS do próprio YouTube/Google
        if (!Uri.TryCreate(args.Source, UriKind.Absolute, out var origem) ||
            !origem.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
            !HostDeDentro(origem.Host))
        {
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(args.WebMessageAsJson);
            if (!doc.RootElement.TryGetProperty("acao", out var acaoProp)) return;
            var acao = acaoProp.GetString();
            switch (acao)
            {
                case "sairCinema":
                    if (_cinema) SairCinema();
                    break;
                case "telaCheia":
                    AlternarTelaCheiaUsuario();
                    break;
            }
        }
        catch
        {
            // Ignora mensagens inesperadas
        }
    }

    private void OnContainsFullScreenChanged(TabEntry entry)
    {
        if (entry != _atual || !entry.Initialized) return;
        _telaCheiaElemento = entry.View.CoreWebView2.ContainsFullScreenElement;
        AtualizarEstadoTelaCheia();
    }

    private void OnProcessFailed(TabEntry entry)
    {
        if (entry == _atual)
        {
            try { entry.View.CoreWebView2?.Reload(); } catch { }
        }
        else
        {
            entry.Crashed = true;
        }
    }

    private static string? ExtrairParametroQuery(string query, string chave)
    {
        if (string.IsNullOrEmpty(query)) return null;
        var q = query.TrimStart('?');
        foreach (var parte in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = parte.IndexOf('=');
            if (idx <= 0) continue;
            var k = Uri.UnescapeDataString(parte[..idx]);
            if (string.Equals(k, chave, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(parte[(idx + 1)..].Replace('+', ' '));
            }
        }
        return null;
    }

    // ---------- Pré-carregamento e atualização em segundo plano ----------

    private List<string> AbasParaPreCarregar()
    {
        var visiveis = AbasVisiveis.Select(s => s.Caminho).ToList();
        return _config.PreCarregar switch
        {
            "todas" => visiveis,
            "desligado" => [AbaInicial],
            _ => visiveis.Where(c => Secoes.Take(4).Any(s => s.Caminho == c)).ToList()
        };
    }

    private void ComecarPreCarregamento()
    {
        _filaPre.Clear();
        foreach (var c in AbasParaPreCarregar())
        {
            if (!_paginas.ContainsKey(c))
                _filaPre.Enqueue(c);
        }
        if (_carregandoPre == null)
            _ = ProximaPreAsync();
    }

    private async Task ProximaPreAsync()
    {
        while (_filaPre.Count > 0)
        {
            var c = _filaPre.Dequeue();
            if (_paginas.ContainsKey(c)) continue;

            var entry = await CriarOuObterPaginaAsync(c, navegarAgora: true);
            _carregandoPre = entry;

            _timerPreTimeout?.Stop();
            _timerPreTimeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _timerPreTimeout.Tick += (_, _) =>
            {
                _timerPreTimeout.Stop();
                if (_carregandoPre == entry)
                {
                    _carregandoPre = null;
                    _ = ProximaPreAsync();
                }
            };
            _timerPreTimeout.Start();
            return;
        }
        _carregandoPre = null;
    }

    private void EscolherPreCarregamento(string modo)
    {
        _config.PreCarregar = modo;
        _config.Save();

        var manter = new HashSet<string>(AbasParaPreCarregar()) { _abaAtual, AbaInicial };
        foreach (var c in _paginas.Keys.Where(k => !manter.Contains(k)).ToList())
        {
            DescartarPagina(c);
        }
        ComecarPreCarregamento();
    }

    private void DescartarPagina(string caminho)
    {
        if (!_paginas.Remove(caminho, out var entry)) return;
        TabHost.Children.Remove(entry.View);
        try { entry.View.Dispose(); } catch { }
    }

    private void AtualizarAbasPorTras()
    {
        foreach (var (caminho, entry) in _paginas)
        {
            if (entry == _atual || entry.IsLoading || entry.Crashed || !entry.Initialized) continue;
            if (CaminhoAtualDe(entry) == caminho)
            {
                try { entry.View.CoreWebView2.Reload(); } catch { }
            }
        }
    }

    private static string? CaminhoAtualDe(TabEntry entry)
    {
        if (!entry.Initialized) return null;
        var src = entry.View.CoreWebView2.Source;
        if (!Uri.TryCreate(src, UriKind.Absolute, out var u)) return null;
        if (src.StartsWith(AbaMusica, StringComparison.OrdinalIgnoreCase)) return AbaMusica;
        return u.AbsolutePath + u.Query;
    }

    private static async Task PausarVideosAsync(TabEntry? entry)
    {
        if (entry == null || !entry.Initialized) return;
        try
        {
            await entry.View.ExecuteScriptAsync(
                "(function(){var p=document.getElementById('movie_player');if(p&&p.pauseVideo)p.pauseVideo();document.querySelectorAll('video').forEach(function(x){if(!x.paused)x.pause();});})()");
        }
        catch { }
    }

    // ---------- Navegação entre abas ----------

    private async Task NavegarAbaAsync(string caminho)
    {
        if (_cinema) SairCinema();
        if (caminho == _abaAtual)
        {
            await VoltarAoInicioDaAbaAsync(_atual, caminho);
            return;
        }

        if (_abaAtual != AbaMusica)
            await PausarVideosAsync(_atual);

        var entry = await CriarOuObterPaginaAsync(caminho, navegarAgora: true);
        if (entry.Crashed)
        {
            entry.Crashed = false;
            try { entry.View.CoreWebView2.Reload(); } catch { }
        }

        _abaAtual = caminho;
        _atual = entry;
        MostrarAba(entry);
        AplicarTemaNaJanela();
        AtualizarTextosInterface();
        AtualizarSetas();
        MarcarSecao();
        await AvisarLayoutDaPaginaAsync(forcar: true, apenas: entry);
        entry.View.Focus();
    }

    private async Task VoltarAoInicioDaAbaAsync(TabEntry? entry, string caminho)
    {
        if (entry == null || !entry.Initialized) return;
        var urlDestino = EnderecoDaAba(caminho);
        var src = entry.View.CoreWebView2.Source;

        if (!Uri.TryCreate(src, UriKind.Absolute, out var u) ||
            !(u.Host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase) ||
              u.Host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase)) ||
            caminho == AbaMusica)
        {
            entry.View.CoreWebView2.Navigate(urlDestino);
            return;
        }

        var cJson = JsonSerializer.Serialize(caminho);
        var urlJson = JsonSerializer.Serialize(urlDestino);
        var js = $"(function(){{ if (window.telaNavegar) {{ window.telaNavegar({cJson}).then(function(ok){{ if (!ok) location.assign({urlJson}); }}); }} else {{ location.assign({urlJson}); }} }})()";
        try
        {
            await entry.View.ExecuteScriptAsync(js);
        }
        catch
        {
            entry.View.CoreWebView2.Navigate(urlDestino);
        }
    }

    private void MontarAbas()
    {
        TabsPanel.Children.Clear();
        var style = (Style)FindResource("SectionTabBtn");
        foreach (var s in AbasVisiveis)
        {
            var btn = new Button
            {
                Content = Tr(s.Nome),
                ToolTip = Tr(s.Nome),
                Style = style,
                Tag = s.Caminho == _abaAtual ? "Active" : null,
                DataContext = s.Caminho
            };
            btn.Click += (_, _) => _ = NavegarAbaAsync(s.Caminho);
            TabsPanel.Children.Add(btn);
        }
    }

    private void MarcarSecao()
    {
        foreach (var child in TabsPanel.Children.OfType<Button>())
        {
            var caminho = child.DataContext as string;
            child.Tag = caminho == _abaAtual ? "Active" : null;
        }

        bool emWatch = false;
        if (_atual is { Initialized: true } &&
            Uri.TryCreate(_atual.View.CoreWebView2.Source, UriKind.Absolute, out var u))
        {
            emWatch = u.AbsolutePath == "/watch";
        }

        BtnCinema.IsEnabled = emWatch;
        if (_cinema && !emWatch)
            SairCinema();
    }

    private void AtualizarSetas()
    {
        if (_atual is { Initialized: true })
        {
            BtnBack.IsEnabled = _atual.View.CoreWebView2.CanGoBack;
            BtnForward.IsEnabled = _atual.View.CoreWebView2.CanGoForward;
        }
        else
        {
            BtnBack.IsEnabled = false;
            BtnForward.IsEnabled = false;
        }
    }

    // ---------- Layout adaptável (--tela-topo e --tela-colunas) ----------

    private async Task AvisarLayoutDaPaginaAsync(bool forcar = false, TabEntry? apenas = null)
    {
        var larguraTela = TabHost.ActualWidth;
        if (larguraTela <= 0) larguraTela = Math.Max(800, ActualWidth);
        var zoom = Math.Max(0.3, _config.Zoom);
        var largura = larguraTela / zoom;
        var colunas = Math.Clamp((int)((largura - 112 + 40) / (380 + 40)), 1, 6);

        var aviso = $"0/{colunas}";
        if (!forcar && aviso == _ultimoAvisoLayout && apenas == null) return;
        if (apenas == null) _ultimoAvisoLayout = aviso;

        var js =
            "(function(){var s=document.getElementById('tela-topo');if(!s){s=document.createElement('style');s.id='tela-topo';(document.head||document.documentElement).appendChild(s);}" +
            $"s.textContent=':root{{--tela-topo:0px !important;--tela-colunas:{colunas} !important}}';}})()";

        var alvos = apenas != null ? new[] { apenas } : _paginas.Values.ToArray();
        foreach (var entry in alvos)
        {
            if (!entry.Initialized || entry.Caminho == AbaMusica) continue;
            try { await entry.View.ExecuteScriptAsync(js); } catch { }
        }
    }

    // ---------- Modo Cinema e Tela Cheia ----------

    private void BtnCinema_Click(object sender, RoutedEventArgs e) => AlternarCinema();

    private void AlternarCinema()
    {
        if (_cinema) SairCinema();
        else _ = EntrarCinemaAsync();
    }

    private async Task EntrarCinemaAsync()
    {
        if (_atual is not { Initialized: true }) return;
        if (!Uri.TryCreate(_atual.View.CoreWebView2.Source, UriKind.Absolute, out var u) || u.AbsolutePath != "/watch")
            return;

        var pagina = _atual;
        string res;
        try
        {
            res = await pagina.View.ExecuteScriptAsync("window.telaCinema ? window.telaCinema(true) : false");
        }
        catch
        {
            return;
        }

        if (res != "true") return;

        if (pagina != _atual)
        {
            try { await pagina.View.ExecuteScriptAsync("window.telaCinema && window.telaCinema(false)"); } catch { }
            return;
        }

        _cinema = true;
        AtualizarVisibilidadeBarra();
        await AvisarLayoutDaPaginaAsync(forcar: true, apenas: pagina);
        pagina.View.Focus();
    }

    private void SairCinema()
    {
        _cinema = false;
        AtualizarVisibilidadeBarra();
        if (_atual is { Initialized: true })
        {
            _ = _atual.View.ExecuteScriptAsync("window.telaCinema && window.telaCinema(false)");
        }
        _ = AvisarLayoutDaPaginaAsync(forcar: true);
    }

    private void AlternarTelaCheiaUsuario()
    {
        _telaCheiaUsuario = !_telaCheiaUsuario;
        AtualizarEstadoTelaCheia();
    }

    private void AtualizarEstadoTelaCheia()
    {
        bool emTelaCheia = _telaCheiaUsuario || _telaCheiaElemento;
        if (emTelaCheia)
        {
            if (WindowStyle != WindowStyle.None)
            {
                _estadoAntesTelaCheia = WindowState;
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Normal;
                WindowState = WindowState.Maximized;
            }
        }
        else
        {
            if (WindowStyle == WindowStyle.None)
            {
                WindowStyle = WindowStyle.SingleBorderWindow;
                WindowState = _estadoAntesTelaCheia;
            }
        }

        AtualizarVisibilidadeBarra();
        AtualizarMargemMaximizada();
        _ = AvisarLayoutDaPaginaAsync(forcar: true);
    }

    private void AtualizarVisibilidadeBarra()
    {
        bool esconderBarra = _cinema || _telaCheiaUsuario || _telaCheiaElemento;
        TopBar.Visibility = esconderBarra ? Visibility.Collapsed : Visibility.Visible;
        TopBarRow.Height = esconderBarra ? new GridLength(0) : new GridLength(52);

        var chrome = WindowChrome.GetWindowChrome(this);
        if (chrome != null)
        {
            chrome.CaptionHeight = esconderBarra ? 0 : 52;
        }
    }

    // ---------- Tema claro / escuro ----------

    private void BtnTheme_Click(object sender, RoutedEventArgs e) => _ = AlternarTemaAsync();

    private async Task AlternarTemaAsync()
    {
        _config.TemaClaro = !_config.TemaClaro;
        _config.Save();

        AplicarTemaNaJanela();
        await AtualizarScriptsEmTodasAbasAsync();

        var val = _config.TemaClaro ? "true" : "false";
        foreach (var entry in _paginas.Values.ToList())
        {
            if (!entry.Initialized) continue;
            entry.View.DefaultBackgroundColor = CorFundoWebView(entry.Caminho);
            entry.View.CoreWebView2.Profile.PreferredColorScheme = EsquemaCorWebView(entry.Caminho);
            if (entry.Caminho != AbaMusica)
            {
                try { await entry.View.ExecuteScriptAsync($"window.telaTema && window.telaTema({val})"); } catch { }
            }
        }
    }

    private void AplicarTemaNaJanela()
    {
        bool escura = !_config.TemaClaro || _abaAtual == AbaMusica;
        var res = Application.Current.Resources;

        if (escura)
        {
            var bg = _abaAtual == AbaMusica ? Color.FromRgb(0, 0, 0) : Color.FromRgb(10, 10, 13);
            res["AppBgBrush"] = new SolidColorBrush(bg);
            res["PillBgBrush"] = new SolidColorBrush(Color.FromRgb(23, 23, 29));
            res["PillBorderBrush"] = new SolidColorBrush(Color.FromRgb(40, 40, 50));
            res["PillHoverBrush"] = new SolidColorBrush(Color.FromRgb(36, 36, 46));
            res["PillActiveBrush"] = new SolidColorBrush(Color.FromRgb(52, 52, 66));
            res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(245, 245, 247));
            res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(154, 154, 166));
            res["MenuBgBrush"] = new SolidColorBrush(Color.FromRgb(28, 28, 35));
            res["MenuBorderBrush"] = new SolidColorBrush(Color.FromRgb(52, 52, 64));
            res["MenuHoverBrush"] = new SolidColorBrush(Color.FromRgb(46, 46, 58));
            res["SeparatorBrush"] = new SolidColorBrush(Color.FromRgb(46, 46, 58));
        }
        else
        {
            res["AppBgBrush"] = new SolidColorBrush(Color.FromRgb(245, 245, 247));
            res["PillBgBrush"] = new SolidColorBrush(Color.FromRgb(233, 233, 238));
            res["PillBorderBrush"] = new SolidColorBrush(Color.FromRgb(215, 215, 224));
            res["PillHoverBrush"] = new SolidColorBrush(Color.FromRgb(223, 223, 230));
            res["PillActiveBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(29, 29, 31));
            res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(102, 102, 110));
            res["MenuBgBrush"] = new SolidColorBrush(Color.FromRgb(252, 252, 254));
            res["MenuBorderBrush"] = new SolidColorBrush(Color.FromRgb(220, 220, 228));
            res["MenuHoverBrush"] = new SolidColorBrush(Color.FromRgb(236, 236, 242));
            res["SeparatorBrush"] = new SolidColorBrush(Color.FromRgb(226, 226, 234));
        }

        // Ícone mostra o que o clique vai fazer: lua no claro (vai pro escuro), sol no escuro (vai pro claro)
        ThemeIconPath.Data = _config.TemaClaro
            ? Geometry.Parse("M20.5 14.5 A8.5 8.5 0 1 1 9.5 3.5 A6.8 6.8 0 0 0 20.5 14.5 Z")
            : Geometry.Parse("M12 7 A5 5 0 1 0 12 17 A5 5 0 1 0 12 7 Z M12 2 V4.2 M12 19.8 V22 M4.2 12 H2 M22 12 H19.8 M5.6 5.6 L7.1 7.1 M16.9 16.9 L18.4 18.4 M18.4 5.6 L16.9 7.1 M7.1 16.9 L5.6 18.4");

        NativeWindow.ApplyDarkMode(this, escura);
    }

    // ---------- Recomendações ao lado dos comentários ----------

    private async Task EscolherModoRecomendacoesAsync(string modo)
    {
        if (modo is not ("todas" or "inscritos" or "desligadas")) return;
        _config.ModoRecomendacoes = modo;
        _config.SemRecomendacoes = modo == "desligadas";
        _config.Save();

        await AtualizarScriptsEmTodasAbasAsync();
        var modoJson = JsonSerializer.Serialize(modo);
        foreach (var entry in _paginas.Values.ToList())
        {
            if (!entry.Initialized || entry.Caminho == AbaMusica) continue;
            try { await entry.View.ExecuteScriptAsync($"window.telaRecomendacoes && window.telaRecomendacoes({modoJson})"); } catch { }
        }
    }

    // ---------- Zoom da interface ----------

    private void MudarZoom(double novo)
    {
        var z = Math.Round(Math.Clamp(novo, 0.5, 2.0) * 10.0) / 10.0;
        _config.Zoom = z;
        _config.Save();

        foreach (var entry in _paginas.Values)
        {
            entry.View.ZoomFactor = z;
        }
        _ = AvisarLayoutDaPaginaAsync(forcar: true);
    }

    // ---------- Idioma ----------

    private async Task EscolherIdiomaAsync(string escolha)
    {
        if (escolha == _config.Idioma) return;
        _config.Idioma = escolha;
        _config.Save();

        await AtualizarScriptsEmTodasAbasAsync();
        var jsonTextos = JsonSerializer.Serialize(Textos.TextosDaPagina(IdiomaAtual));
        foreach (var entry in _paginas.Values.ToList())
        {
            if (!entry.Initialized || entry.Caminho == AbaMusica) continue;
            try { await entry.View.ExecuteScriptAsync($"window.telaIdioma && window.telaIdioma({jsonTextos})"); } catch { }
        }

        MontarAbas();
        AtualizarTextosInterface();

        if (_atual != null)
        {
            await AvisarIdiomaAoYouTubeAsync(_atual);
            foreach (var (caminho, entry) in _paginas)
            {
                if (!entry.Initialized) continue;
                // Aba Música só recarrega se estiver à vista, pra não cortar a música tocando por trás
                if (caminho != AbaMusica || entry == _atual)
                {
                    try { entry.View.CoreWebView2.Reload(); } catch { }
                }
            }
        }
    }

    private async Task AvisarIdiomaAoYouTubeAsync(TabEntry entry)
    {
        if (!entry.Initialized) return;
        try
        {
            var cm = entry.View.CoreWebView2.CookieManager;
            var cookies = await cm.GetCookiesAsync(Site);
            var atual = cookies.FirstOrDefault(c =>
                c.Name == "PREF" &&
                c.Domain.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase));

            var partes = (atual?.Value ?? "")
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !p.StartsWith("hl=", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var hl = Textos.CodigoDoYouTube(_config.Idioma);
            if (!string.IsNullOrEmpty(hl))
                partes.Add("hl=" + hl);

            var novoValor = string.Join("&", partes);
            if ((atual?.Value ?? "") == novoValor) return;

            var cookie = cm.CreateCookie("PREF", novoValor, ".youtube.com", "/");
            cookie.IsSecure = true;
            cookie.Expires = DateTime.UtcNow.AddYears(2);
            cm.AddOrUpdateCookie(cookie);
        }
        catch
        {
            // Ignora erro caso cookies ainda não estejam acessíveis
        }
    }

    private void AtualizarTextosInterface()
    {
        BtnBack.ToolTip = Tr("Voltar");
        BtnForward.ToolTip = Tr("Avançar");
        BtnCinema.ToolTip = Tr("Modo cinema: só o vídeo na janela (Ctrl+Shift+C)");
        BtnTheme.ToolTip = Tr("Alternar modo claro e escuro");
        BtnAccount.ToolTip = Tr("Conta");
        BtnMinimize.ToolTip = Tr("Minimizar");
        BtnClose.ToolTip = Tr("Fechar");
        AtualizarIconeMaximizar();
        SearchPlaceholder.Text = _abaAtual == AbaMusica
            ? Tr("Buscar no YouTube Music")
            : Tr("Buscar no YouTube");
    }

    // ---------- Foto da conta do Google ----------

    private void CarregarAvatarSalvo()
    {
        try
        {
            if (File.Exists(AppConfig.AvatarPath))
            {
                AplicarBytesAvatar(File.ReadAllBytes(AppConfig.AvatarPath));
            }
        }
        catch { }
    }

    private void AplicarBytesAvatar(byte[] bytes)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();

            AccountAvatarBrush.ImageSource = bmp;
            AccountAvatarEllipse.Visibility = Visibility.Visible;
            AccountDefaultIcon.Visibility = Visibility.Collapsed;
        }
        catch { }
    }

    private void LimparAvatar()
    {
        _fotoContaUrl = "";
        try { if (File.Exists(AppConfig.AvatarPath)) File.Delete(AppConfig.AvatarPath); } catch { }
        AccountAvatarEllipse.Visibility = Visibility.Collapsed;
        AccountDefaultIcon.Visibility = Visibility.Visible;
    }

    private void AgendarAtualizacaoFotoConta()
    {
        foreach (var delayMs in new[] { 1500, 5000 })
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
            t.Tick += (_, _) =>
            {
                t.Stop();
                _ = AtualizarFotoContaAsync();
            };
            t.Start();
        }
    }

    private async Task AtualizarFotoContaAsync()
    {
        if (_atual is not { Initialized: true } || _abaAtual == AbaMusica) return;
        const string js =
            """
            (function(){
              var r=document.querySelector('ytd-topbar-menu-button-renderer');
              var t=r&&r.data&&r.data.avatar&&r.data.avatar.thumbnails;
              if(t&&t.length)return t[t.length-1].url;
              var i=document.querySelector('#avatar-btn img');
              if(i&&i.src)return i.src;
              return document.querySelector('ytd-masthead a[href*="ServiceLogin"], #buttons a[href*="ServiceLogin"]')?'SAIU':'';
            })()
            """;

        try
        {
            var raw = await _atual.View.ExecuteScriptAsync(js);
            var url = JsonSerializer.Deserialize<string>(raw) ?? "";
            if (string.IsNullOrEmpty(url)) return;

            if (url == "SAIU")
            {
                LimparAvatar();
                return;
            }

            if (url.StartsWith("//", StringComparison.Ordinal)) url = "https:" + url;
            if (url == _fotoContaUrl || !Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
            if (!uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) || !HostDeAvatar(uri.Host)) return;

            var bytes = await Http.GetByteArrayAsync(uri);
            _fotoContaUrl = url;
            Directory.CreateDirectory(AppConfig.DataDir);
            await File.WriteAllBytesAsync(AppConfig.AvatarPath, bytes);
            AplicarBytesAvatar(bytes);
        }
        catch
        {
            // Tenta novamente na próxima navegação
        }
    }

    // ---------- Menu da Conta e Ajustes do App ----------

    private void BtnAccount_Click(object sender, RoutedEventArgs e)
    {
        var menu = MontarMenuConta();
        menu.PlacementTarget = BtnAccount;
        menu.Placement = PlacementMode.Bottom;
        menu.HorizontalOffset = -180;
        menu.VerticalOffset = 6;
        menu.IsOpen = true;
    }

    private ContextMenu MontarMenuConta()
    {
        var menu = new ContextMenu();

        MenuItem HeaderItem(string texto) => new() { Header = texto, IsEnabled = false };
        MenuItem ActionItem(string texto, Action acao, string? atalho = null, bool marcado = false)
        {
            var item = new MenuItem
            {
                Header = texto,
                IsChecked = marcado,
                InputGestureText = atalho ?? ""
            };
            item.Click += (_, _) => acao();
            return item;
        }

        // Conta do YouTube
        menu.Items.Add(HeaderItem(Tr("Conta do YouTube")));
        menu.Items.Add(ActionItem(Tr("Entrar na conta do Google"), () =>
            AbrirNaAbaAtual("https://accounts.google.com/ServiceLogin?service=youtube&continue=" +
                            Uri.EscapeDataString("https://www.youtube.com/signin?action_handle_signin=true&next=%2Ffeed%2Fsubscriptions"))));
        menu.Items.Add(ActionItem(Tr("Trocar de conta"), () => AbrirNaAbaAtual(Site + "/channel_switcher")));
        menu.Items.Add(ActionItem(Tr("Notificações"), () =>
        {
            if (_atual is { Initialized: true })
                _ = _atual.View.ExecuteScriptAsync("document.querySelector('ytd-notification-topbar-button-renderer button, #notification-button button')?.click()");
        }));
        menu.Items.Add(ActionItem(Tr("Configurações do YouTube"), () => AbrirNaAbaAtual(Site + "/account")));
        menu.Items.Add(ActionItem(Tr("Sair da conta"), () => AbrirNaAbaAtual(Site + "/logout")));

        menu.Items.Add(new Separator());

        // Ajustes do app
        menu.Items.Add(HeaderItem(Tr("Ajustes do app")));

        // Abas na barra
        var subAbas = new MenuItem { Header = Tr("Abas na barra") };
        foreach (var s in Secoes)
        {
            bool fixa = s.Caminho == AbaInicial;
            bool visivel = fixa || !_config.AbasOcultas.Contains(s.Caminho);
            var item = new MenuItem
            {
                Header = Tr(s.Nome),
                IsChecked = visivel,
                IsEnabled = !fixa,
                ToolTip = fixa ? Tr("Inscrições fica sempre na barra") : null
            };
            if (!fixa)
            {
                var caminho = s.Caminho;
                item.Click += (_, _) => AlternarVisibilidadeAba(caminho);
            }
            subAbas.Items.Add(item);
        }
        menu.Items.Add(subAbas);

        // Tema
        var subTema = new MenuItem { Header = Tr("Tema") };
        subTema.Items.Add(ActionItem(Tr("Escuro"), () => { if (_config.TemaClaro) _ = AlternarTemaAsync(); }, marcado: !_config.TemaClaro));
        subTema.Items.Add(ActionItem(Tr("Claro"), () => { if (!_config.TemaClaro) _ = AlternarTemaAsync(); }, marcado: _config.TemaClaro));
        menu.Items.Add(subTema);

        // Idioma
        var subIdioma = new MenuItem { Header = Tr("Idioma") };
        subIdioma.Items.Add(ActionItem(Tr("Automático (do Windows)"), () => _ = EscolherIdiomaAsync("auto"), marcado: _config.Idioma == "auto"));
        subIdioma.Items.Add(new Separator());
        foreach (var (_, codigo, nome) in Textos.Idiomas)
        {
            var c = codigo;
            subIdioma.Items.Add(ActionItem(nome, () => _ = EscolherIdiomaAsync(c), marcado: _config.Idioma == c));
        }
        menu.Items.Add(subIdioma);

        // Recomendações ao lado dos comentários
        var modoRec = ModoRecAtual;
        var subRec = new MenuItem { Header = Tr("Recomendações ao lado dos comentários") };
        subRec.Items.Add(ActionItem(Tr("Apenas canais inscritos"), () => _ = EscolherModoRecomendacoesAsync("inscritos"), marcado: modoRec == "inscritos"));
        subRec.Items.Add(ActionItem(Tr("Todas"), () => _ = EscolherModoRecomendacoesAsync("todas"), marcado: modoRec == "todas"));
        subRec.Items.Add(ActionItem(Tr("Desligadas"), () => _ = EscolherModoRecomendacoesAsync("desligadas"), marcado: modoRec == "desligadas"));
        menu.Items.Add(subRec);

        // Tamanho da interface
        var subZoom = new MenuItem { Header = Tr("Tamanho da interface") };
        int pct = (int)Math.Round(_config.Zoom * 100);
        subZoom.Items.Add(HeaderItem(string.Format(Tr("Tamanho: {0}%"), pct)));
        subZoom.Items.Add(new Separator());
        subZoom.Items.Add(ActionItem(Tr("Aumentar"), () => MudarZoom(_config.Zoom + 0.1), "Ctrl++"));
        subZoom.Items.Add(ActionItem(Tr("Diminuir"), () => MudarZoom(_config.Zoom - 0.1), "Ctrl+-"));
        subZoom.Items.Add(ActionItem(Tr("Tamanho normal"), () => MudarZoom(1.0), "Ctrl+0"));
        menu.Items.Add(subZoom);

        // Pré-carregar abas
        var subPre = new MenuItem { Header = Tr("Pré-carregar abas") };
        var principais = Secoes.Take(4).Select(s => Tr(s.Nome)).ToList();
        var textoPrincipais = Tr("Principais") + " (" +
                              string.Join(", ", principais.Take(principais.Count - 1)) +
                              " " + Tr("e") + " " + principais.Last() + ")";
        subPre.Items.Add(ActionItem(Tr("Desligado (carrega ao clicar)"), () => EscolherPreCarregamento("desligado"), marcado: _config.PreCarregar == "desligado"));
        subPre.Items.Add(ActionItem(textoPrincipais, () => EscolherPreCarregamento("principais"), marcado: _config.PreCarregar == "principais"));
        subPre.Items.Add(ActionItem(Tr("Todas as abas"), () => EscolherPreCarregamento("todas"), marcado: _config.PreCarregar == "todas"));
        subPre.Items.Add(new Separator());
        subPre.Items.Add(HeaderItem(Tr("Cada aba carregada usa uns 400 a 650 MB de memória")));
        menu.Items.Add(subPre);

        menu.Items.Add(new Separator());

        // Ações rápidas
        menu.Items.Add(ActionItem(Tr("Recarregar"), RecarregarAtual, "Ctrl+R"));
        menu.Items.Add(ActionItem(Tr("Tela cheia"), AlternarTelaCheiaUsuario, "F11", marcado: _telaCheiaUsuario));
        menu.Items.Add(ActionItem(Tr("Sobre o Brisa"), MostrarSobre));

        return menu;
    }

    private void AlternarVisibilidadeAba(string caminho)
    {
        if (_config.AbasOcultas.Contains(caminho))
            _config.AbasOcultas.Remove(caminho);
        else
            _config.AbasOcultas.Add(caminho);

        _config.Save();

        if (_config.AbasOcultas.Contains(_abaAtual))
            _ = NavegarAbaAsync(AbaInicial);

        MontarAbas();
        if (_comecouPre) ComecarPreCarregamento();
    }

    private void AbrirNaAbaAtual(string url)
    {
        if (_atual is { Initialized: true })
            _atual.View.CoreWebView2.Navigate(url);
    }

    private void RecarregarAtual()
    {
        if (_atual is { Initialized: true })
            _atual.View.CoreWebView2.Reload();
    }

    private void MostrarSobre()
    {
        var texto = IdiomaAtual == Idioma.Pt
            ? "Brisa para Windows (v1.0.0)\n\n" +
              "Um feed realmente seu. Focado nos conteúdos que você se inscreveu para assistir, sem Shorts e com YouTube Music integrado.\n\n" +
              "Adaptado do projeto open-source para macOS Brisa (pinhoco/Brisa) sob licença MIT.\n" +
              "Não é afiliado ao YouTube nem ao Google."
            : Tr("SobreTexto");

        MessageBox.Show(
            texto,
            Tr("Sobre o Brisa"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // ---------- Controles da barra e busca ----------

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        if (_atual is { Initialized: true } && _atual.View.CoreWebView2.CanGoBack)
            _atual.View.CoreWebView2.GoBack();
    }

    private void BtnForward_Click(object sender, RoutedEventArgs e)
    {
        if (_atual is { Initialized: true } && _atual.View.CoreWebView2.CanGoForward)
            _atual.View.CoreWebView2.GoForward();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            var termo = SearchBox.Text.Trim();
            if (string.IsNullOrEmpty(termo)) return;
            var encoded = Uri.EscapeDataString(termo);
            var url = _abaAtual == AbaMusica
                ? AbaMusica + "search?q=" + encoded
                : Site + "/results?search_query=" + encoded;
            AbrirNaAbaAtual(url);
            _atual?.View.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            SearchBox.Clear();
            _atual?.View.Focus();
            e.Handled = true;
        }
    }

    private void FocarBusca()
    {
        if (_cinema) SairCinema();
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void BtnMaximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    // ---------- Atalhos de teclado globais ----------

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // F11: Tela cheia
        if (key == Key.F11)
        {
            AlternarTelaCheiaUsuario();
            e.Handled = true;
            return;
        }

        // F5: Recarregar
        if (key == Key.F5)
        {
            RecarregarAtual();
            e.Handled = true;
            return;
        }

        // Alt+Left / Alt+Right: Voltar / Avançar
        if (mods == ModifierKeys.Alt)
        {
            if (key == Key.Left) { BtnBack_Click(this, new RoutedEventArgs()); e.Handled = true; return; }
            if (key == Key.Right) { BtnForward_Click(this, new RoutedEventArgs()); e.Handled = true; return; }
        }

        // Ctrl+Shift+C: Modo cinema
        if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.C)
        {
            AlternarCinema();
            e.Handled = true;
            return;
        }

        if (mods == ModifierKeys.Control)
        {
            // Ctrl+1..7: Abas
            if (key >= Key.D1 && key <= Key.D7)
            {
                int idx = key - Key.D1;
                if (idx < Secoes.Length) _ = NavegarAbaAsync(Secoes[idx].Caminho);
                e.Handled = true;
                return;
            }
            if (key >= Key.NumPad1 && key <= Key.NumPad7)
            {
                int idx = key - Key.NumPad1;
                if (idx < Secoes.Length) _ = NavegarAbaAsync(Secoes[idx].Caminho);
                e.Handled = true;
                return;
            }

            switch (key)
            {
                case Key.F:
                case Key.L:
                    FocarBusca();
                    e.Handled = true;
                    return;
                case Key.R:
                    RecarregarAtual();
                    e.Handled = true;
                    return;
                case Key.OemOpenBrackets:
                    BtnBack_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.OemCloseBrackets:
                    BtnForward_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.OemPlus:
                case Key.Add:
                    MudarZoom(_config.Zoom + 0.1);
                    e.Handled = true;
                    return;
                case Key.OemMinus:
                case Key.Subtract:
                    MudarZoom(_config.Zoom - 0.1);
                    e.Handled = true;
                    return;
                case Key.D0:
                case Key.NumPad0:
                    MudarZoom(1.0);
                    e.Handled = true;
                    return;
            }
        }

        // Escape: sai de tela cheia do usuário (se não estiver em modo cinema — no cinema o tela.js trata)
        if (key == Key.Escape && _telaCheiaUsuario && !_cinema)
        {
            _telaCheiaUsuario = false;
            AtualizarEstadoTelaCheia();
            e.Handled = true;
        }
    }
}

using System.Globalization;

namespace Brisa;

public enum Idioma
{
    Pt,
    En,
    Es
}

public static class Textos
{
    public static readonly (Idioma Id, string Codigo, string Nome)[] Idiomas =
    [
        (Idioma.Pt, "pt", "Português"),
        (Idioma.En, "en", "English"),
        (Idioma.Es, "es", "Español")
    ];

    public static Idioma ResolverIdioma(string escolha)
    {
        return escolha switch
        {
            "pt" => Idioma.Pt,
            "en" => Idioma.En,
            "es" => Idioma.Es,
            _ => DetectarIdiomaSistema()
        };
    }

    private static Idioma DetectarIdiomaSistema()
    {
        var iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        if (iso == "pt") return Idioma.Pt;
        if (iso == "es") return Idioma.Es;
        return Idioma.En;
    }

    public static string? CodigoDoYouTube(string escolha)
    {
        var regiao = RegionInfo.CurrentRegion.TwoLetterISORegionName.ToUpperInvariant();
        return escolha switch
        {
            "pt" => "pt",
            "en" => regiao == "GB" ? "en-GB" : "en",
            "es" => regiao == "ES" ? "es" : "es-419",
            _ => null
        };
    }

    public static string Tr(string pt, Idioma idioma)
    {
        if (idioma == Idioma.Pt) return pt;
        if (Traducoes.TryGetValue(pt, out var pair))
            return idioma == Idioma.En ? pair.En : pair.Es;
        return pt;
    }

    public static Dictionary<string, string> TextosDaPagina(Idioma idioma)
    {
        return idioma switch
        {
            Idioma.Pt => new Dictionary<string, string>
            {
                ["aSeguir"] = "A seguir",
                ["dasInscricoes"] = "Das suas inscrições",
                ["sair"] = "Sair do modo cinema (Esc)",
                ["voltar"] = "Voltar 10 segundos (←)",
                ["tocar"] = "Tocar ou pausar (espaço)",
                ["avancar"] = "Avançar 10 segundos (→)"
            },
            Idioma.En => new Dictionary<string, string>
            {
                ["aSeguir"] = "Up next",
                ["dasInscricoes"] = "From your subscriptions",
                ["sair"] = "Exit cinema mode (Esc)",
                ["voltar"] = "Back 10 seconds (←)",
                ["tocar"] = "Play or pause (space)",
                ["avancar"] = "Forward 10 seconds (→)"
            },
            Idioma.Es => new Dictionary<string, string>
            {
                ["aSeguir"] = "A continuación",
                ["dasInscricoes"] = "De tus suscripciones",
                ["sair"] = "Salir del modo cine (Esc)",
                ["voltar"] = "Atrás 10 segundos (←)",
                ["tocar"] = "Reproducir o pausar (espacio)",
                ["avancar"] = "Adelante 10 segundos (→)"
            },
            _ => new Dictionary<string, string>()
        };
    }

    private static readonly Dictionary<string, (string En, string Es)> Traducoes = new()
    {
        // abas
        ["Inscrições"] = ("Subscriptions", "Suscripciones"),
        ["Assistir mais tarde"] = ("Watch later", "Ver más tarde"),
        ["Indicações"] = ("Recommended", "Recomendados"),
        ["Histórico"] = ("History", "Historial"),
        ["Playlists"] = ("Playlists", "Listas"),
        ["Canais"] = ("Channels", "Canales"),
        ["Música"] = ("Music", "Música"),
        ["Inscrições fica sempre na barra"] = ("Subscriptions always stays in the bar", "Suscripciones siempre queda en la barra"),

        // barra de cima
        ["Voltar"] = ("Back", "Atrás"),
        ["Avançar"] = ("Forward", "Adelante"),
        ["Navegar"] = ("Navigate", "Navegar"),
        ["Seções"] = ("Sections", "Secciones"),
        ["Buscar no YouTube"] = ("Search YouTube", "Buscar en YouTube"),
        ["Buscar no YouTube Music"] = ("Search YouTube Music", "Buscar en YouTube Music"),
        ["Modo cinema"] = ("Cinema mode", "Modo cine"),
        ["Modo cinema: só o vídeo na janela (Ctrl+Shift+C)"] = ("Cinema mode: just the video in the window (Ctrl+Shift+C)", "Modo cine: solo el video en la ventana (Ctrl+Shift+C)"),
        ["Tema"] = ("Theme", "Tema"),
        ["Alternar modo claro e escuro"] = ("Switch between light and dark mode", "Cambiar entre modo claro y oscuro"),
        ["Conta"] = ("Account", "Cuenta"),

        // menu da conta
        ["Conta do YouTube"] = ("YouTube account", "Cuenta de YouTube"),
        ["Entrar na conta do Google"] = ("Sign in with Google", "Iniciar sesión con Google"),
        ["Trocar de conta"] = ("Switch account", "Cambiar de cuenta"),
        ["Notificações"] = ("Notifications", "Notificaciones"),
        ["Configurações do YouTube"] = ("YouTube settings", "Configuración de YouTube"),
        ["Sair da conta"] = ("Sign out", "Cerrar sesión"),

        // ajustes do app
        ["Ajustes do app"] = ("App settings", "Ajustes de la app"),
        ["Abas na barra"] = ("Tabs in the bar", "Pestañas en la barra"),
        ["Escuro"] = ("Dark", "Oscuro"),
        ["Claro"] = ("Light", "Claro"),
        ["Recomendações ao lado dos comentários"] = ("Recommendations next to comments", "Recomendaciones junto a los comentarios"),
        ["Todas"] = ("All", "Todas"),
        ["Apenas canais inscritos"] = ("Subscribed channels only", "Solo canales suscritos"),
        ["Desligadas"] = ("Off", "Desactivadas"),
        ["Tamanho: {0}%"] = ("Size: {0}%", "Tamaño: {0}%"),
        ["Aumentar"] = ("Zoom In", "Ampliar"),
        ["Diminuir"] = ("Zoom Out", "Reducir"),
        ["Tamanho normal"] = ("Actual Size", "Tamaño real"),
        ["Tamanho da interface"] = ("Interface size", "Tamaño de la interfaz"),
        ["Desligado (carrega ao clicar)"] = ("Off (loads when clicked)", "Desactivado (carga al hacer clic)"),
        ["Principais"] = ("Main tabs", "Principales"),
        ["e"] = ("and", "y"),
        ["Todas as abas"] = ("All tabs", "Todas las pestañas"),
        ["Cada aba carregada usa uns 400 a 650 MB de memória"] = ("Each loaded tab uses about 400 to 650 MB of memory", "Cada pestaña cargada usa unos 400 a 650 MB de memoria"),
        ["Pré-carregar abas"] = ("Preload tabs", "Precargar pestañas"),
        ["Idioma"] = ("Language", "Idioma"),
        ["Automático (do Windows)"] = ("Automatic (Windows language)", "Automático (idioma de Windows)"),
        ["Recarregar"] = ("Reload", "Volver a cargar"),
        ["Tela cheia"] = ("Full screen", "Pantalla completa"),
        ["Sobre o Brisa"] = ("About Brisa", "Acerca de Brisa"),
        ["Minimizar"] = ("Minimize", "Minimizar"),
        ["Maximizar"] = ("Maximize", "Maximizar"),
        ["Restaurar"] = ("Restore", "Restaurar"),
        ["Fechar"] = ("Close", "Cerrar"),
        ["SobreTexto"] = (
            "Brisa for Windows (v1.0.0)\n\n" +
            "A feed that's truly yours. Focused on the channels you subscribed to, without Shorts and with YouTube Music built in.\n\n" +
            "Adapted from the open-source macOS app Brisa (pinhoco/Brisa) under the MIT License.\n" +
            "Not affiliated with YouTube or Google.",
            "Brisa para Windows (v1.0.0)\n\n" +
            "Un feed realmente tuyo. Enfocado en los canales a los que te suscribiste, sin Shorts y con YouTube Music integrado.\n\n" +
            "Adaptado de la app open-source para macOS Brisa (pinhoco/Brisa) bajo licencia MIT.\n" +
            "No está afiliado a YouTube ni a Google."
        ),
        ["ErroWebView2"] = (
            "Could not start Microsoft Edge WebView2.\n\nPlease make sure the WebView2 Runtime is installed.\n\nDetails: {0}",
            "No se pudo iniciar Microsoft Edge WebView2.\n\nVerifica que WebView2 Runtime esté instalado.\n\nDetalles: {0}"
        ),
    };
}

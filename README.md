# Brisa para Windows

**Um feed realmente seu. Focado nos conteúdos que você se inscreveu para assistir.**

Um jeito calmo e minimalista de assistir YouTube no Windows, sem Shorts e com YouTube Music integrado.

> **Créditos e origem:** Este projeto é um port nativo para Windows (C# / WPF + Microsoft Edge WebView2) baseado no excelente app open-source **[Brisa](https://github.com/pinhoco/Brisa)** criado por **[@pinhoco](https://github.com/pinhoco)** para macOS, sob licença MIT. O CSS (`estilo.css`), a lógica injetada na página (`tela.js`), o ícone e a filosofia de design vêm diretamente do projeto original.
>
> O Brisa não é afiliado ao YouTube nem ao Google. YouTube é marca do Google LLC. O app apenas exibe o site oficial do YouTube, com a sua conta, dentro de uma janela própria.

---

## O que ele faz

- **Seu feed primeiro:** abre direto nas suas **Inscrições**, em ordem cronológica, sem a seção "Mais relevantes" no meio.
- **Sem Shorts:** oculta Shorts das listas, buscas e canais. Links de Shorts são redirecionados automaticamente para o player normal.
- **Abas configuráveis na barra superior:** Inscrições, Assistir mais tarde, Indicações (página inicial do YouTube), Histórico, Playlists, Canais e Música. Você pode ocultar qualquer aba (exceto Inscrições) nos **Ajustes do app**.
- **YouTube Music integrado:** a aba **Música** abre o YouTube Music já logado com a mesma conta e continua tocando em segundo plano enquanto você navega pelas outras abas. A busca da barra pesquisa no Music quando essa aba está ativa.
- **Página do vídeo limpa:** player amplo proporcional ao vídeo, com descrição e comentários abaixo. As **recomendações ao lado dos comentários** podem ser desligadas nos ajustes.
- **Modo cinema (`Ctrl+Shift+C`):** apenas o vídeo ocupando toda a janela, com controles flutuantes que somem automaticamente.
- **Grade adaptável:** ajusta automaticamente de 1 a 6 colunas conforme a largura da janela.
- **Tema claro e escuro** e **zoom da interface** (`Ctrl++`, `Ctrl+-`, `Ctrl+0`).
- **Português, English e Español:** segue automaticamente o idioma do Windows ou permite escolher outro nos ajustes (trocando também o idioma da interface do YouTube e do YouTube Music).
- **Pré-carregamento opcional de abas:** permite carregar abas em segundo plano para troca instantânea (vem desligado por padrão para economizar memória).
- **Privacidade local:** o login com sua conta do Google fica salvo apenas localmente no seu PC (`%LocalAppData%\Brisa\`). O app não coleta nem envia nenhum dado.

---

## Como instalar e usar

### Requisitos
- **Windows 10 ou Windows 11** (64 bits)
- **Microsoft Edge WebView2 Runtime** (já vem pré-instalado no Windows 10/11 atualizado)
- **.NET 8 Desktop Runtime** ([baixar da Microsoft](https://dotnet.microsoft.com/download/dotnet/8.0), caso ainda não tenha)

### Baixar versão pronta (Recomendado)
1. Acesse a página de **[Releases](../../releases)** e baixe o arquivo `Brisa-Windows-v1.0.0.zip`.
2. Extraia o conteúdo do `.zip` em uma pasta de sua preferência.
3. Execute **`Brisa.exe`**.

> **Aviso do Windows SmartScreen:** como este app é open-source e não possui assinatura digital paga da Microsoft, na primeira execução o Windows pode exibir *"O Windows protegeu o computador"*. Para abrir normalmente, clique em **Mais informações → Executar assim mesmo**.

### Compilar a partir do código-fonte

Requer o [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/filipecode/Brisa-Windows.git
cd Brisa-Windows
dotnet publish BrisaWindows\Brisa.csproj -c Release -o Brisa
```

O executável será gerado em `Brisa\Brisa.exe`.

---

## Atalhos de teclado

| Atalho | Ação |
|---|---|
| `Ctrl+1` a `Ctrl+7` | Abre as abas na ordem |
| `Ctrl+F` ou `Ctrl+L` | Focar na barra de busca |
| `Alt+←` / `Alt+→` ou `Ctrl+[` / `Ctrl+]` | Voltar e avançar |
| `Ctrl+R` ou `F5` | Recarregar |
| `Ctrl+Shift+C` | Modo cinema |
| `Ctrl++` / `Ctrl+-` / `Ctrl+0` | Aumentar, diminuir e restaurar zoom |
| `F11` | Tela cheia |

No modo cinema: `Espaço` pausa/toca, `←` e `→` pulam 10 segundos, `Esc` sai e clique duplo alterna tela cheia.

---

## Como é feito

- `BrisaWindows/MainWindow.xaml` e `MainWindow.xaml.cs`: janela nativa WPF com barra minimalista, abas WebView2 independentes, pré-carregamento, modo cinema, tema, zoom e menu de conta/ajustes.
- `BrisaWindows/Textos.cs`: traduções completas em Português, English e Español.
- `BrisaWindows/Config.cs`: persistência das preferências em `%LocalAppData%\Brisa\config.json`.
- `BrisaWindows/web/estilo.css`: folha de estilos minimalista aplicada sobre o YouTube (adaptada de `pinhoco/Brisa`).
- `BrisaWindows/web/tela.js`: regras injetadas na página (remoção de Shorts, modo teatro, modo cinema, troca de tema e navegação interna).

---

## Licença

[MIT](LICENSE) — baseado no projeto original [pinhoco/Brisa](https://github.com/pinhoco/Brisa) (Copyright © 2026 Pinho). Use, copie e modifique livremente.

---

### In English

**Brisa for Windows** is a calm, minimal, native Windows app (C# / WPF + Microsoft Edge WebView2) for watching YouTube, with a built-in YouTube Music tab. It is a Windows port of the open-source macOS app **[Brisa](https://github.com/pinhoco/Brisa)** created by **[@pinhoco](https://github.com/pinhoco)**.

- Opens directly on your **Subscriptions** feed in chronological order.
- **No Shorts:** hides Shorts everywhere and redirects Shorts links to the regular player.
- **Configurable top tabs** (Subscriptions, Watch Later, Recommended, History, Playlists, Channels, and Music) + optional hiding of video page recommendations.
- **Cinema mode** (`Ctrl+Shift+C`), **Light/Dark theme**, **interface zoom** (`Ctrl++`/`Ctrl+-`/`Ctrl+0`), adaptive 1–6 column grid, and optional tab preloading.
- **Full English, Portuguese, and Spanish support:** automatically follows your Windows language, or switch anytime in **App settings** (YouTube and YouTube Music UI languages switch automatically too).
- **Privacy first:** your Google login stays strictly local on your PC. Nothing is collected or sent anywhere.
- **Install:** download `Brisa-Windows-v1.0.0.zip` from [Releases](../../releases), unzip, and run `Brisa.exe` (requires Windows 10/11, Edge WebView2, and .NET 8 Desktop Runtime). Not affiliated with YouTube or Google. MIT License.

---

### En Español

**Brisa para Windows** es una app nativa, ligera y minimalista para Windows (C# / WPF + Microsoft Edge WebView2) para ver YouTube, con pestaña de YouTube Music integrada. Es un port para Windows de la app open-source para macOS **[Brisa](https://github.com/pinhoco/Brisa)** creada por **[@pinhoco](https://github.com/pinhoco)**.

- Abre directamente en tu feed de **Suscripciones** en orden cronológico.
- **Sin Shorts:** oculta los Shorts en listas, búsquedas y canales, y abre los enlaces de Shorts como videos normales.
- **Pestañas configurables** (Suscripciones, Ver más tarde, Recomendados, Historial, Listas, Canales y Música) y opción para ocultar las recomendaciones junto a los comentarios.
- **Modo cine** (`Ctrl+Shift+C`), **tema claro/oscuro**, **zoom de interfaz** (`Ctrl++`/`Ctrl+-`/`Ctrl+0`) y cuadrícula adaptable de 1 a 6 columnas.
- **Soporte completo en Español, Portugués e Inglés:** sigue automáticamente el idioma de Windows o permite cambiarlo en **Ajustes de la app** (cambiando también el idioma de YouTube y YouTube Music).
- **Privacidad local:** tu cuenta de Google queda guardada únicamente en tu PC. No recopila ningún dato.
- **Instalación:** descarga `Brisa-Windows-v1.0.0.zip` en [Releases](../../releases), descomprime y ejecuta `Brisa.exe` (requiere Windows 10/11, Edge WebView2 y .NET 8 Desktop Runtime). No está afiliado a YouTube ni a Google. Licencia MIT.

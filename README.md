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
- **Página do vídeo limpa e "A seguir" só das suas inscrições:** player amplo proporcional ao vídeo, com descrição e comentários abaixo. Nos **Ajustes do app**, você escolhe se a coluna **"A seguir"** mostra **Apenas canais inscritos** *(padrão — filtra o "A seguir" e completa com vídeos recentes das suas Inscrições)*, **Todas** ou **Desligadas**.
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

#### Avisos de segurança do Windows na primeira abertura
Como o Brisa para Windows é um projeto gratuito e open-source **sem certificado digital pago** (emitido por certificadoras como DigiCert ou Microsoft Trusted Signing), o Windows não reconhece a assinatura do executável e pode exibir um dos avisos abaixo:

- **Windows SmartScreen (*"O Windows protegeu o computador"*):** clique em **Mais informações → Executar assim mesmo**.
- **Controle Inteligente de Aplicativos (Smart App Control no Windows 11):** quando está no modo *Ativado*, o Windows 11 bloqueia qualquer executável `.exe` ou `.dll` que não tenha assinatura digital paga — inclusive aplicativos open-source do GitHub ou compilados por você mesmo. Para permitir a execução:
  1. Abra **Segurança do Windows → Controle de aplicativos e do navegador → Configurações do Controle Inteligente de Aplicativos**.
  2. Altere para **Desativado** *(o Windows Defender Antivírus e o SmartScreen tradicional continuam 100% ativos protegendo o seu PC; observe que, segundo a Microsoft, o Controle Inteligente só pode ser religado posteriormente restaurando/reinstalando o Windows)*.

*(Se preferir não confiar em binários prontos, você pode ler todo o código-fonte abaixo e compilar o seu próprio `Brisa.exe` localmente.)*

### Compilar a partir do código-fonte

Requer o [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/filipecode/Brisa-Windows.git
cd Brisa-Windows
dotnet publish BrisaWindows\Brisa.csproj -c Release -o Brisa
```

O executável será gerado em `Brisa\Brisa.exe`.

---

## Segurança e privacidade

Este projeto foi construído com foco em transparência total e proteção de quem usa:

- **100% código aberto e auditável:** o projeto tem apenas poucos arquivos de código-fonte (`BrisaWindows/`), sem código ofuscado nem bibliotecas ocultas. Qualquer pessoa pode ler cada linha antes de usar ou compilar o próprio executável.
- **Zero coleta ou envio de dados:** não há telemetria, analytics, servidores intermediários nem comunicação com terceiros. O app só se conecta aos domínios oficiais do **Google e YouTube** (`youtube.com`, `music.youtube.com`, `google.com`, `gstatic.com`, `googleusercontent.com`, `ytimg.com`, `googlevideo.com`, `ggpht.com`).
- **Sua conta fica apenas no seu computador:** o login do Google e os cookies da sessão são armazenados exclusivamente na pasta local do seu perfil do Windows (`%LocalAppData%\Brisa\WebView2Data\`). Nem o autor nem terceiros têm acesso à sua conta.
- **Não executa outros programas nem baixa arquivos no seu PC:**
  - **Protocolos externos do Windows bloqueados:** o WebView2 bloqueia qualquer tentativa de acionar esquemas externos (`file://`, `ms-msdt:`, `shell:`, `cmd:`, `mailto:`, etc.) via `LaunchingExternalUriScheme` e validação estrita na navegação.
  - **Downloads bloqueados:** `DownloadStarting` é cancelado automaticamente para evitar downloads indesejados pelo navegador interno.
  - **Permissões sensíveis negadas:** câmera, microfone, localização, leitura da área de transferência e acesso a arquivos locais são negados automaticamente (`PermissionRequested`).
  - **Links web externos:** apenas links comuns da web (`http://` ou `https://`, como links na descrição de um vídeo) são abertos no seu navegador padrão — nunca arquivos locais nem outros programas.
- **Foto do perfil isolada:** a única requisição `HttpClient` do código serve apenas para exibir sua foto na barra superior; ela aceita exclusivamente **HTTPS em CDNs oficiais do Google**, sem enviar cookies, sem seguir redirecionamentos e com limite máximo de 512 KB.
- **Superfície reduzida no WebView2:** `AreHostObjectsAllowed`, `AreDevToolsEnabled`, `IsPasswordAutosaveEnabled` e `IsGeneralAutofillEnabled` ficam desabilitados, e a ponte interna JS → C# só aceita mensagens vindas de páginas `https://` do YouTube/Google para duas ações visuais (`sairCinema` e `telaCheia`).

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
- **Security & privacy by design:** 100% open-source and auditable. Your Google login stays strictly local (`%LocalAppData%\Brisa\`), zero telemetry or third-party connections (only official Google/YouTube domains), blocks external Windows URI schemes (`file://`, `ms-msdt:`, etc.), blocks drive-by downloads, and denies camera/mic/location/file permissions.
- **Install:** download `Brisa-Windows-v1.0.0.zip` from [Releases](../../releases), unzip, and run `Brisa.exe` (requires Windows 10/11, Edge WebView2, and .NET 8 Desktop Runtime). Because this is an unsigned open-source app, Windows SmartScreen (*More info → Run anyway*) or Windows 11 Smart App Control (which blocks all unsigned apps when set to On) may warn on first launch — you can also inspect and compile the source yourself with `dotnet publish`. Not affiliated with YouTube or Google. MIT License.

---

### En Español

**Brisa para Windows** es una app nativa, ligera y minimalista para Windows (C# / WPF + Microsoft Edge WebView2) para ver YouTube, con pestaña de YouTube Music integrada. Es un port para Windows de la app open-source para macOS **[Brisa](https://github.com/pinhoco/Brisa)** creada por **[@pinhoco](https://github.com/pinhoco)**.

- Abre directamente en tu feed de **Suscripciones** en orden cronológico.
- **Sin Shorts:** oculta los Shorts en listas, búsquedas y canales, y abre los enlaces de Shorts como videos normales.
- **Pestañas configurables** (Suscripciones, Ver más tarde, Recomendados, Historial, Listas, Canales y Música) y opción para ocultar las recomendaciones junto a los comentarios.
- **Modo cine** (`Ctrl+Shift+C`), **tema claro/oscuro**, **zoom de interfaz** (`Ctrl++`/`Ctrl+-`/`Ctrl+0`) y cuadrícula adaptable de 1 a 6 columnas.
- **Soporte completo en Español, Portugués e Inglés:** sigue automáticamente el idioma de Windows o permite cambiarlo en **Ajustes de la app** (cambiando también el idioma de YouTube y YouTube Music).
- **Seguridad y privacidad:** 100% open-source y auditable. Tu cuenta de Google queda guardada únicamente en tu PC (`%LocalAppData%\Brisa\`), sin telemetría ni servidores externos (solo dominios oficiales de Google/YouTube), bloquea protocolos externos de Windows, descargas y permisos sensibles (cámara, micrófono, ubicación, archivos).
- **Instalación:** descarga `Brisa-Windows-v1.0.0.zip` en [Releases](../../releases), descomprime y ejecuta `Brisa.exe` (requiere Windows 10/11, Edge WebView2 y .NET 8 Desktop Runtime). Al ser un proyecto open-source sin firma digital paga, Windows SmartScreen (*Más información → Ejecutar de todas formas*) o el Control Inteligente de Aplicaciones de Windows 11 (cuando está activado) pueden bloquear ejecutables sin firma — también puedes revisar y compilar el código fuente con `dotnet publish`. No está afiliado a YouTube ni a Google. Licencia MIT.

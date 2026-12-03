# Walkthrough â€” VerificaÃ§Ã£o e Polimento Final do Archipelago KTC

Este documento resume as correÃ§Ãµes feitas, os testes executados e os resultados da verificaÃ§Ã£o para o mod de Archipelago para Kingdom Two Crowns (KTC).

## AlteraÃ§Ãµes Realizadas

### 1. Trava de Senha na Aba de Cheats (C#)
- A aba de **Cheats** no menu suspenso (F11) inicia completamente bloqueada por padrÃ£o.
- **PrevenÃ§Ã£o de ExceÃ§Ã£o IL2CPP e Foco**: O campo de digitaÃ§Ã£o de senha foi reescrito para capturar os caracteres do teclado manualmente atravÃ©s de `Event.current` no lugar de usar `GUILayout.PasswordField` (evitando erros de `TextEditor` estripado). O foco foi simplificado: a digitaÃ§Ã£o de senha Ã© sempre capturada se a aba de cheats estiver ativa e bloqueada, eliminando bugs de perda de foco.
- **Exibir Senha (Show Password)**: Adicionado um checkbox (Toggle) "Show Password" ao lado da senha. Quando marcado, a senha Ã© exibida em texto claro para que o jogador verifique o que estÃ¡ digitando.
- **Suporte a Colar (Ctrl+V)**: Adicionada a captura de eventos de colar (`Ctrl+V` ou `Cmd+V`) utilizando a Ã¡rea de transferÃªncia do sistema (`GUIUtility.systemCopyBuffer`), facilitando a inserÃ§Ã£o rÃ¡pida da senha sem erros.
- **Desbloqueio**: O jogador insere a senha correta (`ktcarchipelago`) e clica em "Unlock" para liberar a aba.
- Adicionado um botÃ£o "Lock Cheats Tab" no rodapÃ© para bloquear novamente quando desejado.

### 2. HUD de Chat Persistente no Jogo (C#)
- Implementada uma HUD de chat persistente no **canto superior esquerdo** da tela, visÃ­vel durante a jogabilidade (mesmo com o menu F11 fechado).
- **Fade-out e Auto-hide (OcultaÃ§Ã£o DinÃ¢mica)**: Para manter a tela limpa, o chat HUD fica invisÃ­vel apÃ³s 10 segundos sem novas mensagens ou interaÃ§Ã£o. Ele inicia um efeito fade-out suave reduzindo a opacidade entre 7 e 10 segundos de inatividade. O chat reaparece instantaneamente quando novas mensagens chegam ou quando o usuÃ¡rio abre a digitaÃ§Ã£o pressionando `Enter`.
- **Escala e Legibilidade**: O chat Ã© renderizado usando uma matriz de transformaÃ§Ã£o (`GUI.matrix`). O tamanho e a posiÃ§Ã£o virtual sÃ£o escalonados dinamicamente baseados na altura real da tela (`Screen.height`), garantindo fonte nÃ­tida e legÃ­vel em qualquer resoluÃ§Ã£o (ex: 2.0x em 1080p).
- **Rolagem HistÃ³rica (ScrollView)**: O chat HUD foi envolvido em um `GUILayout.ScrollView` para permitir a rolagem das Ãºltimas 100 mensagens (quando o chat estÃ¡ ativo). Quando inativo, ele faz auto-scroll automÃ¡tico para as mensagens mais recentes.
- **PrevenÃ§Ã£o de ExceÃ§Ã£o IL2CPP e Entrada manual com Colar (Ctrl+V)**: O input da HUD processa os caracteres manualmente em `Event.current` para evitar exceÃ§Ã£o de `TextEditor` no IL2CPP. O caractere do cursor piscante foi alterado de `|` para `_` (sublinhado) devido a remapeamento de glifos da fonte. TambÃ©m foi adicionado suporte completo a colar texto com `Ctrl+V`/`Cmd+V`.
- **Fechamento Limpo (Filtro de Escape)**: Quando o chat Ã© fechado com a tecla `Escape` ou `Enter`, o frame exato do fechamento Ã© registrado em `Time.frameCount` e o input do jogo continua bloqueado durante esse frame inteiro. Isso impede que o menu de pause do jogo seja acionado acidentalmente ao sair do chat.
- **Fonte do Jogo**: O mod localiza dinamicamente as fontes carregadas pelo Unity em tempo de execuÃ§Ã£o (como fontes com nomes `Pixel`, `Kingdom`, etc.) e as aplica no chat, garantindo estilo pixel art nativo.
- **Bloqueio de Inputs**: Durante a digitaÃ§Ã£o na HUD, todas as aÃ§Ãµes fÃ­sicas e inputs do jogo sÃ£o suspensas automaticamente para evitar comandos indesejados.

### 3. PrevenÃ§Ã£o de Falha Grave na InicializaÃ§Ã£o (C#)
- **CorreÃ§Ã£o em `HasSteed`**:
  - O mod bloqueava as montarias padrÃ£o do jogo (`P1Default` e `P2Default`) se o jogador nÃ£o possuÃ­sse o item "Starter Horse" no Archipelago.
  - O mÃ©todo `HasSteed` em `Plugin.cs` foi corrigido para retornar sempre `true` para `P1Default` e `P2Default`, garantindo o funcionamento estÃ¡vel do cavalo padrÃ£o do jogo e impedindo a NullReferenceException infinita na inicializaÃ§Ã£o.

### 4. Notificações e economia vanilla
- Notificações de itens, DeathLink e conclusão usam a fila de notificações nativa do jogo quando disponível.
- A economia de moedas e gemas permanece sob as regras vanilla. Gemas recebidas pelo Archipelago entram pela entrega explícita do item.

### 5. CorreÃ§Ãµes de ConcorrÃªncia e Thread Safety (C#)
- **`IsItemOwned` em `KTCArchipelagoClient/ArchipelagoGUI.cs`**:
  - Adicionado `lock (Plugin.itemsLock)` ao consultar o dicionÃ¡rio `receivedItemsCache`.
- **`SendMultiplePacketsAsync` em `KTCArchipelagoClient/UnityClientWebSocketHelper.cs`**:
  - Protegido com `SemaphoreSlim(1, 1)` (`sendSemaphore`).

### 6. CorreÃ§Ã£o de Patches InvÃ¡lidos do Harmony (C#)
  - Chamadas diretas fortemente tipadas como `LocalPlayer.wallet?.AddCurrency(...)` no lugar de reflexÃ£o.
- **RemoÃ§Ã£o de `Player_DebugInfiniteStamina_Getter_Patch`**:
  - Removido o patch getter por se tratar de um campo estÃ¡tico direto.

### 7. Durabilidade do Barco CustomizÃ¡vel (C# & Python)
- **OpÃ§Ã£o `boat_uses` no YAML**: Adicionada uma nova opÃ§Ã£o ao Archipelago que permite definir a durabilidade do barco de viagem (de 0 a 10). O valor `0` torna o barco completamente inquebrÃ¡vel (comportamento infinito), enquanto valores de `1` a `10` limitam o nÃºmero de viagens antes que ele precise ser reconstruÃ­do.
- **TransmissÃ£o e SincronizaÃ§Ã£o**: O valor configurado no YAML Ã© lido pelo `apworld` na geraÃ§Ã£o da seed e transmitido via `SlotData` para o cliente C# apÃ³s a conexÃ£o bem-sucedida.
- **IntercepÃ§Ã£o de ColisÃ£o (Harmony)**: A classe `Boat_Crash_Patch` no cliente foi reescrita para monitorar a colisÃ£o do barco e contar dinamicamente as viagens restantes para a instÃ¢ncia atual do barco. Sempre que o jogador viaja, o mod reduz o contador e envia uma mensagem informativa colorida no chat local alertando sobre o status de durabilidade restante do barco. Se for configurado como inquebrÃ¡vel (`0`), a destruiÃ§Ã£o do barco Ã© evitada indefinidamente e o chat informa que o barco Ã© inquebrÃ¡vel.

---

## VerificaÃ§Ã£o e Testes Executados

### 1. CompilaÃ§Ã£o do C# Client com DependÃªncias
- **Ajuste no CSPROJ**: Adicionada a referÃªncia a `UnityEngine.TextRenderingModule.dll` no arquivo `KTCArchipelagoClient.csproj` para suportar a classe `Font`.
- **Comando**: `dotnet build KTCArchipelagoClient/KTCArchipelagoClient.csproj -p:KtcGameRoot="C:\\Games\\Kingdom Two Crowns"`
- **Resultado**: Sucesso absoluto (0 erros, 31 avisos).

### 2. Testes de Unidade do APWorld
- **Comando**: `rtk python test_apworld.py`
- **Resultado**: Todos os testes lÃ³gicos integrados passaram.

### 3. ValidaÃ§Ã£o de Solvabilidade de 100 Sementes
- **Comando**: `rtk python verify_seeds.py`
- **Resultado**: 100 sementes geradas e resolvidas com 100% de sucesso.







# Walkthrough — Verificação e Polimento Final do Archipelago KTC

Este documento resume as correções feitas, os testes executados e os resultados da verificação para o mod de Archipelago para Kingdom Two Crowns (KTC).

## Alterações Realizadas

### 1. Trava de Senha na Aba de Cheats (C#)
- A aba de **Cheats** no menu suspenso (F11) inicia completamente bloqueada por padrão.
- **Prevenção de Exceção IL2CPP e Foco**: O campo de digitação de senha foi reescrito para capturar os caracteres do teclado manualmente através de `Event.current` no lugar de usar `GUILayout.PasswordField` (evitando erros de `TextEditor` estripado). O foco foi simplificado: a digitação de senha é sempre capturada se a aba de cheats estiver ativa e bloqueada, eliminando bugs de perda de foco.
- **Exibir Senha (Show Password)**: Adicionado um checkbox (Toggle) "Show Password" ao lado da senha. Quando marcado, a senha é exibida em texto claro para que o jogador verifique o que está digitando.
- **Suporte a Colar (Ctrl+V)**: Adicionada a captura de eventos de colar (`Ctrl+V` ou `Cmd+V`) utilizando a área de transferência do sistema (`GUIUtility.systemCopyBuffer`), facilitando a inserção rápida da senha sem erros.
- **Desbloqueio**: O jogador insere a senha correta (`ktcarchipelago`) e clica em "Unlock" para liberar a aba.
- Adicionado um botão "Lock Cheats Tab" no rodapé para bloquear novamente quando desejado.

### 2. HUD de Chat Persistente no Jogo (C#)
- Implementada uma HUD de chat persistente no **canto superior esquerdo** da tela, visível durante a jogabilidade (mesmo com o menu F11 fechado).
- **Fade-out e Auto-hide (Ocultação Dinâmica)**: Para manter a tela limpa, o chat HUD fica invisível após 10 segundos sem novas mensagens ou interação. Ele inicia um efeito fade-out suave reduzindo a opacidade entre 7 e 10 segundos de inatividade. O chat reaparece instantaneamente quando novas mensagens chegam ou quando o usuário abre a digitação pressionando `Enter`.
- **Escala e Legibilidade**: O chat é renderizado usando uma matriz de transformação (`GUI.matrix`). O tamanho e a posição virtual são escalonados dinamicamente baseados na altura real da tela (`Screen.height`), garantindo fonte nítida e legível em qualquer resolução (ex: 2.0x em 1080p).
- **Rolagem Histórica (ScrollView)**: O chat HUD foi envolvido em um `GUILayout.ScrollView` para permitir a rolagem das últimas 100 mensagens (quando o chat está ativo). Quando inativo, ele faz auto-scroll automático para as mensagens mais recentes.
- **Prevenção de Exceção IL2CPP e Entrada manual com Colar (Ctrl+V)**: O input da HUD processa os caracteres manualmente em `Event.current` para evitar exceção de `TextEditor` no IL2CPP. O caractere do cursor piscante foi alterado de `|` para `_` (sublinhado) devido a remapeamento de glifos da fonte. Também foi adicionado suporte completo a colar texto com `Ctrl+V`/`Cmd+V`.
- **Fechamento Limpo (Filtro de Escape)**: Quando o chat é fechado com a tecla `Escape` ou `Enter`, o frame exato do fechamento é registrado em `Time.frameCount` e o input do jogo continua bloqueado durante esse frame inteiro. Isso impede que o menu de pause do jogo seja acionado acidentalmente ao sair do chat.
- **Fonte do Jogo**: O mod localiza dinamicamente as fontes carregadas pelo Unity em tempo de execução (como fontes com nomes `Pixel`, `Kingdom`, etc.) e as aplica no chat, garantindo estilo pixel art nativo.
- **Bloqueio de Inputs**: Durante a digitação na HUD, todas as ações físicas e inputs do jogo são suspensas automaticamente para evitar comandos indesejados.

### 3. Prevenção de Falha Grave na Inicialização (C#)
- **Correção em `HasSteed`**:
  - O mod bloqueava as montarias padrão do jogo (`P1Default` e `P2Default`) se o jogador não possuísse o item "Starter Horse" no Archipelago.
  - O método `HasSteed` em `Plugin.cs` foi corrigido para retornar sempre `true` para `P1Default` e `P2Default`, garantindo o funcionamento estável do cavalo padrão do jogo e impedindo a NullReferenceException infinita na inicialização.

### 4. Feedback Visual para o Randomizer de Gemas (C#)
- **Mensagem e Banner na Conversão de Gema**:
  - Adicionado feedback visual chamando `Plugin.ShowItemBanner("Pocketed a Gem!")` e uma mensagem no chat local (`[Archipelago] Pocketed a Gem (2% chance)!`) sempre que o ganho aleatório ocorrer.

### 5. Correções de Concorrência e Thread Safety (C#)
- **`IsItemOwned` em [ArchipelagoGUI.cs](file:///c:/Users/Luis%20Miguel/Gemini%20CLI%20pasta/Kingdom%20Two%20Crowns%20Archipelago/KTCArchipelagoClient/ArchipelagoGUI.cs)**:
  - Adicionado `lock (Plugin.itemsLock)` ao consultar o dicionário `receivedItemsCache`.
- **`SendMultiplePacketsAsync` em [UnityClientWebSocketHelper.cs](file:///c:/Users/Luis%20Miguel/Gemini%20CLI%20pasta/Kingdom%20Two%20Crowns%20Archipelago/KTCArchipelagoClient/UnityClientWebSocketHelper.cs)**:
  - Protegido com `SemaphoreSlim(1, 1)` (`sendSemaphore`).

### 6. Correção de Patches Inválidos do Harmony (C#)
- **Correção em `Player_AddCurrency_Gem_Softlock_Patch`**:
  - Alterado o alvo do patch do Harmony para `typeof(Wallet)` e `nameof(Wallet.AddCurrency)`.
- **Acesso direto à carteira em `Plugin.cs`**:
  - Chamadas diretas fortemente tipadas como `LocalPlayer.wallet?.AddCurrency(...)` no lugar de reflexão.
- **Remoção de `Player_DebugInfiniteStamina_Getter_Patch`**:
  - Removido o patch getter por se tratar de um campo estático direto.

### 7. Durabilidade do Barco Customizável (C# & Python)
- **Opção `boat_uses` no YAML**: Adicionada uma nova opção ao Archipelago que permite definir a durabilidade do barco de viagem (de 0 a 10). O valor `0` torna o barco completamente inquebrável (comportamento infinito), enquanto valores de `1` a `10` limitam o número de viagens antes que ele precise ser reconstruído.
- **Transmissão e Sincronização**: O valor configurado no YAML é lido pelo `apworld` na geração da seed e transmitido via `SlotData` para o cliente C# após a conexão bem-sucedida.
- **Intercepção de Colisão (Harmony)**: A classe `Boat_Crash_Patch` no cliente foi reescrita para monitorar a colisão do barco e contar dinamicamente as viagens restantes para a instância atual do barco. Sempre que o jogador viaja, o mod reduz o contador e envia uma mensagem informativa colorida no chat local alertando sobre o status de durabilidade restante do barco. Se for configurado como inquebrável (`0`), a destruição do barco é evitada indefinidamente e o chat informa que o barco é inquebrável.

---

## Verificação e Testes Executados

### 1. Compilação do C# Client com Dependências
- **Ajuste no CSPROJ**: Adicionada a referência a `UnityEngine.TextRenderingModule.dll` no arquivo `KTCArchipelagoClient.csproj` para suportar a classe `Font`.
- **Comando**: `rtk dotnet build KTCArchipelagoClient/KTCArchipelagoClient.csproj`
- **Resultado**: Sucesso absoluto (0 erros, 31 avisos).

### 2. Testes de Unidade do APWorld
- **Comando**: `rtk python test_apworld.py`
- **Resultado**: Todos os testes lógicos integrados passaram.

### 3. Validação de Solvabilidade de 100 Sementes
- **Comando**: `rtk python verify_seeds.py`
- **Resultado**: 100 sementes geradas e resolvidas com 100% de sucesso.

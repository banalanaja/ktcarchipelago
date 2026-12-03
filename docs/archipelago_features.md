# Manual de Funcionalidades - Kingdom Two Crowns Archipelago Mod

Este manual unificado descreve em detalhes o funcionamento do mod Archipelago para **Kingdom Two Crowns (KTC)**, cobrindo tanto o componente de geração de mundo em Python (`apworld`) quanto o cliente do jogo em C# (`KTCArchipelagoClient`).

---

## 1. Arquitetura Geral

O mod integra o jogo **Kingdom Two Crowns** à rede multiworld do **Archipelago**. A comunicação é realizada entre:
* **APWorld (Servidor/Gerador)**: Define os itens, as localizações (checks), as regras lógicas de progressão e as opções de geração de seeds.
* **Cliente C# (BepInEx + Harmony)**: Roda acoplado ao jogo, gerencia a conexão com o servidor Archipelago, intercepta ações do jogador para enviar "checks" concluídos e aplica itens e modificadores lidos do servidor em tempo real.

---

## 2. Estrutura do APWorld (`apworld/KingdomTwoCrowns/`)

O pacote `apworld` é responsável por descrever as regras que o gerador do Archipelago usará para criar a seed.

### 2.1 Lista e Categorias de Itens (`Items.py`)
Os itens possuem um ID base de **70000** e são divididos em classificações de relevância lógica:

| Item | ID | Categoria | Descrição / Efeito no Jogo |
|---|---|---|---|
| **Stone Technology** | 70002 | Progression | Permite o upgrade do acampamento para a Idade da Pedra. |
| **Iron Technology** | 70003 | Progression | Permite o upgrade do acampamento para a Idade do Ferro. |
| **Bomb Blueprint** | 70040 | Progression | Necessário para fabricar a bomba no Castelo de Ferro e destruir o Cliff Portal. |
| **Stable Hermit** | 70016 | Progression | Eremita necessário para fazer upgrades de estábulo. |
| **Baker Hermit** | 70017 | Progression | Eremita necessário para construir a padaria. |
| **Ballista Hermit** | 70018 | Progression | Eremita necessário para construir a balista. |
| **Berserker Hermit** | 70019 | Progression | Eremita necessário para a torre berserker. |
| **Brewery Hermit** | 70020 | Progression | Eremita necessário para a cervejaria (Norselands). |
| **Horn Hermit** | 70021 | Progression | Eremita necessário para a torre de trombeta. |
| **Island 2 Ticket** | 70050 | Progression | Permite navegar e acessar localizações na Ilha 2. |
| **Island 3 Ticket** | 70051 | Progression | Permite navegar e acessar localizações na Ilha 3. |
| **Island 4 Ticket** | 70052 | Progression | Permite navegar e acessar localizações na Ilha 4. |
| **Island 5 Ticket** | 70053 | Progression | Permite navegar e acessar localizações na Ilha 5. |
| **Standard Horse** | 70004 | Useful | Desbloqueia montaria Standard Horse. |
| **Starter Horse** | 70005 | Useful | Desbloqueia montaria Starter Horse. |
| **Draft Horse** | 70006 | Useful | Desbloqueia montaria Draft Horse. |
| **Wild Boar** | 70007 | Useful | Desbloqueia montaria Wild Boar. |
| **Warhorse** | 70008 | Useful | Desbloqueia montaria Warhorse. |
| **Bear** | 70009 | Useful | Desbloqueia montaria Bear. |
| **Lizard** | 70010 | Useful | Desbloqueia montaria Lizard. |
| **Unicorn** | 70011 | Useful | Desbloqueia montaria Unicorn. |
| **Griffin** | 70012 | Useful | Desbloqueia montaria Griffin. |
| **Reindeer** | 70013 | Useful | Desbloqueia montaria Reindeer. |
| **Undead Horse** | 70014 | Useful | Desbloqueia montaria Undead Horse. |
| **Sea Horse** | 70015 | Useful | Desbloqueia montaria Sea Horse. |
| **Statue of Archery** | 70022 | Useful | Permite ativar o buff da estátua de Arqueiros. |
| **Statue of Building** | 70023 | Useful | Permite ativar o buff da estátua de Construtores. |
| **Statue of Scythe** | 70024 | Useful | Permite ativar o buff da estátua de Fazendeiros (Scythe). |
| **Statue of Knights** | 70025 | Useful | Permite ativar o buff da estátua de Cavaleiros. |
| **Winter Trap** | 70080 | Trap | Gatilho de Armadilha: Inicia o inverno imediatamente. |
| **Greed Attack Trap** | 70081 | Trap | Gatilho de Armadilha: Invoca uma onda de Greed. |
| **Wild Boar Trap** | 70082 | Trap | Gatilho de Armadilha: Invoca um javali enfurecido. |
| **Coin Pouch** | 70099 | Filler (Max 999) | Fornece 10 Moedas adicionais ao jogador. |
| **Gem Bag** | 70100 | Filler (Max 999) | Fornece 3 Gemas adicionais ao jogador. |

### 2.2 Localizações de Checagem por Ilha (`Locations.py`)
As localizações de checks têm ID base de **71000** e estão associadas às cinco ilhas do jogo:

* **Ilha 1**
  * `Island 1 - Vagrant Camp 1` (Aproximação de acampamento de mendigos)
  * `Island 1 - Vagrant Camp 2` (Aproximação de acampamento de mendigos)
  * `Island 1 - Statue of Archery` (Pagar/ativar a estátua de arquearia)
  * `Island 1 - Griffin Spawn` (Pagar o spawn da montaria Griffin)
  * `Island 1 - Merchant Spawn` (Pagar o retorno do Mercador)
  * `Island 1 - Dock Portal` (Destruir o portal do cais)
  * `Island 1 - Cliff Portal` (Destruir o portal do penhasco)
* **Ilha 2**
  * `Island 2 - Stone Mine` (Liberar a mina de pedra)
  * `Island 2 - Gem Chest 1` (Abrir baú de gemas)
  * `Island 2 - Gem Chest 2` (Abrir baú de gemas)
  * `Island 2 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 2 - Statue of Building` (Pagar/ativar a estátua de construção)
  * `Island 2 - Hermit Shack` (Pagar la cabana de eremita)
  * `Island 2 - Mount Spawn` (Pagar o spawn da montaria)
  * `Island 2 - Dock Portal` / `Cliff Portal`
* **Ilha 3**
  * `Island 3 - Gem Chest 1` / `Gem Chest 2`
  * `Island 3 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 3 - Statue of Scythe` (Pagar/ativar a estátua de foice)
  * `Island 3 - Hermit Shack`
  * `Island 3 - Mount Spawn`
  * `Island 3 - Dock Portal` / `Cliff Portal`
* **Ilha 4**
  * `Island 4 - Iron Mine` (Liberar a mina de ferro)
  * `Island 4 - Gem Chest 1` / `Gem Chest 2`
  * `Island 4 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 4 - Hermit Shack`
  * `Island 4 - Mount Spawn`
  * `Island 4 - Dock Portal` / `Cliff Portal`
* **Ilha 5**
  * `Island 5 - Gem Chest 1` / `Gem Chest 2`
  * `Island 5 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 5 - Statue of Knights` (Pagar/ativar a estátua de cavaleiros)
  * `Island 5 - Hermit Shack`
  * `Island 5 - Mount Spawn`
  * `Island 5 - Dock Portal` / `Cliff Portal`

### 2.3 Opções de Customização (`Options.py`)
Configurações disponíveis no arquivo YAML de geração:

1. **`required_portals` (Range: 1-10, Padrão: 10)**: Quantidade de portais totais (Dock Portals e Cliff Portals) que precisam ser destruídos para vencer a partida.
2. **`randomize_mounts` (Toggle, Padrão: On)**: Determina se montarias são misturadas no pool geral.
3. **`randomize_hermits` (Toggle, Padrão: On)**: Determina se eremitas são misturados no pool geral.
4. **`shuffle_techs` (Toggle, Padrão: On)**: Mistura as tecnologias de Pedra (Stone) e Ferro (Iron) no pool geral.
5. **`trap_percentage` (Range: 0-100, Padrão: 10)**: Percentual de itens de preenchimento (filler) que serão substituídos por armadilhas nocivas.
6. **`death_link` (Toggle, Padrão: Off)**: Habilita o elo de morte. Morrer mata todos os jogadores interligados na seed Archipelago.

### 2.4 Lógica de Progressão (`Rules.py` e `Regions.py`)
A progressão garante que a seed possa ser jogada e zerada sem bloqueios intransponíveis:

* **Conectividade de Ilhas**: O jogo começa no "Menu", que se conecta à "Ilha 1". O acesso sequencial de Ilha 1 -> Ilha 2 -> Ilha 3 -> Ilha 4 -> Ilha 5 é intermediado pelas transições lógicas de navegação. Cada transição para a Ilha `X` exige que o jogador possua o item correspondente `"Island X Ticket"`.
* **Stone Quarry e Iron Mine**: 
  * A melhoria da mina de ferro (`Island 4 - Iron Mine`) requer obrigatoriamente a posse do item `Stone Technology` para que a evolução lógica da base seja possível.
* **Cliff Portals**: Para destruir o portal do penhasco em qualquer ilha, a lógica exige `Iron Technology` (necessário para recrutar cavaleiros) e `Bomb Blueprint` (necessário para criar a bomba do penhasco).
* **Condição de Vitória**: Definida programaticamente em `__init__.py`. Vencer exige que o total de portais destruídos (confirmados através das checagens lógicas dos "Dock Portal" e "Cliff Portal" das ilhas) seja maior ou igual ao número configurado na opção `required_portals`.

---

## 3. Cliente C# (`KTCArchipelagoClient/`)

O cliente em C# implementa os ganchos do jogo (Harmony Hooks) para traduzir a jogabilidade física em rede multiworld.

### 3.1 Interface Gráfica (GUI) e Painel de Controle
* **Tecla de Atalho (F11)**: Alterna a visibilidade do menu suspenso a qualquer momento (inclusive no menu principal).
* **Bloqueio de Inputs**: Quando a GUI está aberta, todos os inputs normais do jogo e de controles (via biblioteca `Rewired`) são suspensos, garantindo que o jogador digite sem realizar ações físicas no jogo (mover, gastar moedas, etc.).
* **Cursor do Mouse**: O cliente força a exibição do cursor do mouse do sistema (`Cursor.visible = true` e desbloqueio do estado da janela) para permitir interação simples.

#### Abas da Interface:
1. **Connection**:
   * Permite monitorar o status atual da rede (Conectado/Desconectado).
   * Exibe informações de Host, Porta, Slot Name e Senha criptografada.
   * **Reload Config File**: Recarrega as configurações diretamente do arquivo `BepInEx/config/com.antigravity.ktcarchipelago.cfg` sem precisar reiniciar o jogo.
2. **Chat/Log**:
   * Exibe a conversa global do multiworld do Archipelago e eventos de recebimento de itens.
   * Campo de comando permitindo envio de texto normal ou comandos diretos de servidor (ex: `!help`, `!status`, `!missing`).
   * Botões de atalho rápido para buscar hints do servidor por categoria (Gems, Hermits, Portals, Statues).
3. **Cheats**:
   * **Infinite Stamina**: Habilita corrida sem fadiga para o cavalo.
   * **Add 10 Coins / Add 10 Gems**: Adiciona moedas e gemas diretamente no bolso da carteira física do jogador.
   * **Clear Money Bag**: Esvazia e limpa o bolso visual de moedas e gemas (evitando transbordamento e bugs visuais).
   * **Mock Received Items**: Permite adicionar temporariamente itens virtuais de progresso na sessão local para fins de teste manual rápido.
   * **Simulate Checks**: Simula ações de conquista de localizações específicas (Mina de Pedra, Portal de Cais, etc.) para testes lógicos locais.
4. **Items List**:
   * Tabela visual com todos os 28 itens mapeáveis do jogo.
   * Itens possuídos pelo jogador ficam destacados em verde, enquanto itens ausentes ficam cinza.
   * Botão **Hint** direto para mandar solicitação de localização do item ao servidor.
   * Botão **Mock** para alternar a posse de qualquer item com um clique.

### 3.2 Recebimento de Itens e Integração Física
O mod escuta eventos de entrada do Archipelago e altera variáveis internas do Unity:

* **Tecnologia**: Quando itens são recebidos, o cliente roda `UpdateFromArchipelago()` e chama `SetMinimumTechAge()` na classe do reino (`Kingdom`). A idade tecnológica máxima permitida para o Castelo é sincronizada com a posse dos itens `Stone Technology` e `Iron Technology`.
  * Se o jogador tentar avançar o nível de tecnologia do reino fisicamente e o item Archipelago correspondente não tiver sido liberado, o Harmony patch `Kingdom_SetMinimumTechAge_Patch` bloqueia a operação e cancela o gasto.
* **Montarias**: O Harmony patch em `Player.Ride` intercepta a tentativa de subir em uma montaria (`steedType`). Se o jogador tentar cavalgar um animal para o qual não possui a liberação de item Archipelago, a ação é barrada.
* **Eremitas**: Interceptado em `Player.PickUpPassenger`. O jogador não consegue carregar o eremita na garupa se não tiver o item correspondente desbloqueado na rede.
* **Estátuas**: O patch em `Statue.Pay` envia a notificação de check ao servidor. Se uma estátua estiver desbloqueada no servidor Archipelago, seus buffs correspondentes são ativados no reino do jogador via `Managers.Inst.kingdom.ActivateStatueBuffForCollection()`. Caso o local tenha sido pago (check feito), o jogador só poderá reativar a estátua (pagando moedas adicionais no jogo) se já possuir o item da estátua em seu inventário pessoal (`Statue_CanPay_Patch`).

### 3.3 Tratamento de Armadilhas (Traps)
Ao receber um item do tipo "Trap", o cliente aciona ações imediatas no jogo via fila da thread principal (`mainThreadQueue`):

* **Winter Trap (`TriggerWinterTrap`)**: Invoca via reflexão C# o método `OnStartSeason` na classe global `Director` com o parâmetro de enumeração `Winter` (valor numérico 3). Isso força o início imediato do inverno no jogo de forma síncrona.
* **Greed Attack Trap (`TriggerGreedTrap`)**: Localiza todas as instâncias ativas do componente `EnemyWaveSpawner` no jogo e executa `SpawnDefenseWave()`, provocando ataques maciços de inimigos de ambas as direções.
* **Wild Boar Trap (`TriggerBoarTrap`)**: Inicia uma corrotina do Unity que, após 6 segundos, localiza os prefabs da classe `Boar` e instancia um javali enfurecido 30 unidades de distância no eixo X em relação ao jogador, inicializando-o com o `BoarSpawnGroup` para atacar imediatamente.

### 3.4 Recursos de Estabilidade e Correção de Bugs
O mod adiciona rotinas específicas para corrigir limitações do jogo original em formato Archipelago:

1. **Prevenção de Softlock de Gemas (`Player_AddCurrency_Gem_Softlock_Patch`)**:
   * Como o número de gemas originais nos baús do jogo é fixado e esses baús dão itens randômicos do Archipelago no lugar de gemas puras, o jogador poderia ficar sem gemas para progredir em estruturas locais.
   * O mod intercepta a função de recolhimento de moedas (`Wallet.AddCurrency`). Toda moeda coletada pelo jogador tem **2% de chance** de se transformar em uma gema real na carteira física dele, garantindo suprimento contínuo de gemas.
2. **Prevenção de Queda do Barco (`Boat_Crash_Patch`)**:
   * Intercepta o método `Crash` / `Wreck` da classe `Boat`, retornando `false` no Harmony Prefix. Isso impede que o barco se quebre ou seja danificado durante eventos do jogo, estabilizando as transições de viagens de barco entre ilhas de forma perfeita.
3. **DeathLink**:
   * O mod inicializa o `DeathLinkService`.
   * **Envio**: O patch em `Game.Lose` monitora se o jogador perde a coroa. Ao perder a coroa, o mod envia uma mensagem de morte para o Archipelago (`"[Slot] lost their crown"`).
   * **Recebimento**: Quando outra pessoa na seed morre, o evento `OnDeathLinkReceived` captura o gatilho, enfileira a ação e chama `Managers.Inst.game.Lose(false)` de forma síncrona na thread principal, provocando a derrota imediata e síncrona do jogador.

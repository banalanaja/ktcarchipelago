# Manual de Funcionalidades - Kingdom Two Crowns Archipelago Mod

Este manual unificado descreve em detalhes o funcionamento do mod Archipelago para **Kingdom Two Crowns (KTC)**, cobrindo tanto o componente de geraÃ§Ã£o de mundo em Python (`apworld`) quanto o cliente do jogo em C# (`KTCArchipelagoClient`).

---

## 1. Arquitetura Geral

O mod integra o jogo **Kingdom Two Crowns** Ã  rede multiworld do **Archipelago**. A comunicaÃ§Ã£o Ã© realizada entre:
* **APWorld (Servidor/Gerador)**: Define os itens, as localizaÃ§Ãµes (checks), as regras lÃ³gicas de progressÃ£o e as opÃ§Ãµes de geraÃ§Ã£o de seeds.
* **Cliente C# (BepInEx + Harmony)**: Roda acoplado ao jogo, gerencia a conexÃ£o com o servidor Archipelago, intercepta aÃ§Ãµes do jogador para enviar "checks" concluÃ­dos e aplica itens e modificadores lidos do servidor em tempo real.

---

## 2. Estrutura do APWorld (`apworld/KingdomTwoCrowns/`)

O pacote `apworld` Ã© responsÃ¡vel por descrever as regras que o gerador do Archipelago usarÃ¡ para criar a seed.

### 2.1 Lista e Categorias de Itens (`Items.py`)
Os itens possuem um ID base de **70000** e sÃ£o divididos em classificaÃ§Ãµes de relevÃ¢ncia lÃ³gica:

| Item | ID | Categoria | DescriÃ§Ã£o / Efeito no Jogo |
|---|---|---|---|
| **Stone Technology** | 70002 | Progression | Permite o upgrade do acampamento para a Idade da Pedra. |
| **Iron Technology** | 70003 | Progression | Permite o upgrade do acampamento para a Idade do Ferro. |
| **Bomb Blueprint** | 70040 | Progression | NecessÃ¡rio para fabricar a bomba no Castelo de Ferro e destruir o Cliff Portal. |
| **Stable Hermit** | 70016 | Progression | Eremita necessÃ¡rio para fazer upgrades de estÃ¡bulo. |
| **Baker Hermit** | 70017 | Progression | Eremita necessÃ¡rio para construir a padaria. |
| **Ballista Hermit** | 70018 | Progression | Eremita necessÃ¡rio para construir a balista. |
| **Berserker Hermit** | 70019 | Progression | Eremita necessÃ¡rio para a torre berserker. |
| **Brewery Hermit** | 70020 | Progression | Eremita necessÃ¡rio para a cervejaria (Norselands). |
| **Horn Hermit** | 70021 | Progression | Eremita necessÃ¡rio para a torre de trombeta. |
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
| **Statue of Archery** | 70022 | Useful | Permite ativar o buff da estÃ¡tua de Arqueiros. |
| **Statue of Building** | 70023 | Useful | Permite ativar o buff da estÃ¡tua de Construtores. |
| **Statue of Scythe** | 70024 | Useful | Permite ativar o buff da estÃ¡tua de Fazendeiros (Scythe). |
| **Statue of Knights** | 70025 | Useful | Permite ativar o buff da estÃ¡tua de Cavaleiros. |
| **Winter Trap** | 70080 | Trap | Gatilho de Armadilha: Inicia o inverno imediatamente. |
| **Greed Attack Trap** | 70081 | Trap | Gatilho de Armadilha: Invoca uma onda de Greed. |
| **Wild Boar Trap** | 70082 | Trap | Gatilho de Armadilha: Invoca um javali enfurecido. |
| **Coin Pouch** | 70099 | Filler (Max 999) | Fornece 10 Moedas adicionais ao jogador. |
| **Gem Bag** | 70100 | Filler (Max 999) | Fornece 3 Gemas adicionais ao jogador. |

### 2.2 LocalizaÃ§Ãµes de Checagem por Ilha (`Locations.py`)
As localizaÃ§Ãµes de checks tÃªm ID base de **71000** e estÃ£o associadas Ã s cinco ilhas do jogo:

* **Ilha 1**
  * `Island 1 - Vagrant Camp 1` (AproximaÃ§Ã£o de acampamento de mendigos)
  * `Island 1 - Vagrant Camp 2` (AproximaÃ§Ã£o de acampamento de mendigos)
  * `Island 1 - Statue of Archery` (Pagar/ativar a estÃ¡tua de arquearia)
  * `Island 1 - Griffin Spawn` (Pagar o spawn da montaria Griffin)
  * `Island 1 - Merchant Spawn` (Pagar o retorno do Mercador)
  * `Island 1 - Dock Portal` (Destruir o portal do cais)
  * `Island 1 - Cliff Portal` (Destruir o portal do penhasco)
* **Ilha 2**
  * `Island 2 - Stone Mine` (Liberar a mina de pedra)
  * `Island 2 - Gem Chest 1` (Abrir baÃº de gemas)
  * `Island 2 - Gem Chest 2` (Abrir baÃº de gemas)
  * `Island 2 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 2 - Statue of Building` (Pagar/ativar a estÃ¡tua de construÃ§Ã£o)
  * `Island 2 - Hermit Shack` (Pagar la cabana de eremita)
  * `Island 2 - Mount Spawn` (Pagar o spawn da montaria)
  * `Island 2 - Dock Portal` / `Cliff Portal`
* **Ilha 3**
  * `Island 3 - Gem Chest 1` / `Gem Chest 2`
  * `Island 3 - Vagrant Camp 1` / `Vagrant Camp 2`
  * `Island 3 - Statue of Scythe` (Pagar/ativar a estÃ¡tua de foice)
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
  * `Island 5 - Statue of Knights` (Pagar/ativar a estÃ¡tua de cavaleiros)
  * `Island 5 - Hermit Shack`
  * `Island 5 - Mount Spawn`
  * `Island 5 - Dock Portal` / `Cliff Portal`

### 2.3 OpÃ§Ãµes de CustomizaÃ§Ã£o (`Options.py`)
ConfiguraÃ§Ãµes disponÃ­veis no arquivo YAML de geraÃ§Ã£o:

1. **`required_portals` (Range: 1-10, PadrÃ£o: 10)**: Quantidade de portais totais (Dock Portals e Cliff Portals) que precisam ser destruÃ­dos para vencer a partida.
2. **`randomize_mounts` (Toggle, PadrÃ£o: On)**: Determina se montarias sÃ£o misturadas no pool geral.
3. **`randomize_hermits` (Toggle, PadrÃ£o: On)**: Determina se eremitas sÃ£o misturados no pool geral.
4. **`shuffle_techs` (Toggle, PadrÃ£o: On)**: Mistura as tecnologias de Pedra (Stone) e Ferro (Iron) no pool geral.
5. **`trap_percentage` (Range: 0-100, PadrÃ£o: 10)**: Percentual de itens de preenchimento (filler) que serÃ£o substituÃ­dos por armadilhas nocivas.
6. **`death_link` (Toggle, PadrÃ£o: Off)**: Habilita o elo de morte. Morrer mata todos os jogadores interligados na seed Archipelago.

### 2.4 LÃ³gica de ProgressÃ£o (`Rules.py` e `Regions.py`)
A progressÃ£o garante que a seed possa ser jogada e zerada sem bloqueios intransponÃ­veis:

* **Conectividade de Ilhas**: O jogo comeÃ§a no "Menu", que se conecta Ã  "Ilha 1". O acesso sequencial de Ilha 1 -> Ilha 2 -> Ilha 3 -> Ilha 4 -> Ilha 5 segue o fluxo de viagem vanilla do barco. O cliente nÃ£o cria tickets sintÃ©ticos que nÃ£o possam ser aplicados por um hook estÃ¡vel no jogo.
* **Stone Quarry e Iron Mine**: 
  * A melhoria da mina de ferro (`Island 4 - Iron Mine`) requer obrigatoriamente a posse do item `Stone Technology` para que a evoluÃ§Ã£o lÃ³gica da base seja possÃ­vel.
* **Cliff Portals**: Para destruir o portal do penhasco em qualquer ilha, a lÃ³gica exige `Iron Technology` (necessÃ¡rio para recrutar cavaleiros) e `Bomb Blueprint` (necessÃ¡rio para criar a bomba do penhasco).
* **CondiÃ§Ã£o de VitÃ³ria**: Definida programaticamente em `__init__.py`. Vencer exige que o total de portais destruÃ­dos (confirmados atravÃ©s das checagens lÃ³gicas dos "Dock Portal" e "Cliff Portal" das ilhas) seja maior ou igual ao nÃºmero configurado na opÃ§Ã£o `required_portals`.

---

## 3. Cliente C# (`KTCArchipelagoClient/`)

O cliente em C# implementa os ganchos do jogo (Harmony Hooks) para traduzir a jogabilidade fÃ­sica em rede multiworld.

### 3.1 Interface GrÃ¡fica (GUI) e Painel de Controle
* **Tecla de Atalho (F11)**: Alterna a visibilidade do menu suspenso a qualquer momento (inclusive no menu principal).
* **Bloqueio de Inputs**: Quando a GUI estÃ¡ aberta, todos os inputs normais do jogo e de controles (via biblioteca `Rewired`) sÃ£o suspensos, garantindo que o jogador digite sem realizar aÃ§Ãµes fÃ­sicas no jogo (mover, gastar moedas, etc.).
* **Cursor do Mouse**: O cliente forÃ§a a exibiÃ§Ã£o do cursor do mouse do sistema (`Cursor.visible = true` e desbloqueio do estado da janela) para permitir interaÃ§Ã£o simples.

#### Abas da Interface:
1. **Connection**:
   * Permite monitorar o status atual da rede (Conectado/Desconectado).
   * Exibe informaÃ§Ãµes de Host, Porta, Slot Name e Senha criptografada.
   * **Reload Config File**: Recarrega as configuraÃ§Ãµes diretamente do arquivo `BepInEx/config/com.antigravity.ktcarchipelago.cfg` sem precisar reiniciar o jogo.
2. **Chat/Log**:
   * Exibe a conversa global do multiworld do Archipelago e eventos de recebimento de itens.
   * Campo de comando permitindo envio de texto normal ou comandos diretos de servidor (ex: `!help`, `!status`, `!missing`).
   * BotÃµes de atalho rÃ¡pido para buscar hints do servidor por categoria (Gems, Hermits, Portals, Statues).
3. **Cheats**:
   * **Infinite Stamina**: Habilita corrida sem fadiga para o cavalo.
   * **Add 10 Coins / Add 10 Gems**: Adiciona moedas e gemas diretamente no bolso da carteira fÃ­sica do jogador.
   * **Clear Money Bag**: Esvazia e limpa o bolso visual de moedas e gemas (evitando transbordamento e bugs visuais).
   * **Mock Received Items**: Permite adicionar temporariamente itens virtuais de progresso na sessÃ£o local para fins de teste manual rÃ¡pido.
   * **Simulate Checks**: Simula aÃ§Ãµes de conquista de localizaÃ§Ãµes especÃ­ficas (Mina de Pedra, Portal de Cais, etc.) para testes lÃ³gicos locais.
4. **Items List**:
   * Tabela visual com todos os 28 itens mapeÃ¡veis do jogo.
   * Itens possuÃ­dos pelo jogador ficam destacados em verde, enquanto itens ausentes ficam cinza.
   * BotÃ£o **Hint** direto para mandar solicitaÃ§Ã£o de localizaÃ§Ã£o do item ao servidor.
   * BotÃ£o **Mock** para alternar a posse de qualquer item com um clique.

### 3.2 Recebimento de Itens e IntegraÃ§Ã£o FÃ­sica
O mod escuta eventos de entrada do Archipelago e altera variÃ¡veis internas do Unity:

* **Tecnologia**: Quando itens sÃ£o recebidos, o cliente roda `UpdateFromArchipelago()` e chama `SetMinimumTechAge()` na classe do reino (`Kingdom`). A idade tecnolÃ³gica mÃ¡xima permitida para o Castelo Ã© sincronizada com a posse dos itens `Stone Technology` e `Iron Technology`.
  * Se o jogador tentar avanÃ§ar o nÃ­vel de tecnologia do reino fisicamente e o item Archipelago correspondente nÃ£o tiver sido liberado, o Harmony patch `Kingdom_SetMinimumTechAge_Patch` bloqueia a operaÃ§Ã£o e cancela o gasto.
* **Montarias**: O Harmony patch em `Player.Ride` intercepta a tentativa de subir em uma montaria (`steedType`). Se o jogador tentar cavalgar um animal para o qual nÃ£o possui a liberaÃ§Ã£o de item Archipelago, a aÃ§Ã£o Ã© barrada.
* **Eremitas**: Interceptado em `Player.PickUpPassenger`. O jogador nÃ£o consegue carregar o eremita na garupa se nÃ£o tiver o item correspondente desbloqueado na rede.
* **EstÃ¡tuas**: O patch em `Statue.Pay` envia a notificaÃ§Ã£o de check ao servidor. Se uma estÃ¡tua estiver desbloqueada no servidor Archipelago, seus buffs correspondentes sÃ£o ativados no reino do jogador via `Managers.Inst.kingdom.ActivateStatueBuffForCollection()`. Caso o local tenha sido pago (check feito), o jogador sÃ³ poderÃ¡ reativar a estÃ¡tua (pagando moedas adicionais no jogo) se jÃ¡ possuir o item da estÃ¡tua em seu inventÃ¡rio pessoal (`Statue_CanPay_Patch`).

### 3.3 Tratamento de Armadilhas (Traps)
Ao receber um item do tipo "Trap", o cliente aciona aÃ§Ãµes imediatas no jogo via fila da thread principal (`mainThreadQueue`):

* **Winter Trap (`TriggerWinterTrap`)**: Invoca via reflexÃ£o C# o mÃ©todo `OnStartSeason` na classe global `Director` com o parÃ¢metro de enumeraÃ§Ã£o `Winter` (valor numÃ©rico 3). Isso forÃ§a o inÃ­cio imediato do inverno no jogo de forma sÃ­ncrona.
* **Greed Attack Trap (`TriggerGreedTrap`)**: Localiza todas as instÃ¢ncias ativas do componente `EnemyWaveSpawner` no jogo e executa `SpawnDefenseWave()`, provocando ataques maciÃ§os de inimigos de ambas as direÃ§Ãµes.
* **Wild Boar Trap (`TriggerBoarTrap`)**: Inicia uma corrotina do Unity que, apÃ³s 6 segundos, localiza os prefabs da classe `Boar` e instancia um javali enfurecido 30 unidades de distÃ¢ncia no eixo X em relaÃ§Ã£o ao jogador, inicializando-o com o `BoarSpawnGroup` para atacar imediatamente.

### 3.4 Recursos de Estabilidade e CorreÃ§Ã£o de Bugs
O mod adiciona rotinas especÃ­ficas para corrigir limitaÃ§Ãµes do jogo original em formato Archipelago:

1. **Durabilidade do barco (`Boat_Crash_Patch`)**:
   * O cliente respeita o limite configurado em `boat_uses`; o valor `0` mantém o barco inquebrável.
2. **DeathLink**:
   * O mod inicializa o `DeathLinkService`.
   * **Envio**: O patch em `Game.Lose` monitora se o jogador perde a coroa. Ao perder a coroa, o mod envia uma mensagem de morte para o Archipelago (`"[Slot] lost their crown"`).
   * **Recebimento**: Quando outra pessoa na seed morre, o evento `OnDeathLinkReceived` captura o gatilho, enfileira a aÃ§Ã£o e chama `Managers.Inst.game.Lose(false)` de forma sÃ­ncrona na thread principal, provocando a derrota imediata e sÃ­ncrona do jogador.



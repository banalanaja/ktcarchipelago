# Tutorial de Configuração e Instalação: Kingdom Two Crowns Archipelago

Este guia ensina o passo a passo completo para instalar, configurar, gerar e jogar com o mod **Archipelago** para **Kingdom Two Crowns (KTC)**.

---

## 1. Requisitos Prévios

Antes de começar, certifique-se de ter os seguintes itens:
1. **Jogo Kingdom Two Crowns (PC)**: Versão original instalada.
2. **Archipelago**: Instalado no computador (recomendada versão 0.5.0 ou superior). Você pode baixá-lo no [site oficial do Archipelago](https://archipelago.gg/).
3. **Python (opcional)**: Necessário caso pretenda gerar seeds localmente usando a linha de comando do Archipelago.

---

## 2. Instalação do Arquivo `.apworld`

O arquivo `.apworld` contém toda a definição de itens, localizações e lógica do Kingdom Two Crowns para que o gerador do Archipelago saiba como criar a seed.

1. Gere o pacote `.apworld` com `python scripts/build_apworld.py`.
2. Copie o arquivo gerado `KingdomTwoCrowns.apworld`.
3. Vá para a pasta de instalação dos mundos do seu Archipelago.
   * No **Windows**, o caminho padrão geralmente é:
     `C:\Users\<SeuUsuario>\AppData\Local\Programs\Archipelago\lib\worlds`
     *(Dica: Pressione `Win + R`, digite `%localappdata%\Programs\Archipelago\lib\worlds` e aperte Enter).*
4. Cole o arquivo `KingdomTwoCrowns.apworld` dentro dessa pasta.

---

## 3. Configuração do Arquivo de Opções (YAML)

Cada jogador precisa de um arquivo de configuração `.yaml` que dita as opções da partida. 

1. Localize o arquivo de exemplo em [yaml/KingdomTwoCrowns.yaml](yaml/KingdomTwoCrowns.yaml).
2. Renomeie-o para o nome que deseja usar no jogo (por exemplo, `SeuNome.yaml`) e abra-o com qualquer editor de texto.
3. Altere o campo `name: YourPlayerName` para o seu nome de jogador (sem acentos ou caracteres especiais).
4. Ajuste as opções conforme sua preferência. Veja as opções disponíveis:

* **`required_portals`** (1 a 10): Quantidade total de portais de Greed (cais e penhasco) que precisam ser destruídos para vencer a partida.
* **`randomize_mounts`** (`true` ou `false`): Adiciona as montarias encontradas ao pool de itens distribuídos no multiworld. Se ativo, você precisa receber a liberação do Archipelago para montar outros animais. O cavalo inicial é livre por padrão.
* **`randomize_hermits`** (`true` ou `false`): Adiciona os eremitas nas cabanas das ilhas ao pool de itens distribuídos.
* **`shuffle_techs`** (`true` ou `false`): Coloca os upgrades de pedra e ferro no pool. Se ativado, você não pode construir estruturas de pedra ou ferro até receber o respectivo item.
* **`trap_percentage`** (0 a 100): Percentual de itens comuns substituídos por armadilhas negativas (ex: ataque imediato de Greed, inverno temporário instantâneo ou javalis enfurecidos).
* **`death_link`** (`true` ou `false`): Se ativado, perder a coroa causará a derrota de todos os jogadores conectados na seed, e vice-versa.
* **`boat_uses`** (0 a 10): Quantidade de viagens que um barco pode fazer antes de quebrar em uma ilha.
  * **`0`**: O barco nunca quebra (infinite uses, age como se todas as ilhas tivessem farol ativo).
  * **`1`** (padrão): O barco quebra após a primeira viagem (comportamento padrão do jogo).
  * **`2 a 10`**: Quantidade máxima de viagens antes de colidir e exigir reconstrução. O chat local exibirá avisos coloridos indicando quantas viagens o barco atual ainda suporta.

Save o arquivo após fazer as modificações.

---

## 4. Geração e Hospedagem da Seed

Com os arquivos `.yaml` dos jogadores prontos:

1. Mova os arquivos `.yaml` de todos os participantes para a pasta `Players` do Archipelago.
2. Execute o **ArchipelagoGenerate** (na interface do Archipelago Launcher) ou rode o comando de geração do Archipelago.
3. O gerador criará um arquivo compactado `.zip` na pasta `output` do Archipelago.
4. **Hospedar a Seed**:
   * **Online (Recomendado)**: Acesse [archipelago.gg](https://archipelago.gg/), faça login, vá em "Host Game" e envie o arquivo `.zip`. Ele gerará um servidor online estável e fornecerá o **endereço** (ex: `archipelago.gg:12345`).
   * **Local**: Execute o `ArchipelagoServer.exe` apontando para o seu arquivo `.zip` gerado para abrir um servidor na sua própria máquina (ex: `localhost:38281`).

Guarde as informações geradas:
* **Endereço do Servidor** (ex: `archipelago.gg:38291` ou `localhost:38281`)
* **Nome do Slot** (o nome exato que você escreveu no campo `name:` no seu YAML)
* **Senha** (se o servidor tiver uma configurada)

---

## 5. Instalando o Mod no Jogo (BepInEx)

Para conectar o jogo ao servidor do Archipelago, você deve rodar o jogo com o carregador de mods BepInEx 6 (IL2CPP) e a DLL do cliente.

O código-fonte do cliente está neste repositório. Compile-o localmente com as
assemblies da sua instalação do jogo:
1. Certifique-se de que a pasta `BepInEx` está localizada na pasta raiz do seu jogo **Kingdom Two Crowns** (onde fica o executável `KingdomTwoCrowns.exe`).
2. Compile o cliente informando `-p:KtcGameRoot="C:\\Games\\Kingdom Two Crowns"` ou copie a DLL resultante para `BepInEx/plugins/`.

*(Nota: O projeto já está pré-configurado de fábrica para que toda compilação coloque a DLL atualizada na pasta BepInEx automaticamente).*

---

## 6. Conectando e Jogando

1. Abra o jogo `KingdomTwoCrowns.exe`.
2. A HUD nativa exibe notificações de itens e estado. A janela auxiliar de conexão
   aparece sobreposta à tela do jogo quando você pressiona F11.
3. Insira as credenciais de acesso nos respectivos campos da aba de conexão:
   * **Host / Address**: O IP/porta do servidor (ex: `archipelago.gg:12345` ou `localhost:38281`).
   * **Slot Name**: O nome do seu jogador definido no YAML (exatamente igual, respeitando maiúsculas/minúsculas).
   * **Password**: Deixe em branco se o servidor não tiver senha, ou digite a senha correspondente.
4. Clique em **Connect**.
5. O chat no jogo informará se a conexão foi estabelecida com sucesso. Caso conecte no meio de um jogo, o mod sincronizará todos os itens e desbloqueios recebidos anteriormente de forma instantânea!

---

## 7. Recursos e Comandos Úteis do Cliente

O mod adiciona recursos importantes para a experiência de jogo:

### 💬 Chat HUD Local
* **Como abrir**: Pressione a tecla **Enter** a qualquer momento durante a jogabilidade.
* **Ocultação Automática (Fade-out)**: O chat desaparecerá suavemente após 10 segundos sem novas mensagens ou digitação do usuário para manter a tela limpa. Ele reaparece imediatamente quando chega uma nova mensagem ou se você pressionar **Enter**.
* **Copiar e Colar**: Você pode copiar textos e comandos no sistema e colar diretamente na barra de digitação com **Ctrl+V**.
* **Foco Automático**: Ao abrir o chat, as teclas de locomoção do rei são pausadas temporariamente para que você digite sem movimentar o personagem acidentalmente.
* **Comandos úteis do Archipelago**:
  * `!help`: Mostra os comandos do servidor.
  * `!status`: Verifica o progresso da seed.
  * `!hint <Item>`: Solicita dicas sobre a localização de um item específico.

### ⚙️ Menu de Configurações e Cheats (F11)
* **Como abrir**: Pressione **F11** no seu teclado.
* **Aba de Cheats Travada**: Por segurança e para evitar uso não intencional, a aba de Cheats é bloqueada por senha.
  * **Senha padrão**: `ktcarchipelago`
  * **Colar senha**: Você pode marcar o botão **Show Password** para enxergar o texto e usar **Ctrl+V** para colar a senha rapidamente e clicar em **Unlock**.
  * Lá dentro, você pode spawnar moedas, gemas ou liberar itens caso ocorra algum problema de softlock ou queira depurar.

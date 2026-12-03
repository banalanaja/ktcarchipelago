# Guia de Configuração YAML - Kingdom Two Crowns Archipelago

Este documento descreve como configurar o seu arquivo YAML de jogador para gerar seeds de **Kingdom Two Crowns** no Archipelago.

---

## 1. Estrutura do Arquivo YAML

O arquivo YAML define as configurações específicas do seu jogo no multiworld. Você pode salvar este arquivo com a extensão `.yaml` na pasta de players do Archipelago (ex: `KingdomTwoCrowns.yaml`).

Abaixo está um exemplo padrão de arquivo de configuração completo e otimizado:

```yaml
description: Configuração padrão para Kingdom Two Crowns Archipelago
name: SeuNomeDeJogador
game: Kingdom Two Crowns

Kingdom Two Crowns:
  # Quantidade total de portais (cais e penhasco) que devem ser destruídos para vencer o jogo.
  # Valores: de 1 a 10
  required_portals: 10

  # Determina se as montarias (cavalos, urso, grifo, lagarto, etc.) são adicionadas ao pool de itens.
  # Se ativado, você precisará encontrar os itens de liberação para poder cavalgar outros animais no jogo.
  # Opções: true, false
  randomize_mounts: true

  # Determina se os eremitas (estábulo, padaria, balista, berserker, cervejaria, corneta) são adicionados ao pool.
  # Opções: true, false
  randomize_hermits: true

  # Mistura as tecnologias de melhoria de base (Stone Technology e Iron Technology) no pool de itens.
  # Se ativado, você não poderá melhorar o Castelo para Pedra ou Ferro até obter o item correspondente.
  # Opções: true, false
  shuffle_techs: true

  # Percentual de itens de preenchimento (filler, como moedas adicionais) que serão substituídos por armadilhas.
  # Armadilhas incluem: Inverno imediato (Winter Trap), Ataques de Greed (Greed Trap) e Javali enfurecido (Boar Trap).
  # Valores: de 0 a 100
  trap_percentage: 10

  # Habilita o elo de morte. Quando você perde sua coroa, todos os jogadores interligados morrem.
  # Se outro jogador da seed morrer, você também perde sua coroa instantaneamente no jogo.
  # Opções: true, false
  death_link: false

  # Configurações de acessibilidade lógica comuns do Archipelago
  accessibility: items  # items, locations, ou minimal
  progression_balancing: true
```

---

## 2. Explicação das Opções Customizáveis

### `required_portals`
* **Descrição**: Define a condição de vitória do jogo. Por padrão (10), você precisa limpar os portais de cais e de penhasco de todas as 5 ilhas.
* **Dica**: Se quiser uma partida mais rápida ou casual, você pode reduzir esse valor para `5` (equivalente a limpar apenas os portais de cais ou focar em algumas ilhas).

### `randomize_mounts`
* **Descrição**: Se ativado, o cavalo inicial (`Starter Horse`) é liberado por padrão para evitar crashes, mas todas as outras montarias encontradas nas ilhas precisarão ter seus respectivos itens correspondentes liberados por outros jogadores da seed.
* **Dica**: Recomendado deixar ativado (`true`) para aumentar a variedade de itens no multiworld.

### `randomize_hermits`
* **Descrição**: Se ativado, os eremitas nas cabanas das ilhas não concedem upgrades imediatamente; em vez disso, você precisará receber o item correspondente daquele eremita pelo Archipelago para poder colocá-lo na garupa.
* **Dica**: Deixe como `true` para incentivar o trabalho em equipe.

### `shuffle_techs`
* **Descrição**: Se ativado, adiciona os upgrades de tecnologia (`Stone Technology` e `Iron Technology`) como itens de progresso importantes. Sem eles, sua base fica limitada a madeira, impedindo muralhas fortes e contratação de cavaleiros.
* **Dica**: Essencial deixar como `true` se você quer o desafio completo do randomizer.

### `trap_percentage`
* **Descrição**: Modula a dificuldade da seed adicionando armadilhas.
* **Dica**: Recomenda-se entre `5` a `15` para diversão moderada. Se você odeia armadilhas ou inverno surpresa, mude para `0`.

### `death_link`
* **Descrição**: Integra as derrotas de todos os jogadores na mesma seed.
* **Dica**: Ative apenas se todos os participantes concordarem, pois Kingdom Two Crowns pode ter mortes repentinas por descuido à noite.

# Kingdom Two Crowns Archipelago

Integração de **Kingdom Two Crowns** com [Archipelago](https://archipelago.gg/).
O projeto reúne o mundo `.apworld` e o cliente BepInEx que conecta o jogo ao
servidor, entrega itens, envia verificações de localizações e sincroniza
DeathLink.

## Estado do projeto

- O mundo Archipelago e o cliente são mantidos neste repositório.
- A verificação local cobre regras básicas e 100 sementes simuladas.
- A validação final dentro do jogo ainda depende da versão instalada do KTC,
  dos assemblies IL2CPP e de um servidor Archipelago acessível.

## Estrutura

```text
apworld/KingdomTwoCrowns/     Mundo Archipelago em Python
KTCArchipelagoClient/         Plugin BepInEx em C#/.NET Standard 2.1
tests/                         Testes de regras e solvabilidade
yaml/                          Exemplo de configuração do jogador
docs/                          Notas de arquitetura e auditorias
```

## Interface e HUD

O cliente usa a HUD nativa do jogo para mensagens e estados sempre que há um
gancho disponível. A janela de conexão e o chat são camadas auxiliares de
diagnóstico. O projeto não substitui a tipografia, os ícones ou os painéis
visuais do KTC por assets gerados.

## Desenvolvimento

Os testes que não exigem o jogo podem ser executados com Python 3.12 ou mais
recente:

```powershell
python tests/test_apworld.py
python tests/verify_seeds.py
```

O cliente C# exige o SDK .NET 10, BepInEx IL2CPP e os assemblies do jogo. Como
o repositório não contém a instalação do jogo, informe a raiz local do KTC em
`KtcGameRoot`. A compilação copia a DLL e as dependências para
`BepInEx/plugins` dessa instalação.

```powershell
dotnet build KTCArchipelagoClient/KTCArchipelagoClient.csproj `
  -p:KtcGameRoot="C:\Games\Kingdom Two Crowns"
```

Com as assemblies IL2CPP atuais, a compilação validada gera 0 erros e pode
apresentar avisos de conflito de versões vindos das DLLs do BepInEx.

Consulte [TUTORIAL.md](TUTORIAL.md) para instalar o `.apworld`, gerar uma seed
e configurar o cliente.

## Contribuição

Antes de abrir uma alteração, rode os dois testes Python e descreva a versão do
jogo, do BepInEx e do Archipelago usada na validação. Não envie arquivos do
jogo, DLLs de terceiros ou diretórios gerados.

## Licença

O código deste repositório é distribuído sob a licença MIT. O jogo, o BepInEx,
o Archipelago e seus assets permanecem sob as licenças dos respectivos autores.

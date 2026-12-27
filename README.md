# LGP — Le Grand Polemarkos

4X em tempo real lento e pausável (Godot 4.7.2 / C#).

## Jogar

```bash
dotnet build game/Lgp.Game.csproj
```

Depois abra a pasta `game/` no Godot 4.7.2 .NET e aperte F5. A partida começa pausada, com a ajuda aberta.

- **Objetivo:** controlar 60% das províncias (22 de 36) por 30 dias seguidos.
- **Mouse:** o botão esquerdo seleciona província ou exército, o direito manda o exército marchar, a roda dá
  zoom, o do meio arrasta.
- **Teclas:** espaço pausa, 1 a 3 mudam a velocidade, WASD ou setas movem o mapa, F5 salva, F1 ajuda, Esc menu.

Para mexer no balanceamento, edite `src/Lgp.Core/Data/rules.json`, `factions.json` ou `scenario.json`.

## Testar

```bash
dotnet test
```

A suíte roda sem o Godot instalado, de propósito: o núcleo de simulação não referencia a
engine. Ver [CLAUDE.md](CLAUDE.md) para convenções, princípios e a invariante de
arquitetura, e `docs/` para os relatórios de reconhecimento e as verificações técnicas.

## Ambiente local

- **Godot 4.7.2, versão .NET** (não a padrão, que não roda C#). Precisa ser **exatamente** a
  4.7.2: o `game/Lgp.Game.csproj` usa o `Godot.NET.Sdk/4.7.2` e a CI testa contra a 4.7.2.
  Upgrade de engine é tarefa explícita, num commit próprio.
- **.NET SDK 8 ou mais novo.** O projeto compila para `net8.0`; um SDK mais novo (9, 10) compila
  esse alvo normalmente. A CI usa o 8.

Arte e áudio: ver [docs/arte/lista-de-assets.md](docs/arte/lista-de-assets.md).

# Pesquisa P4: API do Godot usada na primeira partida

**Data:** 2026-12-27 · **Versão:** Godot 4.7.2 .NET. Conferido rodando o jogo nessa versão, não só na doc.

- `Control.SetAnchorsPreset` muda as âncoras e mantém o tamanho atual. Para o painel ocupar a tela, use
  `SetAnchorsAndOffsetsPreset`.
- `GetGlobalMousePosition` devolve a posição atual do mouse, não a do evento. Para clique no mapa, converta
  o próprio evento com `MakeInputLocal`.
- Evento de input criado por código sai com `device` 16 no `project.godot`. Para aceitar qualquer
  dispositivo, grave `-1`.
- Encerrar com um som tocando faz o motor imprimir `ERROR: resources still in use at exit`. O smoke libera
  a cena e espera antes de sair.

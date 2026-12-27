# Pesquisa P2: import do Azgaar, conferido contra um export real

**Data:** 2026-12-27 · **Versão:** Fantasy Map Generator 1.164.0 (commit `2d77578`), rodado localmente.

A verificação anterior (`P2-P3-verificacao-tecnica.md`) leu só o código e deixou pendente validar
contra um export de verdade. Resultado:

- **Usamos o JSON "Pack Cells", não o GeoJSON.** Ele traz os vértices com id. A fronteira entre duas
  províncias é a mesma lista de vértices dos dois lados, sem buraco nem sobreposição. A posição vem em
  pixels do mapa, não em longitude e latitude, e `h` é a altura bruta de 0 a 100 (abaixo de 20 é água).
- **Vizinhança pronta** em `cells[].c`.
- **Biomas** de 0 a 12 com ids fixos; os que aparecem em terra estão em `TerrainClassifier`.
- **Províncias:** o gerador cria ao menos duas por Estado, e nem a menor proporção chega a 36.
  `ProvinceGrouping` agrupa as menores até o número pedido.
- **Célula de terra sem província** (`province: 0`) existe em muitos mapas. O importador recusa esses; a
  seed abaixo não tem nenhuma.

**Como refazer o export:** semente `1789`, template `highIsland`, tela 1600 × 1000, densidade de pontos 2,
12 Estados e proporção de províncias 2. Depois, Export, JSON, Pack Cells. O arquivo usado está em
`tools/Lgp.MapImport/source/azgaar-1789.json`.

O FMG é MIT; os nomes das províncias vieram dele e são provisórios.

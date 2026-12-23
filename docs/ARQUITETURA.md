# Arquitetura

| Pasta | Conteúdo | Depende do Godot |
|---|---|---|
| `sim/` | regras da nave: ar, calor, energia, rombos, emergências, voz | não |
| `game/` | cena 3D, jogador, câmeras, interface, som | sim |
| `tests/` | testes da simulação e da regra de não comentar código | não |
| `scenes/main.tscn` | cena inicial, que só carrega `game/Main.cs` | sim |

## Como um quadro acontece

`Main` chama `Ship.Step` a cada passo de física. A nave avança a simulação e devolve uma lista de eventos, como `HullBreached`. `Main` transforma os eventos em visual, som, tranco e fala.

`Ship` é a única dona do estado. O restante lê esse estado e pede mudanças por métodos como `Weld`, `Repair` e `LaunchMeteor`. No coop, só o anfitrião roda `Ship.Step`, e os outros jogadores recebem o estado pronto. Veja [Rede](REDE.md).

## Planta da nave

`sim/Layout.cs` define salas, portas e máquinas em metros. O 3D e a simulação leem o mesmo arquivo, então mudar uma sala ali muda os dois. O eixo Z negativo é a frente da nave.

## Arquivos do jogo

- `ShipView`: gera paredes, luzes e etiquetas a partir da planta.
- `Targets`: portas, máquinas, rombos e volumes.
- `Player`: andar, flutuar, escada, botas, agarrar, carregar e soldar.
- `Link`, `Avatar`, `Menu`: partida em rede, colegas e tela inicial.
- `Figure`: corpo do tripulante.
- `SchematicCamera`: vista isométrica.
- `Soundscape`: som contínuo da nave, gerado por código; não há arquivos de áudio.
- `AudioSpace`, `DreadNode`, `DreadSounds`, `Synth`: canais de áudio e sustos. Veja [Terror](TERROR.md).
- `Probe`: verificação automática dentro do Godot.

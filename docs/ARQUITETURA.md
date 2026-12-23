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

- `ShipView`: gera paredes, luzes e etiquetas a partir da planta. `Dimmer` multiplica a luz de uma sala.
- `Dressing`: molduras, chanfros, dutos, painéis, janelas, móveis e vapor de cada sala. Pula o que ficaria na frente de `ShipLayout.Windows`. A semente é a sala, então todos veem o mesmo.
- `Lamp`: painel de luz pendurado, que balança com gravidade, vento e tranco, e sinalizador de alarme.
- `Trinkets`: canecas, chaves, papéis e destroços soltos.
- `Shapes`: peças básicas, materiais e camadas de colisão.
- `Targets`: portas, máquinas, rombos e volumes.
- `Player`: andar, flutuar, escada, botas, agarrar, carregar e soldar.
- `Link`, `Avatar`, `Menu`: partida em rede, colegas e tela inicial.
- `Updates`, `Installer`: atualização automática, descrita em [Atualizar](ATUALIZAR.md).
- `Figure`: corpo do tripulante e suas poses, calculadas a partir da velocidade.
- `Hands`: braços vistos em primeira pessoa.
- `Markers`: losangos na tela. Laranja é volume fora do lugar, verde é volume no lugar e azul é o próximo destino.
- `MiniMap`: mapa isométrico no canto superior direito.
- `Radar`: painel de quem pilota.
- `SpaceView`: tudo o que há fora da nave. `HullView`: casco visto de fora. Veja [Navegação](NAVEGACAO.md).
- `Lens`: vinheta, granulação, gelo e falta de ar sobre a imagem.
- `SchematicCamera`: vista isométrica.
- `Soundscape`: som que reage ao jogo, gerado por código; não há arquivos de áudio.
- `Ambience`, `AmbientSynth`: som ambiente contínuo por sala.
- `AudioSpace`, `DreadNode`, `DreadSounds`, `Synth`: canais de áudio e sustos. Veja [Terror](TERROR.md).
- `Nest`, `CreatureNode`, `CreatureBody`, `CreatureSounds`, `Feeler`: criatura. Veja [Criatura](CRIATURA.md).
- `SandboxPanel`: painel do modo de testes. Veja [Modo de testes](SANDBOX.md).
- `Probe`, `ProbeCreature`, `ProbeSandbox`, `ProbeFlight`: verificação automática dentro do Godot.

## Camadas de colisão

| Camada | Uso |
|---|---|
| `WorldLayer` | casco, portas e máquinas |
| `LooseLayer` | volumes e criatura |
| `PlayerLayer` | tripulantes |
| `TargetLayer` | o que a mira encontra |
| `DebrisLayer` | objetos soltos |
| `FurnitureLayer` | móveis; param corpos, mas a mira passa por eles para que um rombo atrás de um armário continue consertável |

`Shapes.Hard` soma casco e móveis. Use em quem anda ou cai.

## Camadas de imagem

| Camada | Uso |
|---|---|
| 1 | interior da nave |
| 2 | espaço, com luz própria |
| 4 | casco externo |

A planta isométrica só mostra a camada 1.

## Aparência

Não há arquivos de textura. `shaders/steel.gdshader` pinta chapas, rebites, ferrugem e listras a partir da posição no mundo. `screen.gdshader` desenha as telas e `lens.gdshader` trata a imagem final. `Shapes.Merge` junta as peças paradas de cada sala por material, para reduzir chamadas de desenho.

Os objetos de `Trinkets` são só enfeite: cada computador simula os seus, e eles podem estar em lugares diferentes para cada jogador.

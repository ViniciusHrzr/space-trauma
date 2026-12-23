# Arquitetura

A base é o [diagrama de arquitetura do Godot](https://docs.godotengine.org/pt-br/4.x/engine_details/architecture/godot_architecture_diagram.html), por decisão do Vinicius.

## O que o diagrama diz

Ele descreve o motor por dentro, em visão geral e sem esgotar o assunto.

| Parte | Papel no motor |
|---|---|
| Scene | camada mais alta: `SceneTree`, `Node`, interface, nós 2D e 3D, malhas e materiais |
| Servers | subsistemas como física, renderização e áudio, iniciados com o motor |
| Drivers & Platform Interface | Vulkan, Direct3D, áudio e sistema operacional |
| Core | tipos e utilidades: `Object`, `Resource`, `Variant`, arquivos, entrada |
| Main | início, fim e laço principal |

As setas de uso descem: Scene usa Servers, que usa Drivers. Scene e Servers também usam Core. Main inicia o laço que move a `SceneTree`.

## Como o jogo segue o diagrama

Esta parte é interpretação nossa. O diagrama não diz como organizar um jogo; aplicamos a mesma separação e o mesmo sentido das setas.

| Parte | No jogo | Regra |
|---|---|---|
| Scene | nós de `game/`, como `ShipView`, `Player` e `Hud` | mostra o estado e recolhe comandos; não decide regra da nave |
| Servers | `Ship` e as regras de `sim/`: ar, crises, viagem, criatura, volumes, alcance do trabalho | dona do estado; não conhece cena, tela nem Godot |
| Drivers | o próprio Godot e, na borda do jogo, `Link` (rede), `AudioSpace` (canais de áudio), `Updates`, `Installer` e `Installation` (internet, arquivos e processos) | só essas classes falam com rede, canais de áudio, internet e arquivos do computador |
| Core | tipos comuns de `sim/`: `Layout`, `Tuning`, `State`, `Events`, `Snapshot` | não dependem das outras partes |
| Main | `game/Main.cs` | monta tudo, chama `Ship.Step` e entrega os eventos |

Regras para código novo:

1. `game/` usa `sim/`; `sim/` nunca usa `game/` nem Godot. O projeto `sim/SpaceTrauma.Sim.csproj` não referencia o Godot, então a compilação reprova o contrário.
2. A cena muda a nave só por métodos de `Ship`. A nave responde com eventos.
3. Regra de jogo nova entra em `sim/` com teste, e só depois ganha visual.
4. Prefira os nós do Godot. Use um servidor do motor direto só quando o nó não resolver.

O código foi conferido contra essas regras na [fase 7.1](../.planning/phases/07.1-arquitetura/07.1-01-SUMMARY.md). Portas, gravidade, perda e dono de um volume não têm escrita pública: a compilação reprova quem tentar mudar pela cena.

Ficam três exceções, de propósito:

- **Corpos.** Quem calcula queda e colisão é a física do Godot. A cena informa a `Ship` o lugar de tripulantes, volumes e criatura, e a `Ship` decide o que acontece com eles.
- **Criatura.** `CreatureNode` escreve posição, velocidade e apoio em `Creature`, pelo mesmo motivo.
- **Arma de mão.** O acerto depende dos corpos da cena, então `Range` calcula, e `Link` confere distância e cadência do pedido do convidado.

## Pastas

| Pasta | Conteúdo | Depende do Godot |
|---|---|---|
| `sim/` | regras da nave: ar, calor, energia, rombos, emergências, voz | não |
| `game/` | cena 3D, jogador, câmeras, interface, som | sim |
| `tests/` | testes da simulação e da regra de não comentar código | não |
| `scenes/main.tscn` | cena inicial, que só carrega `game/Main.cs` | sim |

## Como um quadro acontece

`Main` chama `Ship.Step` a cada passo de física. A nave avança a simulação e devolve uma lista de eventos, como `HullBreached`. `Main` transforma os eventos em visual, som, tranco e fala.

`Ship` é a única dona do estado. O restante lê esse estado e pede mudanças por métodos como `Work`, `Carry`, `ToggleDoor` e `LaunchMeteor`. No coop, só o anfitrião roda `Ship.Step`, e os outros jogadores recebem o estado pronto. Veja [Rede](REDE.md).

## Planta da nave

Há duas naves, em metros, com o eixo Z negativo na frente:

| Nave | Arquivo | Onde aparece |
|---|---|---|
| Cargueiro, dois andares e seis salas | `sim/Freighter.cs` | missão |
| Arraia, um andar e sete salas | `sim/Manta.cs` | modo de testes |

`sim/Layout.cs` define o que toda planta tem: salas, portas, máquinas, janelas, doca, torre, posto do canhão, olho do piloto e volume de colisão. O 3D e a simulação leem a mesma planta, então mudar uma sala ali muda os dois. As regras não sabem qual nave está em uso: perguntam a `Ship.Layout`.

`Ship.Refit` troca a planta, e `Main.Fit` refaz o que depende dela na cena. O estado enviado aos convidados começa pelo número da planta, então eles trocam sozinhos.

Para criar outra nave: um arquivo de planta em `sim/`, com número novo, incluído em `ShipLayout.All`; móveis em `Dressing`; casco em `HullView`. `tests/LayoutTests.cs` confere cada planta de `All`. As salas são caixas alinhadas aos eixos e cada parede aceita uma abertura só, porta ou janela.

Para levar a Arraia à missão, `new Ship(semente, ShipLayout.Manta)` em `Main` é a troca. As outras verificações dentro do Godot usam posições do cargueiro e precisariam mudar junto.

## Arquivos do jogo

- `ShipView`: gera paredes, luzes e etiquetas a partir da planta. `Dimmer` multiplica a luz de uma sala.
- `DressingManta`, `HullManta`: móveis e casco da Arraia.
- `Dressing`: molduras, chanfros, dutos, painéis, janelas, móveis e vapor de cada sala. Pula o que ficaria na frente de `ShipLayout.Windows`. A semente é a sala, então todos veem o mesmo.
- `Lamp`: painel de luz pendurado, que balança com gravidade, vento e tranco, e sinalizador de alarme.
- `Trinkets`: canecas, chaves, papéis e destroços soltos.
- `Shapes`: peças básicas, materiais e camadas de colisão.
- `Targets`: portas, máquinas, rombos e volumes. `Crate` é o corpo do volume; o estado é `Cargo`, em `Ship`.
- `Player`: andar, flutuar, escada, botas, agarrar, carregar e soldar.
- `Link`, `Avatar`, `Menu`: partida em rede, colegas e tela inicial.
- `Updates`, `Installer`: atualização automática, descrita em [Atualizar](ATUALIZAR.md).
- `Figure`: corpo do tripulante e suas poses, calculadas a partir da velocidade.
- `Hands`: braços vistos em primeira pessoa.
- `Markers`: losangos na tela. Laranja é volume fora do lugar, verde é volume no lugar e azul é o próximo destino.
- `Overlay`: setas, losangos, textos e molduras desenhados sobre a tela.
- `MiniMap`: mapa isométrico no canto superior direito.
- `Radar`: painel de quem pilota.
- `SpaceView`: tudo o que há fora da nave. `HullView`: casco visto de fora. Veja [Navegação](NAVEGACAO.md).
- `CombatView`, `TurretView`, `GunSight`, `Range`: inimigas, torre, mira e tiros. As regras ficam em `sim/Combat.cs`. Veja [Combate](COMBATE.md).
- `Lens`: vinheta, granulação, gelo e falta de ar sobre a imagem.
- `SchematicCamera`: vista isométrica.
- `Soundscape`: som que reage ao jogo, gerado por código; não há arquivos de áudio.
- `Ambience`, `AmbientSynth`: som ambiente contínuo por sala.
- `AudioSpace`, `DreadNode`, `DreadSounds`, `Synth`: canais de áudio e sustos. Veja [Terror](TERROR.md).
- `Nest`, `CreatureNode`, `CreatureBody`, `CreatureSounds`, `Feeler`: criatura. Veja [Criatura](CRIATURA.md).
- `SandboxPanel`: painel do modo de testes. Veja [Modo de testes](SANDBOX.md).
- `Probe`, `ProbeCreature`, `ProbeSandbox`, `ProbeFlight`, `ProbeManta`: verificação automática dentro do Godot.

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

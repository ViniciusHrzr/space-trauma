# Modo de testes

Na tela inicial, ligue **Modo de testes (sandbox)** e escolha **Jogar sem companhia** ou **Hospedar**. A nave abre sem emergências sorteadas, sem sustos sorteados e sem fim de entrega.

## Nave

O modo abre na **Arraia**, feita a partir das imagens de referência do Vinicius. A missão continua no cargueiro. A linha **Nave** do painel troca entre as duas e recomeça a partida.

| Sala | O que tem |
|---|---|
| Cockpit | leme, sensores, cadeira central e consoles |
| Corredor | liga cockpit, med bay, estoque e motores |
| Med bay | duas camas, mesa em L, monitor e armários |
| Estoque | prateleira, caixas e a escotilha para a doca, à direita |
| O2 | suporte de vida, tanques e cilindros |
| Motores | motor e posto do canhão |
| Reator | reator roxo e caixa vermelha de chaves |

Camas, extintores, chaves e caixas fixas são só cenário. O fogo continua sendo apagado como antes. As pontas das asas não colidem; veja [Navegação](NAVEGACAO.md).

## Painel

F1 abre e fecha. Clicar fora do painel devolve o mouse para a câmera, com o painel ainda visível. Esc solta o mouse de novo. WASD continua funcionando com o painel aberto.

A linha **Sala** escolhe onde os botões agem. "Onde estou" acompanha o jogador; na doca, vale a carga.

| Linha | O que faz |
|---|---|
| Nave | troca entre cargueiro e Arraia, e recomeça |
| Casco | chama um meteorito, que chega em 5 a 9 segundos; abre um rombo; fecha os rombos da sala |
| Fogo | acende ou apaga na sala |
| Gravidade | seis direções ou zero, na sala ou na nave inteira |
| Ar | pressão da sala: quase zero, 40% ou normal |
| Reserva de ar | estoque que o suporte de vida usa para repor o ar |
| Temperatura | leva a sala a -48 °C, 21 °C ou 72 °C, sem mudar a pressão |
| Portas | abre, fecha ou emperra as portas da sala; a da doca fica de fora |
| Reator, Motor, Oxigênio, Sensores, Leme | quebra ou conserta. "Superaquecer" leva o reator à explosão em cerca de 75 segundos. "Frio" e "Febre" são a pane de temperatura do suporte de vida |
| Gerador | gravidade da sala escolhida. "Dar pane" faz o chão mudar sozinho |
| Energia | derruba ou religa |
| Criatura | chama, mata ou faz sumir. Só existe uma viva por vez |
| Inimiga | chama uma nave inimiga ou destrói as que houver. Só durante a viagem: solte da doca antes |
| Sustos | toca um susto na hora. Sussurro e passos são só para o anfitrião. Com rombo ou fogo, não tocam |
| Tripulação | imortal, curar todos, apagar o próprio jogador |
| Volumes | leva todos para a doca ou para a carga, ou traz um para a frente do jogador. Volumes perdidos voltam |
| Viagem | solta da doca ou volta para ela a qualquer momento |
| Sorteio | religa as emergências ou os sustos sorteados. As emergências também acontecem na doca |
| Tudo | "Consertar tudo" desfaz as crises e cura todos. "Recomeçar" volta ao começo sem sair do modo |

A nave continua reagindo: com as portas abertas, o ar e o calor das salas vizinhas voltam aos poucos, e o suporte de vida repõe o que falta. Para segurar um valor, feche as portas da sala e quebre o oxigênio.

As teclas G, T, F8, F9 e F10 funcionam como no jogo normal.

## Em grupo

Só quem hospeda tem o painel. Os convidados veem todos os efeitos e recebem um aviso da nave ao entrar. O texto de objetivo deles ainda é o da entrega, porque o modo não vai no estado enviado.

## Código

- `sim/Sandbox.cs`: as ações do painel, como métodos de `Ship`. `StartSandbox` liga o modo, e `Restart` não o desliga.
- `game/SandboxPanel.cs`: o painel. Uma crise nova ganha botão com uma chamada de `Press` em `BuildHazards`, `BuildMachines` ou `BuildCrew`.
- `Player.Distracted`: impede que um clique no painel solde ou conserte o que está na mira.

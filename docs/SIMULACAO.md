# Simulação

Todos os números ficam em `sim/Tuning.cs`.

## Ar e pressão

Cada sala guarda oxigênio, gás inerte e temperatura. A pressão sai da lei dos gases ideais. O ar passa pelas portas abertas conforme a diferença de pressão e escapa pelos rombos em vazão sônica para o vácuo. Cada troca é limitada à metade do que igualaria as duas salas, o que evita oscilação.

## Vento

A direção do vento aponta para a abertura. A intensidade usa uma lei própria, `7,5 × vazão / (distância + 1)`, porque o vento fisicamente correto seria fraco demais a poucos metros. É uma escolha de jogo. A força sobre pessoas e volumes cai junto com a densidade do ar, então o vento morre quando a sala esvazia.

O vazamento usa 8% da área visível do rombo. Sem isso, a sala esvaziaria antes de alguém chegar.

## Temperatura

O ar troca calor com as paredes. As paredes perdem calor para o espaço, oito vezes mais rápido em sala com rombo. O suporte de vida aquece.

## Energia

Sem reator, param motor, suporte de vida, sensores, leme e gravidade. Um sistema falha com 25% de integridade ou menos.

## Meteorito

Sala, face, massa (0,5 a 6 kg) e velocidade (2 a 6 km/s) são sorteadas. A energia define o tamanho do rombo e o dano ao casco. Máquinas a menos de 6 m do impacto sofrem dano. O tranco é a quantidade de movimento dividida pela massa da nave e multiplicada por 6, para ser sentido.

## Crises

| Crise | O que acontece | Como resolver |
|---|---|---|
| Fogo | aquece a sala, gasta oxigênio, danifica máquinas próximas e se espalha dentro da sala | apagar, ou deixar a sala sem ar |
| Reator | com integridade entre 25% e 70%, o calor sobe. Em cerca de 75 segundos, o reator para, abre um rombo e pega fogo | consertar acima de 70% |
| Energia | o disjuntor cai e tudo para | religar no reator |
| Gravidade | a direção muda a cada 9 segundos enquanto o gerador está abaixo de 60% | consertar o gerador |
| Antepara | a porta abre e fecha sozinha por 24 segundos | esperar |
| Temperatura | o suporte de vida esfria ou aquece demais | consertar acima de 95% |

O fogo não passa de uma sala para outra. As regras estão em `sim/Crises.cs`. Um meteorito que danifica o reator ou um gerador provoca as mesmas crises.

## Sorteio

O meteorito tem o maior peso, seguido do fogo.

O intervalo entre emergências vai de 45 a 110 segundos. Há 20% de chance de emendar outra em 4 a 10 segundos. A mesma semente gera a mesma sequência.

## Viagem

Veja [Navegação](NAVEGACAO.md).

## Tripulação

Abaixo de 16 kPa de oxigênio, o fôlego cai. Sem fôlego, a saúde cai. Vácuo, frio e calor extremos também ferem. Os tempos foram escolhidos para dar chance de soldar, não para reproduzir fisiologia.

## Volumes

`Ship.Cargo` guarda lugar, dono e perda de cada volume. Um volume se perde quando fica na doca na partida, quando sai da nave ou quando chega solto perto de um rombo com menos de metade da solda. Quem está carregando segura o volume. Cada pessoa leva um. A entrega conta os que estão na doca. As regras estão em `sim/Cargo.cs`.

## Alcance

Soldar, consertar, apagar, queimar, reanimar, pilotar e pegar volumes exigem estar a menos de 3,6 m, ou 4,6 m para máquinas. As regras estão em `sim/Work.cs`.

## Voz da nave

`ShipVoice` converte eventos em falas. Com os sensores quebrados, a nave sente o dano e não diz onde foi.

## Teclas de teste da gravidade

G e T seguem a ordem zero, esquerda, direita, chão, teto, proa e popa. T parte da direção da sala do jogador e aplica a próxima em todas as salas. Sem energia ou com o gerador quebrado, a sala continua sem gravidade, e o painel mostra "sem gerador". A doca não tem gerador e sempre obedece. Ela volta ao chão quando a nave parte.

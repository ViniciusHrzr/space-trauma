# Navegação

A nave nunca se move na cena. O interior fica parado na origem, e `SpaceView` move e gira o espaço em volta. Por isso andar, soldar e carregar volumes funcionam como numa sala parada, e a gravidade interna não muda quando a nave gira.

## Quem comanda

| Situação | O que a nave faz |
|---|---|
| Ninguém no leme | segue os anéis, desvia de rochas, atraca sozinha |
| Alguém no leme | obedece ao piloto |
| Ninguém no leme e sensores quebrados | segue reto, com a última potência |
| Leme quebrado ou sem energia | mantém a última potência e o último giro |
| Motor quebrado | mantém a velocidade por inércia, mas ainda gira |

Soltar a nave da estação continua sendo uma ação no leme. Só uma pessoa pilota por vez.

## Medidas do vídeo de referência

Tiradas dos quadros entre 0 e 8 segundos, a 30 quadros por segundo. Os graus supõem campo de visão vertical de 75°, que o vídeo não informa.

| Medida | Vídeo | Jogo |
|---|---|---|
| Velocidade de cruzeiro | 25 m/s | 25 m/s |
| Constante de tempo da velocidade | 0,75 s | 0,75 s |
| Rolagem máxima | 109°/s | 109°/s |
| Constante de tempo da rolagem, ao iniciar e ao soltar | 0,23 s e 0,20 s | 0,21 s |
| Maior giro da proa visto | 39°/s | limite de 45°/s |
| Troca de anel | a cerca de 16 m do centro | 16 m |
| Distância até o anel seguinte | cerca de 190 m | 200 m |
| Atraso da câmera em primeira pessoa | nenhum | nenhum |

No vídeo, a nave rola cerca de 188° em dois segundos e termina de cabeça para baixo. As colunas da cabine não saem do lugar, então a câmera é presa à nave.

O vídeo não mostra as teclas, o limite real de giro da proa nem uma visão de fora. O controle por mouse, o limite de 45°/s e o leve atraso da câmera externa são escolhas nossas.

A velocidade segue a direção da proa, sem deriva lateral longa, enquanto o motor funciona.

## Rota

`sim/Course.cs` cria a rota a partir da semente: anéis a cada 200 m, cerca de 2 mil rochas, um planeta e quatro nuvens. O caminho pelos anéis é livre de rochas. A viagem automática dura cerca de 10 minutos. Os testes medem isso em seis sementes.

O casco colide como cápsulas de raio fixo em volta dos eixos de `ShipLayout.Spines`: uma no cargueiro, duas em cruz na Arraia. Na Arraia elas cobrem o corpo até 11 m de cada lado, e as pontas das asas passam por cima das rochas. Com asas que colidem, o piloto automático batia em parte das rotas, porque o caminho livre tem 15 m. Com as medidas atuais, nenhuma de 60 rotas teve batida.

Bater abre um rombo perto do ponto de contato e empurra a nave de volta.

## O que se sente dentro

A câmera só treme em impacto e dentro das nuvens, que são as zonas de turbulência. Com gravidade ligada, a manobra não arrasta ninguém. Sem gravidade, girar a nave joga volumes e objetos soltos, com 35% da força real e limite de 8 m/s². Pessoas flutuando sentem 40% disso.

Os números ficam em `sim/Tuning.cs`.

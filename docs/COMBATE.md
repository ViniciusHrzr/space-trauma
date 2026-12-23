# Combate

Três partes: a nave inimiga, o canhão externo e a arma de mão.

## O que veio do vídeo

Vieram dos quadros entre 1,8 e 3,6 segundos e entre 21 e 30 segundos. O vídeo não mostra teclas, vida da inimiga, dano nem o que acontece quando ela acerta.

| No vídeo | No jogo |
|---|---|
| corpo vermelho facetado, núcleo aceso, espinhos atrás | igual em ideia, com malha própria |
| losango vermelho na inimiga, círculo vermelho ao lado | losango marca a inimiga, círculo marca onde atirar |
| triângulos vermelhos em volta da mira | apontam inimigas fora da tela. É a nossa leitura dos quadros |
| câmera entre dois canos claros | câmera no centro da torre, entre os canos |
| tiros amarelos | tiros amarelos do canhão, vermelhos da inimiga |
| "mira independente do piloto" | a mira fica presa ao espaço: a nave gira e ela continua no mesmo ponto |

Velocidades, dano e cadência são escolhas nossas, em `sim/Tuning.cs`, com os prefixos `Cannon`, `Hostile` e `Rivet`.

## Nave inimiga

Entra no sorteio de emergências durante a viagem. F8 chama uma. Com quatro pessoas de pé ou mais, a emergência traz duas. O limite é de três ao mesmo tempo. Não aparece a menos de 900 m do destino.

Ela chega por trás, troca de posição a cada 4 a 7 segundos e atira em rajadas de dois, à frente da nave. Os tiros viajam de verdade, então manobrar ajuda, e rochas os bloqueiam. Cada acerto balança a nave e gasta o casco. A cada seis acertos abre um rombo. Depois de 100 segundos ela desiste, para uma pessoa sozinha não ficar presa.

As posições de ataque ficam acima da nave, onde o canhão alcança. Chegar ao destino encerra a luta.

## Canhão

O posto fica no alojamento, no pilar que sobe até a torre. Na Arraia, fica nos motores. E assume e larga. Só uma pessoa por vez, e o piloto pode continuar no leme.

- Mouse mira, clique esquerdo atira, clique direito aproxima.
- A torre gira para todos os lados e desce até 9 graus abaixo do horizonte, para não mirar através do casco.
- Sem energia, não atira. Sem sensores, perde os marcadores.
- Dez acertos destroem uma inimiga.

## Arma de mão

Pistola de rebites. A tecla 1 saca e guarda. Com ela na mão, o clique esquerdo atira em vez de soldar.

- Pente de oito, que recarrega sozinho.
- Nove acertos matam a criatura.
- Empurra volumes e objetos soltos.
- Sem gravidade, o coice empurra quem atira. Botas magnéticas seguram.
- Não fere a tripulação e não fura o casco.

## Rede

O anfitrião decide tudo. O artilheiro manda a direção da mira e se está atirando. Quem atira com a arma manda origem e direção; o anfitrião confere distância, cadência e se a pessoa está de pé, calcula o acerto e avisa todos. Inimigas e tiros vão no estado da nave. `Link.Protocol` subiu para 9 com o combate e para 10 com a troca de nave.

## Código

| Arquivo | Papel |
|---|---|
| `sim/Combat.cs` | inimiga, tiros, torre, acertos |
| `game/CombatView.cs` | desenha inimigas, tiros e explosão |
| `game/TurretView.cs` | torre no teto |
| `game/GunStation.cs` | posto no alojamento |
| `game/GunSight.cs` | mira e marcadores, também no leme |
| `game/RivetGun.cs`, `game/Range.cs` | modelo da pistola; acertos, rastros e faíscas |

`ShipLayout.Turret` e `ShipLayout.GunSeat` dizem onde ficam a torre e o posto.

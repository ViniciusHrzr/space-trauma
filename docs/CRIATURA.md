# Criatura

Predador de quatro patas, com placas nas costas, bico e duas mandíbulas laterais. É inspirado no estilo do mudraptor, sem usar arquivos do Barotrauma: a malha e os sons são gerados por código.

## Como ela aparece

A crise "Criatura" entra no sorteio durante a viagem. F10 chama uma para teste. Só existe uma viva por vez.

1. Por 9 segundos ela anda do lado de fora. A nave avisa, e quem está perto ouve batidas e arranhões.
2. Ela entra pelo rombo aberto mais próximo. Se não houver rombo, rasga um. A nave não tem escotilha externa além da doca, por isso a entrada é sempre pelo casco.

## Comportamento

| Estado | O que faz |
|---|---|
| `Stalking` | segue a pessoa mais próxima pelas portas e escotilhas abertas |
| `Crouching` | abaixa, chia e abre a boca por 0,6 segundo. É o aviso do bote |
| `Leaping` | salta em arco na direção da pessoa. Se encostar, morde: 22% de saúde e um empurrão |
| `Recoiling` | recua antes de tentar de novo |
| `Pounding` | bate na porta fechada, que treme |
| `Gnawing` | sem ninguém ao alcance, rói a máquina mais próxima |
| `Stunned` | cai solta, sujeita a gravidade e vento |
| `Fleeing` | foge uma vez, ao cair abaixo de 40% de vida |
| `Dead` | corpo no chão por 60 segundos |

A porta fechada segura a criatura, mas prendê-la com uma máquina importante custa caro: no reator, ela pode causar o superaquecimento.

## Como vencer

- **Maçarico:** segurar o clique esquerdo mirando nela. Cinco segundos no total matam.
- **Volume:** um volume a mais de 3,2 m/s fere e atordoa.
- **Rombo:** atordoada perto de um rombo com ar na sala, ela é sugada para fora.
- **Fogo:** queima.
- **Porta:** isola.
- **Botas magnéticas:** ligadas, evitam o empurrão da mordida.
- **Doca:** se estiver nela quando a nave soltar, fica para trás.

## Gravidade

Com gravidade, ela anda no chão da sala, qualquer que seja a direção. Sem gravidade, as garras prendem na superfície mais próxima e ela salta entre paredes. O salto compensa a gravidade da sala.

## Código

| Arquivo | Papel |
|---|---|
| `sim/Creatures.cs` | estado, decisões, caminho, dano. Roda dentro de `Ship.Step` |
| `game/Nest.cs` | cria e remove os corpos, repassa trancos e mordidas |
| `game/CreatureNode.cs` | corpo físico. No anfitrião, move e informa a posição; nos convidados, copia |
| `game/CreatureBody.cs` | malha e animação |
| `game/CreatureSounds.cs` | sons gerados |
| `game/Feeler.cs` | raio usado para achar chão e paredes |

A simulação diz para onde ir (`Goal`) e o corpo decide como chegar, com colisão real. Isso repete a divisão usada para a tripulação.

As patas não têm animação gravada. Cada pé fica preso ao ponto onde pisou e dá um passo quando o corpo se afasta, com o joelho calculado por cinemática inversa. Por isso ela pisa certo em qualquer superfície. A cauda segue o corpo com atraso.

Se ela ficar presa em um móvel, salta para o centro da sala depois de 1,2 segundo. Depois de 6 segundos, é recolocada lá.

Os números ficam em `sim/Tuning.cs`, com o prefixo `Creature`.

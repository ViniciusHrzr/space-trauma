# Terror

O sorteio fica em `sim/Dread.cs` e roda só no anfitrião. `game/DreadNode.cs` toca o som, mexe na luz e envia o susto pela rede.

## Sustos

| Susto | Quem percebe | O que acontece |
|---|---|---|
| Sussurro | uma pessoa | frase sussurrada perto de uma das orelhas, difícil de entender |
| Passos | uma pessoa | alguém anda atrás do jogador e se aproxima. Olhar para trás faz parar. Se chegar perto, respira no ouvido |
| Batida | todos | de duas a quatro pancadas no casco da sala |
| Arrasto | todos | algo raspa o casco pelo lado de fora |
| Gemido | todos | o metal range |
| Silêncio | todos | raro: nunca antes de 4 minutos de jogo, nem com menos de 4 minutos entre um e outro. O som da nave some por 3 a 4,5 segundos e sobra o coração. Em 60% das vezes, uma batida ou um arrasto quebra o silêncio |
| Lâmpada falhando | todos | a luz de uma sala treme |
| Apagão | todos | as salas apagam uma a uma, da mais distante até a sala sorteada, e voltam juntas |

Os sustos pessoais não aparecem para os outros. É de propósito: cada um precisa dizer o que ouviu, e os colegas podem não acreditar.

## Quando acontecem

- O primeiro susto coletivo vem depois de 25 a 45 segundos de calma. Os seguintes, a cada 28 a 65 segundos.
- Cada pessoa tem o próprio relógio, de 45 a 100 segundos. Ele corre até 2,5 vezes mais rápido para quem está sozinho na sala, no escuro, ferido ou sem fôlego.
- Com rombo, fogo, meteorito a caminho, criatura viva ou reator quente, nada é sorteado. Rombo e fogo também cortam o susto em andamento, para não esconder o alarme.
- Sem energia, os sustos de luz saem do sorteio. Quem está na doca não recebe sustos. Sem gravidade ou com pouco ar, os passos viram sussurro.

Os tempos são uma primeira proposta. Precisam de gente jogando.

## Canais de áudio

`game/AudioSpace.cs` cria dois canais:

| Canal | O que vai nele | Vácuo | Silêncio repentino |
|---|---|---|---|
| `Ship` | nave, vento, máquinas, passos, casco | abafa e baixa conforme a pressão da sala | some |
| `Body` | sussurro, respiração, coração | não muda | não muda |

Todo som novo do ambiente deve usar `Bus = AudioSpace.ShipBus`. O sussurro fica em `Body`, então continua claro no vácuo, onde não deveria haver som.

O coração também bate quando o jogador perde fôlego ou saúde.

## Som ambiente

`game/Ambience.cs` toca sem parar, para o silêncio ser exceção:

- em toda a nave: casco, ventilação e zumbido elétrico;
- por sala: eletrônica na ponte, canos no alojamento e na carga, fole no suporte de vida, pulso no reator e batida no motor;
- a cada 2,5 a 8 segundos: estalo de cano, pingo, jato de vapor ou pancada metálica distante.

Sem energia, param zumbido, reator e eletrônica. A ventilação e o fole dependem do suporte de vida. O casco e os sons soltos continuam, e o casco fica mais alto.

Os sons contínuos são gerados por `game/AmbientSynth.cs` ao abrir o jogo e repetem a cada 8 segundos. Eles ocupam a faixa acima de 150 Hz, porque caixas de notebook quase não reproduzem os graves. `Soundscape` continua com o que reage ao jogo: vento, passos, porta, solda, fogo e alarme.

## Sons

Todos são gerados por `game/Synth.cs` e `game/AmbientSynth.cs` ao abrir o jogo. Não há arquivo de áudio nem material de terceiros. Os sussurros montam frases em português a partir de ruído filtrado, em `Synth.Phrases`, com uma escrita fonética própria.

## Luz

`ShipView.Dimmer` recebe uma função que devolve o multiplicador da luz de cada sala. Ele vale para as lâmpadas penduradas e as de parede. O giroflex não obedece, porque é alarme.

## Testar

Verificação dentro do Godot, com o roteiro em `game/DreadProbe.cs`:

```
godot --headless --path . --fixed-fps 60 -- --check-dread
```

Passeio de 5 segundos por sala, para ouvir o ambiente:

```
godot --path . -- --dread-demo --ambience
```

Demonstração com um susto atrás do outro:

```
godot --path . -- --dread-demo
```

Para ouvir os sons fora do jogo, defina `SOUNDS_DIR` com uma pasta existente ao rodar `dotnet test tests`. Os arquivos saem em PCM de 16 bits, mono, 44100 Hz.

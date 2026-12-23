# Testes

O GitHub roda tudo isto em cada pull request e em cada mudança na `main`, em `.github/workflows/testes.yml`. O resultado único é **Testes aprovados**. As capturas de tela ficam de fora.

`tests/roteiros.sh /caminho/do/godot` roda de uma vez as sete verificações abaixo que usam só um processo.

Simulação e regra de não comentar código:

```
dotnet test tests
```

Jogo dentro do Godot, sem janela. Troque `godot` pelo executável da versão .NET:

```
dotnet build SpaceTrauma.csproj
godot --headless --path . --import
godot --headless --path . --fixed-fps 60 -- --check
```

A verificação anda, muda a gravidade, sobe e desce a escada, abre portas, abre um rombo, solda e chama um meteorito. A saída termina com `PROBE failures=0`.

Sustos, som e luz, com a mesma saída `PROBE failures=0`:

```
godot --headless --path . --fixed-fps 60 -- --check-dread
```

Criatura, no mesmo formato:

```
godot --headless --path . --fixed-fps 60 -- --check-creature
godot --headless --path . --fixed-fps 60 -- --check-creature-entries
godot --headless --path . --fixed-fps 60 -- --check-manta-entries
```

A segunda solta a criatura em cada sala, quatro vezes, e confere se ela alcança o jogador.

Canhão, nave inimiga e arma de mão. Os tiros do teste usam a mesma mira e os mesmos botões do jogador:

```
godot --headless --path . --fixed-fps 60 -- --check-combat
```

Modo de testes, sozinho e com um convidado:

```
godot --headless --path . --fixed-fps 60 -- --check-sandbox
tests/sandbox-coop.sh /caminho/do/godot
```

Coop com seis processos na mesma máquina, em cerca de um minuto e meio. `COOP_SIZE` muda a quantidade, de 3 a 6. Com seis, um sétimo tenta entrar e precisa ser recusado. `COOP_GUEST_ROOT` aponta para outra cópia do projeto e faz os convidados rodarem aquela versão. Compile antes com `dotnet build SpaceTrauma.csproj`:

```
tests/coop.sh /caminho/do/godot
```

Para testar por um endereço de rede em vez do endereço local, defina `COOP_HOST` com o IP da máquina antes do comando.

O fim do teste de coop também passa o leme para um convidado e confere se todos veem o espaço no mesmo lugar. Depois o convidado assume o canhão, destrói uma inimiga e atira com a arma de mão, e os outros precisam ver tudo.

Manobra do vídeo de referência, com capturas nos mesmos instantes. `FLIGHT_PART=cenas` troca a manobra por vistas de fora, janelas, turbulência e chegada:

```
godot --path . --fixed-fps 60 -- --check-flight-shots
```

Capturas de tela, com a pasta de destino em `SHOTS_DIR`:

```
godot --path . --fixed-fps 60 -- --shots
godot --path . --fixed-fps 60 -- --check-creature-shots
godot --path . --fixed-fps 60 -- --check-sandbox-shots
godot --path . --fixed-fps 60 -- --check-manta-shots
COMBAT_PART=canhao godot --path . --fixed-fps 60 -- --check-combat-shots
COMBAT_PART=arma godot --path . --fixed-fps 60 -- --check-combat-shots
```

# Space Trauma

Jogo cooperativo de terror cósmico para 2 a 6 pessoas dentro de uma nave que fala com a tripulação. Godot 4.8 (versão .NET), C# e .NET 10.

**Estado:** fases 1 a 7 de 8 construídas, com coop de até 6 jogadores. Veja o [roteiro](.planning/ROADMAP.md).

## Baixar para Windows

Baixe o zip na página de [versões](https://github.com/ViniciusHrzr/space-trauma/releases/latest), extraia tudo e abra `SpaceTrauma.exe`. O passo a passo para jogar em grupo está no `LEIA-ME.txt`.

## Rodar pelo código

1. Instale o [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) e o [Godot 4.8 .NET](https://godotengine.org/download). A versão comum do Godot, sem .NET, não abre o projeto.
2. Abra `project.godot` no Godot, espere a importação e aperte F5.

## Controles

| Tecla | Ação |
|---|---|
| WASD, Shift | mover, correr |
| Espaço, C | pular; sem gravidade, subir e descer |
| Z, X | girar o corpo sem gravidade |
| E | porta, volume, direção da gravidade no gerador, religar a energia no reator |
| Clique esquerdo (segurar) | soldar rombo, consertar máquina, apagar fogo, queimar a criatura, reanimar colega |
| Clique direito (segurar) | pegar volume ou objeto solto; sem gravidade ou com vento, agarrar a parede e se arrastar com WASD |
| B | botas magnéticas |
| V | primeira ou terceira pessoa |
| Tab | planta isométrica da nave |
| F | lanterna |
| H | mostrar ou esconder a ajuda |
| No leme: mouse, W/S, A/D | apontar a nave, potência, rolar |
| No leme: Q, Espaço, E | parar e centrar, soltar ou atracar, devolver o comando à nave |
| No leme: V, clique direito | ver a nave de dentro ou de fora, olhar em volta |
| G | mudar a gravidade da sala onde você está, de qualquer ponto dela, para teste |
| T | mudar a gravidade da nave inteira, para teste |
| F9 | chamar um meteorito, para teste |
| F10 | chamar a criatura, para teste |
| F1 | abrir ou fechar o painel do modo de testes |
| R | recomeçar quando todos apagaram; só o anfitrião |

Na escada, olhe para cima ou para a frente e ande para subir. Olhe bem para baixo e ande para descer. A escotilha precisa estar aberta.

## Modo de testes

Ligue **Modo de testes** na tela inicial para abrir a nave sem emergências sorteadas e disparar o que quiser por um painel. Veja [Modo de testes](docs/SANDBOX.md).

## Jogar em grupo

Uma pessoa escolhe **Hospedar**. As outras digitam o endereço IP dela e escolhem **Entrar**. Cabem até 6 pessoas. As versões precisam ser compatíveis; o jogo avisa quando não são. A 0.2.0 não conversa com as 0.1.x.

- Na mesma rede: use o IP local do anfitrião.
- Pela internet: o anfitrião libera a porta UDP 24565 no roteador, ou o grupo usa uma rede privada virtual.

## Documentação

- [Arquitetura](docs/ARQUITETURA.md)
- [Simulação e números](docs/SIMULACAO.md)
- [Navegação](docs/NAVEGACAO.md)
- [Combate](docs/COMBATE.md)
- [Criatura](docs/CRIATURA.md)
- [Modo de testes](docs/SANDBOX.md)
- [Rede](docs/REDE.md)
- [Atualizar o jogo no Windows](docs/ATUALIZAR.md)
- [Publicar uma versão](docs/VERSOES.md)
- [Testes](docs/TESTES.md)
- [Trabalho em equipe](docs/COLABORACAO.md)

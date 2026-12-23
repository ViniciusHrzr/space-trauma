# Space Trauma

Jogo cooperativo de terror cósmico para 2 a 4 pessoas dentro de uma nave que fala com a tripulação. Godot 4.8 (versão .NET), C# e .NET 10.

**Estado:** fases 1 e 2 de 8 construídas, para um jogador. Veja o [roteiro](.planning/ROADMAP.md).

## Rodar

1. Instale o [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) e o [Godot 4.8 .NET](https://godotengine.org/download). A versão comum do Godot, sem .NET, não abre o projeto.
2. Abra `project.godot` no Godot, espere a importação e aperte F5.

## Controles

| Tecla | Ação |
|---|---|
| WASD, Shift | mover, correr |
| Espaço, C | pular; sem gravidade, subir e descer |
| Z, X | girar o corpo sem gravidade |
| E | porta, volume, direção da gravidade no gerador |
| Clique esquerdo (segurar) | soldar rombo, consertar máquina |
| Clique direito (segurar) | agarrar uma superfície |
| B | botas magnéticas |
| V | primeira ou terceira pessoa |
| Tab | planta isométrica da nave |
| F | lanterna |
| F9 | chamar um meteorito, para teste |
| R | recomeçar depois de apagar |

Na escada, olhe para cima ou para a frente e ande para subir. Olhe bem para baixo e ande para descer. A escotilha precisa estar aberta.

## Documentação

- [Arquitetura](docs/ARQUITETURA.md)
- [Simulação e números](docs/SIMULACAO.md)
- [Testes](docs/TESTES.md)
- [Trabalho em equipe](docs/COLABORACAO.md)

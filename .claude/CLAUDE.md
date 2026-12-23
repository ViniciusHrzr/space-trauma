# Space Trauma

- Nunca escreva comentários em arquivos de código. Explique em `docs/`.
- Fale com a equipe em português. Textos do jogo em português; nomes no código em inglês.
- Commits só com o nome da pessoa, sem atribuição ao Claude.
- Godot 4.8 .NET, C#, .NET 10.

## Arquitetura

A base é o [diagrama do Godot](https://docs.godotengine.org/pt-br/4.x/engine_details/architecture/godot_architecture_diagram.html): camadas separadas, com dependências só para baixo. Leia `docs/ARQUITETURA.md` antes de criar ou mover classes.

- Regras da nave ficam em `sim/`, sem dependência do Godot. `Ship` é a única dona do estado.
- `game/` mostra o estado e pede mudanças por métodos de `Ship`.

## Trabalho

- O projeto segue o GSD. Leia `.planning/STATE.md` e `.planning/ROADMAP.md` antes de começar.
- Planeje antes de editar `sim/`, rede, atualização ou `.github/`. Se o pedido estiver ambíguo, pergunte.
- Trabalhe em branch própria com pull request. Junte só com **Testes aprovados** verde.
- Diga que terminou só com prova: rode `docs/TESTES.md` e mostre o resultado.
- Revise regressões, casos extremos, segurança e arquitetura separado do estilo.
- Não contorne os bloqueios de `.claude/settings.json`.
- Faça o mínimo que resolve. Versões: `docs/VERSOES.md`.

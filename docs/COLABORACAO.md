# Trabalho em equipe

Proposta de uso do GitHub para cada pessoa e seus agentes verem o que os outros fazem. Ainda depende da aprovação do Vinicius.

1. Cada tarefa vira uma issue, atribuída a quem vai fazer.
2. Ao começar, a pessoa cria um branch `fase-N/assunto` e abre um pull request em rascunho. O rascunho mostra o trabalho enquanto ele acontece.
3. O agente envia commits pequenos e com frequência.
4. O pull request sai do rascunho quando os testes passam. A outra pessoa revisa.
5. `.planning/STATE.md` só muda no pull request que termina uma fase, para evitar conflito.

## Instalar o GSD

Precisa de Node 24 ou mais novo. Na pasta do projeto:

```
npx @opengsd/gsd-core@1.25.0 --claude --local --relative-includes --profile=standard
```

A pasta `.claude/` fica fora do Git porque a configuração gerada guarda caminhos do computador de cada um. Só `.claude/CLAUDE.md` é compartilhado.

Depois, no Claude Code, `/gsd-progress` mostra a situação e `/gsd-plan-phase 3` planeja a próxima fase.

## Regra do código

Nenhum arquivo de código tem comentário. A explicação vai em `docs/`. O teste `CodeHasNoComments` reprova quem esquecer.

# Trabalho em equipe

Uso do GitHub para cada pessoa e seus agentes verem o que os outros fazem.

1. Cada tarefa vira uma issue, atribuída a quem vai fazer.
2. Ao começar, a pessoa cria um branch `fase-N/assunto` e abre um pull request em rascunho. O rascunho mostra o trabalho enquanto ele acontece.
3. O agente envia commits pequenos e com frequência.
4. O pull request sai do rascunho e entra na `main` quando **Testes aprovados** fica verde. O Vinicius autorizou os agentes dele a juntar sem esperar o ok dele (2026-12-23).
5. `.planning/STATE.md` só muda no pull request que termina uma fase, para evitar conflito.

## Instalar o GSD

Precisa de Node 24 ou mais novo. Na pasta do projeto:

```
npx @opengsd/gsd-core@1.25.0 --claude --local --relative-includes --profile=standard
```

A pasta `.claude/` fica fora do Git porque a configuração gerada guarda caminhos do computador de cada um. Só `.claude/CLAUDE.md` e `.claude/settings.json` são compartilhados. O GSD grava a configuração dele em `settings.local.json`, então os dois convivem.

Depois, no Claude Code, `/gsd-progress` mostra a situação e `/gsd-plan-phase 3` planeja a próxima fase.

## Bloqueios do Claude Code

`.claude/settings.json` proíbe ler segredos (`.env`, chaves, credenciais do usuário) e ações difíceis de desfazer, como `git push --force`, apagar branch remota, `git clean`, apagar Release e apagar a pasta pessoal. `git push --force-with-lease` e `git reset --hard` continuam permitidos.

As regras comparam o texto do comando e não são uma barreira completa. Um script, um `curl` ou o mesmo comando escrito de outra forma passa. Para limite de verdade, ligue o [sandbox](https://code.claude.com/docs/en/sandboxing).

## Pedir revisão

1. Escreva o plano antes de mexer em `sim/`, na rede, na atualização ou nos fluxos do GitHub.
2. Revise primeiro regressões, casos extremos, segurança e as regras de [Arquitetura](ARQUITETURA.md). Estilo vem depois, em outra passada.

## Regra do código

Nenhum arquivo de código tem comentário. A explicação vai em `docs/`. O teste `CodeHasNoComments` reprova quem esquecer.

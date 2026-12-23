# Publicar uma versão

O GitHub gera o zip do Windows e cria a Release em `.github/workflows/versao.yml`.

1. Mude `config/version` em `project.godot` e junte na `main`.
2. Marque o commit da `main` com a mesma versão:

```
git tag v1.2.3
git push origin v1.2.3
```

Sem terminal: abra [Versão](https://github.com/ViniciusHrzr/space-trauma/actions/workflows/versao.yml), clique em **Run workflow** e mantenha a branch `main`. A marca é criada com o número de `project.godot`.

O fluxo confere a marca, roda os testes, gera o zip e só então publica. Ele para se a marca for diferente de `config/version`, se o commit estiver fora da `main`, se um teste falhar ou se a versão já existir.

A Release vai para todos: o jogo instalado baixa sozinho a versão mais nova.

## Formato

| Item | Valor |
|---|---|
| Marca | `v1.2.3` |
| Anexo | `SpaceTrauma-1.2.3-windows.zip` |
| Integridade | campo `digest` (SHA-256) que o GitHub calcula para o anexo |

A atualização automática depende desse formato. Mudar um exige mudar o outro.

## Segurança

- O fluxo não usa segredos cadastrados. Só a etapa que cria a Release pode escrever no repositório, e ela não executa código do projeto.
- As ações do GitHub ficam presas ao commit exato: `checkout` 7.0.1, `setup-dotnet` 6.1.0, `upload-artifact` 7.0.2 e `download-artifact` 8.0.2.
- `tools/instalar-godot.sh` confere o SHA-512 do Godot 4.8 e dos modelos de exportação. Ao trocar de versão, atualize as somas pelo `SHA512-SUMS.txt` oficial.
- Em pull requests que mexem no empacotamento, o zip é gerado para teste e não é publicado.

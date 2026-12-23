# Atualizar o jogo no Windows

O atalho da área de trabalho abre `Jogar.cmd`, em `Jogos Salvos\SpaceTrauma`. Esse arquivo instala o que estiver em `pacote` e abre o jogo.

Para gerar uma atualização:

```
tools/pacote.sh /caminho/do/godot /pasta/de/saida
```

Copie `atualizacao.zip` para `Jogos Salvos\SpaceTrauma\pacote`. O jogo se atualiza na próxima vez que o atalho for aberto. É preciso ter os modelos de exportação do Godot 4.8 .NET instalados.

## Publicar para outras pessoas

O caminho normal é marcar a versão e deixar o GitHub fazer o resto: veja [Publicar uma versão](VERSOES.md). Para gerar o mesmo zip no seu computador:

```
tools/publicar.sh /caminho/do/godot /pasta/de/saida
```

O zip gerado abre em qualquer Windows de 64 bits, sem instalar nada, e leva o `LEIA-ME.txt` de `tools/distribuir` e as licenças do Godot e do .NET. Ele é o anexo da Release no GitHub.

A versão fica só em `config/version`, no `project.godot`. O script, a tela inicial e a atualização automática leem dali. Aumente esse número antes de publicar e use a mesma versão na tag, como `v0.2.0`.

## Atualização automática

Ao abrir, `Updates` pergunta à API pública do GitHub qual é a última Release. Se ela for mais nova que a instalada:

1. baixa o anexo `-windows.zip` do repositório para a pasta de dados do jogo;
2. compara o arquivo com o SHA-256 que o GitHub informa no campo `digest`, e descarta se for diferente;
3. extrai em uma pasta à parte e espera a pessoa estar parada na tela inicial;
4. abre a versão nova com `--install`. `Installer` espera o jogo antigo fechar, guarda uma cópia dos arquivos, troca pelos novos e abre o jogo de novo. Se algo falhar no meio, devolve os antigos.

O jogo não se atualiza sozinho, e mostra só o botão de baixar, quando a Release não tem `digest`, quando a pasta do jogo não aceita escrita, quando outra janela do jogo já está atualizando ou quando essa versão já foi tentada e não instalou. Sem internet, a tela inicial abre normalmente, sem aviso. Quem está jogando não é interrompido.

A conferência garante que o arquivo é o mesmo publicado no GitHub. Quem tiver acesso para publicar Releases no repositório consegue enviar código a todos os jogadores, então dê esse acesso com cuidado. Os arquivos não têm assinatura digital.

As versões 0.1.x não têm essa função e precisam ser trocadas à mão uma última vez.

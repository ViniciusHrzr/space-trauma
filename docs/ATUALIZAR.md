# Atualizar o jogo no Windows

O atalho da área de trabalho abre `Jogar.cmd`, em `Jogos Salvos\SpaceTrauma`. Esse arquivo instala o que estiver em `pacote` e abre o jogo.

Para gerar uma atualização:

```
tools/pacote.sh /caminho/do/godot /pasta/de/saida
```

Copie `atualizacao.zip` para `Jogos Salvos\SpaceTrauma\pacote`. O jogo se atualiza na próxima vez que o atalho for aberto. É preciso ter os modelos de exportação do Godot 4.8 .NET instalados.

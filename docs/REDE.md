# Rede

O anfitrião roda a nave. Os convidados mostram o que ele manda e pedem mudanças.

| Dado | Direção | Frequência |
|---|---|---|
| Nave, volumes e criatura | anfitrião para todos | 20 vezes por segundo |
| Posição, olhar, postura, trabalho e volume carregado | cada jogador para o anfitrião, que repassa | 20 vezes por segundo |
| Potência e giro | quem está no leme para o anfitrião | 15 vezes por segundo |
| Porta, gravidade, soltar, atracar, encerrar, meteorito e criatura de teste | convidado para o anfitrião | quando acontece |
| Susto coletivo | anfitrião para todos | quando acontece |
| Sussurro e passos | anfitrião para uma pessoa | quando acontece |
| Fala da nave, tranco e reinício | anfitrião para todos | quando acontece |
| Empurrão da mordida | anfitrião para quem foi mordido | quando acontece |

Cada jogador move o próprio corpo, então o movimento não espera a rede. O anfitrião confia nessa posição: não há proteção contra trapaça. Solda, conserto, reanimação, leme, canhão e volumes só contam se a pessoa estiver perto do alvo; quem confere é `Ship`.

O espaço não é enviado: rochas, anéis, planeta e nuvens saem da semente da viagem, igual para todos. O anfitrião manda posição, direção e giro da nave, e cada computador move o espaço em volta. Só uma pessoa pilota por vez, e o anfitrião decide quem.

Quem entra no meio da partida recebe o estado completo. Se o anfitrião sai, a partida acaba. O estado começa pelo número da planta da nave, e o convidado troca de nave quando ele muda. `Link.Protocol` precisa subir quando o formato das mensagens mudar, para recusar versões diferentes. Está em 11 desde que os volumes passaram a viajar no estado da nave.

A porta é a UDP 24565. Não há servidor intermediário nem convite pela Steam.

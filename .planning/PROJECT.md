# Space Trauma

## What This Is

Jogo cooperativo de 2 a 4 pessoas, em primeira ou terceira pessoa, no estilo de Barotrauma dentro de uma nave espacial. Ficção científica industrial com terror cósmico. A tripulação leva carga de uma estação a outra enquanto a nave quebra e fala com ela.

## Core Value

A nave é a personagem principal: o que acontece com ela é físico, imprevisível e muda o que a tripulação precisa fazer.

## Requirements

### Validated

(Nenhum. Falta o Vinicius jogar.)

### Active

Ver REQUIREMENTS.md.

### Out of Scope

- Mais de uma nave: o MVP pede uma nave fixa.
- Mais de um tipo de criatura: o MVP pede um.

## Constraints

- **Tecnologia**: Godot 4.8, C#, .NET 10
- **Código**: nenhum comentário; explicações em `docs/`
- **Equipe**: várias pessoas, cada uma com seus agentes, pelo GitHub

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Simulação separada do Godot | testes rápidos e um só dono do estado para o anfitrião | — Pending |
| Meteorito primeiro | pedido do Vinicius; testa física, ar e reparo juntos | — Pending |
| Coop na fase 3 | adaptar para rede fica mais caro a cada sistema novo | — Pending |
| Vento mais forte que o real | o vento correto não moveria nada a poucos metros | — Pending |
| Escotilhas começam fechadas | evita quedas e separa os andares | — Pending |

---
*Last updated: 2026-12-23 após as fases 1 e 2*

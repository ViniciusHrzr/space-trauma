# Roadmap: Space Trauma

## Overview

Da nave habitável até a entrega completa em grupo. A rede vem antes dos sistemas novos.

## Phases

- [x] **Phase 1: Fundação** - Uma pessoa anda pela nave com ar, calor e gravidade simulados
- [x] **Phase 2: Meteorito** - Um meteorito abre o casco e a tripulação conserta
- [x] **Phase 3: Coop** - Duas a quatro pessoas na mesma nave
- [x] **Phase 4: Sistemas e crises** - Os sistemas quebram e derrubam uns aos outros
- [x] **Phase 5: Navegação e missão** - Uma entrega completa, do início ao resultado
- [x] **Phase 5.1: Navegação em três dimensões (INSERTED)** - A nave se guia sozinha e o piloto voa em qualquer direção
- [x] **Phase 5.2: Combate (INSERTED)** - Nave inimiga, canhão externo e arma de mão
- [x] **Phase 5.3: Arraia (INSERTED)** - Nave nova no modo de testes, com mapa trocável
- [x] **Phase 6: Criatura** - Uma criatura entra e caça a tripulação
- [x] **Phase 7: Terror** - O som e a luz deixam a tripulação insegura
- [x] **Phase 7.1: Arquitetura (INSERTED)** - Camadas do diagrama, sem código duplicado nem morto
- [ ] **Phase 8: Construção** - A visão isométrica serve para montar a nave

## Phase Details

### Phase 1: Fundação
**Goal**: Uma pessoa anda pela nave com ar, calor e gravidade simulados
**Depends on**: Nothing (first phase)
**Requirements**: FIS-01, FIS-02, FIS-03, NAV-01, NAV-02, MOV-01, MOV-02, MOV-03, MOV-04
**Success Criteria** (what must be TRUE):
  1. Andar pelas seis salas e pela escada
  2. Mudar a gravidade de uma sala muda o chão
  3. Fechar uma porta isola o ar
**Plans**: 1 plan

Plans:
- [x] 01-01: Uma pessoa anda pela nave com ar, calor e gravidade simulados

### Phase 2: Meteorito
**Goal**: Um meteorito abre o casco e a tripulação conserta
**Depends on**: Phase 1
**Requirements**: FIS-04, FIS-05, NAV-05, NAV-06, CRI-01, CRI-02, REP-01, REP-02, TER-01, TER-02
**Success Criteria** (what must be TRUE):
  1. O vento suga volumes, que se perdem
  2. Soldar fecha o rombo e o ar volta
  3. A nave avisa em primeira pessoa
**Plans**: 1 plan

Plans:
- [x] 02-01: Um meteorito abre o casco e a tripulação conserta

### Phase 3: Coop
**Goal**: Duas a quatro pessoas na mesma nave
**Depends on**: Phase 2
**Requirements**: REP-04, COP-01
**Success Criteria** (what must be TRUE):
  1. Um jogador hospeda e os outros entram
  2. Todos veem o mesmo rombo, os mesmos volumes e as mesmas portas
  3. Um jogador reanima outro
**Plans**: 1 plan

Plans:
- [x] 03-01: Duas a quatro pessoas na mesma nave

### Phase 4: Sistemas e crises
**Goal**: Os sistemas quebram e derrubam uns aos outros
**Depends on**: Phase 3
**Requirements**: NAV-03, NAV-04, CRI-03, CRI-04, CRI-05, CRI-06, REP-03
**Success Criteria** (what must be TRUE):
  1. Reator superaquecido abre rombo e inicia fogo
  2. Fogo gasta oxigênio e apaga no vácuo
  3. Portas e gravidade falham sozinhas
**Plans**: 1 plan

Plans:
- [x] 04-01: Os sistemas quebram e derrubam uns aos outros

### Phase 5: Navegação e missão
**Goal**: Uma entrega completa, do início ao resultado
**Depends on**: Phase 4
**Requirements**: FIS-06, MIS-01, MIS-02, MIS-03
**Success Criteria** (what must be TRUE):
  1. O piloto controla potência e rumo, e a nave mantém a inércia
  2. A viagem dura cerca de 10 minutos
  3. O resultado conta os volumes que chegaram
**Plans**: 1 plan

Plans:
- [x] 05-01: Uma entrega completa, do início ao resultado

### Phase 5.1: Navegação em três dimensões (INSERTED)
**Goal**: A nave se guia sozinha e o piloto voa em qualquer direção
**Depends on**: Phase 5
**Requirements**: FIS-06, MIS-01
**Success Criteria** (what must be TRUE):
  1. Sem ninguém no leme, a nave chega ao destino
  2. No leme, a nave gira em qualquer direção sem mudar a gravidade interna
  3. Todos veem o mesmo espaço pelas janelas
**Plans**: 1 plan

Plans:
- [x] 05.1-01: A nave se guia sozinha e o piloto voa em qualquer direção

### Phase 5.2: Combate (INSERTED)
**Goal**: A tripulação se defende de naves inimigas e da criatura
**Depends on**: Phase 5.1
**Success Criteria** (what must be TRUE):
  1. Uma nave inimiga persegue, atira e pode ser destruída pelo canhão
  2. O artilheiro mira sem depender do piloto
  3. O jogador saca uma arma de mão e mata a criatura com ela
  4. Todos os jogadores veem a mesma luta
**Plans**: 1 plan

Plans:
- [x] 05.2-01: Nave inimiga, canhão externo e arma de mão

### Phase 5.3: Arraia (INSERTED)
**Goal**: Uma segunda nave, jogável no modo de testes
**Depends on**: Phase 5.2
**Requirements**: FIS-06
**Success Criteria** (what must be TRUE):
  1. O modo de testes abre na Arraia, com as sete salas da planta de referência
  2. Todas as regras valem nas duas naves
  3. Os convidados recebem a nave do anfitrião
**Plans**: 1 plan

Plans:
- [x] 05.3-01: Mapa trocável e a nave Arraia

### Phase 6: Criatura
**Goal**: Uma criatura entra e caça a tripulação
**Depends on**: Phase 5
**Requirements**: CRI-07
**Success Criteria** (what must be TRUE):
  1. A criatura usa o rombo ou a escotilha
  2. A tripulação consegue feri-la ou isolá-la
**Plans**: 1 plan

Plans:
- [x] 06-01: Uma criatura entra e caça a tripulação

### Phase 7: Terror
**Goal**: O som e a luz deixam a tripulação insegura
**Depends on**: Phase 6
**Requirements**: TER-03
**Success Criteria** (what must be TRUE):
  1. Sussurros e passos surgem atrás do jogador
  2. O silêncio repentino acontece de propósito
**Plans**: 1 plan

Plans:
- [x] 07-01: O som e a luz deixam a tripulação insegura

### Phase 7.1: Arquitetura (INSERTED)
**Goal**: O código segue as camadas de `docs/ARQUITETURA.md` antes da 0.2.0
**Depends on**: Phase 7
**Requirements**: nenhum novo
**Success Criteria** (what must be TRUE):
  1. A cena não muda o estado da nave por fora de `Ship`
  2. Todas as verificações de `docs/TESTES.md` passam
**Plans**: 1 plan

Plans:
- [x] 07.1-01: Camadas, código duplicado e código morto

### Phase 8: Construção
**Goal**: A visão isométrica serve para montar a nave
**Depends on**: Phase 7
**Requirements**: CON-01
**Success Criteria** (what must be TRUE):
  1. A definir com o Vinicius: o MVP fala em nave fixa e também em construção
**Plans**: TBD

## Progress

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Fundação | 1/1 | Complete | 2026-12-23 |
| 2. Meteorito | 1/1 | Complete | 2026-12-23 |
| 3. Coop | 1/1 | Complete | 2026-12-23 |
| 4. Sistemas e crises | 1/1 | Complete | 2026-12-23 |
| 5. Navegação e missão | 1/1 | Complete | 2026-12-23 |
| 5.1. Navegação em três dimensões | 1/1 | Complete | 2026-12-23 |
| 5.2. Combate | 1/1 | Complete | 2026-12-23 |
| 5.3. Arraia | 1/1 | Complete | 2026-12-23 |
| 6. Criatura | 1/1 | Complete | 2026-12-23 |
| 7. Terror | 1/1 | Complete | 2026-12-23 |
| 7.1. Arquitetura | 1/1 | Complete | 2026-12-23 |
| 8. Construção | 0/TBD | Not started | - |

# ExoAtlas

Catálogo e explorador de exoplanetas: consolida dados do **NASA Exoplanet Archive**, associa imagens da
**NASA Image and Video Library**, oferece filtros combinados com paginação eficiente e calcula indicadores de
habitabilidade e comparação com a Terra e Júpiter.

Stack: **.NET 11 / C# 15**, ASP.NET Core Minimal APIs, EF Core 11 (SQLite por padrão, PostgreSQL por configuração),
HybridCache, Serilog (JSON estruturado), Microsoft.Extensions.Http.Resilience (Polly), xUnit.

## Estrutura

```
src/
  ExoAtlas.Domain          Entidades/read models (Exoplanet, HostStar, MediaAsset, ImportRun)
                           Value objects (HabitabilityScore, ComparisonMetrics) e regras de cálculo
  ExoAtlas.Infrastructure  EF Core, clientes NASA (TAP + Images), importador em lotes, enriquecimento de mídia,
                           consultas com filtros/ordenação dinâmica, cache
  ExoAtlas.Api             Minimal APIs (/api/v1/exoplanets…)
  ExoAtlas.Worker          Job de importação/enriquecimento (agendado ou execução única)
tests/ExoAtlas.Tests       53 testes (domínio, normalização, CSV, importação, consultas, mídia, API ponta a ponta)
data/sample-exoplanets.csv Amostra com 13 planetas (valores APROXIMADOS, só para desenvolvimento/testes)
```

## Como rodar

Pré-requisito: SDK do .NET 11.

```bash
dotnet test

# 1) Importar: dados reais do NASA Exoplanet Archive (~6,5 mil planetas, poucos segundos)
dotnet run --project src/ExoAtlas.Worker -- --once
#    ou a amostra local, sem rede:
dotnet run --project src/ExoAtlas.Worker -- --once --Import:SourceFile=data/sample-exoplanets.csv
#    sem --once o worker fica rodando e reimporta a cada Import:Interval (padrão 24h)

# 2) API
dotnet run --project src/ExoAtlas.Api
```

Os dois processos compartilham `data/exoatlas.db` (SQLite em modo WAL, leitura não bloqueia a escrita do worker).
Caminhos relativos do SQLite são resolvidos a partir da raiz do repositório (pasta do `ExoAtlas.slnx`), então tanto faz rodar da raiz ou da pasta do projeto.
Para PostgreSQL: `Database:Provider=Postgres` e `ConnectionStrings:ExoAtlas=Host=…;Database=exoatlas;…`.

## Endpoints

### `GET /api/v1/exoplanets`
Busca paginada com filtros combinados, ordenação e contagem total.

| Parâmetro | Descrição |
|---|---|
| `page`, `pageSize` | padrão 1 e 20; `pageSize` máx. 100 |
| `sortBy` | `name`, `radius`, `mass`, `period`, `semiMajorAxis`, `temperature`, `insolation`, `distance`, `habitability`, `discoveryYear` |
| `sortDir` | `asc` \| `desc` (valores desconhecidos ficam sempre no fim) |
| `search` | trecho do nome do planeta ou da estrela |
| `minRadius`/`maxRadius` | R⊕ |
| `minMass`/`maxMass` | M⊕ |
| `minPeriod`/`maxPeriod` | dias |
| `minTemp`/`maxTemp` | temperatura de equilíbrio, K |
| `minDistance`/`maxDistance` + `distanceUnit` | `ly` (padrão) ou `pc` |
| `minHabitability`/`maxHabitability` | índice 0–100 |
| `habitability` | classes: `High,Moderate,Low,InsufficientData` |
| `discoveryMethod` | ex.: `Transit,Radial Velocity` |
| `spectralClass` | classe da estrela: `G,K,M`… |
| `minDiscoveryYear`/`maxDiscoveryYear` | |

Parâmetros inválidos retornam `400` com `ProblemDetails` por campo. Um filtro de faixa nunca casa com valor desconhecido (`null`).

### `GET /api/v1/exoplanets/{id}`
Ficha completa: medições (com `derivedFields` indicando valores estimados), estrela hospedeira, `habitability`
(score, classe, componentes, `missingFields`), `comparison` (razões vs Terra e Júpiter) e `media` (imagens da NASA, tópico mais específico primeiro).

### `POST /api/v1/exoplanets/compare`
```json
{ "ids": [12, 34, 56], "includeEarth": true, "includeJupiter": false }
```
2 a 4 ids. Retorna `bodies`, `metrics` (valor bruto, razão vs Terra, normalizado 0–1; escala `log` para massa, período,
semi-eixo e fluxo) e `matrix[métrica][corpo]` pronta para gráficos. Valores desconhecidos ficam `null`.

Extras: `GET /health`, `GET /api/v1/import-runs/latest` (status da última importação).

## Importação e enriquecimento

- **Fonte**: TAP síncrono do Exoplanet Archive, tabela `pscomppars` (um registro por planeta). A resposta CSV é lida em
  **streaming** (`ResponseHeadersRead` + leitor CSV próprio, registro a registro); o mesmo leitor serve para arquivos locais grandes.
- **Lotes**: upsert a cada `Import:BatchSize` linhas (padrão 500), com `ChangeTracker.Clear()` entre lotes → memória constante.
- **Atualização**: a tabela `pscomppars` não tem coluna de data de atualização, então cada execução via TAP é uma carga completa com upsert
  (atualiza o que existe, insere o novo; ~6,5 mil linhas em segundos). Para CSVs locais exportados de tabelas que têm `rowupdate`, o maior valor é registrado em `ImportRun.SourceWatermark`.
- **Normalização**: tudo em R⊕, M⊕, dias, UA, K, S⊕, pc/ly e L☉ linear. Unidades de Júpiter são convertidas; valores
  impossíveis (≤ 0, NaN, excentricidade ≥ 1) viram `null`. Lacunas preenchidas por relações físicas (luminosidade por
  Stefan–Boltzmann, semi-eixo pela 3ª lei de Kepler, fluxo = L/a², temperatura de equilíbrio com albedo 0,3) são marcadas em `derivedFields`.
- **Mídia**: 8 tópicos fixos (Kepler, K2, TESS, James Webb, Hubble, Spitzer, ilustração, zona habitável) buscados no
  lote, não a cada clique. Cada planeta recebe os tópicos conforme a instalação de descoberta e a habitabilidade.
  Falha em um tópico não interrompe os outros: é logada (`Topic`, `Query`, exceção) e o cache anterior daquele tópico é mantido;
  a execução fica `PartiallySucceeded`.
- **Resiliência HTTP**: retry exponencial com jitter e timeout para o TAP; *standard resilience handler* (retry, timeout, circuit breaker) para imagens.

## Habitabilidade (heurística educacional)

`HabitabilityScore` (0–100) = 70% componente térmico + 30% tamanho:
- **Térmico**: média do que existir entre temperatura de equilíbrio (pleno em 200–300 K) e fluxo estelar (pleno em 0,36–1,11 S⊕, escala log; derivado de L/a² se faltar).
- **Tamanho**: raio (pleno em 0,5–1,6 R⊕) ou, sem raio, massa (pleno em 0,1–5 M⊕).
- Classes: `High` ≥ 75, `Moderate` ≥ 45, `Low` abaixo disso.
- Se faltar **todo** o grupo térmico ou **todo** o grupo de tamanho → `"Insufficient Data"`, score `null` e `missingFields` explicando.

Não é uma probabilidade científica de habitabilidade.

## Cache e observabilidade

- **HybridCache** para listagem, ficha e comparação (TTL configurável em `ReadCache`), com proteção contra *stampede*.
  A chave inclui a **versão dos dados** (id da última importação concluída), então quando o worker termina uma importação
  a API para de servir dados antigos sem precisar de invalidação entre processos. Para escalar horizontalmente, registre um `IDistributedCache` (ex.: Redis) e o HybridCache passa a usá-lo como L2.
- **Serilog** em JSON compacto: logs de requisição (`RequestPath`, `QueryString`, `StatusCode`, `Elapsed`), e no worker
  `ImportRunId`/`ImportKind` em escopo, contagem por lote, linhas rejeitadas e falhas parciais de mídia por tópico.

## Decisões e limitações do MVP

- Banco padrão SQLite (zero configuração); PostgreSQL suportado por configuração. O schema é criado com `EnsureCreated`;
  para produção, trocar por migrations do EF Core.
- A filtragem de texto usa `lower(...) LIKE`, suficiente para o volume do arquivo (~6 mil planetas). Em PostgreSQL, um índice trigram melhora a busca.
- O teste ponta a ponta contra as APIs reais da NASA não roda no CI (depende de rede); os clientes são testados com dublês.

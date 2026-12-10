# ExoAtlas

Catálogo e explorador de exoplanetas: consolida dados do **NASA Exoplanet Archive**, associa imagens da
**NASA Image and Video Library**, oferece filtros combinados com paginação eficiente e calcula indicadores de
habitabilidade e comparação com a Terra e Júpiter.

Stack: **.NET 11 / C# 15**, ASP.NET Core Minimal APIs, EF Core 11 (SQLite por padrão, PostgreSQL por configuração),
HybridCache, Serilog (JSON estruturado), Microsoft.Extensions.Http.Resilience (Polly), xUnit.

Frontend: **React 19 + Vite + TypeScript** em `web/`, com um buraco negro simulado em WebGL na abertura,
catálogo com filtros, ficha do planeta e comparação com gráficos (veja [Frontend](#frontend)).

## Estrutura

```
src/
  ExoAtlas.Domain          Entidades/read models (Exoplanet, HostStar, MediaAsset, ImportRun)
                           Value objects (HabitabilityScore, ComparisonMetrics) e regras de cálculo
  ExoAtlas.Infrastructure  EF Core, clientes NASA (TAP + Images), importador em lotes, enriquecimento de mídia,
                           consultas com filtros/ordenação dinâmica, cache
  ExoAtlas.Api             Minimal APIs (/api/v1/exoplanets…)
  ExoAtlas.Worker          Job de importação/enriquecimento (agendado ou execução única)
  ExoAtlas.Migrations.*    Migrations do EF Core, uma pasta por banco (Sqlite e Postgres)
web/                     Frontend React (catálogo, ficha do planeta, comparação)
tests/ExoAtlas.Tests       Testes (domínio, normalização, CSV, importação, consultas, mídia, migrations, API ponta a ponta)
                           e testes opcionais contra as APIs reais da NASA
Dockerfile, render.yaml    Imagem da API e Blueprint do Render (deploy gratuito, veja [Deploy](#deploy-gratuito))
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

### Banco e migrations

O schema vem das migrations do EF Core, aplicadas pela API e pelo worker ao iniciar (`Database:ApplyMigrations`, padrão `true`).
Cada banco tem o seu projeto de migrations: `src/ExoAtlas.Migrations.Sqlite` e `src/ExoAtlas.Migrations.Postgres`.
Um arquivo SQLite antigo, criado antes das migrations, tem as tabelas recriadas na primeira execução e a próxima importação o preenche de novo.

No PostgreSQL a busca por nome usa índices GIN com `pg_trgm`, então `LIKE '%termo%'` não varre a tabela inteira.
A migration cria a extensão; o usuário do banco precisa de permissão para `CREATE EXTENSION` (ou um administrador cria `pg_trgm` antes).

Ao mudar o modelo, gere a migration para os dois bancos:

```bash
dotnet tool restore
dotnet ef migrations add NomeDaMudanca --project src/ExoAtlas.Migrations.Sqlite
dotnet ef migrations add NomeDaMudanca --project src/ExoAtlas.Migrations.Postgres
```

Um teste falha se o modelo mudar sem migration nova.

### Testes contra as APIs reais da NASA

`dotnet test` usa dublês para os clientes da NASA e não depende de rede. Os testes `Category=Live` chamam o
Exoplanet Archive e a Image Library de verdade e só rodam com a variável `EXOATLAS_LIVE_TESTS=1`:

```bash
EXOATLAS_LIVE_TESTS=1 dotnet test --filter Category=Live          # bash
$env:EXOATLAS_LIVE_TESTS=1; dotnet test --filter Category=Live    # PowerShell
```

No GitHub, o workflow `CI` roda build e testes (sem os Live) e o build do frontend em cada push e PR.
O workflow `Live NASA tests` roda os testes Live toda segunda-feira e pode ser disparado à mão em Actions.

## Frontend

Fica em `web/`. Pré-requisito: **Node.js 22.12 ou mais novo** (exigência do Vite 8). O `npm install` pode avisar `EBADENGINE` para o
React Router 8, que declara Node 22.22+ por causa da renderização no servidor; aqui ele roda só no navegador, então o aviso pode ser ignorado.

```bash
# com a API rodando (por padrão em http://localhost:5080)
cd web
npm install
npm run dev          # abre em http://localhost:5173
```

Em desenvolvimento o Vite repassa `/api/*` para a API, então navegador e API parecem a mesma origem e não é preciso CORS.
Se a API estiver em outra porta (por exemplo 5008, a do `launchSettings.json`), aponte o proxy para ela:

```bash
EXOATLAS_API_URL=http://localhost:5008 npm run dev          # bash
$env:EXOATLAS_API_URL="http://localhost:5008"; npm run dev  # PowerShell
```

`npm run build` faz a checagem de tipos e gera `web/dist/` (arquivos estáticos). Para servir o frontend num domínio
diferente do da API, defina `VITE_API_BASE` no build com a URL da API (um host sem `https://` também serve) e libere a
origem do site em `Cors:AllowedOrigins` na API (`*` ou uma lista separada por vírgulas; vazio desliga o CORS).

### Telas

![Abertura com o buraco negro](docs/screenshots/home.jpg)

| Catálogo | Ficha do planeta | Comparação |
|---|---|---|
| ![Catálogo](docs/screenshots/catalog.jpg) | ![Ficha](docs/screenshots/planet.jpg) | ![Comparação](docs/screenshots/cmp.jpg) |

| Rota | O que mostra |
|---|---|
| `/` | Abertura com buraco negro de Schwarzschild renderizado em tempo real (shader WebGL com curvatura da luz, disco de acreção com efeito Doppler e faixa galáctica), total de planetas, busca, atalhos e os 6 candidatos mais promissores |
| `/catalogo` | Todos os filtros da API (habitabilidade, classe espectral, faixas de raio, massa, temperatura, período, distância, índice e ano, método de descoberta), busca, ordenação, tamanho de página, paginação e visualização em cartões ou tabela. O estado fica na URL, então dá para compartilhar uma busca |
| `/planeta/:id` | Medições (com selo de "estimado" nos campos derivados), índice de habitabilidade com os três componentes e campos ausentes, diagrama do sistema com zona habitável e órbita da Terra, tamanho ao lado da Terra e de Júpiter, estrela hospedeira com a cor real da temperatura e galeria de imagens da NASA |
| `/comparar?ids=…` | 2 a 4 planetas, com Terra e Júpiter opcionais: radar da matriz normalizada, tamanhos em escala e barras por métrica com valor bruto e razão com a Terra |

Cada planeta é desenhado de forma procedural a partir dos próprios dados (cor pela temperatura de equilíbrio, faixas
para gigantes, tamanho pelo raio), já que nenhum exoplaneta tem foto real. A seleção para comparar fica numa barra
flutuante e é guardada no navegador. A animação respeita `prefers-reduced-motion`, pausa fora da tela e reduz a
resolução sozinha em GPUs lentas; sem WebGL, aparece uma versão estática.

Estrutura: `src/api` (cliente e tipos espelhando os DTOs), `src/pages` (uma por rota), `src/components`
(BlackHole, Planet, FilterPanel, RadarChart, OrbitDiagram…), `src/lib` (formatação, filtros, aparência dos planetas, seleção) e `src/styles/app.css`.

## Deploy gratuito

O projeto sobe de graça no [Render](https://render.com) com o Blueprint `render.yaml`, que cria dois serviços:

| Serviço | O que é | Plano |
|---|---|---|
| `exoatlas-api` | API .NET em Docker (`Dockerfile`) | Free: dorme após ~15 min sem acesso e acorda em cerca de 1 minuto na próxima visita |
| `exoatlas-web` | Frontend React como site estático | Grátis, sempre no ar, servido por CDN |

Passo a passo (uma vez só):

1. Entre em [dashboard.render.com](https://dashboard.render.com) com a conta do GitHub e autorize o acesso ao repositório `exo-atlas`.
2. **New > Blueprint**, escolha o repositório e a branch `main` e confirme. O Render lê o `render.yaml` e cria os dois serviços sem pedir cartão.
3. Espere os dois builds terminarem (a API leva alguns minutos no primeiro). O site fica em `https://exoatlas-web.onrender.com`
   (ou com um sufixo, se o nome já estiver em uso) e a API em `https://exoatlas-api.onrender.com`.

Depois disso, cada push na `main` refaz só o serviço afetado (`buildFilter`): mudanças em `web/` publicam o site, mudanças em `src/` publicam a API.

Como funciona:

- **Dados**: a importação do NASA Exoplanet Archive roda durante o build da imagem (`dotnet ExoAtlas.Worker.dll --once`), então
  a API já nasce com os ~6,5 mil planetas e responde logo que acorda. O SQLite fica dentro do contêiner, só para leitura na prática.
  Se a NASA estiver fora do ar no build, a imagem sai sem dados e o contêiner importa ao iniciar (`deploy/docker-entrypoint.sh`).
  O worker em modo `--once` sai com código 1 quando a importação falha.
- **Atualizar os dados**: no serviço `exoatlas-api`, **Manual Deploy > Clear build cache & deploy** baixa o catálogo de novo.
- **Endereço da API no site**: o `render.yaml` passa o host da API para o build do frontend em `VITE_API_BASE`. A API libera CORS
  com `Cors__AllowedOrigins=*` (API pública e só de leitura); para restringir, troque pelo endereço do site.
- **Primeiro acesso depois de um tempo parado**: o site abre na hora, e enquanto a API acorda as telas mostram um aviso de que
  o servidor gratuito está acordando.

Rodar a mesma imagem localmente:

```bash
docker build -t exoatlas-api .
docker run --rm -p 8080:8080 -e Cors__AllowedOrigins="*" exoatlas-api   # http://localhost:8080/health
```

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

- Banco padrão SQLite (zero configuração); PostgreSQL suportado por configuração. O schema vem de migrations do EF Core, uma por banco.
- A busca por nome usa colunas em minúsculas (`SearchName`) com `LIKE`. No PostgreSQL elas têm índice trigram (`pg_trgm`);
  no SQLite o volume do arquivo (~6 mil planetas) não precisa disso.
- Os testes contra as APIs reais da NASA rodam à parte (`EXOATLAS_LIVE_TESTS=1` ou o workflow semanal), porque dependem de rede.

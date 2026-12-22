# FIAP.Hackaton.ONG.CampaignsAPI

Microsserviço de **campanhas e doações** da plataforma **Conexão Solidária** (Hackaton FIAP — ONG Esperança Solidária).

| Responsabilidade | Acesso |
|---|---|
| Criar, editar e alterar o status de campanhas | `GestorONG` |
| Painel de transparência: campanhas **Ativas** com título, meta e valor arrecadado | Público |
| Receber a **intenção de doação** e publicar `DoacaoRecebidaEvent` no RabbitMQ | `Doador` |

> A API **nunca** altera o valor arrecadado. Ela só valida a campanha e publica o evento. Quem soma o valor à campanha é o [DonationWorker](https://github.com/Projeto-Pos-Tech-FIAP/FIAP.Hackaton.ONG.DonationWorker), ao consumir a fila.

## Endpoints

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| `POST` | `/api/campanhas` | GestorONG | Cria campanha (`201`) |
| `PUT` | `/api/campanhas/{id}` | GestorONG | Edita todos os campos editáveis, inclusive o status |
| `PATCH` | `/api/campanhas/{id}/status` | GestorONG | `Ativa`, `Concluida` ou `Cancelada` |
| `GET` | `/api/campanhas?status=` | GestorONG | Lista campanhas de qualquer status |
| `GET` | `/api/campanhas/{id}` | GestorONG | Detalhe |
| `GET` | `/api/transparencia/campanhas` | Público | Só campanhas `Ativa`: título, meta e `valorTotalArrecadado` |
| `GET` | `/api/transparencia/campanhas/{id}` | Público | Detalhe de campanha ativa |
| `POST` | `/api/doacoes` | Doador | `{ "idCampanha", "valorDoacao" }` → `202 Accepted` |
| `GET` | `/health`, `/health/live`, `/metrics` | Infra | Health checks (MongoDB, RabbitMQ) e métricas Prometheus |

Swagger: `http://localhost:5102/swagger`. Pelo gateway: `http://localhost:8000/api/...`.

### Regras de negócio

- Campanha exige `Titulo`, `Descricao`, `DataInicio`, `DataFim`, `MetaFinanceira` e `Status`.
- A data de término **não pode estar no passado** e a **meta deve ser maior que zero** (também `DataFim > DataInicio`).
- Uma campanha ativa não pode ficar com o término no passado. Também não dá para reativar uma campanha vencida.
- Doação recusada (`400`) quando a campanha está **Cancelada**, **Concluída**, com prazo vencido ou ainda não iniciada. O valor também precisa ser maior que zero, ter no máximo 2 casas decimais e ser de no máximo R$ 1.000.000.

## Eventos publicados

Exchange `conexao-solidaria.events` (topic):

| Routing key | Evento | Quando |
|---|---|---|
| `campanha.criada` | `CampanhaCriadaEvent` | Campanha criada |
| `campanha.atualizada` | `CampanhaAtualizadaEvent` | Edição ou troca de status |
| `doacao.recebida` | `DoacaoRecebidaEvent` | Intenção de doação aceita |

A publicação usa *publisher confirms* e `mandatory=true`. Se o broker não confirmar a doação, a API responde `503` e nenhuma doação é perdida em silêncio. Quando a falha é na publicação de um evento de campanha, a campanha continua gravada e o erro fica no log e na métrica `conexao_eventos_publicacao_falhas_total`.

## Arquitetura

```
src/
├── FIAP.Hackaton.ONG.CampaignsAPI.Domain          Entidade Campanha (regras), eventos, exceções, contrato do repositório
├── FIAP.Hackaton.ONG.CampaignsAPI.Application     CampanhaService, DoacaoService, DTOs, mapeamentos
├── FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure  MongoDB (coleção campanhas), RabbitMQ (topologia + publisher), métricas
├── FIAP.Hackaton.ONG.CampaignsAPI.Api             Controllers, JWT Keycloak, Swagger, ProblemDetails, /health, /metrics
└── FIAP.Hackaton.ONG.CampaignsAPI.Tests           xUnit + Moq + FluentAssertions
```

- **Banco:** MongoDB, database `ong_campanhas`, coleção `campanhas`. As edições usam `$set` só nos campos editáveis, para nunca sobrescrever o `valorArrecadado`.
- **Autorização:** JWT emitido pelo Keycloak (realm `ConexaoSolidaria`), validado por emissor, audiência (`conexao-api`) e roles (`[Authorize(Roles = "GestorONG")]`).
- **Topologia RabbitMQ:** cada serviço declara de forma idempotente a mesma topologia (exchange, filas quorum com `x-delivery-limit` e DLQs). Assim a ordem de subida não importa e nenhuma mensagem fica sem rota.

## Executando

A forma recomendada é subir a plataforma inteira pelo [FIAP.Hackaton.ONG.Orchestration](https://github.com/Projeto-Pos-Tech-FIAP/FIAP.Hackaton.ONG.Orchestration) (Docker Compose ou Kubernetes).

Para rodar só esta API com `dotnet run`, com a infra do Compose no ar:

```bash
dotnet user-secrets --project src/FIAP.Hackaton.ONG.CampaignsAPI.Api set "MongoDb:ConnectionString" "mongodb://conexao:TroqueMongo123@localhost:27019/?authSource=admin"
dotnet user-secrets --project src/FIAP.Hackaton.ONG.CampaignsAPI.Api set "RabbitMq:UserName" "conexao"
dotnet user-secrets --project src/FIAP.Hackaton.ONG.CampaignsAPI.Api set "RabbitMq:Password" "TroqueRabbit123"
dotnet run --project src/FIAP.Hackaton.ONG.CampaignsAPI.Api
```

## Testes

```bash
dotnet test FIAP.Hackaton.ONG.CampaignsAPI.slnx
```

São 52 testes, cobrindo as regras da entidade `Campanha`, os serviços (publicação do evento, recusas, falha do broker), os controllers (roles, `201`/`202`) e a serialização/topologia das mensagens.

## CI/CD

`.github/workflows/ci-cd.yml` chama o pipeline reutilizável do Orchestration a cada push na `main`:

1. `dotnet build` + `dotnet test` (com resultados e cobertura publicados);
2. build da **imagem Docker**, scan do Trivy e push para `ghcr.io/projeto-pos-tech-fiap/conexao-campaigns-api`;
3. promoção da tag no overlay de produção (GitOps), quando o secret `ORCHESTRATION_TOKEN` está configurado.

## Métricas próprias

`conexao_campanhas_criadas_total`, `conexao_campanhas_atualizadas_total{status}`, `conexao_doacoes_recebidas_total`, `conexao_doacoes_recebidas_valor_reais_total`, `conexao_doacoes_recusadas_total{status_campanha}`, `conexao_eventos_publicados_total{evento}` e `conexao_evento_publicacao_segundos`, além das métricas HTTP e de runtime do `prometheus-net`.

# MyHomeManager developer commands. Run `make help` to list them.
#
# Keep this file up to date: when you add a service to docker-compose.yml, change a port,
# or move a project, update the variables and targets here. The help text is built from the
# "## description" comments, so a new target with one of those comments shows up automatically.

COMPOSE     ?= docker compose
SOLUTION    := MyHomeManager.slnx
API_PROJECT := src/Presentation/Shopping.Api
API_URL     ?= http://localhost:5183
DB_NAME     := myhomemanager
DB_SERVICE  := postgres

.DEFAULT_GOAL := help
.PHONY: help up down restart status logs psql reset build test run dev

help: ## Show the available commands
	@awk 'BEGIN {FS = ":.*## "} /^[a-zA-Z_-]+:.*## / {printf "  \033[36m%-10s\033[0m %s\n", $$1, $$2}' $(MAKEFILE_LIST)

up: ## Start PostgreSQL and wait until it accepts connections
	$(COMPOSE) up -d --wait $(DB_SERVICE)
	@echo "PostgreSQL is ready on localhost:5432 (database: $(DB_NAME), user: postgres)"

down: ## Stop the infrastructure (keeps the data)
	$(COMPOSE) down

restart: down up ## Restart the infrastructure (keeps the data)

status: ## Show the state of the infrastructure containers
	$(COMPOSE) ps

logs: ## Follow the PostgreSQL logs
	$(COMPOSE) logs -f $(DB_SERVICE)

psql: ## Open a psql shell on the local database
	$(COMPOSE) exec $(DB_SERVICE) psql -U postgres -d $(DB_NAME)

reset: ## DELETE the local database and recreate it empty
	$(COMPOSE) down -v
	$(MAKE) up

build: ## Build the whole solution
	dotnet build $(SOLUTION)

test: ## Run all test projects (the repository and API tests start their own PostgreSQL in Docker)
	dotnet test $(SOLUTION)

run: ## Run the API on localhost:5183 with Swagger (needs `make up` first)
	@echo "Swagger: $(API_URL)/swagger"
	ASPNETCORE_ENVIRONMENT=Development dotnet run --project $(API_PROJECT) --no-launch-profile --urls $(API_URL)

dev: up run ## Start PostgreSQL, then the API

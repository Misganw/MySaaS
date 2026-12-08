
# ==========================================
# Time Management System - Makefile
# ==========================================

SOLUTION = ControlPlane.slnx

API_PROJECT = src/WebAPI/WebAPI.csproj

INFRA_PROJECT = src/Infrastructure/Infrastructure.csproj

STARTUP_PROJECT = src/WebAPI/WebAPI.csproj

# ==========================================
# Restore NuGet packages
# ==========================================

restore:
	dotnet restore $(SOLUTION)

# ==========================================
# Build the solution
# ==========================================

build:
	dotnet build $(SOLUTION) --no-restore

# ==========================================
# Run all tests
# ==========================================

test:
	dotnet test $(SOLUTION) --no-build

# ==========================================
# Clean build output
# ==========================================

clean:
	dotnet clean $(SOLUTION)

# ==========================================
# Format source code
# ==========================================

format:
	dotnet format $(SOLUTION)

format-check:
	dotnet format $(SOLUTION) --verify-no-changes

# ==========================================
# Run WebAPI
# ==========================================

run:
	dotnet run --project $(API_PROJECT)

# ==========================================
# Create EF Core migration
# Usage: make migration-add name=InitialCreate
# ==========================================

migration-add:
	dotnet ef migrations add $(name) --project $(INFRA_PROJECT) --startup-project $(STARTUP_PROJECT) --output-dir Persistence/Migrations

# ==========================================
# Apply migrations to PostgreSQL
# ==========================================

db-update:
	dotnet ef database update --project $(INFRA_PROJECT) --startup-project $(STARTUP_PROJECT)

# ==========================================
# Remove latest unapplied migration
# ==========================================

migration-remove:
	dotnet ef migrations remove --project $(INFRA_PROJECT) --startup-project $(STARTUP_PROJECT)

# ==========================================
# Show available commands
# ==========================================

help:
	@echo "Available commands:"
	@echo "  make restore"
	@echo "  make build"
	@echo "  make test"
	@echo "  make clean"
	@echo "  make format"
	@echo "  make format-check"
	@echo "  make run"
	@echo "  make migration-add name=InitialCreate"
	@echo "  make db-update"
	@echo "  make migration-remove"

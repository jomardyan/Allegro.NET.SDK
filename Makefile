# GNU Make; Git Bash is required on Windows for existing shell recipes.
ifeq ($(OS),Windows_NT)
BASH ?= C:/Program Files/Git/bin/bash.exe
else
BASH ?= /bin/bash
endif
SHELL := $(BASH)
.DEFAULT_GOAL := help
PYTHON ?= python
DOTNET ?= dotnet
GIT ?= git
SOURCE_ZIP ?= dist/source.zip


help: ## Show available targets without starting services or changing files
	@"$(PYTHON)" tools/make_support.py help

lint: ## Run source quality checks without changing files
	"$(PYTHON)" tools/check_sources.py

clean: ## Remove only the committed-source archive; preserve dependencies and data
	"$(PYTHON)" tools/make_support.py clean "$(SOURCE_ZIP)"

package: ## Archive committed sources into SOURCE_ZIP (not an installable binary)
	"$(PYTHON)" tools/make_support.py source-package "$(SOURCE_ZIP)" --git "$(GIT)"

install: ## Install declared development dependencies
	"$(DOTNET)" restore "AllegroApi.sln"

dev: ## Run the demo application (requires local Allegro API configuration)
	"$(DOTNET)" run --project "examples/DemoApp/DemoApp.csproj"

test: ## Run the project regression suite
	"$(DOTNET)" test "AllegroApi.sln" --configuration Release

build: ## Build or validate the project artifacts
	"$(DOTNET)" build "AllegroApi.sln" --configuration Release

security: ## Run the project security/dependency checks
	"$(PYTHON)" tools/check_dotnet_dependencies.py "AllegroApi.sln"

audit-lint: makefile-check ## Run the CI source quality checks
	"$(PYTHON)" tools/check_sources.py

audit-test: ## Run the complete CI regression suite
	"$(DOTNET)" test "AllegroApi.sln" --configuration Release

audit-build: ## Run the CI build checks
	"$(DOTNET)" build "AllegroApi.sln" --configuration Release

audit-security: ## Run the CI security checks
	"$(PYTHON)" tools/check_dotnet_dependencies.py "AllegroApi.sln"

repository-check: audit-lint audit-test audit-build ## Run all existing CI lint, test and build checks

audit-install: ## Install the locked CI dependencies
	"$(DOTNET)" restore "AllegroApi.sln"

source-package: package ## Alias for the committed-source archive
check: repository-check ## Run the existing lint, test and build gate


CONFIGURATION ?= Release
PACK_DIR ?= dist/nuget
pack: ## Build a NuGet package into the guarded PACK_DIR
	"$(PYTHON)" tools/make_support.py guard "$(PACK_DIR)"
	"$(DOTNET)" pack "src/AllegroApi/AllegroApi.csproj" --configuration "$(CONFIGURATION)" --output "$(PACK_DIR)"

makefile-check: ## Test output safety, path spaces and source-archive integrity
	"$(PYTHON)" tools/test_make_support.py

.PHONY: help lint clean package install dev test build \
	security audit-lint audit-test audit-build audit-security repository-check audit-install source-package \
	check pack makefile-check

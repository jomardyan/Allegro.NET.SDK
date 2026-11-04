.DEFAULT_GOAL := help

help:
	@echo "Targets: install dev test lint build clean package security repository-check"

.PHONY: lint
lint:
	python3 tools/check_sources.py

.PHONY: clean
clean:
	python3 -c "from pathlib import Path; import shutil; p=Path('dist/source.zip'); p.unlink(missing_ok=True)"

.PHONY: package
package:
	mkdir -p dist
	git archive --format=zip HEAD -o dist/source.zip

.PHONY: install
install:
	dotnet restore "AllegroApi.sln"

.PHONY: dev
dev:
	@echo "See README.md for the application-specific development entry point."

.PHONY: test
test:
	dotnet test "AllegroApi.sln" --configuration Release

.PHONY: build
build:
	dotnet build "AllegroApi.sln" --configuration Release

.PHONY: security
security:
	python3 tools/check_dotnet_dependencies.py "AllegroApi.sln"

.PHONY: audit-lint
audit-lint:
	python3 tools/check_sources.py

.PHONY: audit-test
audit-test:
	dotnet test "AllegroApi.sln" --configuration Release

.PHONY: audit-build
audit-build:
	dotnet build "AllegroApi.sln" --configuration Release

.PHONY: audit-security
audit-security:
	python3 tools/check_dotnet_dependencies.py "AllegroApi.sln"

.PHONY: repository-check
repository-check: audit-lint audit-test audit-build

.PHONY: audit-install
audit-install:
	dotnet restore "AllegroApi.sln"

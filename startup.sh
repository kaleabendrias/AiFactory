#!/usr/bin/env bash
set -euo pipefail

SOLUTION_NAME="AiFactory"
ROOT_DIR="${SOLUTION_NAME}"
SRC_DIR="${ROOT_DIR}/src"
MODULES_DIR="${SRC_DIR}/Modules"

if [[ -d "${ROOT_DIR}" ]]; then
  echo "Directory '${ROOT_DIR}' already exists. Remove it or choose a new solution name."
  exit 1
fi

mkdir -p "${SRC_DIR}" "${MODULES_DIR}"
cd "${ROOT_DIR}" || exit 1

dotnet new sln -n "${SOLUTION_NAME}"

# Core + Infrastructure
dotnet new classlib -n AiFactory.Core -o src/AiFactory.Core
dotnet new classlib -n AiFactory.Infra.Kafka -o src/AiFactory.Infra.Kafka
dotnet new classlib -n AiFactory.Infra.Data -o src/AiFactory.Infra.Data
dotnet new classlib -n AiFactory.Infra.Identity -o src/AiFactory.Infra.Identity

# API
dotnet new webapi -n AiFactory.Api -o src/AiFactory.Api --use-controllers

# Modules
dotnet new classlib -n AiFactory.Modules.Projects -o src/Modules/Projects
dotnet new classlib -n AiFactory.Modules.Engine -o src/Modules/Engine
dotnet new classlib -n AiFactory.Modules.Quality -o src/Modules/Quality
dotnet new classlib -n AiFactory.Modules.Identity -o src/Modules/Identity

# Add all projects to solution
dotnet sln add src/AiFactory.Core/AiFactory.Core.csproj
dotnet sln add src/AiFactory.Infra.Kafka/AiFactory.Infra.Kafka.csproj
dotnet sln add src/AiFactory.Infra.Data/AiFactory.Infra.Data.csproj
dotnet sln add src/AiFactory.Infra.Identity/AiFactory.Infra.Identity.csproj
dotnet sln add src/AiFactory.Api/AiFactory.Api.csproj
dotnet sln add src/Modules/Projects/AiFactory.Modules.Projects.csproj
dotnet sln add src/Modules/Engine/AiFactory.Modules.Engine.csproj
dotnet sln add src/Modules/Quality/AiFactory.Modules.Quality.csproj
dotnet sln add src/Modules/Identity/AiFactory.Modules.Identity.csproj

# API references
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/AiFactory.Core/AiFactory.Core.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/AiFactory.Infra.Kafka/AiFactory.Infra.Kafka.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/AiFactory.Infra.Data/AiFactory.Infra.Data.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/AiFactory.Infra.Identity/AiFactory.Infra.Identity.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/Modules/Projects/AiFactory.Modules.Projects.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/Modules/Engine/AiFactory.Modules.Engine.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/Modules/Quality/AiFactory.Modules.Quality.csproj
dotnet add src/AiFactory.Api/AiFactory.Api.csproj reference src/Modules/Identity/AiFactory.Modules.Identity.csproj

# Shared module references
dotnet add src/Modules/Projects/AiFactory.Modules.Projects.csproj reference src/AiFactory.Core/AiFactory.Core.csproj
dotnet add src/Modules/Engine/AiFactory.Modules.Engine.csproj reference src/AiFactory.Core/AiFactory.Core.csproj
dotnet add src/Modules/Quality/AiFactory.Modules.Quality.csproj reference src/AiFactory.Core/AiFactory.Core.csproj
dotnet add src/Modules/Identity/AiFactory.Modules.Identity.csproj reference src/AiFactory.Core/AiFactory.Core.csproj

# Recommended package seeds
for PROJECT in \
  src/AiFactory.Api/AiFactory.Api.csproj \
  src/Modules/Projects/AiFactory.Modules.Projects.csproj \
  src/Modules/Engine/AiFactory.Modules.Engine.csproj \
  src/Modules/Quality/AiFactory.Modules.Quality.csproj
  do
  dotnet add "$PROJECT" package MediatR
  dotnet add "$PROJECT" package FluentValidation
done

dotnet add src/AiFactory.Infra.Kafka/AiFactory.Infra.Kafka.csproj package Confluent.Kafka --version 2.14.0
dotnet add src/AiFactory.Infra.Data/AiFactory.Infra.Data.csproj package Npgsql.EntityFrameworkCore.PostgreSQL --version 9.0.4
dotnet add src/AiFactory.Infra.Identity/AiFactory.Infra.Identity.csproj package Microsoft.AspNetCore.Authentication.JwtBearer --version 9.0.4

echo "AiFactory solution scaffolded successfully."

#!/usr/bin/env bash
set -euo pipefail

CREATE_SECRETS=false
REBUILD=false
DETACH=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --create-secrets) CREATE_SECRETS=true; shift ;;
    --rebuild) REBUILD=true; shift ;;
    --detach) DETACH=true; shift ;;
    -h|--help)
      echo "Uso: $0 [--create-secrets] [--rebuild] [--detach]"
      exit 0 ;;
    *)
      echo "Opción desconocida: $1" >&2
      exit 1 ;;
  esac
done

ROOT_DIR="$(pwd)"

# 1) Crear .env.dev si no existe
if [ ! -f ".env.dev" ]; then
  if [ -f ".env.dev.example" ]; then
    cp .env.dev.example .env.dev
    echo ".env.dev creado desde .env.dev.example"
  else
    echo "Aviso: .env.dev.example no existe. Crea .env.dev manualmente." >&2
  fi
else
  echo ".env.dev ya existe, no se sobrescribirá."
fi

# 2) Crear carpeta secrets y archivos jwt_secret, db_connection
SECRETS_DIR="$ROOT_DIR/secrets"
mkdir -p "$SECRETS_DIR"

get_env_value_from_file() {
  local file="$1" key="$2"
  if [ ! -f "$file" ]; then return 1; fi
  local line
  line=$(grep -E "^${key}=" "$file" || true)
  if [ -z "$line" ]; then return 1; fi
  echo "${line#*=}"
}

JWT_FILE="$SECRETS_DIR/jwt_secret"
DBCONN_FILE="$SECRETS_DIR/db_connection"

jwt_from_env=$(get_env_value_from_file ".env.dev" "JWT_SECRET" || true)
dbconn_from_env=$(get_env_value_from_file ".env.dev" "DB_CONNECTION" || true)

if [ "$CREATE_SECRETS" = true ] || [ ! -f "$JWT_FILE" ]; then
  if [ -n "$jwt_from_env" ]; then
    printf "%s" "$jwt_from_env" > "$JWT_FILE"
    echo "jwt_secret creado desde .env.dev"
  else
    if [ ! -f "$JWT_FILE" ]; then
      printf "%s" "change_me_local_jwt_secret" > "$JWT_FILE"
    fi
    echo "jwt_secret creado con placeholder en ./secrets/jwt_secret"
  fi
fi

if [ "$CREATE_SECRETS" = true ] || [ ! -f "$DBCONN_FILE" ]; then
  if [ -n "$dbconn_from_env" ]; then
    printf "%s" "$dbconn_from_env" > "$DBCONN_FILE"
    echo "db_connection creado desde .env.dev"
  else
    if [ ! -f "$DBCONN_FILE" ]; then
      printf "%s" "Host=prestamos-db;Port=5432;Database=PrestamosDb;Username=postgres;Password=change_me" > "$DBCONN_FILE"
    fi
    echo "db_connection creado con placeholder en ./secrets/db_connection"
  fi
fi

# 3) Construir argumentos para docker compose
ARGS=(compose up)
if [ "$REBUILD" = true ]; then ARGS+=(--build); fi
if [ "$DETACH" = true ]; then ARGS+=(-d); fi

echo "Ejecutando: docker ${ARGS[*]}"
docker "${ARGS[@]}"
echo "docker compose finalizó"

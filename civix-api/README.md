# Civix API

API mínima con FastAPI y SQLite. Ejecuta los comandos desde la carpeta `civix-api`.

## Ejecución local

```sh
python3 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
.venv/bin/python -m uvicorn main:app --host 127.0.0.1 --port 8000
```

Por defecto, `/health/db` usa `data/civix.sqlite3` y crea el directorio y el archivo si faltan. Para usar otra ruta:

```sh
DATABASE_PATH=/ruta/a/civix.sqlite3 .venv/bin/python -m uvicorn main:app --host 127.0.0.1 --port 8000
```

Para detener el servidor local, pulsa `Ctrl+C`.

## Docker Compose

```sh
docker compose up --build -d
curl -i http://127.0.0.1:8000/health/db
docker compose run --rm sqlite sqlite3 /data/civix.sqlite3 '.tables'
docker compose down
```

El servicio `sqlite` prepara el archivo si falta y termina. FastAPI y la CLI de SQLite usan el mismo archivo `/data/civix.sqlite3` en el volumen `sqlite-data`. SQLite no requiere un servidor ni un puerto propio. `docker compose down` conserva el volumen y sus datos.

## Endpoints

- [GET /health](http://127.0.0.1:8000/health) devuelve `{"status":"ok"}`.
- [GET /health/db](http://127.0.0.1:8000/health/db) consulta el esquema de SQLite y devuelve `{"status":"ok"}` o HTTP 503 si la base de datos no se puede consultar.
- [GET /docs](http://127.0.0.1:8000/docs) abre la documentación interactiva.

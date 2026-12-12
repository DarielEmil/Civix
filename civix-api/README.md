# Civix API

API con FastAPI, SQLAlchemy asíncrono y SQLite (`aiosqlite`). Ejecuta los comandos desde la carpeta `civix-api`.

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
docker compose exec sqlite sqlite3 /data/civix.sqlite3 '.tables'
docker compose down
```

El servicio `sqlite` prepara la base y queda activo para ejecutar `sqlite3` con `docker compose exec`. FastAPI y la consola usan el mismo archivo `/data/civix.sqlite3` del volumen `sqlite-data`. La app se conecta por HTTP a FastAPI; SQLite no abre un puerto propio. `docker compose down` conserva los datos.

## Endpoints

- [GET /health](http://127.0.0.1:8000/health) devuelve `{"status":"ok"}`.
- [GET /health/db](http://127.0.0.1:8000/health/db) consulta el esquema de SQLite y devuelve `{"status":"ok"}` o HTTP 503 si la base de datos no se puede consultar.
- `POST /auth/register` recibe JSON con `full_name` (entre 1 y 120 caracteres), `email`, `password` (entre 8 y 128 caracteres) y `location` (opcional, entre 1 y 120 caracteres). Devuelve HTTP 201 con `id`, `full_name`, `email` y `location`, o HTTP 409 si el correo normalizado ya está registrado.
- `POST /auth/login` recibe JSON con `email` y `password`. Devuelve `access_token`, `token_type: "bearer"` y `expires_in: 86400`, o HTTP 401 si las credenciales son incorrectas.
- `GET /auth/me` usa `Authorization: Bearer <access_token>` y devuelve `id`, `full_name`, `email` y `location`. La ubicación es `null` si no se registró. Un token ausente, inválido o vencido devuelve HTTP 401.
- [GET /docs](http://127.0.0.1:8000/docs) abre la documentación interactiva.

La primera solicitud a una ruta de autenticación inicializa las tablas `users` y `auth_sessions` en `DATABASE_PATH`, conservando los datos existentes. `users` guarda el nombre, el correo único y el hash Argon2id de la contraseña. `auth_sessions` guarda el hash SHA-256 del token, la referencia al usuario y el vencimiento; el token solo se entrega en la respuesta de login.

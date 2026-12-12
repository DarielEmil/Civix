import os
from pathlib import Path

import aiosqlite
from fastapi import FastAPI, HTTPException

DEFAULT_DATABASE_PATH = Path(__file__).resolve().parent / "data" / "civix.sqlite3"
DATABASE_PATH = Path(os.getenv("DATABASE_PATH") or DEFAULT_DATABASE_PATH)

app = FastAPI(title="Civix API")


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "ok"}


@app.get("/health/db")
async def database_health() -> dict[str, str]:
    try:
        DATABASE_PATH.parent.mkdir(parents=True, exist_ok=True)
        async with aiosqlite.connect(DATABASE_PATH) as database:
            async with database.execute("PRAGMA schema_version") as cursor:
                await cursor.fetchone()
    except (OSError, aiosqlite.Error) as error:
        raise HTTPException(status_code=503, detail="Database unavailable") from error

    return {"status": "ok"}

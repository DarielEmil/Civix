import aiosqlite
from fastapi import FastAPI, HTTPException, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse

from auth import router as auth_router
from database import DATABASE_PATH
from incidents import router as incidents_router

app = FastAPI(title="Civix API")
app.include_router(auth_router)
app.include_router(incidents_router)


@app.exception_handler(RequestValidationError)
async def validation_error(_request: Request, error: RequestValidationError) -> JSONResponse:
    # Validation errors must not echo submitted credentials.
    details = [{key: item[key] for key in ("type", "loc", "msg")} for item in error.errors()]
    return JSONResponse(status_code=422, content={"detail": details})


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

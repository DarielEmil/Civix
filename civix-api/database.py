import os
from asyncio import Lock
from collections.abc import AsyncIterator
from pathlib import Path

from fastapi import HTTPException
from sqlalchemy import URL, ForeignKey, LargeBinary, event
from sqlalchemy.exc import DBAPIError
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column
from sqlalchemy.pool import NullPool

DEFAULT_DATABASE_PATH = Path(__file__).resolve().parent / "data" / "civix.sqlite3"
DATABASE_PATH = Path(os.getenv("DATABASE_PATH") or DEFAULT_DATABASE_PATH)

engine = create_async_engine(
    URL.create("sqlite+aiosqlite", database=str(DATABASE_PATH)),
    poolclass=NullPool,
    hide_parameters=True,
)
session_factory = async_sessionmaker(engine)
schema_lock = Lock()
schema_ready = False


class Base(DeclarativeBase):
    pass


class User(Base):
    __tablename__ = "users"

    id: Mapped[int] = mapped_column(primary_key=True)
    full_name: Mapped[str]
    email: Mapped[str] = mapped_column(unique=True)
    password_hash: Mapped[str]
    location: Mapped[str | None]


class AuthSession(Base):
    __tablename__ = "auth_sessions"

    token_digest: Mapped[bytes] = mapped_column(LargeBinary(32), primary_key=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("users.id", ondelete="CASCADE"))
    expires_at: Mapped[int]  # Unix timestamp in seconds


@event.listens_for(engine.sync_engine, "connect")
def enable_foreign_keys(connection, _record) -> None:
    cursor = connection.cursor()
    try:
        cursor.execute("PRAGMA foreign_keys = ON")
    finally:
        cursor.close()


async def initialize_schema() -> None:
    global schema_ready

    async with schema_lock:
        if schema_ready:
            return

        DATABASE_PATH.parent.mkdir(parents=True, exist_ok=True)
        async with engine.begin() as connection:
            # Serialize schema inspection and creation across SQLite processes.
            await connection.exec_driver_sql("BEGIN IMMEDIATE")
            await connection.run_sync(Base.metadata.create_all)
            columns = await connection.exec_driver_sql("PRAGMA table_info(users)")
            if not any(column["name"] == "location" for column in columns.mappings()):
                await connection.exec_driver_sql("ALTER TABLE users ADD COLUMN location VARCHAR")

        schema_ready = True


async def get_session() -> AsyncIterator[AsyncSession]:
    global schema_ready

    try:
        if not schema_ready:
            await initialize_schema()
        async with session_factory() as session:
            yield session
    except (OSError, DBAPIError) as error:
        schema_ready = False
        raise HTTPException(status_code=503, detail="Database unavailable") from error

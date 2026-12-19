import os
from asyncio import Lock
from collections.abc import AsyncIterator
from pathlib import Path

from fastapi import HTTPException
from sqlalchemy import URL, Float, ForeignKey, LargeBinary, UniqueConstraint, event
from sqlalchemy.dialects.sqlite import insert
from sqlalchemy.exc import DBAPIError
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column
from sqlalchemy.pool import NullPool

DEFAULT_CATEGORIES = (
    {
        "slug": "baches",
        "short_name": "Baches",
        "name": "Baches",
        "description": "Hundimientos o grietas en el pavimento",
        "icon_key": "warning",
        "background_tone": "PrimaryContainer",
        "foreground_tone": "OnPrimaryContainer",
        "sort_order": 1,
    },
    {
        "slug": "alumbrado",
        "short_name": "Alumbrado",
        "name": "Alumbrado público",
        "description": "Farola apagada, dañada o intermitente",
        "icon_key": "light",
        "background_tone": "WarningContainer",
        "foreground_tone": "OnWarningContainer",
        "sort_order": 2,
    },
    {
        "slug": "basura",
        "short_name": "Basura",
        "name": "Acumulación de basura",
        "description": "Residuos en vía pública o contenedor lleno",
        "icon_key": "trash",
        "background_tone": "TertiaryContainer",
        "foreground_tone": "OnTertiaryContainer",
        "sort_order": 3,
    },
    {
        "slug": "fugas-de-agua",
        "short_name": "Fugas de agua",
        "name": "Fugas de agua",
        "description": "Tubería rota, alcantarilla o desperdicio",
        "icon_key": "water",
        "background_tone": "PrimaryContainer",
        "foreground_tone": "OnPrimaryContainer",
        "sort_order": 4,
    },
    {
        "slug": "aceras",
        "short_name": "Aceras",
        "name": "Aceras deterioradas",
        "description": "Banqueta rota o rampas obstruidas",
        "icon_key": "walk",
        "background_tone": "SurfaceContainer",
        "foreground_tone": "OnSurface",
        "sort_order": 5,
    },
    {
        "slug": "senalizacion",
        "short_name": "Señalización",
        "name": "Señalización vial",
        "description": "Semáforo apagado o señal caída",
        "icon_key": "traffic",
        "background_tone": "SecondaryContainer",
        "foreground_tone": "OnSecondaryContainer",
        "sort_order": 6,
    },
    {
        "slug": "otros",
        "short_name": "Otros",
        "name": "Otros problemas",
        "description": "Mobiliario urbano, árboles o parques",
        "icon_key": "more",
        "background_tone": "SurfaceLow",
        "foreground_tone": "OnSurfaceVariant",
        "sort_order": 7,
    },
)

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


class Category(Base):
    __tablename__ = "categories"

    id: Mapped[int] = mapped_column(primary_key=True)
    slug: Mapped[str] = mapped_column(unique=True)
    short_name: Mapped[str]
    name: Mapped[str]
    description: Mapped[str]
    icon_key: Mapped[str]
    background_tone: Mapped[str]
    foreground_tone: Mapped[str]
    sort_order: Mapped[int]


class Incident(Base):
    __tablename__ = "incidents"

    id: Mapped[int] = mapped_column(primary_key=True)
    reference_code: Mapped[str | None] = mapped_column(unique=True)
    category_id: Mapped[int] = mapped_column(ForeignKey("categories.id"))
    reporter_id: Mapped[int] = mapped_column(ForeignKey("users.id", ondelete="CASCADE"))
    title: Mapped[str]
    description: Mapped[str]
    location: Mapped[str]
    latitude: Mapped[float | None] = mapped_column(Float)
    longitude: Mapped[float | None] = mapped_column(Float)
    status: Mapped[str]
    photo_url: Mapped[str | None]
    created_at: Mapped[int]  # Unix timestamp in seconds
    updated_at: Mapped[int]  # Unix timestamp in seconds


class IncidentUpdate(Base):
    __tablename__ = "incident_updates"

    id: Mapped[int] = mapped_column(primary_key=True)
    incident_id: Mapped[int] = mapped_column(ForeignKey("incidents.id", ondelete="CASCADE"))
    title: Mapped[str]
    description: Mapped[str]
    status: Mapped[str]
    created_at: Mapped[int]  # Unix timestamp in seconds


class IncidentConfirmation(Base):
    __tablename__ = "incident_confirmations"
    __table_args__ = (UniqueConstraint("incident_id", "user_id"),)

    incident_id: Mapped[int] = mapped_column(ForeignKey("incidents.id", ondelete="CASCADE"), primary_key=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("users.id", ondelete="CASCADE"), primary_key=True)
    created_at: Mapped[int]  # Unix timestamp in seconds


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
            await connection.execute(
                insert(Category)
                .values(list(DEFAULT_CATEGORIES))
                .on_conflict_do_nothing(index_elements=[Category.slug])
            )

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

from datetime import datetime, timezone
from time import time
from typing import Annotated, Literal

from fastapi import APIRouter, HTTPException, Query
from pydantic import BaseModel, Field, StringConstraints, model_validator
from sqlalchemy import func, select
from sqlalchemy.dialects.sqlite import insert

from auth import CurrentUser, DatabaseSession
from database import Category, Incident, IncidentConfirmation, IncidentUpdate

IncidentStatus = Literal["pending", "in_review", "in_progress", "resolved"]

router = APIRouter(tags=["incidents"])


class CategoryResponse(BaseModel):
    id: int
    slug: str
    short_name: str
    name: str
    description: str
    icon_key: str
    background_tone: str
    foreground_tone: str


class IncidentCreateRequest(BaseModel):
    category_id: int = Field(gt=0)
    title: Annotated[str, StringConstraints(strip_whitespace=True, min_length=3, max_length=140)]
    description: Annotated[str, StringConstraints(strip_whitespace=True, min_length=5, max_length=1000)]
    location: Annotated[str, StringConstraints(strip_whitespace=True, min_length=3, max_length=200)]
    latitude: float | None = Field(default=None, ge=-90.0, le=90.0)
    longitude: float | None = Field(default=None, ge=-180.0, le=180.0)

    @model_validator(mode="after")
    def validate_coordinates(self) -> "IncidentCreateRequest":
        if (self.latitude is None) != (self.longitude is None):
            raise ValueError("latitude and longitude must both be provided or both omitted")
        return self


class IncidentUpdateResponse(BaseModel):
    id: int
    title: str
    description: str
    status: IncidentStatus
    created_at: int


class IncidentSummaryResponse(BaseModel):
    id: int
    reference_code: str
    category_id: int
    category_slug: str
    category_short_name: str
    category_name: str
    category_icon_key: str
    category_background_tone: str
    category_foreground_tone: str
    title: str
    description: str
    location: str
    latitude: float | None
    longitude: float | None
    status: IncidentStatus
    photo_url: str | None
    confirmation_count: int
    confirmed_by_me: bool
    created_at: int
    updated_at: int


class IncidentDetailResponse(IncidentSummaryResponse):
    updates: list[IncidentUpdateResponse]


class ConfirmationResponse(BaseModel):
    incident_id: int
    confirmation_count: int
    confirmed_by_me: bool


def _build_summary_query(current_user_id: int):
    confirmation_counts = (
        select(
            IncidentConfirmation.incident_id.label("incident_id"),
            func.count(IncidentConfirmation.user_id).label("confirmation_count"),
        )
        .group_by(IncidentConfirmation.incident_id)
        .subquery()
    )
    user_confirmations = (
        select(IncidentConfirmation.incident_id.label("incident_id"))
        .where(IncidentConfirmation.user_id == current_user_id)
        .subquery()
    )

    return (
        select(
            Incident,
            Category,
            func.coalesce(confirmation_counts.c.confirmation_count, 0).label("confirmation_count"),
            user_confirmations.c.incident_id.is_not(None).label("confirmed_by_me"),
        )
        .join(Category, Incident.category_id == Category.id)
        .outerjoin(confirmation_counts, confirmation_counts.c.incident_id == Incident.id)
        .outerjoin(user_confirmations, user_confirmations.c.incident_id == Incident.id)
    )


def _to_summary(incident: Incident, category: Category, confirmation_count: int, confirmed_by_me: bool) -> dict:
    return {
        "id": incident.id,
        "reference_code": incident.reference_code or f"CIV-{incident.id:04d}",
        "category_id": category.id,
        "category_slug": category.slug,
        "category_short_name": category.short_name,
        "category_name": category.name,
        "category_icon_key": category.icon_key,
        "category_background_tone": category.background_tone,
        "category_foreground_tone": category.foreground_tone,
        "title": incident.title,
        "description": incident.description,
        "location": incident.location,
        "latitude": incident.latitude,
        "longitude": incident.longitude,
        "status": incident.status,
        "photo_url": incident.photo_url,
        "confirmation_count": int(confirmation_count),
        "confirmed_by_me": bool(confirmed_by_me),
        "created_at": incident.created_at,
        "updated_at": incident.updated_at,
    }


@router.get("/categories")
async def list_categories(
    database: DatabaseSession,
    _user: CurrentUser,
) -> list[CategoryResponse]:
    statement = select(Category).order_by(Category.sort_order, Category.id)
    categories = (await database.execute(statement)).scalars().all()
    return [
        CategoryResponse(
            id=item.id,
            slug=item.slug,
            short_name=item.short_name,
            name=item.name,
            description=item.description,
            icon_key=item.icon_key,
            background_tone=item.background_tone,
            foreground_tone=item.foreground_tone,
        )
        for item in categories
    ]


@router.get("/incidents")
async def list_incidents(
    database: DatabaseSession,
    user: CurrentUser,
    category_id: Annotated[int | None, Query(gt=0)] = None,
    category: Annotated[str | None, Query(min_length=1, max_length=60)] = None,
    status: IncidentStatus | None = None,
) -> list[IncidentSummaryResponse]:
    statement = _build_summary_query(user.id)
    if category_id is not None:
        statement = statement.where(Incident.category_id == category_id)
    if category is not None:
        statement = statement.where(Category.slug == category.strip().casefold())
    if status is not None:
        statement = statement.where(Incident.status == status)
    statement = statement.order_by(Incident.created_at.desc(), Incident.id.desc())

    rows = (await database.execute(statement)).all()
    return [
        IncidentSummaryResponse(**_to_summary(incident, cat, count, confirmed))
        for incident, cat, count, confirmed in rows
    ]


@router.get("/incidents/{incident_id}")
async def get_incident(
    incident_id: int,
    database: DatabaseSession,
    user: CurrentUser,
) -> IncidentDetailResponse:
    statement = _build_summary_query(user.id).where(Incident.id == incident_id)
    row = (await database.execute(statement)).one_or_none()
    if row is None:
        raise HTTPException(status_code=404, detail="Incident not found")

    incident, category, confirmation_count, confirmed_by_me = row
    updates_statement = (
        select(IncidentUpdate)
        .where(IncidentUpdate.incident_id == incident_id)
        .order_by(IncidentUpdate.created_at.desc(), IncidentUpdate.id.desc())
    )
    updates = (await database.execute(updates_statement)).scalars().all()
    summary = _to_summary(incident, category, confirmation_count, confirmed_by_me)
    return IncidentDetailResponse(
        **summary,
        updates=[
            IncidentUpdateResponse(
                id=update.id,
                title=update.title,
                description=update.description,
                status=update.status,
                created_at=update.created_at,
            )
            for update in updates
        ],
    )


@router.post("/incidents", status_code=201)
async def create_incident(
    body: IncidentCreateRequest,
    database: DatabaseSession,
    user: CurrentUser,
) -> IncidentDetailResponse:
    category = (
        await database.execute(select(Category).where(Category.id == body.category_id))
    ).scalar_one_or_none()
    if category is None:
        raise HTTPException(status_code=404, detail="Category not found")

    now = int(time())
    year = datetime.fromtimestamp(now, tz=timezone.utc).year
    incident = Incident(
        reference_code=None,
        category_id=category.id,
        reporter_id=user.id,
        title=body.title,
        description=body.description,
        location=body.location,
        latitude=body.latitude,
        longitude=body.longitude,
        status="pending",
        photo_url=None,
        created_at=now,
        updated_at=now,
    )
    database.add(incident)
    await database.flush()
    incident.reference_code = f"CIV-{year}-{incident.id:04d}"

    initial_update = IncidentUpdate(
        incident_id=incident.id,
        title="Pendiente (Reportado)",
        description="Reporte ciudadano registrado y pendiente de revisión.",
        status="pending",
        created_at=now,
    )
    database.add(initial_update)
    await database.flush()

    summary = _to_summary(incident, category, 0, False)
    update_response = IncidentUpdateResponse(
        id=initial_update.id,
        title=initial_update.title,
        description=initial_update.description,
        status=initial_update.status,
        created_at=initial_update.created_at,
    )
    await database.commit()

    return IncidentDetailResponse(
        **summary,
        updates=[update_response],
    )


@router.post("/incidents/{incident_id}/confirm")
async def confirm_incident(
    incident_id: int,
    database: DatabaseSession,
    user: CurrentUser,
) -> ConfirmationResponse:
    exists = (
        await database.execute(select(Incident.id).where(Incident.id == incident_id))
    ).scalar_one_or_none()
    if exists is None:
        raise HTTPException(status_code=404, detail="Incident not found")

    statement = (
        insert(IncidentConfirmation)
        .values(incident_id=incident_id, user_id=user.id, created_at=int(time()))
        .on_conflict_do_nothing(index_elements=[IncidentConfirmation.incident_id, IncidentConfirmation.user_id])
    )
    await database.execute(statement)
    await database.commit()

    count = (
        await database.execute(
            select(func.count(IncidentConfirmation.user_id)).where(
                IncidentConfirmation.incident_id == incident_id
            )
        )
    ).scalar_one()

    return ConfirmationResponse(
        incident_id=incident_id,
        confirmation_count=int(count),
        confirmed_by_me=True,
    )

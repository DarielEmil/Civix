from hashlib import sha256
from secrets import token_urlsafe
from time import time
from typing import Annotated, Literal
from unicodedata import normalize

from argon2 import PasswordHasher
from argon2.exceptions import InvalidHashError, VerificationError
from fastapi import APIRouter, Depends, HTTPException, Response
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from pydantic import BaseModel, EmailStr, Field, SecretStr, StringConstraints, field_validator
from sqlalchemy import select
from sqlalchemy.dialects.sqlite import insert
from sqlalchemy.ext.asyncio import AsyncSession
from starlette.concurrency import run_in_threadpool

from database import AuthSession, User, get_session

SESSION_DURATION = 24 * 60 * 60

router = APIRouter(prefix="/auth", tags=["auth"])
bearer = HTTPBearer(auto_error=False)
password_hasher = PasswordHasher()
dummy_password_hash = password_hasher.hash(token_urlsafe(32))
DatabaseSession = Annotated[AsyncSession, Depends(get_session, scope="function")]


class LoginRequest(BaseModel):
    email: EmailStr
    password: SecretStr = Field(min_length=1, max_length=128)

    @field_validator("email")
    @classmethod
    def normalize_email(cls, email: str) -> str:
        local_part, domain = email.rsplit("@", 1)
        return f"{normalize('NFC', local_part.casefold())}@{domain}"


class RegistrationRequest(LoginRequest):
    full_name: Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=120)]
    password: SecretStr = Field(min_length=8, max_length=128)
    location: Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=120)] | None = None


class PublicUser(BaseModel):
    id: int
    full_name: str
    email: str
    location: str | None


class LoginResponse(BaseModel):
    access_token: str
    token_type: Literal["bearer"] = "bearer"
    expires_in: int = SESSION_DURATION


def verify_password(password_hash: str, password: str) -> bool:
    try:
        return password_hasher.verify(password_hash, password)
    except (InvalidHashError, VerificationError):
        return False


def unauthorized() -> HTTPException:
    return HTTPException(
        status_code=401,
        detail="Invalid credentials",
        headers={"WWW-Authenticate": "Bearer"},
    )


@router.post("/register", status_code=201)
async def register(body: RegistrationRequest, database: DatabaseSession) -> PublicUser:
    password_hash = await run_in_threadpool(password_hasher.hash, body.password.get_secret_value())
    statement = (
        insert(User)
        .values(
            full_name=body.full_name,
            email=body.email,
            password_hash=password_hash,
            location=body.location,
        )
        .on_conflict_do_nothing(index_elements=[User.email])
        .returning(User.id)
    )
    user_id = (await database.execute(statement)).scalar_one_or_none()
    if user_id is None:
        raise HTTPException(status_code=409, detail="Email already registered")
    await database.commit()
    return PublicUser(id=user_id, full_name=body.full_name, email=body.email, location=body.location)


@router.post("/login")
async def login(body: LoginRequest, database: DatabaseSession, response: Response) -> LoginResponse:
    statement = select(User.id, User.password_hash).where(User.email == body.email)
    user = (await database.execute(statement)).one_or_none()
    password_hash = user.password_hash if user else dummy_password_hash
    password_matches = await run_in_threadpool(
        verify_password, password_hash, body.password.get_secret_value()
    )
    if user is None or not password_matches:
        raise unauthorized()

    token = token_urlsafe(32)
    database.add(
        AuthSession(
            token_digest=sha256(token.encode()).digest(),
            user_id=user.id,
            expires_at=int(time()) + SESSION_DURATION,
        )
    )
    await database.commit()
    response.headers["Cache-Control"] = "no-store"
    return LoginResponse(access_token=token)


async def get_current_user(
    database: DatabaseSession,
    credentials: Annotated[HTTPAuthorizationCredentials | None, Depends(bearer)],
) -> PublicUser:
    if credentials is None:
        raise unauthorized()

    statement = (
        select(User.id, User.full_name, User.email, User.location)
        .join(AuthSession)
        .where(
            AuthSession.token_digest == sha256(credentials.credentials.encode()).digest(),
            AuthSession.expires_at > int(time()),
        )
    )
    user = (await database.execute(statement)).one_or_none()
    if user is None:
        raise unauthorized()
    return PublicUser(id=user.id, full_name=user.full_name, email=user.email, location=user.location)


CurrentUser = Annotated[PublicUser, Depends(get_current_user)]


@router.get("/me")
async def me(user: CurrentUser) -> PublicUser:
    return user

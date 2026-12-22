import sqlite3
from contextlib import closing

import pytest

import auth
import database
from conftest import USER


def stored_users():
    with closing(sqlite3.connect(database.DATABASE_PATH)) as connection:
        return connection.execute("SELECT email, password_hash FROM users").fetchall()


def test_cp01_valid_registration(client):
    response = client.post("/auth/register", json=USER)

    assert response.status_code == 201
    assert response.json() == {"id": 1, "full_name": USER["full_name"], "email": USER["email"], "location": None}
    [(email, password_hash)] = stored_users()
    assert email == USER["email"]
    assert password_hash.startswith("$argon2id$")
    assert USER["password"] not in password_hash


@pytest.mark.parametrize("email", [USER["email"], "ANA@example.com"])
def test_cp02_duplicate_email(client, email):
    client.post("/auth/register", json=USER)

    response = client.post("/auth/register", json={**USER, "email": email})

    assert response.status_code == 409
    assert len(stored_users()) == 1


@pytest.mark.parametrize(
    ("field", "value"),
    [
        ("full_name", ""),
        ("full_name", "   "),
        ("email", ""),
        ("email", "ana.example.com"),
        ("password", ""),
        ("password", "corta-7"),
        ("password", "x" * 129),
    ],
)
def test_cp03_invalid_fields(client, field, value):
    response = client.post("/auth/register", json={**USER, field: value})

    assert response.status_code == 422
    assert [error["loc"] for error in response.json()["detail"]] == [["body", field]]
    # Validation errors must not echo what was submitted.
    assert all(set(error) == {"type", "loc", "msg"} for error in response.json()["detail"])
    # The rejected user was not created: a valid registration gets the first id.
    assert client.post("/auth/register", json=USER).json()["id"] == 1


def test_cp04_valid_login(client):
    client.post("/auth/register", json=USER)

    response = client.post("/auth/login", json={"email": USER["email"], "password": USER["password"]})

    assert response.status_code == 200
    assert response.json()["access_token"]
    assert response.json()["token_type"] == "bearer"
    assert response.json()["expires_in"] == 86400
    assert response.headers["cache-control"] == "no-store"


def test_cp05_wrong_credentials_are_indistinguishable(client):
    client.post("/auth/register", json=USER)

    wrong_password = client.post("/auth/login", json={"email": USER["email"], "password": "otra-clave"})
    unknown_email = client.post("/auth/login", json={"email": "nadie@example.com", "password": USER["password"]})

    assert wrong_password.status_code == unknown_email.status_code == 401
    assert wrong_password.json() == unknown_email.json() == {"detail": "Invalid credentials"}


def test_cp06_authenticated_user(client, headers):
    response = client.get("/auth/me", headers=headers)

    assert response.status_code == 200
    assert response.json() == {"id": 1, "full_name": USER["full_name"], "email": USER["email"], "location": None}


def test_cp07_missing_or_altered_token(client, headers):
    altered = {"Authorization": headers["Authorization"] + "x"}

    assert client.get("/auth/me").status_code == 401
    assert client.get("/auth/me", headers=altered).status_code == 401


def test_cp08_token_lasts_24_hours(client, sign_in, monkeypatch):
    now = 1_800_000_000
    monkeypatch.setattr(auth, "time", lambda: now)
    headers = sign_in()

    monkeypatch.setattr(auth, "time", lambda: now + 86400 - 1)
    assert client.get("/auth/me", headers=headers).status_code == 200

    monkeypatch.setattr(auth, "time", lambda: now + 86400)
    assert client.get("/auth/me", headers=headers).status_code == 401

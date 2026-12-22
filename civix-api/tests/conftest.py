import os
import tempfile
from pathlib import Path

# database.py reads DATABASE_PATH on import, so point it at a disposable file first.
_directory = tempfile.TemporaryDirectory(prefix="civix-tests-")
os.environ["DATABASE_PATH"] = str(Path(_directory.name) / "test.sqlite3")

import pytest
from fastapi.testclient import TestClient

import database
from main import app

USER = {"full_name": "Ana Prueba", "email": "ana@example.com", "password": "clave-segura-1"}


@pytest.fixture
def client():
    assert database.DATABASE_PATH.is_relative_to(_directory.name)
    for suffix in ("", "-wal", "-shm", "-journal"):
        Path(f"{database.DATABASE_PATH}{suffix}").unlink(missing_ok=True)
    database.schema_ready = False
    with TestClient(app) as test_client:
        yield test_client


@pytest.fixture
def sign_in(client):
    """Register a user, log in and return the authorization headers."""

    def _sign_in(**overrides):
        user = {**USER, **overrides}
        assert client.post("/auth/register", json=user).status_code == 201
        response = client.post("/auth/login", json={"email": user["email"], "password": user["password"]})
        assert response.status_code == 200
        return {"Authorization": f"Bearer {response.json()['access_token']}"}

    return _sign_in


@pytest.fixture
def headers(sign_in):
    return sign_in()

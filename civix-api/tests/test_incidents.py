import pytest

REPORT = {
    "category_id": 1,
    "title": "Bache en la avenida",
    "description": "Hundimiento profundo en el carril derecho",
    "location": "Av. Principal 100",
}


def create(client, headers, **overrides):
    response = client.post("/incidents", json={**REPORT, **overrides}, headers=headers)
    assert response.status_code == 201
    return response.json()


def test_cp12_create_report(client, headers):
    incident = create(client, headers)

    assert incident["status"] == "pending"
    assert incident["reference_code"].endswith(f"-{incident['id']:04d}")
    assert [update["status"] for update in incident["updates"]] == ["pending"]
    listed = client.get("/incidents", headers=headers).json()
    assert [item["id"] for item in listed] == [incident["id"]]
    assert client.get(f"/incidents/{incident['id']}", headers=headers).json() == incident


@pytest.mark.parametrize(
    "overrides",
    [{"title": "ab"}, {"description": "abcd"}, {"location": ""}, {"latitude": 18.5}, {"latitude": 91, "longitude": 0}],
)
def test_invalid_report_is_rejected(client, headers, overrides):
    response = client.post("/incidents", json={**REPORT, **overrides}, headers=headers)

    assert response.status_code == 422
    assert client.get("/incidents", headers=headers).json() == []


@pytest.mark.parametrize(
    ("method", "path"),
    [
        ("GET", "/categories"),
        ("GET", "/incidents"),
        ("GET", "/incidents/1"),
        ("POST", "/incidents"),
        ("POST", "/incidents/1/confirm"),
    ],
)
def test_cp13_reports_require_a_session(client, headers, method, path):
    create(client, headers)

    response = client.request(method, path, json=REPORT if path == "/incidents" and method == "POST" else None)

    assert response.status_code == 401


def test_cp13_other_users_can_read_reports_without_personal_data(client, headers, sign_in):
    incident = create(client, headers)
    other = sign_in(email="luis@example.com", full_name="Luis Prueba")

    response = client.get(f"/incidents/{incident['id']}", headers=other)

    assert response.status_code == 200
    assert "ana@example.com" not in response.text
    assert "Ana Prueba" not in response.text


def test_filters(client, headers):
    pothole = create(client, headers, category_id=1)
    lighting = create(client, headers, category_id=2)

    def ids(query):
        return [item["id"] for item in client.get(f"/incidents?{query}", headers=headers).json()]

    assert ids("category_id=1") == [pothole["id"]]
    assert ids("category=alumbrado") == [lighting["id"]]
    assert ids("status=pending") == [lighting["id"], pothole["id"]]
    assert ids("status=resolved") == []
    assert client.get("/incidents?status=unknown", headers=headers).status_code == 422


def test_missing_resources(client, headers):
    assert client.get("/incidents/999", headers=headers).status_code == 404
    assert client.post("/incidents/999/confirm", headers=headers).status_code == 404
    assert client.post("/incidents", json={**REPORT, "category_id": 999}, headers=headers).status_code == 404


def test_confirmation_counts_once_per_user(client, headers, sign_in):
    path = f"/incidents/{create(client, headers)['id']}/confirm"
    other = sign_in(email="luis@example.com")

    counts = [client.post(path, headers=who).json()["confirmation_count"] for who in (headers, headers, other)]

    assert counts == [1, 1, 2]

FROM alpine:3.23 AS sqlite
RUN apk add --no-cache sqlite
CMD ["sqlite3"]

FROM python:3.14-slim AS api
WORKDIR /app
COPY requirements.txt .
RUN python -m pip install --no-cache-dir -r requirements.txt
COPY main.py auth.py database.py incidents.py ./
CMD ["python", "-m", "uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]

# Build context is the repository root so the shared db/schema.sql can be copied in.
FROM python:3.12-slim
WORKDIR /app
COPY pipeline/pyproject.toml pipeline/
COPY pipeline/lattice_pipeline pipeline/lattice_pipeline
RUN pip install --no-cache-dir ./pipeline
COPY db/schema.sql db/schema.sql
ENTRYPOINT ["python", "-m", "lattice_pipeline"]

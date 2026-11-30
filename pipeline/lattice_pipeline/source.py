"""Download StatsBomb open data, keeping a local copy so each file is fetched once."""

import json
import urllib.request
from pathlib import Path
from typing import Any

BASE_URL = "https://raw.githubusercontent.com/statsbomb/open-data/master/data"


class OpenDataSource:
    def __init__(self, cache_dir: Path, base_url: str = BASE_URL, timeout: float = 30.0):
        self.cache_dir = cache_dir
        self.base_url = base_url.rstrip("/")
        self.timeout = timeout

    def _get(self, relative_path: str) -> Any:
        cached = self.cache_dir / relative_path
        if cached.exists():
            return json.loads(cached.read_text(encoding="utf-8"))

        url = f"{self.base_url}/{relative_path}"
        request = urllib.request.Request(url, headers={"User-Agent": "lattice-pipeline"})
        with urllib.request.urlopen(request, timeout=self.timeout) as response:
            body = response.read().decode("utf-8")

        cached.parent.mkdir(parents=True, exist_ok=True)
        cached.write_text(body, encoding="utf-8")
        return json.loads(body)

    def competitions(self) -> list[dict[str, Any]]:
        return self._get("competitions.json")

    def matches(self, competition_id: int, season_id: int) -> list[dict[str, Any]]:
        return self._get(f"matches/{competition_id}/{season_id}.json")

    def events(self, match_id: int) -> list[dict[str, Any]]:
        return self._get(f"events/{match_id}.json")

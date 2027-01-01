import csv
import json
import re
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

API = "https://en.wikipedia.org/w/api.php"
SEASON = 2025
ARTICLES_PER_REQUEST = 25
SECONDS_BETWEEN_REQUESTS = 5
STATISTICS_PER_ROW = 11
COLUMNS = {"Minutes": 2, "FieldGoalPercentage": 3, "Rebounds": 6, "Assists": 7, "Steals": 8, "Blocks": 9, "Points": 10}
TEAMS = [
    "Atlanta Hawks", "Boston Celtics", "Brooklyn Nets", "Charlotte Hornets", "Chicago Bulls",
    "Cleveland Cavaliers", "Dallas Mavericks", "Denver Nuggets", "Detroit Pistons", "Golden State Warriors",
    "Houston Rockets", "Indiana Pacers", "Los Angeles Clippers", "Los Angeles Lakers", "Memphis Grizzlies",
    "Miami Heat", "Milwaukee Bucks", "Minnesota Timberwolves", "New Orleans Pelicans", "New York Knicks",
    "Oklahoma City Thunder", "Orlando Magic", "Philadelphia 76ers", "Phoenix Suns", "Portland Trail Blazers",
    "Sacramento Kings", "San Antonio Spurs", "Toronto Raptors", "Utah Jazz", "Washington Wizards",
]


def request_json(parameters):
    request = urllib.request.Request(
        API,
        data=urllib.parse.urlencode(parameters).encode(),
        headers={"User-Agent": "nba-statistics-sample/1.0 (python-urllib)"},
    )
    while True:
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                return json.load(response)
        except urllib.error.HTTPError as error:
            if error.code not in (429, 503):
                raise
            time.sleep(int(error.headers.get("Retry-After") or 30) + 1)


def download_articles(titles):
    for start in range(0, len(titles), ARTICLES_PER_REQUEST):
        answer = request_json({
            "action": "query", "format": "json", "formatversion": 2, "redirects": 1, "prop": "revisions",
            "rvprop": "ids|content", "rvslots": "main", "titles": "|".join(titles[start:start + ARTICLES_PER_REQUEST]),
        })
        for page in answer["query"]["pages"]:
            if "revisions" in page:
                revision = page["revisions"][0]
                yield page["title"], revision["revid"], revision["slots"]["main"]["content"]
        time.sleep(SECONDS_BETWEEN_REQUESTS)


def read_player_titles(roster):
    for template in re.findall(r"\{\{\s*player2?\s*\|(.*?)\}\}", roster, re.DOTALL | re.IGNORECASE):
        pairs = (field.partition("=") for field in template.split("|"))
        fields = {name.strip(): value.strip() for name, _, value in pairs}
        name = f"{fields.get('first', '')} {fields.get('last', '')}".strip()
        yield f"{name} ({fields['dab']})" if fields.get("dab") else name


def read_first_statistics_table(article):
    start = article.find("{{NBA player statistics start")
    if start < 0:
        return ""
    ends = [article.find("\n|}", start), article.lower().find("{{s-end", start)]
    return article[start:min((end for end in ends if end > 0), default=len(article))]


def read_number(cell):
    text = re.sub(r"<ref.*?(/>|</ref>)", "", cell, flags=re.DOTALL)
    if "{{" in text:
        return 0.0
    number = re.search(r"\d*\.?\d+", re.sub(r"['*†‡,\s]", "", text.rsplit("|", 1)[-1]))
    return float(number[0]) if number else 0.0


def read_season_rows(article):
    season = None
    for row in re.split(r"\n\|-[^\n]*", read_first_statistics_table(article)):
        season_cell = re.search(r"\{\{\s*nbay\s*\|\s*(\d{4})", row, re.IGNORECASE)
        if season_cell:
            season = int(season_cell[1])
        elif "colspan" in row:
            season = None
        cells = row.rpartition("\n|")[2].split("||")
        if season == SEASON and len(cells) >= STATISTICS_PER_ROW:
            yield [read_number(cell) for cell in cells[-STATISTICS_PER_ROW:]]


def summarize(title, revision, rows):
    games = sum(row[0] for row in rows)
    averages = {
        name: round(sum(row[0] * row[position] for row in rows) / games, 3) for name, position in COLUMNS.items()
    }
    return {"Player": title.split(" (")[0], "Revision": revision, "Games": int(games), **averages}


def main():
    rosters = download_articles([f"Template:{team} roster" for team in TEAMS])
    titles = sorted({title for _, _, roster in rosters for title in read_player_titles(roster)})
    players = []
    for title, revision, article in download_articles(titles):
        rows = list(read_season_rows(article))
        if sum(row[0] for row in rows) > 0:
            players.append(summarize(title, revision, rows))
    players.sort(key=lambda player: (player["Player"], player["Revision"]))
    with open(Path(__file__).parent / "players.csv", "w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, players[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(players)
    print(f"{len(players)} players")


if __name__ == "__main__":
    main()

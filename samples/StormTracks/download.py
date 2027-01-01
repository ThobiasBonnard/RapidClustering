import urllib.request
from pathlib import Path

SOURCE = "https://www.nhc.noaa.gov/data/hurdat/hurdat2-1851-2025-092326.txt"
FIRST_YEAR = 1991
REGULAR_TIMES = {"0000", "0600", "1200", "1800"}
TROPICAL_STATUSES = {"TD", "TS", "HU", "SD", "SS"}
TROPICAL_STORM_KNOTS = 34
SMALLEST_NUMBER_OF_POSITIONS = 4


def read_storms(text):
    lines = iter(text.splitlines())
    for header in lines:
        identifier, name, row_count = [field.strip() for field in header.split(",")][:3]
        rows = [[field.strip() for field in next(lines).split(",")] for _ in range(int(row_count))]
        yield identifier, name, [row for row in rows if row[3] in TROPICAL_STATUSES]


def signed_degrees(text):
    degrees = float(text[:-1])
    return f"{-degrees if text[-1] in 'SW' else degrees:g}"


def main():
    with urllib.request.urlopen(SOURCE, timeout=60) as response:
        text = response.read().decode("ascii")
    output = ["Id,Name,Start,MaxWindInKnots,HitLand,Track"]
    for identifier, name, rows in read_storms(text):
        track = [row for row in rows if row[1] in REGULAR_TIMES]
        max_wind = max((int(row[6]) for row in rows), default=0)
        if (int(identifier[4:]) < FIRST_YEAR or max_wind < TROPICAL_STORM_KNOTS
                or len(track) < SMALLEST_NUMBER_OF_POSITIONS):
            continue
        day = track[0][0]
        hit_land = any(row[2] == "L" for row in rows)
        positions = " ".join(f"{signed_degrees(row[4])} {signed_degrees(row[5])}" for row in track)
        output.append(
            f"{identifier},{name.title()},{day[:4]}-{day[4:6]}-{day[6:]},{max_wind},{str(hit_land).lower()},{positions}")
    path = Path(__file__).parent / "storms.csv"
    path.write_text("\n".join(output) + "\n")
    print(f"{len(output) - 1} storms")


if __name__ == "__main__":
    main()

"""Turns takvimi.sqlite into shared/data/prayer-times.json, used by the Windows and iOS apps.

The table in the database follows the summer time dates of one fixed year (31 March to
26 October). The real dates move every year, so everything is stored here in winter time
and each app adds the summer hour on the days it really applies.

Run:  python tools/build_data.py
"""
import datetime
import json
import sqlite3
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
COLUMNS = ["imsaku", "lindja_diellit", "dreka", "ikindia", "akshami", "jacia"]
SUMMER_FIRST, SUMMER_LAST = (3, 31), (10, 26)
# Two cells in the table are exactly one hour too early compared to the days around them.
HOUR_TOO_EARLY = {("03-29", "ikindia"), ("03-30", "lindja_diellit")}


def minutes(text):
    hours, mins = text.strip().split(":")
    return int(hours) * 60 + int(mins)


def main():
    db = sqlite3.connect(ROOT / "takvimi.sqlite")
    days = {}
    for data, *values in db.execute(f"select data, {', '.join(COLUMNS)} from kosova"):
        day, month, _ = data.strip().split("-")
        key = f"{month}-{day}"
        summer = SUMMER_FIRST <= (int(month), int(day)) <= SUMMER_LAST
        row = []
        for column, value in zip(COLUMNS, values):
            mins = minutes(value) - (60 if summer else 0)
            if (key, column) in HOUR_TOO_EARLY:
                mins += 60
            row.append(mins)
        days[key] = row

    # The database has no 29 February, so it sits between the days around it.
    days["02-29"] = [(a + b) // 2 for a, b in zip(days["02-28"], days["03-01"])]
    days = dict(sorted(days.items()))

    check(days)
    out = ROOT / "shared" / "data" / "prayer-times.json"
    lines = ",\n".join(f'  "{key}": {json.dumps(row)}' for key, row in days.items())
    out.write_text("{\n" + lines + "\n}\n", encoding="utf-8")
    print(f"{out.relative_to(ROOT)}: {len(days)} days")


def check(days):
    assert len(days) == 366
    date, previous = datetime.date(2016, 1, 1), None
    while date.year == 2016:
        row = days[date.strftime("%m-%d")]
        assert all(a < b for a, b in zip(row, row[1:])), f"{date}: times out of order {row}"
        if previous:
            for column, a, b in zip(COLUMNS, previous, row):
                assert abs(a - b) <= 4, f"{date} {column}: jumps {b - a} min"
        previous, date = row, date + datetime.timedelta(days=1)


if __name__ == "__main__":
    main()

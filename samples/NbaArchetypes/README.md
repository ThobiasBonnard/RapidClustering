# NBA player archetypes

This demo gives a playing style to 428 NBA players with [`RapidClustering.KMedoids`](../../src/RapidClustering.KMedoids/README.md). Each style is represented by a real player, its medoid: the one whose statistics are the closest to the rest of the group.

![A map of the 428 players for each style](styles.svg)

## Run it

You need the .NET 10 SDK. From the root of the repository:

```sh
dotnet run --project samples/NbaArchetypes
```

It prints every player of each style. To look for one player, by any part of the name:

```sh
dotnet run --project samples/NbaArchetypes -- Wembanyama
```

```text
Victor Wembanyama, 1,869 minutes
  Style:        like Neemias Queta (high field goal percentage, high rebounds, high blocks, low assists, low steals)
  Most similar: Alex Sarr, Chet Holmgren, Anthony Davis, Donovan Clingan, Jay Huff
```

To draw the map again, use `-- --map styles.svg`.

## Result

| Medoid | In short | Players | Style | Also in the group |
|---|---|---|---|---|
| **Franz Wagner** | Scorers | 50 | high points | Jaylen Brown, Kevin Durant, Kawhi Leonard, Anthony Edwards |
| **Brandon Williams** | Playmakers | 69 | high assists, low rebounds, high points | Luka Dončić, Shai Gilgeous-Alexander, Tyrese Maxey, Donovan Mitchell |
| **Onyeka Okongwu** | Versatile bigs | 83 | high rebounds, high blocks | Karl-Anthony Towns, Alperen Şengün, Bam Adebayo, Scottie Barnes |
| **Devin Vassell** | Wings in a supporting role | 131 | low rebounds, low field goal percentage, low blocks, low steals | Jabari Smith Jr., V. J. Edgecombe, Mikal Bridges, Toumani Camara |
| **Neemias Queta** | Rim protectors | 39 | high field goal percentage, high rebounds, high blocks, low assists, low steals | Victor Wembanyama, Jalen Duren, Chet Holmgren, Donovan Clingan |
| **Jake LaRavia** | Ball thieves | 56 | high steals, low points | OG Anunoby, Reed Sheppard, Dyson Daniels, Ausar Thompson |

The names in the second column were chosen by hand. The program prints the rest.

A group is a style, not a level: Brandon Williams represents the playmakers for having the most typical statistics, not the best ones.

## How it works

**Players.** Everyone who was in an NBA team on 2027-01-01 and played in the 2025-26 regular season. Rookies and players who missed that whole season are not there.

**Statistics.** Points, rebounds, assists, steals and blocks per 36 minutes, and the field goal percentage. Counting per 36 minutes compares styles instead of playing time. The three-point percentage is left out, because the source does not give the number of attempts: a player with 1 shot made out of 2 would look like a great shooter.

**Playing time.** With 24 minutes in the whole season, Norchad Omier scored 25 points per 36 minutes, as much as a star. That says little, so the statistics of each player are mixed with the average of the league. A player with 250 minutes counts for half, and a player with 2,000 minutes for 89%. The 37 players below 250 minutes have a `*` in the results.

**Styles first, then everyone.** The styles are found with the 269 players who have at least 1,000 minutes, so that a medoid is always a regular player. `FindCluster` then puts each of the 428 players in the nearest style.

**Scale.** With `ScaleFeatures`, points do not count more than blocks.

**Number of styles.** `MedoidSilhouette` goes from 0 to 1, and higher means better separated groups. Here it barely changes, so it does not decide alone:

| Styles | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|
| Score | 0.289 | 0.345 | 0.354 | 0.334 | **0.329** | 0.326 | 0.333 | 0.328 | 0.325 |
| Players who keep their style | | 87% | 75% | 96% | **90%** | 84% | 76% | 71% | 70% |

The second row was measured apart. It tells how many players keep the same style when a regular player has at least 700, 800, and up to 1,300 minutes. With 10 styles, Wembanyama, Holmgren and Mobley get their own group, which is tempting, but almost one player in three changes group with the limit. The demo uses 6, the largest number that keeps 90% of them.

## Limits

- **The styles overlap.** They summarize the league, they are not separate families. Victor Wembanyama and Rudy Gobert are in the same group, although one scores much more than the other. The list of similar players is more precise than the style.
- **The choices matter.** With another limit for the regular players, 83% to 100% of the players keep the same style. With 100 or 500 minutes instead of 250 for the playing time, 96% or 97% do.
- **Six statistics do not describe a player.** Shooting from far away, defense without steals or blocks, and the role in the team are not there.

## Data

`players.csv` comes from the career statistics tables of the [English Wikipedia](https://en.wikipedia.org) articles of 428 players, written by Wikipedia contributors. It is available under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), not under the MIT license of the code. The map is made from it, so it has the same license.

- `Revision` is the version of the article that was read. Open `https://en.wikipedia.org/w/index.php?oldid=<Revision>` to see it with its authors.
- When a player changed teams during the season, the rows were merged into one average, weighted by the number of games. For the field goal percentage, this is an approximation.

To download the data again, with Python 3 and no other package:

```sh
python samples/NbaArchetypes/download.py
```

It takes a few minutes, because it waits between requests to spare Wikipedia. The rosters change, so the players and the groups may change too.

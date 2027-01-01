# NBA player archetypes

This demo groups NBA players by playing style with [`RapidClustering.KMedoids`](../../src/RapidClustering.KMedoids/README.md). Each group is represented by a real player, its medoid: the one whose style is the closest to the rest of the group.

## Run it

You need the .NET 10 SDK. From the root of the repository:

```sh
dotnet run --project samples/NbaArchetypes
```

## Result

| Medoid | In short | Players | Style | Also in the group |
|---|---|---|---|---|
| **Austin Reaves** | Scorers | 40 | high points, high assists | Luka Dončić, Shai Gilgeous-Alexander, Jaylen Brown, Kevin Durant |
| **Santi Aldama** | Versatile bigs | 50 | high rebounds, high blocks | Paolo Banchero, Karl-Anthony Towns, Cooper Flagg, Alperen Şengün |
| **Javon Small** | Playmakers | 39 | high assists, low blocks, low rebounds | Jalen Johnson, De'Aaron Fox, Ryan Rollins, Derrick White |
| **Devin Vassell** | Wings in a supporting role | 85 | low rebounds, low steals, low blocks, low field goal percentage | Kon Knueppel, Miles Bridges, Saddiq Bey, Jabari Smith Jr. |
| **Neemias Queta** | Rim protectors | 33 | high field goal percentage, high blocks, high rebounds, low assists | Victor Wembanyama, Jalen Duren, Chet Holmgren, Donovan Clingan |
| **Jake LaRavia** | Ball thieves | 42 | high steals, low points | OG Anunoby, Reed Sheppard, Ausar Thompson, Kelly Oubre Jr. |

The names in the second column were chosen by hand. The program prints the rest.

A group is a style, not a level: Javon Small represents the playmakers for having the most typical statistics, not the best ones. The averages are per 36 minutes.

The styles overlap, so the limits between groups are not sharp. For example, Victor Wembanyama and Rudy Gobert are in the same group, although one scores much more than the other.

## How it works

**Players.** The 289 players of the 2025-26 regular season with at least 41 games and 15 minutes per game, among those who were in an NBA team when the data was downloaded, on 2027-01-01.

**Statistics.** Points, rebounds, assists, steals and blocks per 36 minutes, and the field goal percentage. Counting per 36 minutes compares styles instead of playing time. The three-point percentage is left out, because the source does not give the number of attempts: a player with 1 shot made out of 2 would look like a great shooter.

**Scale.** Each statistic is scaled to a mean of 0 and a standard deviation of 1, so that points do not count more than blocks. The distance is `VectorDistance.Euclidean`.

**Number of groups.** The demo prints the average silhouette for 2 to 10 groups. It goes from -1 to 1, and higher means better separated groups:

| Groups | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|
| Silhouette | 0.269 | 0.230 | 0.219 | 0.202 | **0.201** | 0.186 | 0.140 | 0.158 | 0.121 |

The best value is for 2 groups, but they only separate the bigs, who play close to the basket, from the others. Going from 5 to 6 groups costs almost nothing, and the value falls after 7. The demo uses 6, to show as many styles as possible before that.

**Search.** The demo runs k-medoids with 20 seeds and keeps the smallest total distance.

## Data

`players.csv` comes from the career statistics tables of the [English Wikipedia](https://en.wikipedia.org) articles of 428 players, written by Wikipedia contributors. It is available under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), not under the MIT license of the code.

- `Revision` is the version of the article that was read. Open `https://en.wikipedia.org/w/index.php?oldid=<Revision>` to see it with its authors.
- When a player changed teams during the season, the rows were merged into one average, weighted by the number of games. For the field goal percentage, this is an approximation.

To download the data again, with Python 3 and no other package:

```sh
python samples/NbaArchetypes/download.py
```

It takes a few minutes, because it waits between requests to spare Wikipedia. The rosters change, so the players and the groups may change too.

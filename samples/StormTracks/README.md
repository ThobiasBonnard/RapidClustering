# Atlantic storm tracks

This sample analyzes 511 Atlantic storms with both packages. It answers three questions:

1. **Where do storms form?** [`RapidClustering.Hdbscan`](../../src/RapidClustering.Hdbscan/README.md) finds the areas by itself, and leaves out the storms that formed elsewhere.
2. **Which routes do they follow?** [`RapidClustering.KMedoids`](../../src/RapidClustering.KMedoids/README.md) groups whole tracks, and represents each route by a real storm.
3. **Which routes do the storms of each area take?** The two results are combined.

The same steps work on other data made of paths or events, such as deliveries, visits to a website or the movements of a machine.

## Run it

You need the .NET 10 SDK. From the root of the repository:

```sh
dotnet run --configuration Release --project samples/StormTracks
```

## Result

The names in the first column of each table were chosen by hand. The program prints the rest.

### Where storms form

| Area | Center | Storms | Hurricanes | Major hurricanes | Hit land | Busiest month |
|---|---|---|---|---|---|---|
| Between Africa and the Caribbean | 13°N 38°W | 155 | 59% | 37% | 35% | September (41%) |
| Gulf of Mexico | 23°N 92°W | 55 | 22% | 4% | 95% | September (31%) |
| Western Caribbean | 16°N 83°W | 50 | 72% | 38% | 94% | October (40%) |
| Off the southeastern United States | 30°N 76°W | 45 | 24% | 2% | 44% | July (31%) |
| Elsewhere | | 206 | 50% | 17% | 37% | September (31%) |

Storms from the Gulf of Mexico nearly all hit land, but few of them become hurricanes. Storms from the western Caribbean hit land as often, and 72% of them become hurricanes.

### Which routes they follow

| Route | Typical storm | Storms | Hurricanes | Major hurricanes | Hit land | Busiest month |
|---|---|---|---|---|---|---|
| Gulf of Mexico and western Caribbean | Karen 2013 | 149 | 46% | 18% | 94% | September (23%) |
| Along North America | Nicole 2004 | 144 | 42% | 10% | 28% | September (24%) |
| West, towards the Caribbean islands | Fiona 2010 | 111 | 53% | 35% | 51% | August (41%) |
| Curve to the north in the open ocean | Kirk 2024 | 107 | 63% | 34% | 11% | September (51%) |

### Which routes the storms of each area take

| Area | Routes |
|---|---|
| Between Africa and the Caribbean | 57% like Fiona 2010, 39% like Kirk 2024 |
| Gulf of Mexico | 98% like Karen 2013 |
| Western Caribbean | 94% like Karen 2013 |
| Off the southeastern United States | 76% like Nicole 2004, 24% like Karen 2013 |

A storm that forms between Africa and the Caribbean has two likely routes. About half of the storms of the first one hit land, against 11% for the second.

## How it works

**Areas.** HDBSCAN groups the first position of each storm, with the distance along the surface of the Earth. An area needs at least 20 storms, and `MinSamples` is 10.

**Distance between two tracks.** Tracks have different lengths, so they cannot be compared position by position. The sample uses the discrete Fréchet distance: both storms are followed from start to end, each at its own pace, and the distance is the largest gap between them along the way, for the best choice of paces. It is in kilometers.

**Distances computed once.** k-medoids is run 50 times for each number of routes. The distances between tracks are slow to compute, so the sample stores them first and clusters the numbers of the storms.

**Number of routes.** More routes always bring the storms closer to their typical storm. The sample also counts how many of the 50 attempts, which start from different random routes, find the best result:

| Routes | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|
| Average distance to the typical storm (km) | 1981 | 1696 | **1542** | 1423 | 1339 | 1273 | 1218 |
| Attempts that find them | 50 | 50 | **46** | 20 | 4 | 40 | 3 |

With 5, 6 or 8 routes, most attempts end with other routes that are almost as good, so the choice between them is arbitrary. The sample uses 4, the largest number before that. With 7, the routes are stable too, and more detailed.

## Limits

- **The routes overlap.** A storm is on average 1,542 km away from its typical storm, at the largest gap. The routes summarize the data, they are not separate families.
- **The areas depend on the settings.** The same four areas appear with at least 15 to 40 storms per area. With `MinSamples` at 15 or more, the three areas close to America become one.
- **40% of the storms are in no area.** They formed in places where storms are too scattered.
- **A route says nothing about causes.** For example, strong storms last longer, so they have longer tracks.
- **This is not a forecast.** The sample describes past storms only.

## Data

`storms.csv` is made from [HURDAT2](https://www.nhc.noaa.gov/data/#hurdat), the record of Atlantic storms of the National Hurricane Center of the United States. It is [in the public domain](https://www.weather.gov/disclaimer). This file is a modified extract, not an official product of NOAA.

It keeps:

- The storms of 1991 to 2025 that reached at least 34 knots, the speed of a tropical storm. Before 1991, landfalls were not recorded for every year.
- One position every 6 hours, while the storm was tropical or subtropical. Storms with fewer than 4 positions are left out.
- The maximum wind, and whether the center crossed a coast during that time. A hurricane has winds of at least 64 knots, and a major hurricane at least 96.

To build the file again, with Python 3 and no other package:

```sh
python samples/StormTracks/download.py
```

## Papers

- T. Eiter, H. Mannila, [Computing Discrete Fréchet Distance](https://www.kr.tuwien.ac.at/staff/eiter/et-archive/files/cdtr9464.pdf), 1994: the distance between two tracks
- C. W. Landsea, J. L. Franklin, [Atlantic Hurricane Database Uncertainty and Presentation of a New Database Format](https://doi.org/10.1175/MWR-D-12-00254.1), 2013: the data

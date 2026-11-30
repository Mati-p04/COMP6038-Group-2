# Talk to Stats Columns and Outlier Demo

## Run the scene

1. Add this repository folder in Unity Hub and open it with Unity 6000.3.23f1.
2. In the Project window, open `Assets/Scenes/Columns_Weiguo.unity`.
3. Enter Play Mode. The Game view should show 142 Gapminder 2007 records.

## Reproduce the test results

| Action | Expected result |
| --- | --- |
| With all continents visible, select **Population** and click **Highlight outliers**. | 15 of 142 records are flagged and highlighted. |
| Click **Clear highlight**. | Original continent colours return. Population and all 142 records stay visible. |
| Select **Europe** and click **Highlight outliers**. | 5 of 30 European records are flagged and highlighted. |
| With the European results highlighted, select **Asia**. | 33 Asian records are shown and the previous highlights and count clear. |
| Click **Highlight outliers** and then **Reset**. | All 142 records and the life expectancy metric return. Highlights and the count clear. |

The chart also supports GDP per capita, continent filtering and clicking a country column to inspect its value. The outlier calculation uses the 1.5 × IQR rule on the current metric and visible records, with quartiles computed by the median of each half.

The manual results were recorded in the Windows Unity Editor for this scene on 30 November 2026. The table covers desktop interactions within the Columns scene.

## Contributions

- The `WeiguoCountryColumns`, `WeiguoColumnsDemo` and `WeiguoColumnsOutlierBridge` scripts were initially developed with AI assistance and are labelled in source.
- The CSV and `DavisCsvPreview` are from the team's `original/feature/davis` branch. `CountryOutlierHighlighter` is from the `zzy` branch. These files and their Unity metadata are included as scene dependencies.

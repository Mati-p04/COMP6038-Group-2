using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Desktop navigation and direct data controls for the Talk to Stats chart.
/// Loads the 2007 Gapminder subset from Resources/gapminder_2007_subset.csv.
/// </summary>
public sealed class ControlsModule : MonoBehaviour
{
    private const float MinCameraDistance = 5f;
    private const float MaxCameraDistance = 32f;
    private const int GridColumns = 12;
    private const float GridSpacing = 1.1f;
    private const float MinBarHeight = 0.65f;
    private const float MaxBarHeight = 5.8f;

    private static readonly string[] ContinentOptions = { "All", "Africa", "Americas", "Asia", "Europe", "Oceania" };
    private static readonly string[] HeightOptions = { "Life exp.", "GDP / cap.", "Population" };
    private static readonly Dictionary<string, Color> ContinentColors = new Dictionary<string, Color>
    {
        { "Africa", new Color(0.91f, 0.43f, 0.25f) },
        { "Americas", new Color(0.62f, 0.43f, 0.88f) },
        { "Asia", new Color(0.08f, 0.68f, 0.65f) },
        { "Europe", new Color(0.30f, 0.52f, 0.91f) },
        { "Oceania", new Color(0.91f, 0.68f, 0.22f) }
    };

    private readonly List<CountryData> countries = new List<CountryData>();
    private readonly List<ChartItem> chartItems = new List<ChartItem>();
    private readonly Dictionary<string, Material> continentMaterials = new Dictionary<string, Material>();

    private Camera viewCamera;
    private Vector3 focusPoint;
    private float yaw;
    private float pitch = 14f;
    private float cameraDistance = 22f;
    private int continentFilterIndex;
    private int heightMetricIndex;
    private ChartItem selectedItem;
    private string interactionStatus = "Ready";
    private string dataLoadError;

    private static GUIStyle headerStyle;
    private static GUIStyle subtitleStyle;
    private static GUIStyle bodyStyle;
    private static GUIStyle smallStyle;

    private sealed class CountryData
    {
        public string Country;
        public int Year;
        public long Population;
        public string Continent;
        public float LifeExpectancy;
        public float GdpPerCapita;
    }

    private sealed class ChartItem
    {
        public CountryData Data;
        public GameObject GameObject;
        public Renderer Renderer;
        public Color BaseColor;
    }

    private void Start()
    {
        viewCamera = GetComponent<Camera>();
        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera == null)
        {
            Debug.LogError("ControlsModule needs a Camera on the same GameObject or tagged MainCamera.");
            enabled = false;
            return;
        }

        focusPoint = new Vector3((GridColumns - 1) * GridSpacing * 0.5f, 0f, (GridColumns - 1) * GridSpacing * 0.5f);
        if (!LoadCountries())
            return;

        CreateCountryChart();
        ApplyCamera();
    }

    private void Update()
    {
        if (Mouse.current == null || Keyboard.current == null || viewCamera == null)
            return;

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * 0.22f;
            pitch = Mathf.Clamp(pitch - delta.y * 0.18f, -5f, 65f);
            interactionStatus = "Orbiting the chart";
        }

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            cameraDistance = Mathf.Clamp(cameraDistance - scroll * 0.01f, MinCameraDistance, MaxCameraDistance);
            interactionStatus = "Zoom adjusted";
        }

        Vector3 forward = viewCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = viewCamera.transform.right;
        right.y = 0f;
        right.Normalize();
        float moveSpeed = (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? 8f : 4f) * Time.deltaTime;
        Vector3 movement = Vector3.zero;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) movement += forward;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) movement -= forward;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) movement += right;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) movement -= right;
        if (keyboard.eKey.isPressed) movement += Vector3.up;
        if (keyboard.qKey.isPressed) movement -= Vector3.up;
        if (movement.sqrMagnitude > 0f)
        {
            focusPoint += movement.normalized * moveSpeed;
            interactionStatus = "Moving through the chart";
        }

        if (mouse.middleButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            focusPoint += (-viewCamera.transform.right * delta.x - viewCamera.transform.up * delta.y) * (cameraDistance * 0.0015f);
            interactionStatus = "Panning the chart";
        }

        if (mouse.leftButton.wasPressedThisFrame && !PointerIsOnPanel(mouse.position.ReadValue()))
            InspectAtPointer(mouse.position.ReadValue());

        if (keyboard.rKey.wasPressedThisFrame)
            ResetView();

        ApplyCamera();
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(16f, 16f, 354f, 520f), GUIContent.none);
        GUILayout.BeginArea(new Rect(30f, 27f, 326f, 496f));
        GUILayout.Label("TALK TO STATS  /  CONTROLS", HeaderStyle());
        GUILayout.Label("Gapminder 2007  •  " + countries.Count + " countries", SubtitleStyle());
        GUILayout.Space(8f);

        GUILayout.Label("HEIGHT BY", SubtitleStyle());
        int nextMetric = GUILayout.SelectionGrid(heightMetricIndex, HeightOptions, 3, GUILayout.Height(30f));
        if (nextMetric != heightMetricIndex)
        {
            heightMetricIndex = nextMetric;
            RemapHeights();
            interactionStatus = "Height mapped to " + HeightOptions[heightMetricIndex];
        }

        GUILayout.Space(6f);
        GUILayout.Label("FILTER BY CONTINENT", SubtitleStyle());
        int nextContinent = GUILayout.SelectionGrid(continentFilterIndex, ContinentOptions, 3, GUILayout.Height(56f));
        if (nextContinent != continentFilterIndex)
        {
            continentFilterIndex = nextContinent;
            ApplyContinentFilter();
            interactionStatus = continentFilterIndex == 0 ? "Showing all continents" : "Showing " + ContinentOptions[continentFilterIndex];
        }

        GUILayout.Label("Visible: " + VisibleCountryCount() + " / " + countries.Count, SmallStyle());
        if (GUILayout.Button("Reset view and filters", GUILayout.Height(30f)))
            ResetView();

        GUILayout.Space(7f);
        GUILayout.Label("STATUS", SubtitleStyle());
        GUILayout.Label(interactionStatus, BodyStyle());
        GUILayout.Label("SELECTED COUNTRY", SubtitleStyle());
        GUILayout.Label(SelectedCountryDetails(), BodyStyle(), GUILayout.MinHeight(85f));
        if (!string.IsNullOrEmpty(dataLoadError))
            GUILayout.Label(dataLoadError, SmallStyle());

        GUILayout.Space(6f);
        GUILayout.Label("RIGHT DRAG  Orbit    •    MIDDLE DRAG  Pan", SmallStyle());
        GUILayout.Label("SCROLL  Zoom    •    WASD / Arrows  Move", SmallStyle());
        GUILayout.Label("Q / E  Down / up    •    R  Reset", SmallStyle());
        GUILayout.Label("Click a column to inspect its country values.", SmallStyle());
        GUILayout.EndArea();
    }

    private bool LoadCountries()
    {
        TextAsset csv = Resources.Load<TextAsset>("gapminder_2007_subset");
        if (csv == null)
        {
            dataLoadError = "Data file missing: Resources/gapminder_2007_subset.csv";
            Debug.LogError(dataLoadError);
            return false;
        }

        using (StringReader reader = new StringReader(csv.text))
        {
            string headerLine = reader.ReadLine();
            if (string.IsNullOrEmpty(headerLine))
            {
                dataLoadError = "The Gapminder CSV is empty.";
                Debug.LogError(dataLoadError);
                return false;
            }

            List<string> headers = ParseCsvLine(headerLine);
            Dictionary<string, int> columnIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Count; i++)
                columnIndexes[headers[i].Trim()] = i;

            string[] required = { "country", "year", "population", "continent", "life_exp", "gdp_cap" };
            foreach (string name in required)
            {
                if (!columnIndexes.ContainsKey(name))
                {
                    dataLoadError = "Required CSV column missing: " + name;
                    Debug.LogError(dataLoadError);
                    return false;
                }
            }

            string line;
            int lineNumber = 1;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                List<string> fields = ParseCsvLine(line);
                try
                {
                    CountryData country = new CountryData
                    {
                        Country = fields[columnIndexes["country"]].Trim(),
                        Year = int.Parse(fields[columnIndexes["year"]], CultureInfo.InvariantCulture),
                        Population = long.Parse(fields[columnIndexes["population"]], CultureInfo.InvariantCulture),
                        Continent = fields[columnIndexes["continent"]].Trim(),
                        LifeExpectancy = float.Parse(fields[columnIndexes["life_exp"]], CultureInfo.InvariantCulture),
                        GdpPerCapita = float.Parse(fields[columnIndexes["gdp_cap"]], CultureInfo.InvariantCulture)
                    };
                    countries.Add(country);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Skipping invalid Gapminder CSV row " + lineNumber + ": " + exception.Message);
                }
            }
        }

        if (countries.Count == 0)
        {
            dataLoadError = "No valid country rows were found in the Gapminder CSV.";
            Debug.LogError(dataLoadError);
            return false;
        }

        return true;
    }

    private void CreateCountryChart()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Gapminder Chart Ground";
        ground.transform.position = new Vector3(focusPoint.x, -0.06f, focusPoint.z);
        ground.transform.localScale = new Vector3(1.55f, 1f, 1.55f);
        ground.GetComponent<Renderer>().material = CreateMaterial(new Color(0.12f, 0.16f, 0.2f));

        for (int i = 0; i < countries.Count; i++)
        {
            CountryData data = countries[i];
            if (!continentMaterials.TryGetValue(data.Continent, out Material material))
            {
                Color color = ContinentColors.TryGetValue(data.Continent, out Color knownColor)
                    ? knownColor
                    : new Color(0.65f, 0.68f, 0.72f);
                material = CreateMaterial(color);
                continentMaterials[data.Continent] = material;
            }

            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bar.name = data.Country;
            bar.transform.localScale = new Vector3(0.62f, 0.5f, 0.62f);
            Renderer renderer = bar.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            ChartItem item = new ChartItem { Data = data, GameObject = bar, Renderer = renderer, BaseColor = material.color };
            chartItems.Add(item);
        }

        RemapHeights();
        ApplyContinentFilter();
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    private void RemapHeights()
    {
        if (chartItems.Count == 0)
            return;

        float min = float.MaxValue;
        float max = float.MinValue;
        for (int i = 0; i < chartItems.Count; i++)
        {
            float value = ScaledMetric(chartItems[i].Data);
            min = Mathf.Min(min, value);
            max = Mathf.Max(max, value);
        }

        for (int i = 0; i < chartItems.Count; i++)
        {
            int column = i % GridColumns;
            int row = i / GridColumns;
            float value = ScaledMetric(chartItems[i].Data);
            float normalized = max > min ? Mathf.InverseLerp(min, max, value) : 0.5f;
            float height = Mathf.Lerp(MinBarHeight, MaxBarHeight, normalized);
            chartItems[i].GameObject.transform.position = new Vector3(column * GridSpacing, height * 0.5f, row * GridSpacing);
            chartItems[i].GameObject.transform.localScale = new Vector3(0.62f, height * 0.5f, 0.62f);
        }
    }

    private float ScaledMetric(CountryData data)
    {
        switch (heightMetricIndex)
        {
            case 1: return Mathf.Log10(Mathf.Max(1f, data.GdpPerCapita));
            case 2: return Mathf.Log10(Mathf.Max(1f, data.Population));
            default: return data.LifeExpectancy;
        }
    }

    private void ApplyContinentFilter()
    {
        string selectedContinent = ContinentOptions[continentFilterIndex];
        for (int i = 0; i < chartItems.Count; i++)
        {
            ChartItem item = chartItems[i];
            bool visible = continentFilterIndex == 0 || item.Data.Continent == selectedContinent;
            item.GameObject.SetActive(visible);
            if (!visible && selectedItem == item)
                SetSelected(null);
        }
    }

    private int VisibleCountryCount()
    {
        if (continentFilterIndex == 0)
            return countries.Count;

        int count = 0;
        string continent = ContinentOptions[continentFilterIndex];
        for (int i = 0; i < countries.Count; i++)
            if (countries[i].Continent == continent) count++;
        return count;
    }

    private void InspectAtPointer(Vector2 pointerPosition)
    {
        Ray ray = viewCamera.ScreenPointToRay(pointerPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 500f))
        {
            for (int i = 0; i < chartItems.Count; i++)
            {
                if (chartItems[i].GameObject == hit.collider.gameObject)
                {
                    SetSelected(chartItems[i]);
                    interactionStatus = "Selected " + chartItems[i].Data.Country;
                    return;
                }
            }
        }

        SetSelected(null);
        interactionStatus = "Selection cleared";
    }

    private void SetSelected(ChartItem next)
    {
        if (selectedItem != null)
            selectedItem.Renderer.material.color = selectedItem.BaseColor;

        selectedItem = next;
        if (selectedItem != null)
            selectedItem.Renderer.material.color = new Color(1f, 0.76f, 0.23f);
    }

    private string SelectedCountryDetails()
    {
        if (selectedItem == null)
            return "Click a country column to inspect its data.";

        CountryData data = selectedItem.Data;
        return data.Country + "  •  " + data.Continent + "  •  " + data.Year + "\n" +
               "Life expectancy: " + data.LifeExpectancy.ToString("0.0", CultureInfo.InvariantCulture) + " years\n" +
               "Population: " + data.Population.ToString("N0", CultureInfo.InvariantCulture) + "\n" +
               "GDP per capita: $" + data.GdpPerCapita.ToString("N0", CultureInfo.InvariantCulture);
    }

    private void ResetView()
    {
        continentFilterIndex = 0;
        heightMetricIndex = 0;
        yaw = 0f;
        pitch = 14f;
        cameraDistance = 22f;
        focusPoint = new Vector3((GridColumns - 1) * GridSpacing * 0.5f, 0f, (GridColumns - 1) * GridSpacing * 0.5f);
        SetSelected(null);
        RemapHeights();
        ApplyContinentFilter();
        interactionStatus = "View and filters reset";
        ApplyCamera();
    }

    private void ApplyCamera()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rotation * new Vector3(0f, 8f, -cameraDistance);
        viewCamera.transform.position = focusPoint + offset;
        viewCamera.transform.LookAt(focusPoint);
    }

    private static List<string> ParseCsvLine(string line)
    {
        List<string> fields = new List<string>();
        StringBuilder field = new StringBuilder();
        bool insideQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char current = line[i];
            if (current == '"')
            {
                if (insideQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }
            }
            else if (current == ',' && !insideQuotes)
            {
                fields.Add(field.ToString());
                field.Length = 0;
            }
            else
            {
                field.Append(current);
            }
        }

        fields.Add(field.ToString());
        return fields;
    }

    private static bool PointerIsOnPanel(Vector2 pointerPosition)
    {
        Vector2 guiPosition = new Vector2(pointerPosition.x, Screen.height - pointerPosition.y);
        return new Rect(0f, 0f, 382f, 550f).Contains(guiPosition);
    }

    private static GUIStyle HeaderStyle()
    {
        if (headerStyle == null)
            headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        return headerStyle;
    }

    private static GUIStyle SubtitleStyle()
    {
        if (subtitleStyle == null)
            subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.47f, 0.85f, 0.91f) } };
        return subtitleStyle;
    }

    private static GUIStyle BodyStyle()
    {
        if (bodyStyle == null)
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = Color.white } };
        return bodyStyle;
    }

    private static GUIStyle SmallStyle()
    {
        if (smallStyle == null)
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, wordWrap = true, normal = { textColor = new Color(0.76f, 0.79f, 0.82f) } };
        return smallStyle;
    }
}

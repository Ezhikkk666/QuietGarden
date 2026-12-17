using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QuietGardenGame : MonoBehaviour
{
    const int PlantCount = 4;
    const float WaterPerSecond = 24f;
    readonly Color sky = GardenPalette.NightSky;
    readonly Color ground = GardenPalette.Grass;
    readonly Color[] petalColors = { GardenPalette.Rose, GardenPalette.Butter, GardenPalette.Lavender, GardenPalette.Mint };
    readonly float[] moisture = { 0.22f, 0.08f, 0.18f, 0.12f };
    readonly GameObject[] flowers = new GameObject[PlantCount];
    readonly Transform[] flowerHeads = new Transform[PlantCount];
    readonly List<GameObject> droplets = new List<GameObject>();
    readonly string[] plantNames = { "Лютик", "Мята", "Ромашка", "Колокольчик" };

    Camera cam;
    Canvas canvas;
    Text waterText;
    Text hintText;
    Text bloomText;
    Image waterFill;
    Image[] plantPips = new Image[PlantCount];
    Transform can;
    Transform pond;
    AudioSource chime;
    AudioClip chimeClip;
    float water = 1f;
    float sprinkleTimer;
    int lastBloomCount;
    bool finished;
    bool started;
    RectTransform startButton;
    RectTransform restartButton;
    GameObject titleOverlay;
    GameObject winOverlay;
    Image waterPanel;
    Image hintPanel;
    Image titlePanel;
    Text titleHeader;
    Vector3 pointerWorld;

    void Start()
    {
        Application.targetFrameRate = 60;
        BuildWorld();
        BuildUI();
        chime = gameObject.AddComponent<AudioSource>();
        chime.playOnAwake = false;
        chime.volume = 0.22f;
        chimeClip = MakeChime();
        UpdateUI();
    }

    void Update()
    {
        if (cam == null) return;
        UpdatePointer();
        AnimateWorld();
        bool clicked = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                       (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
        Vector2 screenPoint = Mouse.current != null ? Mouse.current.position.ReadValue() :
                              (Touchscreen.current != null ? Touchscreen.current.primaryTouch.position.ReadValue() : Vector2.zero);
        if (!started)
        {
            if (clicked && RectTransformUtility.RectangleContainsScreenPoint(startButton, screenPoint)) BeginGame();
            return;
        }
        if (finished)
        {
            if (clicked && RectTransformUtility.RectangleContainsScreenPoint(restartButton, screenPoint)) RestartGarden();
            return;
        }

        bool pressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) pressed = true;
        int target = FindPlant(pointerWorld);
        bool overPond = Vector2.Distance(pointerWorld, pond.position) < 1.15f;

        if (pressed && overPond)
        {
            water = Mathf.MoveTowards(water, 1f, Time.deltaTime * 0.75f);
            hintText.text = "Набираем свежую воду...";
        }
        else if (pressed && target >= 0 && water > 0f)
        {
            float old = moisture[target];
            moisture[target] = Mathf.Clamp01(moisture[target] + Time.deltaTime * WaterPerSecond / 100f);
            water = Mathf.Max(0f, water - Time.deltaTime * 0.18f);
            sprinkleTimer -= Time.deltaTime;
            if (sprinkleTimer <= 0f)
            {
                MakeDroplet(pointerWorld, flowers[target].transform.position + Vector3.up * 0.55f);
                sprinkleTimer = 0.055f;
            }
            if (old < 0.65f && moisture[target] >= 0.65f) PlayChime();
            hintText.text = "Капля за каплей — сад просыпается";
            UpdateUI();
        }
        else if (water <= 0.01f)
            hintText.text = "Лейка пустая — набери воды в пруду";
        else
            hintText.text = "Зажми цветок, чтобы полить · пруд пополнит лейку";

        int blooms = CountBloomed();
        if (blooms > lastBloomCount) PlayChime();
        lastBloomCount = blooms;
        if (blooms == PlantCount)
        {
            finished = true;
            hintText.text = "Сад расцвёл. Можно остаться ещё немного 🌙";
            bloomText.text = "ТИХИЙ САД РАСЦВЁЛ";
            winOverlay.SetActive(true);
        }
    }

    void BuildWorld()
    {
        cam = Camera.main;
        if (cam == null) cam = new GameObject("Garden Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.backgroundColor = sky;
        cam.clearFlags = CameraClearFlags.SolidColor;

        MakeCircle("Moon", new Vector3(5.3f, 3.15f, 0), 0.72f, GardenPalette.Moon);
        MakeCircle("Moon glow", new Vector3(5.3f, 3.15f, 0), 1.18f, new Color(GardenPalette.Moon.r, GardenPalette.Moon.g, GardenPalette.Moon.b, 0.12f), -1);
        Random.InitState(19);
        for (int i = 0; i < 38; i++)
        {
            float x = Random.Range(-7.3f, 7.3f);
            float y = Random.Range(0.8f, 4.35f);
            var star = MakeCircle("Star", new Vector3(x, y, 0), Random.Range(0.025f, 0.055f), StarColor());
            star.AddComponent<SoftTwinkle>();
        }
        MakeEllipse("Far hill", new Vector3(-3.4f, -2.7f, 0), 9.4f, 3.2f, GardenPalette.FarHillBlue);
        MakeEllipse("Far hill 2", new Vector3(4.0f, -2.7f, 0), 8.8f, 3.0f, GardenPalette.FarHillGreen);
        MakeRect("Lawn", new Vector3(0, -4.08f, 0), new Vector2(18, 2.4f), ground);
        MakeRect("Path", new Vector3(0, -3.72f, -0.1f), new Vector2(18, 0.28f), GardenPalette.Path);
        MakeRect("Path light", new Vector3(0, -3.56f, -0.12f), new Vector2(18, 0.07f), GardenPalette.PathEdge);

        // A little cottage and warm window make the garden feel lived in.
        MakeRect("Cottage", new Vector3(-6.0f, -1.2f, 0.3f), new Vector2(2.3f, 2.6f), GardenPalette.House);
        var roofLeft = MakeRect("Roof left", new Vector3(-6.5f, 0.42f, 0.18f), new Vector2(1.7f, 0.38f), GardenPalette.Roof);
        roofLeft.transform.rotation = Quaternion.Euler(0, 0, 36f);
        var roofRight = MakeRect("Roof right", new Vector3(-5.45f, 0.42f, 0.18f), new Vector2(1.7f, 0.38f), GardenPalette.Roof);
        roofRight.transform.rotation = Quaternion.Euler(0, 0, -36f);
        MakeRect("Window", new Vector3(-6.05f, -1.1f, -0.1f), new Vector2(0.63f, 0.9f), GardenPalette.Window);
        MakeRect("Window cross", new Vector3(-6.05f, -1.1f, -0.15f), new Vector2(0.08f, 0.9f), GardenPalette.WindowFrame);
        MakeRect("Window cross", new Vector3(-6.05f, -1.1f, -0.15f), new Vector2(0.63f, 0.08f), GardenPalette.WindowFrame);

        for (int i = 0; i < PlantCount; i++) BuildFlower(i, -4.2f + i * 2.8f);

        pond = MakeCircle("Pond", new Vector3(5.9f, -2.72f, -0.2f), 0.88f, GardenPalette.Pond).transform;
        MakeCircle("Pond shimmer", new Vector3(5.72f, -2.59f, -0.25f), 0.28f, new Color(GardenPalette.PondShimmer.r, GardenPalette.PondShimmer.g, GardenPalette.PondShimmer.b, 0.7f));
        MakeCircle("Pond ripple", new Vector3(6.12f, -2.8f, -0.25f), 0.16f, new Color(GardenPalette.PondShimmer.r, GardenPalette.PondShimmer.g, GardenPalette.PondShimmer.b, 0.7f));
        MakeRect("Pond label backing", new Vector3(5.9f, -3.68f, 0), new Vector2(1.7f, 0.34f), new Color(GardenPalette.PondLabel.r, GardenPalette.PondLabel.g, GardenPalette.PondLabel.b, 0.78f));

        var canObj = new GameObject("Watering can cursor");
        can = canObj.transform;
        MakeCircleChild(can, "Can body", new Vector3(0, 0, -0.4f), 0.27f, GardenPalette.Can);
        MakeCircleChild(can, "Can rim", new Vector3(0.25f, 0.03f, -0.41f), 0.13f, GardenPalette.CanRim);
    }

    void BuildFlower(int index, float x)
    {
        var root = new GameObject(plantNames[index]);
        root.transform.position = new Vector3(x, -2.83f, -0.3f);
        flowers[index] = root;
        MakeCircleChild(root.transform, "Pot", new Vector3(0, -0.36f, 0), 0.52f, GardenPalette.Pot);
        MakeCircleChild(root.transform, "Pot rim", new Vector3(0, -0.13f, -0.05f), 0.54f, GardenPalette.PotRim);
        MakeRectChild(root.transform, "Stem", new Vector3(0, 0.34f, 0.03f), new Vector2(0.075f, 0.95f), GardenPalette.Stem);
        MakeCircleChild(root.transform, "Leaf left", new Vector3(-0.2f, 0.35f, 0), 0.24f, GardenPalette.Leaf);
        MakeCircleChild(root.transform, "Leaf right", new Vector3(0.22f, 0.56f, 0), 0.23f, GardenPalette.LeafLight);
        var head = new GameObject("Flower head");
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0, 0.9f, -0.08f);
        flowerHeads[index] = head.transform;
        for (int petal = 0; petal < 7; petal++)
        {
            float angle = petal * Mathf.PI * 2f / 7f;
            var p = MakeCircleChild(head.transform, "Petal", new Vector3(Mathf.Cos(angle) * 0.22f, Mathf.Sin(angle) * 0.22f, 0), 0.22f, petalColors[index]);
            p.transform.localScale = Vector3.zero;
        }
        MakeCircleChild(head.transform, "Heart", Vector3.zero, 0.17f, GardenPalette.FlowerHeart);
    }

    void BuildUI()
    {
        var canvasObject = new GameObject("Garden UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        titlePanel = Panel("Top panel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(650, 142), new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, 0.86f));
        titleHeader = Label("Title", "ТИХИЙ САД", 34, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(520, 48), GardenPalette.Moon, FontStyle.Bold);
        bloomText = Label("Bloom status", "", 17, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -91), new Vector2(500, 26), GardenPalette.UiSoft, FontStyle.Normal);

        waterPanel = Panel("Water panel", new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -42), new Vector2(260, 74), new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, 0.82f));
        waterText = Label("Water text", "Лейка", 18, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -30), new Vector2(210, 24), GardenPalette.UiText, FontStyle.Bold, TextAnchor.MiddleLeft);
        waterText.rectTransform.pivot = new Vector2(0, 0.5f);
        var barBg = Panel("Water bar", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -52), new Vector2(205, 10), GardenPalette.UiBar);
        barBg.rectTransform.pivot = new Vector2(0, 0.5f);
        waterFill = Panel("Water fill", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(205, 10), GardenPalette.Water);
        waterFill.transform.SetParent(barBg.transform, false);
        waterFill.rectTransform.anchorMin = new Vector2(0, 0.5f);
        waterFill.rectTransform.anchorMax = new Vector2(0, 0.5f);
        waterFill.rectTransform.pivot = new Vector2(0, 0.5f);
        hintText = Label("Hint", "Зажми цветок, чтобы полить · пруд пополнит лейку", 18, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(760, 44), GardenPalette.UiText, FontStyle.Normal);
        hintPanel = Panel("Hint backing", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 35), new Vector2(790, 46), new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, 0.80f));
        hintPanel.transform.SetAsFirstSibling();
        for (int i = 0; i < PlantCount; i++)
            plantPips[i] = Panel("Bloom pip", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-72 + i * 48, -116), new Vector2(12, 12), GardenPalette.UiInactive);
        var pondLabel = Label("Pond label", "ПРУД · НАБРАТЬ ВОДУ", 12, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190, 24), GardenPalette.PondShimmer, FontStyle.Bold);
        pondLabel.transform.position = cam.WorldToScreenPoint(new Vector3(5.9f, -3.68f, 0));

        titlePanel.gameObject.SetActive(false);
        titleHeader.gameObject.SetActive(false);
        waterPanel.gameObject.SetActive(false);
        waterText.gameObject.SetActive(false);
        waterFill.gameObject.SetActive(false);
        hintPanel.gameObject.SetActive(false);
        hintText.gameObject.SetActive(false);
        bloomText.gameObject.SetActive(false);
        for (int i = 0; i < PlantCount; i++) plantPips[i].gameObject.SetActive(false);
        titleOverlay = MakeOverlay("Title screen", new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, 0.28f));
        Transform titleContent = MakeOverlayContainer(titleOverlay.transform, "Title content", new Vector2(0, 80));
        MakeOverlayPanel(titleContent, "Title card", new Vector2(560, 300));
        MakeOverlayLabel(titleContent, "Тихий сад", 42, new Vector2(0, 76), new Vector2(500, 60), GardenPalette.Moon, FontStyle.Bold);
        MakeOverlayLabel(titleContent, "Ночной полив — маленькая радость перед сном", 19, new Vector2(0, 25), new Vector2(500, 36), GardenPalette.UiText, FontStyle.Normal);
        MakeOverlayLabel(titleContent, "Полей четыре цветка. Если лейка опустеет,\nнажми на пруд и набери ещё воды.", 17, new Vector2(0, -31), new Vector2(500, 58), GardenPalette.UiSoft, FontStyle.Normal);
        startButton = MakeOverlayButton(titleContent, "Начать полив", new Vector2(0, -111), new Vector2(240, 56));

        winOverlay = MakeOverlay("Bloom screen", new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, 0.28f));
        MakeOverlayPanel(winOverlay.transform, "Bloom card", new Vector2(560, 280));
        MakeOverlayLabel(winOverlay.transform, "Тихий сад расцвёл", 36, new Vector2(0, 55), new Vector2(500, 54), GardenPalette.Moon, FontStyle.Bold);
        MakeOverlayLabel(winOverlay.transform, "Спасибо, что позаботился о цветах", 18, new Vector2(0, 3), new Vector2(500, 38), GardenPalette.UiText, FontStyle.Normal);
        restartButton = MakeOverlayButton(winOverlay.transform, "Ещё раз", new Vector2(0, -68), new Vector2(200, 54));
        winOverlay.SetActive(false);
    }

    void UpdatePointer()
    {
        Vector2 screen = Mouse.current != null ? Mouse.current.position.ReadValue() : (Touchscreen.current != null ? Touchscreen.current.primaryTouch.position.ReadValue() : Vector2.zero);
        pointerWorld = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
        pointerWorld.z = -0.8f;
        can.position = pointerWorld + new Vector3(0.32f, 0.25f, 0);
        can.gameObject.SetActive(pointerWorld.y < 2.55f && pointerWorld.y > -3.45f);
    }

    int FindPlant(Vector2 point)
    {
        for (int i = 0; i < PlantCount; i++)
            if (Vector2.Distance(point, flowers[i].transform.position) < 0.9f) return i;
        return -1;
    }

    void AnimateWorld()
    {
        for (int i = 0; i < PlantCount; i++)
        {
            float growth = Mathf.SmoothStep(0f, 1f, moisture[i]);
            Transform head = flowerHeads[i];
            head.localScale = Vector3.one * Mathf.Lerp(0.48f, 1f, growth);
            head.localPosition = new Vector3(0, Mathf.Lerp(0.49f, 0.9f, growth), -0.08f);
            for (int p = 0; p < head.childCount - 1; p++)
            {
                Transform petal = head.GetChild(p);
                float petalGrowth = Mathf.InverseLerp(0.16f, 0.55f, moisture[i]);
                petal.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, petalGrowth);
            }
            head.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.5f + i) * 3f);
        }
        for (int i = droplets.Count - 1; i >= 0; i--)
            if (droplets[i] == null) droplets.RemoveAt(i);
    }

    void MakeDroplet(Vector3 start, Vector3 end)
    {
        var drop = MakeCircle("Water drop", start, 0.09f, GardenPalette.WaterDrop);
        droplets.Add(drop);
        StartCoroutine(FlyDrop(drop.transform, end));
    }

    IEnumerator FlyDrop(Transform drop, Vector3 end)
    {
        Vector3 start = drop.position;
        float t = 0;
        while (t < 1f && drop != null)
        {
            t += Time.deltaTime * 2.2f;
            Vector3 p = Vector3.Lerp(start, end, t);
            p.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
            drop.position = p;
            yield return null;
        }
        if (drop != null) Destroy(drop.gameObject);
    }

    void BeginGame()
    {
        started = true;
        titleOverlay.SetActive(false);
        waterPanel.gameObject.SetActive(true);
        waterText.gameObject.SetActive(true);
        waterFill.gameObject.SetActive(true);
        hintPanel.gameObject.SetActive(true);
        hintText.gameObject.SetActive(true);
        bloomText.gameObject.SetActive(true);
        for (int i = 0; i < PlantCount; i++) plantPips[i].gameObject.SetActive(true);
        UpdateUI();
    }

    void RestartGarden()
    {
        for (int i = 0; i < PlantCount; i++) moisture[i] = 0.12f;
        water = 1f;
        finished = false;
        winOverlay.SetActive(false);
        UpdateUI();
    }

    int CountBloomed()
    {
        int count = 0;
        foreach (float amount in moisture) if (amount >= 0.98f) count++;
        return count;
    }

    void UpdateUI()
    {
        if (waterText != null) waterText.text = "Лейка  " + Mathf.RoundToInt(water * 100f) + "%";
        if (waterFill != null) waterFill.rectTransform.sizeDelta = new Vector2(205 * water, 10);
        if (bloomText != null) bloomText.text = "";
        for (int i = 0; i < PlantCount; i++)
            if (plantPips[i] != null) plantPips[i].color = moisture[i] >= 0.98f ? petalColors[i] : GardenPalette.UiInactive;
        if (bloomText != null && !finished) bloomText.text = "Цветов расцвело: " + CountBloomed() + " / " + PlantCount;
    }

    void PlayChime()
    {
        if (chime != null && chimeClip != null) chime.PlayOneShot(chimeClip, Random.Range(0.7f, 1.1f));
    }

    AudioClip MakeChime()
    {
        const int rate = 22050;
        int length = (int)(rate * 0.36f);
        float[] samples = new float[length];
        float frequency = 620f + Random.Range(0, 5) * 70f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)rate;
            float fade = Mathf.Exp(-t * 9f);
            samples[i] = (Mathf.Sin(2 * Mathf.PI * frequency * t) + 0.28f * Mathf.Sin(2 * Mathf.PI * frequency * 2f * t)) * fade * 0.24f;
        }
        var clip = AudioClip.Create("Soft glass chime", length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    GameObject MakeOverlay(string name, Color tint)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>(); image.color = tint; image.raycastTarget = false;
        return go;
    }

    Transform MakeOverlayContainer(Transform parent, string name, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        return go.transform;
    }
    void MakeOverlayPanel(Transform parent, string name, Vector2 size)
    {
        var image = Panel(name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size, new Color(GardenPalette.UiPanel.r, GardenPalette.UiPanel.g, GardenPalette.UiPanel.b, .94f));
        image.transform.SetParent(parent, false);
    }

    Text MakeOverlayLabel(Transform parent, string value, int fontSize, Vector2 position, Vector2 size, Color color, FontStyle style)
    {
        var label = Label("Screen text", value, fontSize, new Vector2(.5f, .5f), new Vector2(.5f, .5f), position, size, color, style);
        label.transform.SetParent(parent, false);
        return label;
    }

    RectTransform MakeOverlayButton(Transform parent, string value, Vector2 position, Vector2 size)
    {
        var button = Panel("Garden button", new Vector2(.5f, .5f), new Vector2(.5f, .5f), position, size, GardenPalette.PotRim);
        button.transform.SetParent(parent, false);
        MakeOverlayLabel(parent, value, 20, position, size, GardenPalette.UiText, FontStyle.Bold);
        return button.rectTransform;
    }

    Color StarColor()
    {
        Color color = GardenPalette.Star;
        color.a = Random.Range(.45f, .9f);
        return color;
    }

    Image Panel(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }

    Text Label(string name, string value, int size, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, Color color, FontStyle style, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        var text = go.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.fontStyle = style; text.alignment = alignment; text.color = color; text.raycastTarget = false;
        return text;
    }

    GameObject MakeCircle(string name, Vector3 position, float size, Color color, int order = 0)
    {
        var go = new GameObject(name); go.transform.position = position; go.transform.localScale = Vector3.one * size * 2f;
        var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = GardenShapes.Circle; renderer.color = color; renderer.sortingOrder = order;
        return go;
    }

    GameObject MakeEllipse(string name, Vector3 position, float width, float height, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = new Vector3(width, height, 1);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = GardenShapes.Circle;
        renderer.color = color;
        return go;
    }
    GameObject MakeRect(string name, Vector3 position, Vector2 size, Color color)
    {
        var go = new GameObject(name); go.transform.position = position; go.transform.localScale = new Vector3(size.x, size.y, 1);
        var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = GardenShapes.Pixel; renderer.color = color;
        return go;
    }

    GameObject MakeCircleChild(Transform parent, string name, Vector3 localPosition, float size, Color color)
    {
        var go = MakeCircle(name, Vector3.zero, size, color);
        go.transform.SetParent(parent, false); go.transform.localPosition = localPosition; return go;
    }

    GameObject MakeRectChild(Transform parent, string name, Vector3 localPosition, Vector2 size, Color color)
    {
        var go = MakeRect(name, Vector3.zero, size, color);
        go.transform.SetParent(parent, false); go.transform.localPosition = localPosition; return go;
    }
}

static class GardenShapes
{
    static Sprite circle;
    static Sprite pixel;
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f));
                float a = Mathf.Clamp01(size / 2f - d + 1f);
                texture.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            texture.Apply(); circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size); return circle;
        }
    }
    public static Sprite Pixel
    {
        get
        {
            if (pixel != null) return pixel;
            var texture = Texture2D.whiteTexture; pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1); return pixel;
        }
    }
}

public class SoftTwinkle : MonoBehaviour
{
    float phase;
    SpriteRenderer sprite;
    void Start() { phase = Random.value * 8f; sprite = GetComponent<SpriteRenderer>(); }
    void Update() { if (sprite != null) { var color = sprite.color; color.a = 0.35f + (Mathf.Sin(Time.time * 1.4f + phase) + 1f) * 0.28f; sprite.color = color; } }
}












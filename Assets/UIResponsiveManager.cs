using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class UIResponsiveManager : MonoBehaviour
{
    private RectTransform safeAreaRT;
    private Rect lastSafeArea;

    private Canvas canvas;
    private CanvasScaler scaler;

    private Image bgImage;
    private RectTransform bgRT;

    private RectTransform btnRT;
    private Text btnText;

    [Header("Navigation")]
    [SerializeField] private string inicioSceneName = "InicioScene";

    [Header("Background (Resources)")]
    [Tooltip("Ruta dentro de Assets/Resources, sin extensión. Ej: Backgrounds/fondo")]
    [SerializeField] private string backgroundResourcePath = "Backgrounds/fondo";

    [Header("Button Center Offset")]
    [Tooltip("Offset vertical desde el centro. Negativo baja, positivo sube.")]
    [SerializeField] private float centerOffsetYPx = 0f; // 0 = centro exacto

    [Header("Responsive Settings")]
    [SerializeField] private Vector2 referenceLandscape = new Vector2(1920, 1080);
    [SerializeField] private Vector2 referencePortrait = new Vector2(1080, 1920);

    private bool isLandscapeLast;

    void Awake()
    {
        SetupCanvas();

        CleanupIfExists("Background");
        CleanupIfExists("SafeArea");
        CleanupIfExists("BtnInicio");

        CreateSafeArea();
        CreateBackground();
        CreateInicioButton();

        ApplyAll();
    }

    void Update()
    {
        if (lastSafeArea != Screen.safeArea)
        {
            ApplyAll();
            return;
        }

        bool isLandscapeNow = Screen.width >= Screen.height;
        if (isLandscapeNow != isLandscapeLast)
        {
            ApplyAll();
        }
    }

    void CleanupIfExists(string name)
    {
        var t = canvas.transform.Find(name);
        if (t != null)
        {
            Destroy(t.gameObject);
        }
    }

    void SetupCanvas()
    {
        canvas = FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            GameObject canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            scaler = canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        else
        {
            scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
    }

    void CreateSafeArea()
    {
        GameObject safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(canvas.transform, false);

        safeAreaRT = safeAreaGO.GetComponent<RectTransform>();
        safeAreaRT.anchorMin = Vector2.zero;
        safeAreaRT.anchorMax = Vector2.one;
        safeAreaRT.offsetMin = Vector2.zero;
        safeAreaRT.offsetMax = Vector2.zero;
        safeAreaRT.pivot = new Vector2(0.5f, 0.5f);
    }

    void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        lastSafeArea = safe;

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;

        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        safeAreaRT.anchorMin = min;
        safeAreaRT.anchorMax = max;
        safeAreaRT.offsetMin = Vector2.zero;
        safeAreaRT.offsetMax = Vector2.zero;
    }

    void ApplyScalerForOrientation()
    {
        bool isLandscape = Screen.width >= Screen.height;
        isLandscapeLast = isLandscape;

        scaler.referenceResolution = isLandscape ? referenceLandscape : referencePortrait;
        scaler.matchWidthOrHeight = isLandscape ? 0.5f : 0.75f;
    }

    void CreateBackground()
    {
        GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(canvas.transform, false);

        bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0.5f, 0.5f);
        bgRT.anchorMax = new Vector2(0.5f, 0.5f);
        bgRT.pivot = new Vector2(0.5f, 0.5f);

        bgImage = bgGO.GetComponent<Image>();
        bgImage.raycastTarget = false;

        Sprite bgSprite = Resources.Load<Sprite>(backgroundResourcePath);
        if (bgSprite != null)
        {
            bgImage.sprite = bgSprite;
            bgImage.type = Image.Type.Simple;
        }
        else
        {
            bgImage.color = new Color(0.15f, 0.25f, 0.45f, 1f);
            Debug.LogWarning($"No se encontró el fondo en Resources: '{backgroundResourcePath}'.");
        }

        bgGO.transform.SetAsFirstSibling();
    }

    void ApplyBackgroundCover()
    {
        if (bgImage == null || bgImage.sprite == null) return;

        Vector2 targetSize = ((RectTransform)canvas.transform).rect.size;

        float spriteW = bgImage.sprite.rect.width;
        float spriteH = bgImage.sprite.rect.height;
        if (spriteW <= 0 || spriteH <= 0) return;

        float scale = Mathf.Max(targetSize.x / spriteW, targetSize.y / spriteH);

        bgRT.sizeDelta = new Vector2(spriteW * scale, spriteH * scale);
        bgRT.anchoredPosition = Vector2.zero;
    }

    void CreateInicioButton()
    {
        GameObject buttonGO = new GameObject("BtnInicio", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGO.transform.SetParent(safeAreaRT, false);

        btnRT = buttonGO.GetComponent<RectTransform>();

        ForceButtonCenteredAnchors();

        Image img = buttonGO.GetComponent<Image>();
        img.color = new Color(0.18f, 0.45f, 0.85f, 1f);

        Outline outline = buttonGO.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.55f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button btn = buttonGO.GetComponent<Button>();
        btn.onClick.AddListener(IrAInicio);

        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGO.transform.SetParent(buttonGO.transform, false);

        btnText = textGO.GetComponent<Text>();
        btnText.text = "Inicio";
        btnText.alignment = TextAnchor.MiddleCenter;
        btnText.color = Color.white;
        btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Shadow shadow = textGO.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.6f);
        shadow.effectDistance = new Vector2(2f, -2f);

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;

        buttonGO.transform.SetAsLastSibling();
    }

    void ForceButtonCenteredAnchors()
    {
        if (btnRT == null) return;

        btnRT.anchorMin = new Vector2(0.5f, 0.5f);
        btnRT.anchorMax = new Vector2(0.5f, 0.5f);
        btnRT.pivot = new Vector2(0.5f, 0.5f);
        btnRT.localScale = Vector3.one; 
    }

    void ApplyButtonLayoutResponsive()
    {
        if (btnRT == null) return;

        ForceButtonCenteredAnchors();

        float w = Mathf.Clamp(safeAreaRT.rect.width * 0.45f, 220f, 520f);
        float h = Mathf.Clamp(safeAreaRT.rect.height * 0.09f, 80f, 160f);
        btnRT.sizeDelta = new Vector2(w, h);

        btnRT.anchoredPosition = new Vector2(0f, centerOffsetYPx);

        if (btnText != null)
        {
            btnText.fontSize = Mathf.RoundToInt(Mathf.Clamp(h * 0.42f, 28f, 56f));
        }
    }


    void ApplyAll()
    {
        ApplySafeArea();
        ApplyScalerForOrientation();

        Canvas.ForceUpdateCanvases();

        ApplyBackgroundCover();
        ApplyButtonLayoutResponsive();
    }

    void IrAInicio()
    {
        if (SceneManager.GetSceneByName(inicioSceneName).IsValid())
            SceneManager.LoadScene(inicioSceneName);
        else
            Debug.LogWarning($"La escena '{inicioSceneName}' no existe o no está agregada en Build Settings.");
    }
}

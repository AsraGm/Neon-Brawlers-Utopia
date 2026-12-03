using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Fader global de pantalla negra. Se crea solo si no hay uno en la escena.
/// Usa tiempo sin escalar, así funciona aunque Time.timeScale = 0.
public class ScreenFader : MonoBehaviour
{
    static ScreenFader _instance;

    public static ScreenFader Instance
    {
        get
        {
            if (_instance != null) return _instance;
#if UNITY_2023_1_OR_NEWER
            _instance = FindFirstObjectByType<ScreenFader>();
#else
            _instance = FindObjectOfType<ScreenFader>();
#endif
            if (_instance == null)
                _instance = new GameObject("ScreenFader").AddComponent<ScreenFader>();
            return _instance;
        }
    }

    [SerializeField] int sortingOrder = 999;
    [SerializeField] Color fadeColor = Color.black;

    CanvasGroup _group;

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        Build();
    }

    void Build()
    {
        if (_group != null) return;

        var canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        _group = gameObject.GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        var imgGO = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
        imgGO.transform.SetParent(transform, false);
        var rt = (RectTransform)imgGO.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = imgGO.GetComponent<Image>();
        img.color = fadeColor;
        img.raycastTarget = true;
    }

    /// Lleva el alpha a "target" (0 = transparente, 1 = negro) en "duration" segundos.
    public IEnumerator Fade(float target, float duration)
    {
        Build();
        _group.blocksRaycasts = true; // evita clics mientras se oscurece

        float start = _group.alpha;
        if (duration <= 0f)
        {
            _group.alpha = target;
        }
        else
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            _group.alpha = target;
        }

        _group.blocksRaycasts = target > 0.99f;
    }
}
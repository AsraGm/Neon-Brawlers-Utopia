using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class CinematicTrigger : MonoBehaviour
{
    [Header("Detección")]
    [SerializeField] LayerMask playerLayer;

    [Header("Cinemática")]
    [Tooltip("Carpeta (GameObject con Canvas) que contiene las cinemáticas. Déjala desactivada.")]
    [SerializeField] GameObject cinematicRoot;
    [SerializeField] bool triggerOnce = true;

    [Header("Tiempos del fade (segundos)")]
    [SerializeField, Min(0f)] float fadeToBlackDuration = 0.75f;
    [SerializeField, Min(0f)] float blackHoldDuration = 1f;
    [SerializeField, Min(0f)] float fadeFromBlackDuration = 0.75f;
    [Tooltip("Tiempo en negro al cerrar la cinemática.")]
    [SerializeField, Min(0f)] float closeBlackHoldDuration = 0.25f;

    [Header("Pausa")]
    [SerializeField] bool pauseGame = true;
    [Tooltip("Scripts a desactivar mientras dura la cinemática (ej. mouse look, controlador del jugador).")]
    [SerializeField] Behaviour[] disableWhilePlaying;

    [Header("Gizmo (solo editor)")]
    [SerializeField] Color gizmoColor = new Color(0.2f, 0.8f, 1f, 0.35f);

    [Header("Eventos")]
    [SerializeField] UnityEvent onRevealed;   
    [SerializeField] UnityEvent onClosed;    

    bool _used, _busy, _open;
    float _prevTimeScale = 1f;
    CursorLockMode _prevLock;
    bool _prevCursorVisible;

    void Reset()
    {
        var col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        playerLayer = LayerMask.GetMask("Player");
    }

    void Awake()
    {
        if (cinematicRoot != null) cinematicRoot.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (_busy || _open) return;
        if (triggerOnce && _used) return;
        if ((playerLayer.value & (1 << other.gameObject.layer)) == 0) return;
        if (cinematicRoot == null) return;

        _used = true;
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        _busy = true;
        var fader = ScreenFader.Instance;

        // Pausa desde el inicio para que el jugador no se mueva durante el fade
        if (pauseGame)
        {
            _prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
        }
        SetBehaviours(false);
        _prevLock = Cursor.lockState;
        _prevCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        yield return fader.Fade(1f, fadeToBlackDuration);

        cinematicRoot.SetActive(true);
        yield return new WaitForSecondsRealtime(blackHoldDuration);
        onRevealed?.Invoke();
        yield return fader.Fade(0f, fadeFromBlackDuration);

        _open = true;
        _busy = false;
    }

    /// Llámalo desde el OnClick de tu botón de cerrar.
    public void CloseCinematic()
    {
        if (!_open || _busy) return;
        StartCoroutine(CloseRoutine());
    }

    IEnumerator CloseRoutine()
    {
        _busy = true;
        var fader = ScreenFader.Instance;

        yield return fader.Fade(1f, fadeToBlackDuration);

        cinematicRoot.SetActive(false);
        onClosed?.Invoke();
        if (pauseGame) Time.timeScale = _prevTimeScale;
        SetBehaviours(true);
        Cursor.lockState = _prevLock;
        Cursor.visible = _prevCursorVisible;

        yield return new WaitForSecondsRealtime(closeBlackHoldDuration);
        yield return fader.Fade(0f, fadeFromBlackDuration);

        _open = false;
        _busy = false;
    }

    void SetBehaviours(bool enabled)
    {
        if (disableWhilePlaying == null) return;
        foreach (var b in disableWhilePlaying)
            if (b != null) b.enabled = enabled;
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(col.center, col.size);
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(col.center, col.size);
    }
}
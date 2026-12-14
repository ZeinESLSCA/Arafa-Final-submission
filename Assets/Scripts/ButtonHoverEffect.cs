using UnityEngine;
using UnityEngine.EventSystems;

// Put this on a UI Button: it smoothly grows when the mouse is over it
// (or when it is selected with keyboard/gamepad) and shrinks a little when clicked.
public class ButtonHoverEffect : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] float hoverScale = 1.1f;
    [SerializeField] float pressedScale = 0.95f;
    [SerializeField] float speed = 12f;
    [SerializeField] AudioClip hoverSFX;

    Vector3 normalScale;
    Vector3 targetScale;
    bool isHovered;
    AudioSource audioSource;

    void Awake()
    {
        normalScale = transform.localScale;
        targetScale = normalScale;
        audioSource = GetComponentInParent<AudioSource>();
    }

    void OnDisable()
    {
        // Reset so the button is not stuck big when the menu is hidden and shown again.
        isHovered = false;
        transform.localScale = normalScale;
        targetScale = normalScale;
    }

    void Update()
    {
        // unscaledDeltaTime keeps the effect working even if the game is paused (Time.timeScale = 0).
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, speed * Time.unscaledDeltaTime);
    }

    public void OnPointerEnter(PointerEventData eventData) => Grow();
    public void OnPointerExit(PointerEventData eventData) => Shrink();
    public void OnSelect(BaseEventData eventData) => Grow();
    public void OnDeselect(BaseEventData eventData) => Shrink();

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = normalScale * pressedScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = isHovered ? normalScale * hoverScale : normalScale;
    }

    void Grow()
    {
        if (!isHovered && hoverSFX != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverSFX);
        }
        isHovered = true;
        targetScale = normalScale * hoverScale;
    }

    void Shrink()
    {
        isHovered = false;
        targetScale = normalScale;
    }
}

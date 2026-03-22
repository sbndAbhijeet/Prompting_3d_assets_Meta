using UnityEngine;
using UnityEngine.UI;

public class AutoScroll : MonoBehaviour
{
    public ScrollRect scrollRect;

    void Awake()
    {
        if (scrollRect == null)
        {
            scrollRect = GetComponent<ScrollRect>();

            if (scrollRect == null)
                scrollRect = GetComponentInParent<ScrollRect>();
        }
    }

    void LateUpdate()
    {
        if (scrollRect == null)
            return;

        scrollRect.verticalNormalizedPosition = 0f;
    }

    public void ScrollToBottom()
    {
        if (scrollRect == null)
            return;

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }
}
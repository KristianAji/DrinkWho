using UnityEngine;

public class LogoFloat : MonoBehaviour
{
    [SerializeField] private float amplitude = 10f;
    [SerializeField] private float speed = 1.5f;

    private Vector2 startPos;
    private RectTransform rt;

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
        startPos = rt.anchoredPosition;
    }

    private void Update()
    {
        rt.anchoredPosition = startPos + new Vector2(0, Mathf.Sin(Time.time * speed) * amplitude);
    }
}
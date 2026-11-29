using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Efecto de lluvia / nieve / tormenta hecho con imagenes de UI (no necesita sprites ni particulas). //
// Lo prende Climate segun el clima REAL que trajo la API (WeatherService). //
public class WeatherFX : MonoBehaviour
{
    private class Drop
    {
        public RectTransform Rect;
        public float Speed;
        public float Sway;
    }

    private readonly List<Drop> _drops = new List<Drop>();
    private WeatherService.WeatherKind _kind = WeatherService.WeatherKind.Clear;
    private RectTransform _area;

    private void Awake()
    {
        _area = (RectTransform)transform;
    }

    public void SetKind(WeatherService.WeatherKind kind, bool enabled)
    {
        _kind = enabled ? kind : WeatherService.WeatherKind.Clear;
        int count;
        switch (_kind)
        {
            case WeatherService.WeatherKind.Rain:  count = 90;  break;
            case WeatherService.WeatherKind.Storm: count = 140; break;
            case WeatherService.WeatherKind.Snow:  count = 70;  break;
            default:                               count = 0;   break;
        }
        Build(count);
    }

    private void Build(int count)
    {
        foreach (Drop d in _drops) if (d.Rect != null) Destroy(d.Rect.gameObject);
        _drops.Clear();
        bool snow = _kind == WeatherService.WeatherKind.Snow;
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Drop", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.color = snow ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.75f, 0.85f, 1f, 0.45f);
            RectTransform r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
            r.sizeDelta = snow ? new Vector2(7f, 7f) : new Vector2(2.5f, 34f);
            r.localRotation = snow ? Quaternion.identity : Quaternion.Euler(0f, 0f, -12f);
            Drop d = new Drop
            {
                Rect = r,
                Speed = snow ? Random.Range(60f, 140f) : Random.Range(900f, 1500f),
                Sway = snow ? Random.Range(10f, 40f) : 0f
            };
            r.anchoredPosition = new Vector2(Random.Range(0f, Width), Random.Range(0f, Height));
            _drops.Add(d);
        }
    }

    private float Width => _area.rect.width > 1f ? _area.rect.width : 1920f;
    private float Height => _area.rect.height > 1f ? _area.rect.height : 1080f;

    private void Update()
    {
        if (_drops.Count == 0) return;
        float dt = Time.deltaTime;
        float w = Width, h = Height;
        for (int i = 0; i < _drops.Count; i++)
        {
            Drop d = _drops[i];
            Vector2 p = d.Rect.anchoredPosition;
            p.y -= d.Speed * dt;
            p.x += (d.Sway > 0f ? Mathf.Sin(Time.time + i) * d.Sway : d.Speed * 0.2f) * dt;
            if (p.y < -40f) { p.y = h + 40f; p.x = Random.Range(0f, w); }
            if (p.x > w + 20f) p.x = -20f;
            d.Rect.anchoredPosition = p;
        }
    }
}

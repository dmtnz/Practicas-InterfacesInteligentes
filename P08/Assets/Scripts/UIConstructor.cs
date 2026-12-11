using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Crea por código los elementos de interfaz que usan las dos escenas (Canvas, textos, paneles y botones).
// Así las escenas no dependen de prefabs ni de TextMeshPro.
public static class UIConstructor
{
    static Font fuente;
    public static Font Fuente => fuente != null ? fuente : (fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    public static Canvas Canvas(string nombre)
    {
        var go = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = go.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // el diseño 1920x1080 cabe entero en cualquier proporción (móviles 20:9)

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return canvas;
    }

    // Rectángulo anclado a la esquina superior izquierda, en píxeles de la resolución de referencia
    public static RectTransform Rect(string nombre, Transform padre, float x, float y, float w, float h)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static Image Panel(string nombre, Transform padre, float x, float y, float w, float h, Color color)
    {
        var img = Rect(nombre, padre, x, y, w, h).gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Text Texto(string nombre, Transform padre, float x, float y, float w, float h, int tam,
                             Color color, TextAnchor alineacion = TextAnchor.UpperLeft, FontStyle estilo = FontStyle.Normal)
    {
        var t = Rect(nombre, padre, x, y, w, h).gameObject.AddComponent<Text>();
        t.font = Fuente;
        t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.fontStyle = estilo;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Button Boton(string nombre, Transform padre, float x, float y, float w, float h, string texto,
                               Color fondo, Color colorTexto, UnityEngine.Events.UnityAction accion)
    {
        var img = Panel(nombre, padre, x, y, w, h, fondo);
        var b = img.gameObject.AddComponent<Button>();
        b.onClick.AddListener(accion);
        Texto("Texto", img.transform, 0, 0, w, h, 30, colorTexto, TextAnchor.MiddleCenter, FontStyle.Bold).text = texto;
        return b;
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}

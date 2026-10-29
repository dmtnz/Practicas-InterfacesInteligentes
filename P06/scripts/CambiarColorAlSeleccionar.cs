using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Cambia el color del objeto cuando un interactor (rayo) lo selecciona.
/// Ponlo en el mismo objeto que el XR Grab Interactable.
/// </summary>
public class CambiarColorAlSeleccionar : MonoBehaviour
{
    [SerializeField] private Color colorSeleccionado = Color.red;
    [SerializeField] private bool volverAlColorOriginalAlSoltar = true;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private XRBaseInteractable interactable;
    private Renderer rend;
    private Color colorOriginal;

    private void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        rend = GetComponent<Renderer>();
        colorOriginal = ObtenerColor();
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(AlSeleccionar);
        interactable.selectExited.AddListener(AlSoltar);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(AlSeleccionar);
        interactable.selectExited.RemoveListener(AlSoltar);
    }

    private void AlSeleccionar(SelectEnterEventArgs args) => PonerColor(colorSeleccionado);

    private void AlSoltar(SelectExitEventArgs args)
    {
        if (volverAlColorOriginalAlSoltar)
            PonerColor(colorOriginal);
    }

    private Color ObtenerColor()
    {
        var mat = rend.material;
        return mat.HasProperty(BaseColor) ? mat.GetColor(BaseColor) : mat.color;
    }

    private void PonerColor(Color c)
    {
        var mat = rend.material;
        if (mat.HasProperty(BaseColor)) mat.SetColor(BaseColor, c);
        else mat.color = c;
    }
}

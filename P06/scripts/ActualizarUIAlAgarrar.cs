using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Actualiza un texto de la UI cuando el objeto se agarra o se suelta.
/// Ponlo en el mismo objeto que el XR Grab Interactable y arrastra el texto al campo "Texto".
/// </summary>
public class ActualizarUIAlAgarrar : MonoBehaviour
{
    [SerializeField] private TMP_Text texto;
    [SerializeField] private string nombreObjeto = "Zombi";

    private XRBaseInteractable interactable;
    private int vecesAgarrado;

    private void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        Mostrar($"{nombreObjeto}: cógelo con la mano");
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(AlAgarrar);
        interactable.selectExited.AddListener(AlSoltar);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(AlAgarrar);
        interactable.selectExited.RemoveListener(AlSoltar);
    }

    private void AlAgarrar(SelectEnterEventArgs args)
    {
        vecesAgarrado++;
        Mostrar($"{nombreObjeto} AGARRADO\nVeces: {vecesAgarrado}");
    }

    private void AlSoltar(SelectExitEventArgs args)
    {
        Mostrar($"{nombreObjeto} soltado\nVeces: {vecesAgarrado}");
    }

    private void Mostrar(string mensaje)
    {
        if (texto != null) texto.text = mensaje;
    }
}

using UnityEngine;

public class HideAfterTime : MonoBehaviour
{
    [SerializeField] private float tiempo = 3f;

    private void OnEnable()
    {
        CancelInvoke();
        Invoke(nameof(OcultarObjeto), tiempo);
    }

    private void OcultarObjeto()
    {
        gameObject.SetActive(false);
    }
}
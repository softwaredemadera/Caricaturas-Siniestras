using UnityEngine;

public class ControlAscensor : MonoBehaviour
{
    public Animator animatorAscensor;
    private GameManager gameManager;
    public float retrasoAlCerrar = 0.8f;

    private void Awake()
    {
        gameManager = FindFirstObjectByType<GameManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            CancelInvoke(nameof(CerrarPuertas));
            gameManager.OpenElevator();
            if (animatorAscensor != null)
                animatorAscensor.SetBool("EstaAbierto", true);
            
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Invoke(nameof(CerrarPuertas), retrasoAlCerrar);
            
        }
    }

    private void CerrarPuertas()
    {
        gameManager.OpenElevator();
        if (animatorAscensor != null)
            animatorAscensor.SetBool("EstaAbierto", false);
    }
}

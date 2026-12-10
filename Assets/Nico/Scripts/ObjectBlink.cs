
using UnityEngine;
using System.Collections;

public class ObjectBlink : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private GameObject target;
    [SerializeField] private float blinkInterval = 0.2f;
    [SerializeField] private float blinkDuration = 2f;
    [SerializeField] private AudioSource blinkSound;
    [SerializeField] private bool startBlinking = true;


    private Coroutine blinkCoroutine;

    private void Awake()
    {
        if (target == null)
            target = gameObject;
        if(startBlinking)
            StartBlink(false, false);
    }

    // 1. Parpadea durante un tiempo y termina apagado
    public void BlinkAndOff()
    {
        StartBlink(false, true);
    }

    // 2. Parpadea indefinidamente
    public void BlinkForever()
    {
        StartBlink(false, false);
    }

    // 3. Parpadea durante un tiempo y termina encendido
    public void BlinkAndOn()
    {
        StartBlink(true, true);
    }

    // Enciende directamente
    public void TurnOn()
    {
        StopBlink();
        target.SetActive(true);
    }

    // Apaga directamente
    public void TurnOff()
    {
        StopBlink();
        target.SetActive(false);
    }

    private void StartBlink(bool finalState, bool timed)
    {
        StopBlink();

        blinkCoroutine = StartCoroutine(BlinkRoutine(finalState, timed));
    }

    private void StopBlink()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }
    }

    private IEnumerator BlinkRoutine(bool finalState, bool timed)
    {
        float elapsed = 0f;
        blinkSound?.Play();
        while (!timed || elapsed < blinkDuration)
        {
            target.SetActive(!target.activeSelf);

            yield return new WaitForSeconds(blinkInterval);

            elapsed += blinkInterval;
        }
        blinkSound?.Stop();
        target.SetActive(finalState);
        blinkCoroutine = null;
    }
}

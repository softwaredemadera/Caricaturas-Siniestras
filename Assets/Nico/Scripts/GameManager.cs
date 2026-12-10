using JetBrains.Annotations;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    CameraDamageEffect cameraDamageEffect;
    SoundManager soundManager;
    DamageUIController damageUIController;

    [Header("Texto de misión")]
    [SerializeField] private TMP_Text textMission;

    [SerializeField] private float letterDelay = 0.04f;

    [Header("Stamina")]
    [SerializeField] private Scrollbar staminaBar;

    private Coroutine missionCoroutine;

    PlayerController playerController;
    void Start()
    {
        soundManager = FindFirstObjectByType<SoundManager>();
        cameraDamageEffect = FindFirstObjectByType<CameraDamageEffect>();
        damageUIController = FindFirstObjectByType<DamageUIController>();
        playerController = FindFirstObjectByType<PlayerController>();
    }

    public void SetStamina(float stamina, float maxStamina)
    {
        if (staminaBar == null) return;

        float percentage = Mathf.Clamp01(stamina / maxStamina);
        staminaBar.size = percentage;

        // Con size en 0 el handle se sigue viendo un poco, por eso se oculta
        staminaBar.targetGraphic.gameObject.SetActive(percentage > 0.02f);
    }

    public void SetHealth(float health, float maxHealth)
    {
        if (cameraDamageEffect.SetHealth(health, maxHealth))
        {
            chooseDamagedUI(health, maxHealth);
        }
    }

    public void DamagePlayer()
    {
        playerController.MakeDamage();
    }

    public void OpenElevator()
    {
        soundManager.StopSound("elevator");
        soundManager.PlaySound("elevator");
    }

    public void setMission(string mission)
    {
        if (textMission == null) return;

        // Cancelar animación anterior si existe
        if (missionCoroutine != null)
            StopCoroutine(missionCoroutine);

        missionCoroutine = StartCoroutine(ChangeMission(mission));
    }

    private IEnumerator ChangeMission(string newMission)
    {

        if (newMission == textMission.text)
        {
            yield break; // No hacer nada si la misión es la misma
        }
        // 1. Desaparecer letra por letra
        string currentText = textMission.text;

        for (int i = currentText.Length; i >= 0; i--)
        {
            textMission.text = currentText.Substring(0, i);

            yield return new WaitForSeconds(letterDelay);
        }

        // 2. Aparecer la nueva misión letra por letra
        for (int i = 0; i <= newMission.Length; i++)
        {
            textMission.text = newMission.Substring(0, i);

            yield return new WaitForSeconds(letterDelay);
        }

        missionCoroutine = null;
    }


    public void chooseDamagedUI(float health, float maxHealth)
    {
        float healthPercentage = health / maxHealth;
        StartCoroutine(damage(healthPercentage));
    }

    IEnumerator damage(float healthPercentage)
    {
        if (healthPercentage <= 0f)
        {
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
            yield return new WaitForSeconds(2f);
            soundManager.PlaySound("hit2");
            damageUIController.ShowMuerto();

        }
        else if (healthPercentage <= 0.3f)
        {
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
            yield return new WaitForSeconds(2f);
            soundManager.PlaySound("hit2");
            damageUIController.ShowHerido();

        }
        else
        {
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
            yield return new WaitForSeconds(2f);
            soundManager.PlaySound("hit2");
            damageUIController.ShowGolpeado();

        }
    }

    public void Walk(bool isWalking, float speed)
    {
        if (isWalking)
        {
            soundManager.StartSteps(speed);
        }
        else
        {
            soundManager.StopSteps();
        }
    }
}
